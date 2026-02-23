using HarmonyLib;

namespace ValheimHudRevizualized
{
    public static class HudPatch
    {
        [HarmonyPatch(typeof(Hud), "Awake")]
        [HarmonyPostfix]
        private static void Hud_Awake_Postfix()
        {
            // Clean up any previous custom HUD (scene reload)
            CustomHotbar.Destroy();
            HotkeyBarPatch.ResetState();
        }

        [HarmonyPatch(typeof(Hud), "Update")]
        [HarmonyPostfix]
        private static void Hud_Update_Postfix(Hud __instance)
        {
            // Lazy build — ensures the Canvas and all components are fully initialized
            if (!CustomHotbar.IsBuilt)
                CustomHotbar.Build(__instance.transform);
            CustomHotbar.UpdateSlots();
            CustomHotbar.UpdateBars();
            CustomHotbar.UpdateGuardianPower();
            CustomHotbar.HideVanillaHud(__instance);

        }
    }
}
