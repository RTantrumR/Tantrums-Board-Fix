using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace DanceFix
{
    [BepInPlugin(Guid, "Tantrum's Board Fix", "0.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.rtantrumr.dancefix";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> FixEnabled;
        internal static ConfigEntry<bool> LogBoard;

        private void Awake()
        {
            Log = Logger;
            FixEnabled = Config.Bind("General", "FixEnabled", true,
                "Keep the friendly Battlegrounds board from jumping around while you shop.");
            LogBoard = Config.Bind("Debug", "LogBoard", false,
                "Write every move of the friendly board, and what caused it, to the BepInEx log.");

            var harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            foreach (var m in harmony.GetPatchedMethods())
                Log.LogInfo("patched " + m.DeclaringType?.Name + "." + m.Name);
        }
    }
}
