using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace DanceFix
{
    // A timeline of the friendly Battlegrounds board: every source that moves a card, and the drawn order
    // after each layout. Read-only: nothing here changes what the game does.
    internal static class BoardLog
    {
        private static string _lastOrder = "";

        internal static bool Active =>
            Plugin.LogBoard.Value && GameMgr.Get() != null && GameMgr.Get().IsBattlegrounds();

        internal static bool IsFriendlyBoard(Zone zone) =>
            zone is ZonePlay && zone.m_Side == Player.Side.FRIENDLY;

        internal static string Id(Entity e) => e == null ? "#?" : "#" + e.GetEntityId() + " " + e.GetName();

        internal static void Write(string what)
        {
            var zm = ZoneMgr.Get();
            string phase = zm == null ? "?" : zm.IsBattlegroundShoppingPhase() ? "shop" : zm.IsBattlegroundBattlePhase() ? "combat" : "-";
            Plugin.Log.LogInfo($"[board {Time.realtimeSinceStartup:F2} {phase}] {what}");
        }

        internal static string Order(ZonePlay zone)
        {
            var sb = new StringBuilder();
            foreach (Card c in zone.GetCards())
            {
                Entity e = c.GetEntity();
                if (sb.Length > 0) sb.Append(" | ");
                sb.Append(e == null ? "?" : e.GetEntityId().ToString())
                  .Append(" c").Append(c.GetZonePosition())
                  .Append(" rt").Append(e == null ? 0 : e.GetRealTimeZonePosition());
            }
            return sb.ToString();
        }

        [HarmonyPatch(typeof(ZoneMgr), nameof(ZoneMgr.OnRealTimeZonePosChange))]
        private static class RealTimeSnap
        {
            private static void Prefix(Entity entity)
            {
                if (!Active || entity == null) return;
                Card card = entity.GetCard();
                if (card == null || !IsFriendlyBoard(card.GetZone())) return;
                Write($"rt-snap {Id(entity)} card {card.GetZonePosition()} -> rt {entity.GetRealTimeZonePosition()}");
            }
        }

        [HarmonyPatch(typeof(ZoneMgr), nameof(ZoneMgr.AddPredictedLocalZoneChange))]
        private static class Drop
        {
            private static void Prefix(Card triggerCard, Zone destinationZone, int destinationPos, int predictedPos)
            {
                if (!Active || triggerCard == null || !IsFriendlyBoard(destinationZone)) return;
                Write($"drop {Id(triggerCard.GetEntity())} slot {destinationPos} predicted {predictedPos}");
            }
        }

        [HarmonyPatch(typeof(ZoneMgr), "PostProcessServerChangeList")]
        private static class Replay
        {
            private static void Postfix(ZoneChangeList serverChangeList)
            {
                if (!Active || serverChangeList == null) return;
                var lines = new List<string>();
                foreach (ZoneChange ch in serverChangeList.GetChanges())
                {
                    Entity e = ch.GetEntity();
                    Card card = e?.GetCard();
                    if (card == null || !ch.HasDestinationPosition()) continue;
                    if (!IsFriendlyBoard(ch.GetDestinationZone() ?? card.GetZone())) continue;
                    string kind = ch.HasDestinationZoneChange() ? "enter" : "pos";
                    lines.Add($"{kind} {Id(e)} -> {ch.GetDestinationPosition()} (card {card.GetZonePosition()}, rt {e.GetRealTimeZonePosition()}, task {(ch.GetPowerTask() == null ? "none" : "yes")})");
                }
                if (lines.Count == 0) return;
                var block = serverChangeList.GetTaskList()?.GetBlockStart();
                Write($"replay list {serverChangeList.GetId()} block {(block == null ? "-" : block.BlockType.ToString())} ignorePurePos={serverChangeList.ShouldIgnoreCardZonePurePosChanges()}\n    " + string.Join("\n    ", lines));
            }
        }

        [HarmonyPatch(typeof(ZonePlay), nameof(ZonePlay.UpdateLayout))]
        private static class Layout
        {
            private static void Postfix(ZonePlay __instance)
            {
                if (!Active || !IsFriendlyBoard(__instance)) return;
                string order = Order(__instance);
                if (order == _lastOrder) return;
                _lastOrder = order;
                Write("layout " + order);
            }
        }
    }
}
