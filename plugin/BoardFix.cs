using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DanceFix
{
    // In the Battlegrounds shop the client moves your board from every real-time ZONE_POSITION tag, one card
    // per tag, in the middle of a packet (ZoneMgr.OnRealTimeZonePosChange). A packet is often a sequence of
    // intermediate states - a magnetic drop shifts the board +1 then -1, and the magnetic itself gets
    // ZONE_POSITION=0 a line before it leaves PLAY, which sorts it to the far left (Zone.CardSortComparison).
    //
    // Instead: skip those snaps, and once per frame derive the order the real-time state implies and apply it
    // as one move. Cards that are leaving (a magnetic merging, a sold minion) stay where they are drawn.
    internal static class BoardFix
    {
        private const float AnswerTimeout = 3f;

        private static bool _broken;
        private static bool _awaitingAnswer;
        private static float _sentAt;

        private static bool Active
        {
            get
            {
                if (_broken || !Plugin.FixEnabled.Value) return false;
                ZoneMgr zm = ZoneMgr.Get();
                return zm != null && GameState.Get() != null && zm.ShouldIgnorePosChange() && zm.IsBattlegroundShoppingPhase();
            }
        }

        private static void Fail(string where, Exception e)
        {
            _broken = true;
            Plugin.Log.LogError($"board fix off for this session ({where}): {e}");
        }

        private static bool IsFriendlyBoardCard(Entity entity)
        {
            Card card = entity?.GetCard();
            return card != null && BoardLog.IsFriendlyBoard(card.GetZone());
        }

        [HarmonyPatch(typeof(ZoneMgr), nameof(ZoneMgr.OnRealTimeZonePosChange))]
        private static class SkipSnap
        {
            [HarmonyPriority(Priority.Low)]
            private static bool Prefix(Entity entity)
            {
                try { return !(Active && IsFriendlyBoardCard(entity)); }
                catch (Exception e) { Fail("snap", e); return true; }
            }
        }

        // The client sends one action at a time and waits for the next options packet before it can send
        // another (GameState.OnSelectedOptionsSent clears m_options). Until that answer arrives the real-time
        // state does not include the action yet, so placing the board from it would undo a reposition.
        [HarmonyPatch(typeof(GameState), nameof(GameState.SendOption))]
        private static class Sent
        {
            private static void Postfix() { _awaitingAnswer = true; _sentAt = Time.realtimeSinceStartup; }
        }

        [HarmonyPatch(typeof(GameState), nameof(GameState.OnAllOptions))]
        private static class Answered
        {
            private static void Postfix() { _awaitingAnswer = false; }
        }

        [HarmonyPatch(typeof(GameState), nameof(GameState.OnOptionRejected))]
        private static class Rejected
        {
            private static void Postfix() { _awaitingAnswer = false; }
        }

        [HarmonyPatch(typeof(ZoneMgr), "Update")]
        private static class EachFrame
        {
            private static void Postfix()
            {
                try { Reconcile(); }
                catch (Exception e) { Fail("reconcile", e); }
            }
        }

        private static bool IsPlaced(Card card)
        {
            Entity e = card.GetEntity();
            return e != null && e.GetRealTimeZone() == TAG_ZONE.PLAY && e.GetRealTimeZonePosition() > 0
                && !e.HasQueuedControllerTagChange();
        }

        private static void Reconcile()
        {
            if (!Active) return;
            if (_awaitingAnswer && Time.realtimeSinceStartup - _sentAt < AnswerTimeout) return;

            ZoneMgr zm = ZoneMgr.Get();
            if (zm.HasActiveLocalChange()) return;
            if (InputManager.Get() != null && InputManager.Get().GetHeldCard() != null) return;

            ZonePlay zone = zm.FindZoneOfType<ZonePlay>(Player.Side.FRIENDLY);
            if (zone == null) return;
            List<Card> cards = zone.GetCards();
            if (cards.Count == 0) return;
            foreach (Card c in cards)
                if (c == null || c.GetEntity() == null || c.IsBeingDragged) return;

            List<Card> desired = DesiredOrder(cards);

            ZoneChangeList list = null;
            for (int i = 0; i < desired.Count; i++)
            {
                Card card = desired[i];
                int slot = i + 1;
                if (card.GetZonePosition() == slot) continue;
                var change = new ZoneChange();
                change.SetEntity(card.GetEntity());
                change.SetSourceZone(zone);
                change.SetSourceZoneTag(zone.m_ServerTag);
                change.SetSourcePosition(card.GetZonePosition());
                change.SetDestinationPosition(slot);
                change.SetDestinationZone(zone);
                change.SetDestinationZoneTag(zone.m_ServerTag);
                if (list == null) list = new ZoneChangeList();
                change.SetParentList(list);
                list.AddChange(change);
            }
            if (list == null) return;

            if (BoardLog.Active)
            {
                var names = new List<string>();
                foreach (Card c in desired) names.Add(c.GetEntity().GetEntityId() + (IsPlaced(c) ? "" : "*"));
                BoardLog.Write($"fix: {list.GetChanges().Count} card(s) -> [{string.Join(" ", names)}]  (* = leaving, kept in place)");
            }
            zm.ProcessGeneratedLocalChangeLists(new List<ZoneChangeList> { list }, zm.GetCancellationToken());
        }

        // Placed cards in real-time order; each leaving card goes just left of its anchor: the mech it is
        // magnetizing onto, else the next placed card to its right in the order drawn now, else the end.
        private static List<Card> DesiredOrder(List<Card> cards)
        {
            var drawn = new List<Card>(cards);
            drawn.Sort(Zone.CardSortComparison);

            var order = new List<Card>();
            foreach (Card c in drawn) if (IsPlaced(c)) order.Add(c);
            order.Sort((a, b) => a.GetEntity().GetRealTimeZonePosition() - b.GetEntity().GetRealTimeZonePosition());

            for (int i = 0; i < drawn.Count; i++)
            {
                Card c = drawn[i];
                if (IsPlaced(c)) continue;

                Card anchor = null;
                Card mech = c.GetMagneticPlayData()?.m_targetMech;
                if (mech != null && order.Contains(mech) && IsPlaced(mech)) anchor = mech;
                for (int j = i + 1; anchor == null && j < drawn.Count; j++)
                    if (IsPlaced(drawn[j])) anchor = drawn[j];

                int at = anchor == null ? order.Count : order.IndexOf(anchor);
                order.Insert(at, c);
            }
            return order;
        }
    }
}
