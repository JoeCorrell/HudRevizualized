using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimHudRevizualized
{
    /// <summary>
    /// Handles hotbar input (RMB+scroll cycling, keyboard 1-8 tracking, debounced equip)
    /// and hides the vanilla HotkeyBar.
    /// </summary>
    public static class HotkeyBarPatch
    {
        // Reflection fields
        private static readonly FieldInfo ElementsField =
            AccessTools.Field(typeof(HotkeyBar), "m_elements");

        private static readonly FieldInfo SelectedField =
            AccessTools.Field(typeof(HotkeyBar), "m_selected");

        // Selection tracking — synced from vanilla m_selected each frame so keyboard,
        // controller, and all other input methods work identically to vanilla.
        private static int _selectedSlot;

        // Debounce — scroll moves selection instantly, equip fires when scrolling stops
        private static bool _pendingEquip;
        private static int _pendingSlot;

        // ── Public API ────────────────────────────────────────────────────

        public static int GetSelectedSlot() => _selectedSlot;

        internal static void ResetState()
        {
            _selectedSlot = 0;
            _pendingEquip = false;
            _pendingSlot = 0;
        }

        // ── HotkeyBar.Update postfix ────────────────────────────────────

        [HarmonyPatch(typeof(HotkeyBar), "Update")]
        [HarmonyPostfix]
        private static void HotkeyBar_Update_Postfix(HotkeyBar __instance)
        {
            if (SelectedField == null || ElementsField == null) return;

            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead()) return;

            // ── Sync from vanilla — covers keyboard, controller, and any other input ──
            int vanillaSelected = (int)SelectedField.GetValue(__instance);
            if (vanillaSelected >= 0)
                _selectedSlot = vanillaSelected;

            // ── Keyboard 1-8: direct override so it always works even if vanilla misses ──
            for (int i = 0; i < 8; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    _selectedSlot = i;
                    SelectedField.SetValue(__instance, i);
                    break;
                }
            }

            // ── Debounced equip: fire when scrolling stops ──
            if (_pendingEquip)
            {
                float scrollCheck = Input.GetAxis("Mouse ScrollWheel");
                bool stillScrolling = Input.GetMouseButton(1) && scrollCheck != 0f;

                if (!stillScrolling)
                {
                    _pendingEquip = false;
                    player.UseHotbarItem(_pendingSlot + 1);
                }
            }

            // ── RMB + scroll hotbar cycling ──
            if (!Input.GetMouseButton(1)) return;

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll == 0f) return;

            var elements = ElementsField.GetValue(__instance) as IList;
            if (elements == null || elements.Count == 0) return;

            int count = elements.Count;

            if (scroll > 0f)
                _selectedSlot = (_selectedSlot - 1 + count) % count;
            else
                _selectedSlot = (_selectedSlot + 1) % count;

            SelectedField.SetValue(__instance, _selectedSlot);

            _pendingEquip = true;
            _pendingSlot = _selectedSlot;
        }

        // ── Block camera zoom while RMB is held ─────────────────────────
        // When the player holds RMB to scroll through hotbar slots, prevent
        // the scroll value from reaching the camera zoom system.

        [HarmonyPatch(typeof(ZInput), nameof(ZInput.GetMouseScrollWheel))]
        [HarmonyPrefix]
        private static bool ZInput_GetMouseScrollWheel_Prefix(ref float __result)
        {
            if (!Input.GetMouseButton(1)) return true;

            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead()) return true;

            __result = 0f;
            return false;
        }

        // ── Hide the vanilla HotkeyBar ──────────────────────────────────

        [HarmonyPatch(typeof(HotkeyBar), "UpdateIcons")]
        [HarmonyPostfix]
        private static void HotkeyBar_UpdateIcons_Postfix(HotkeyBar __instance)
        {
            var rt = __instance.GetComponent<RectTransform>();
            if (rt != null)
                rt.localPosition = new Vector3(10000f, 0f, 0f);
        }
    }
}
