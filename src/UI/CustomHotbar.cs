using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimHudRevizualized
{
    /// <summary>
    /// Fully custom HUD that replaces the vanilla hotbar, resource bars, and guardian power icon.
    /// Parented to the Hud canvas — completely independent of the vanilla HotkeyBar hierarchy.
    /// All children use consistent center-center anchors/pivot, no LayoutGroups, no fighting.
    ///
    /// Layout (HudRevizualized_Root local space, Y=0 = root bottom):
    ///   [=====Health=======]        [========Stamina========]  (above slots)
    ///   [1][2][3][4]   [ GP 128px ]   [5][6][7][8]
    ///   [=======Eitr=======]        [======Adrenaline=======]  (below slots)
    ///
    /// Slot positions (center X, with GpGap=140):
    ///   Left:  -318, -246, -174, -102
    ///   Right:  102,  174,  246,  318
    ///   GP icon: 0
    /// Bars are pixel-aligned to their slot group edges (GroupWidth = 280)
    /// </summary>
    public static class CustomHotbar
    {
        // ── Layout constants ──────────────────────────────────────────────
        private const int SlotCount = 8;
        private const int LeftGroupCount = 4;
        private const float SlotSize = 64f;
        private const float SlotSpacing = 8f;
        private const float GpGap = 140f;
        private const float BottomMargin = 45f;
        private const float HudScale = 0.65f;

        // Resource bars
        private const float BarHeight = 22f;
        private const float BarSlotGap = 5f;

        // Guardian power — intentionally larger than slots (128 vs 64) so it dominates the gap
        private const float GpIconSize = 128f;

        // Derived
        private static readonly float GroupWidth =
            LeftGroupCount * SlotSize + (LeftGroupCount - 1) * SlotSpacing; // 280
        private static readonly float HalfGap = GpGap / 2f; // 70

        // ── State ─────────────────────────────────────────────────────────
        private static GameObject _hudRoot;
        private static bool _built;
        public static bool IsBuilt => _built;

        // Slots
        private static Image[] _slotIcons;
        private static GameObject[] _slotSelections;
        private static TextMeshProUGUI[] _slotStackTexts;

        // Resource bars
        private static ResourceBarElement _healthBar;
        private static ResourceBarElement _staminaBar;
        private static ResourceBarElement _eitrBar;
        private static ResourceBarElement _adrenalineBar;

        // Guardian power
        private static GameObject _gpRoot;
        private static Image _gpIconImage;
        private static Image _gpCooldownOverlay;
        private static TextMeshProUGUI _gpCooldownText;

        // Vanilla hiding
        private static RectTransform _vanillaHotkeyBarRT;
        private static readonly Vector3 OffScreen = new Vector3(10000f, 0f, 0f);

        // ── Build ─────────────────────────────────────────────────────────

        public static void Build(Transform hudParent)
        {
            if (_built) return;

            // Parent to the root Canvas for proper screen-relative anchoring
            var canvas = hudParent.GetComponentInParent<Canvas>();
            var parent = canvas != null ? canvas.transform : hudParent;

            // Root container — anchored to bottom-center of screen
            _hudRoot = new GameObject("HudRevizualized_Root", typeof(RectTransform));
            _hudRoot.transform.SetParent(parent, false);
            var rootRT = _hudRoot.GetComponent<RectTransform>();
            rootRT.anchorMin = new Vector2(0.5f, 0f);
            rootRT.anchorMax = new Vector2(0.5f, 0f);
            rootRT.pivot = new Vector2(0.5f, 0f);
            rootRT.anchoredPosition = new Vector2(0f, BottomMargin);
            rootRT.sizeDelta = Vector2.zero;
            rootRT.localScale = new Vector3(HudScale, HudScale, 1f);

            // Transparent look — alpha drives all children; input flags prevent it blocking the game
            var cg = _hudRoot.AddComponent<CanvasGroup>();
            cg.alpha = 0.80f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            // Resolve the game's TMP font before creating any text components.
            // AddComponent<TextMeshProUGUI>() renders nothing without an explicit font in the
            // BepInEx context, so we borrow the font from the game's own live TMP objects.
            ResourceBarElement.GameFont = FindGameFont();

            // Allocate slot arrays
            _slotIcons = new Image[SlotCount];
            _slotSelections = new GameObject[SlotCount];
            _slotStackTexts = new TextMeshProUGUI[SlotCount];

            // Compute slot positions relative to root (bottom-center origin)
            //   Left group right edge at -HalfGap, so left group starts at -(HalfGap + GroupWidth)
            //   Slot center = group start + SlotSize/2 + index * (SlotSize + SlotSpacing)
            float leftStart = -(HalfGap + GroupWidth) + SlotSize / 2f;
            float rightStart = HalfGap + SlotSize / 2f;
            float slotY = SlotSize / 2f;

            for (int i = 0; i < SlotCount; i++)
            {
                float x = i < LeftGroupCount
                    ? leftStart + i * (SlotSize + SlotSpacing)
                    : rightStart + (i - LeftGroupCount) * (SlotSize + SlotSpacing);

                BuildSlot(i, new Vector2(x, slotY));
            }

            // Bar positions — each bar lines up exactly with its slot group
            // (left edge of slot 1 to right edge of slot 4, same for 5-8).
            float leftBarCenterX  = -(HalfGap + GroupWidth / 2f);
            float rightBarCenterX =  (HalfGap + GroupWidth / 2f);

            // Health/Stamina sit ABOVE the slots; Eitr/Adrenaline sit BELOW
            float barAboveY = SlotSize + BarSlotGap + BarHeight / 2f;
            float barBelowY = -(BarSlotGap + BarHeight / 2f);

            var barSize = new Vector2(GroupWidth, BarHeight);

            _healthBar = new ResourceBarElement(
                _hudRoot.transform, "HealthBar", barSize, new Vector2(leftBarCenterX, barAboveY),
                new Color(0.85f, 0.15f, 0.15f, 1f),
                new Color(0.85f, 0.15f, 0.15f, 0.35f),
                isHorizontal: true);

            _staminaBar = new ResourceBarElement(
                _hudRoot.transform, "StaminaBar", barSize, new Vector2(rightBarCenterX, barAboveY),
                new Color(0.50f, 0.43f, 0.0f, 1f),
                new Color(0.50f, 0.43f, 0.0f, 0.35f),
                isHorizontal: true);

            _eitrBar = new ResourceBarElement(
                _hudRoot.transform, "EitrBar", barSize, new Vector2(leftBarCenterX, barBelowY),
                new Color(0.15f, 0.8f, 0.35f, 1f),
                new Color(0.15f, 0.8f, 0.35f, 0.35f),
                isHorizontal: true);

            _adrenalineBar = new ResourceBarElement(
                _hudRoot.transform, "AdrenalineBar", barSize, new Vector2(rightBarCenterX, barBelowY),
                new Color(0.60f, 0.28f, 0.0f, 1f),
                new Color(0.60f, 0.28f, 0.0f, 0.35f),
                isHorizontal: true);

            // Move every bar's text object to be the last children of _hudRoot.
            // This guarantees they render above all bar fill Images regardless of
            // how Unity batches TMP vs Image components within the same canvas layer.
            LiftBarText(_healthBar.TextRectTransform,    leftBarCenterX,  barAboveY, GroupWidth);
            LiftBarText(_staminaBar.TextRectTransform,   rightBarCenterX, barAboveY, GroupWidth);
            LiftBarText(_eitrBar.TextRectTransform,      leftBarCenterX,  barBelowY, GroupWidth);
            LiftBarText(_adrenalineBar.TextRectTransform, rightBarCenterX, barBelowY, GroupWidth);

            BuildGuardianIcon(slotY);

            _built = true;
        }

        // ── Slot construction ─────────────────────────────────────────────

        private static void BuildSlot(int index, Vector2 center)
        {
            // Slot root — fixed size, centered pivot
            var root = new GameObject($"Slot_{index}", typeof(RectTransform));
            root.transform.SetParent(_hudRoot.transform, false);
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(SlotSize, SlotSize);
            rt.anchoredPosition = center;

            // Render order (first sibling = furthest back):
            // 1. Selection border  (golden highlight, extends 3px beyond slot edges)
            // 2. Slot background   (dark grey panel tint)
            // 3. Item icon         (item sprite, slightly inset)
            // 4. Stack count text  (bottom-right corner)
            // 5. Key binding text  (top-left corner, subtle)

            // 1) Selection highlight — extends beyond slot for a border-glow effect
            var selGo = new GameObject("Selection", typeof(RectTransform), typeof(Image));
            selGo.transform.SetParent(root.transform, false);
            var selRT = selGo.GetComponent<RectTransform>();
            selRT.anchorMin = Vector2.zero;
            selRT.anchorMax = Vector2.one;
            selRT.offsetMin = new Vector2(-3f, -3f);
            selRT.offsetMax = new Vector2(3f, 3f);
            var selImg = selGo.GetComponent<Image>();
            selImg.sprite = ResourceBarElement.WhiteSprite;
            selImg.type = Image.Type.Simple;
            selImg.color = new Color(1f, 0.85f, 0.2f, 0.7f);
            selImg.raycastTarget = false;
            selGo.SetActive(false);
            _slotSelections[index] = selGo;

            // 2) Background — SlotBackground.png stretched to fill
            var bgGo = new GameObject("SlotBG", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(root.transform, false);
            var bgRT = bgGo.GetComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero;
            bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = ResourceBarElement.WhiteSprite;
            bgImg.type = Image.Type.Simple;
            bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.90f);
            bgImg.raycastTarget = false;

            // 3) Item icon — centered, slightly inset from edges
            var iconGo = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(root.transform, false);
            var iconRT = iconGo.GetComponent<RectTransform>();
            iconRT.anchorMin = iconRT.anchorMax = iconRT.pivot = new Vector2(0.5f, 0.5f);
            iconRT.sizeDelta = new Vector2(SlotSize - 8f, SlotSize - 8f);
            iconRT.anchoredPosition = Vector2.zero;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.enabled = false;
            _slotIcons[index] = iconImg;

            // 4) Stack count text — bottom-right corner
            var stackGo = new GameObject("StackText", typeof(RectTransform));
            stackGo.transform.SetParent(root.transform, false);
            var stackRT = stackGo.GetComponent<RectTransform>();
            stackRT.anchorMin = new Vector2(1f, 0f);
            stackRT.anchorMax = new Vector2(1f, 0f);
            stackRT.pivot = new Vector2(1f, 0f);
            stackRT.sizeDelta = new Vector2(SlotSize, 16f);
            stackRT.anchoredPosition = new Vector2(-2f, 2f);
            var stackTmp = stackGo.AddComponent<TextMeshProUGUI>();
            if (ResourceBarElement.GameFont != null) stackTmp.font = ResourceBarElement.GameFont;
            stackTmp.fontSize = 11f;
            stackTmp.alignment = TextAlignmentOptions.BottomRight;
            stackTmp.color = Color.white;
            stackTmp.raycastTarget = false;
            _slotStackTexts[index] = stackTmp;

            // 5) Key binding label — top-left corner, subtle
            var bindGo = new GameObject("BindingText", typeof(RectTransform));
            bindGo.transform.SetParent(root.transform, false);
            var bindRT = bindGo.GetComponent<RectTransform>();
            bindRT.anchorMin = new Vector2(0f, 1f);
            bindRT.anchorMax = new Vector2(0f, 1f);
            bindRT.pivot = new Vector2(0f, 1f);
            bindRT.sizeDelta = new Vector2(20f, 14f);
            bindRT.anchoredPosition = new Vector2(2f, -2f);
            var bindTmp = bindGo.AddComponent<TextMeshProUGUI>();
            if (ResourceBarElement.GameFont != null) bindTmp.font = ResourceBarElement.GameFont;
            bindTmp.fontSize = 9f;
            bindTmp.alignment = TextAlignmentOptions.TopLeft;
            bindTmp.color = new Color(1f, 1f, 1f, 0.5f);
            bindTmp.raycastTarget = false;
            bindTmp.text = (index + 1).ToString();
        }

        // ── Guardian power icon ───────────────────────────────────────────

        private static void BuildGuardianIcon(float centerY)
        {
            float totalSize = GpIconSize + 4f;

            // Root container
            _gpRoot = new GameObject("GPRoot", typeof(RectTransform));
            _gpRoot.transform.SetParent(_hudRoot.transform, false);
            var gpRT = _gpRoot.GetComponent<RectTransform>();
            gpRT.anchorMin = gpRT.anchorMax = gpRT.pivot = new Vector2(0.5f, 0.5f);
            gpRT.sizeDelta = new Vector2(totalSize, totalSize);
            gpRT.anchoredPosition = new Vector2(0f, centerY);

            // Background panel — dark grey tint (no external sprite)
            var bgGo = new GameObject("GPIconBG", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(_gpRoot.transform, false);
            var bgRT = bgGo.GetComponent<RectTransform>();
            bgRT.anchorMin = bgRT.anchorMax = bgRT.pivot = new Vector2(0.5f, 0.5f);
            bgRT.sizeDelta = new Vector2(totalSize, totalSize);
            bgRT.anchoredPosition = Vector2.zero;
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = ResourceBarElement.WhiteSprite;
            bgImg.type = Image.Type.Simple;
            bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.90f);
            bgImg.raycastTarget = false;

            // Power icon
            var iconGo = new GameObject("GPIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(_gpRoot.transform, false);
            var iconRT = iconGo.GetComponent<RectTransform>();
            iconRT.anchorMin = iconRT.anchorMax = iconRT.pivot = new Vector2(0.5f, 0.5f);
            iconRT.sizeDelta = new Vector2(GpIconSize, GpIconSize);
            iconRT.anchoredPosition = Vector2.zero;
            _gpIconImage = iconGo.GetComponent<Image>();
            _gpIconImage.preserveAspect = true;
            _gpIconImage.raycastTarget = false;

            // Radial cooldown overlay
            var cdGo = new GameObject("GPCooldown", typeof(RectTransform), typeof(Image));
            cdGo.transform.SetParent(_gpRoot.transform, false);
            var cdRT = cdGo.GetComponent<RectTransform>();
            cdRT.anchorMin = cdRT.anchorMax = cdRT.pivot = new Vector2(0.5f, 0.5f);
            cdRT.sizeDelta = new Vector2(GpIconSize, GpIconSize);
            cdRT.anchoredPosition = Vector2.zero;
            _gpCooldownOverlay = cdGo.GetComponent<Image>();
            _gpCooldownOverlay.sprite = ResourceBarElement.WhiteSprite;
            _gpCooldownOverlay.type = Image.Type.Filled;
            _gpCooldownOverlay.fillMethod = Image.FillMethod.Radial360;
            _gpCooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
            _gpCooldownOverlay.fillClockwise = true;
            _gpCooldownOverlay.color = new Color(0f, 0f, 0f, 0.65f);
            _gpCooldownOverlay.fillAmount = 0f;
            _gpCooldownOverlay.raycastTarget = false;

            // Cooldown text below icon
            var textGo = new GameObject("GPCooldownText", typeof(RectTransform));
            textGo.transform.SetParent(_gpRoot.transform, false);
            var textRT = textGo.GetComponent<RectTransform>();
            textRT.anchorMin = textRT.anchorMax = textRT.pivot = new Vector2(0.5f, 0.5f);
            textRT.sizeDelta = new Vector2(GpIconSize + 20f, 18f);
            textRT.anchoredPosition = new Vector2(0f, -(GpIconSize / 2f + 11f));
            _gpCooldownText = textGo.AddComponent<TextMeshProUGUI>();
            if (ResourceBarElement.GameFont != null) _gpCooldownText.font = ResourceBarElement.GameFont;
            _gpCooldownText.fontSize = 11f;
            _gpCooldownText.alignment = TextAlignmentOptions.Center;
            _gpCooldownText.color = Color.white;
            _gpCooldownText.raycastTarget = false;
        }

        // ── Per-frame updates ─────────────────────────────────────────────

        /// <summary>
        /// Reads item data from the player's inventory and selection state
        /// from the vanilla HotkeyBar, then updates all custom slot visuals.
        /// </summary>
        public static void UpdateSlots()
        {
            if (!_built) return;

            var player = Player.m_localPlayer;
            if (player == null || player.IsDead())
            {
                SetAllVisible(false);
                return;
            }

            SetAllVisible(true);

            var inventory = player.GetInventory();
            if (inventory == null) return;

            int selected = HotkeyBarPatch.GetSelectedSlot();

            for (int i = 0; i < SlotCount; i++)
            {
                var item = inventory.GetItemAt(i, 0);

                if (item != null)
                {
                    _slotIcons[i].sprite = item.GetIcon();
                    _slotIcons[i].enabled = true;

                    _slotStackTexts[i].text = item.m_shared.m_maxStackSize > 1
                        ? item.m_stack.ToString()
                        : "";
                }
                else
                {
                    _slotIcons[i].enabled = false;
                    _slotStackTexts[i].text = "";
                }

                // Highlight the selected slot AND any slot whose item is currently equipped
                // (e.g. weapon in slot 1 + shield in slot 5 both glow)
                bool highlight = (i == selected);
                if (!highlight && item != null)
                    highlight = player.IsItemEquiped(item);
                _slotSelections[i].SetActive(highlight);
            }
        }

        /// <summary>
        /// Reads player resource values and updates the 4 animated bars.
        /// </summary>
        public static void UpdateBars()
        {
            if (!_built) return;

            var player = Player.m_localPlayer;
            if (player == null || player.IsDead()) return;

            float dt = Time.deltaTime;
            _healthBar.UpdateValue(player.GetHealth(), player.GetMaxHealth(), dt);
            _staminaBar.UpdateValue(player.GetStamina(), player.GetMaxStamina(), dt);
            _eitrBar.UpdateValue(player.GetEitr(), player.GetMaxEitr(), dt);
            _adrenalineBar.UpdateValue(player.GetAdrenaline(), player.GetMaxAdrenaline(), dt);
        }

        /// <summary>
        /// Reads guardian power state and updates the icon, cooldown overlay, and text.
        /// </summary>
        public static void UpdateGuardianPower()
        {
            if (!_built || _gpIconImage == null) return;

            var player = Player.m_localPlayer;
            if (player == null || player.IsDead()) return;

            player.GetGuardianPowerHUD(out var se, out var cooldown);

            if (se != null)
            {
                _gpIconImage.gameObject.SetActive(true);
                _gpIconImage.sprite = se.m_icon;
                _gpIconImage.color = cooldown <= 0f ? Color.white : new Color(1f, 1f, 1f, 0.5f);

                _gpCooldownText.gameObject.SetActive(true);
                if (cooldown > 0f)
                {
                    _gpCooldownOverlay.gameObject.SetActive(true);
                    _gpCooldownOverlay.fillAmount = Mathf.Clamp01(cooldown);
                    _gpCooldownText.text = StatusEffect.GetTimeString(cooldown);
                    _gpCooldownText.color = Color.white;
                }
                else
                {
                    _gpCooldownOverlay.gameObject.SetActive(false);
                    _gpCooldownText.text = "Ready";
                    _gpCooldownText.color = new Color(0.4f, 1f, 0.4f, 1f);
                }
            }
            else
            {
                _gpIconImage.sprite = null;
                _gpIconImage.color = new Color(0.2f, 0.2f, 0.2f, 0.5f);
                _gpCooldownOverlay.gameObject.SetActive(false);
                _gpCooldownText.gameObject.SetActive(false);
            }
        }

        // ── Vanilla hiding ────────────────────────────────────────────────

        /// <summary>
        /// Moves all vanilla HUD elements offscreen every frame.
        /// The vanilla HotkeyBar stays alive (just invisible) so keyboard
        /// selection (1-8) and our RMB+scroll logic continue to work.
        /// </summary>
        public static void HideVanillaHud(Hud hud)
        {
            if (hud.m_healthBarRoot != null) hud.m_healthBarRoot.localPosition = OffScreen;
            if (hud.m_staminaBar2Root != null) hud.m_staminaBar2Root.localPosition = OffScreen;
            if (hud.m_eitrBarRoot != null) hud.m_eitrBarRoot.localPosition = OffScreen;
            if (hud.m_adrenalineBarRoot != null) hud.m_adrenalineBarRoot.localPosition = OffScreen;
            if (hud.m_gpRoot != null) hud.m_gpRoot.localPosition = OffScreen;
            if (hud.m_foodBarRoot != null) hud.m_foodBarRoot.localPosition = OffScreen;

            // Cache and hide the vanilla HotkeyBar
            if (_vanillaHotkeyBarRT == null)
            {
                var hkb = hud.GetComponentInChildren<HotkeyBar>();
                if (hkb != null)
                    _vanillaHotkeyBarRT = hkb.GetComponent<RectTransform>();
            }
            if (_vanillaHotkeyBarRT != null)
                _vanillaHotkeyBarRT.localPosition = OffScreen;

            // Hide any additional food/health elements not covered by the direct field hiding above
            ResolveExtraFoodElements(hud);
            if (_extraFoodElements != null)
                foreach (var t in _extraFoodElements)
                    if (t != null) t.localPosition = OffScreen;
        }

        // One-time scan for food-related elements not covered by m_foodBarRoot
        private static Transform[] _extraFoodElements;
        private static bool _foodFieldsResolved;

        private static void ResolveExtraFoodElements(Hud hud)
        {
            if (_foodFieldsResolved) return;
            _foodFieldsResolved = true;

            var list = new List<Transform>();

            // Scan the Hud's entire child hierarchy for GameObjects whose names contain
            // "food" or "health". Catches any elements not covered by the direct field hiding above.
            // GameObject names are stable across game updates; private field names are not.
            foreach (var t in hud.GetComponentsInChildren<Transform>(true))
            {
                if (t == hud.transform) continue;
                // Skip our own custom HUD elements — the Hud hierarchy includes the Canvas,
                // so GetComponentsInChildren would otherwise find "HealthBar" inside _hudRoot.
                if (_hudRoot != null && t.IsChildOf(_hudRoot.transform)) continue;
                var n = t.gameObject.name;
                if (n.IndexOf("food",   System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("health", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    list.Add(t);
            }

            _extraFoodElements = list.Count > 0 ? list.ToArray() : null;
        }

        // ── Lifecycle ─────────────────────────────────────────────────────

        /// <summary>
        /// Destroys the entire custom HUD tree and clears all references.
        /// Called on scene reload / Hud.Awake to prepare for a fresh build.
        /// </summary>
        public static void Destroy()
        {
            if (_hudRoot != null) Object.Destroy(_hudRoot);

            ResourceBarElement.GameFont = null;
            _hudRoot = null;
            _slotIcons = null;
            _slotSelections = null;
            _slotStackTexts = null;
            _healthBar = null;
            _staminaBar = null;
            _eitrBar = null;
            _adrenalineBar = null;
            _gpRoot = null;
            _gpIconImage = null;
            _gpCooldownOverlay = null;
            _gpCooldownText = null;
            _vanillaHotkeyBarRT = null;
            _extraFoodElements = null;
            _foodFieldsResolved = false;
            _built = false;
        }

        /// <summary>
        /// Searches the live scene for any TextMeshProUGUI that already has a valid font asset.
        /// Called once per build so all our TMP components get an explicit font — without this,
        /// TMP renders nothing in the BepInEx mod context when its settings asset isn't auto-loaded.
        /// </summary>
        private static TMPro.TMP_FontAsset FindGameFont()
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>(UnityEngine.FindObjectsSortMode.None))
                if (t.font != null) return t.font;
            return null;
        }

        /// <summary>
        /// Reparents a bar's text RectTransform to _hudRoot as its last child and sets
        /// its position/size to match the bar it belongs to. Being the last siblings of
        /// _hudRoot means these text objects are drawn on top of all fill Images.
        /// </summary>
        private static void LiftBarText(RectTransform textRT, float cx, float cy, float barWidth)
        {
            textRT.SetParent(_hudRoot.transform, false);
            textRT.anchorMin = textRT.anchorMax = textRT.pivot = new Vector2(0.5f, 0.5f);
            textRT.anchoredPosition = new Vector2(cx, cy);
            textRT.sizeDelta = new Vector2(barWidth - 4f, BarHeight + 4f);
        }

        private static void SetAllVisible(bool visible)
        {
            if (_hudRoot != null) _hudRoot.SetActive(visible);
        }
    }
}
