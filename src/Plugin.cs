using BepInEx;
using HarmonyLib;

namespace ValheimHudRevizualized
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.shadow.hudrevizualized";
        public const string PluginName = "Valheim HUD Revizualized";
        public const string PluginVersion = "0.2.0";

        private Harmony _harmony;

        private void Awake()
        {
            _harmony = new Harmony(PluginGUID);
            _harmony.PatchAll(typeof(HotkeyBarPatch));
            _harmony.PatchAll(typeof(HudPatch));
            Logger.LogInfo($"{PluginName} v{PluginVersion} loaded.");
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }
    }
}
