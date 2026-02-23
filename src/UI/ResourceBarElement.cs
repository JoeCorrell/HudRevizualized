using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimHudRevizualized
{
    public class ResourceBarElement
    {
        private const float FastBarSpeed = 8f;
        private const float SlowDecaySpeed = 1.5f;
        private const float SlowGainSpeed = 6f;

        // Fill bars are inset from the bar edges so the background texture border is always visible
        private const float FillInset = 2f;

        private readonly bool _isHorizontal;

        private readonly GameObject _root;
        private readonly RectTransform _rootRT;
        private readonly RectTransform _bgRT;
        private readonly Image _slowBarImage;
        private readonly RectTransform _slowBarRT;
        private readonly Image _fastBarImage;
        private readonly RectTransform _fastBarRT;
        private readonly TextMeshProUGUI _valueText;
        private readonly GameObject _textRoot;

        private float _currentFast;
        private float _currentSlow;
        private float _targetValue;

        // Set once per build from a live game TMP component so text always has a valid font.
        public static TMPro.TMP_FontAsset GameFont { get; set; }

        // Shared 1x1 white sprite for fill images
        private static Sprite _whiteSprite;
        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite == null)
                {
                    var tex = new Texture2D(4, 4);
                    for (int x = 0; x < 4; x++)
                        for (int y = 0; y < 4; y++)
                            tex.SetPixel(x, y, Color.white);
                    tex.Apply();
                    _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                }
                return _whiteSprite;
            }
        }

        // Vertical gradient sprite — top bright (1.0), bottom dark (0.40).
        // Used as the fill image sprite so bar fills have natural top-lit depth.
        private static Sprite _gradientSprite;
        public static Sprite GradientSprite
        {
            get
            {
                if (_gradientSprite == null)
                {
                    const int w = 4, h = 32;
                    var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    tex.filterMode = FilterMode.Bilinear;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    for (int y = 0; y < h; y++)
                    {
                        float t = y / (float)(h - 1);          // 0=bottom, 1=top in UV
                        float b = Mathf.Lerp(0.40f, 1.0f, t); // bottom darker, top brighter
                        var c = new Color(b, b, b, 1f);
                        for (int x = 0; x < w; x++)
                            tex.SetPixel(x, y, c);
                    }
                    tex.Apply();
                    _gradientSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
                }
                return _gradientSprite;
            }
        }

        /// <summary>
        /// Creates a resource bar.
        /// isHorizontal=true  → fills left-to-right, BarBackground.png used without rotation.
        /// isHorizontal=false → fills bottom-to-top, BarBackground.png rotated 90°.
        /// </summary>
        public ResourceBarElement(
            Transform parent,
            string name,
            Vector2 size,
            Vector2 position,
            Color fastColor,
            Color slowColor,
            bool isHorizontal = false)
        {
            _isHorizontal = isHorizontal;

            // Root container
            _root = new GameObject(name, typeof(RectTransform));
            _root.transform.SetParent(parent, false);
            _rootRT = _root.GetComponent<RectTransform>();
            _rootRT.anchorMin = _rootRT.anchorMax = _rootRT.pivot = new Vector2(0.5f, 0.5f);
            _rootRT.sizeDelta = size;
            _root.transform.localPosition = new Vector3(position.x, position.y, 0f);

            // Background — dark grey panel tint (no external sprite)
            var bgGo = new GameObject(name + "_BG", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(_root.transform, false);
            _bgRT = bgGo.GetComponent<RectTransform>();
            _bgRT.anchorMin = _bgRT.anchorMax = _bgRT.pivot = new Vector2(0.5f, 0.5f);
            _bgRT.anchoredPosition = Vector2.zero;
            SetBgSize(size);

            var bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = WhiteSprite;
            bgImg.type = Image.Type.Simple;
            bgImg.color = new Color(0.10f, 0.10f, 0.10f, 1.0f);
            bgImg.raycastTarget = false;

            // Fill bars (inset so background border is always visible)
            var fillSize = FillSize(size);

            var slowImg = CreateFilledImage(_root.transform, name + "_Slow", fillSize, slowColor, isHorizontal);
            _slowBarImage = slowImg;
            _slowBarRT = slowImg.GetComponent<RectTransform>();

            var fastImg = CreateFilledImage(_root.transform, name + "_Fast", fillSize, fastColor, isHorizontal);
            _fastBarImage = fastImg;
            _fastBarRT = fastImg.GetComponent<RectTransform>();

            // Value text — parented here temporarily; caller moves it to the HUD root so it
            // renders above every fill Image regardless of per-canvas batch ordering.
            _textRoot = new GameObject(name + "_Text", typeof(RectTransform));
            _textRoot.transform.SetParent(_root.transform, false);
            var textRT = _textRoot.GetComponent<RectTransform>();
            textRT.anchorMin = textRT.anchorMax = textRT.pivot = new Vector2(0.5f, 0.5f);

            _valueText = _textRoot.AddComponent<TextMeshProUGUI>();
            if (GameFont != null) _valueText.font = GameFont;
            _valueText.alignment = TextAlignmentOptions.Center;
            _valueText.color = Color.white;
            _valueText.enableAutoSizing = false;
            _valueText.overflowMode = TextOverflowModes.Overflow;
            _valueText.raycastTarget = false;

            PositionText(textRT, size);
        }

        /// <summary>Rect transform of the value text — moved to HUD root by caller after build.</summary>
        public RectTransform TextRectTransform => _textRoot.GetComponent<RectTransform>();

        public void UpdateValue(float current, float max, float deltaTime)
        {
            _targetValue = (max > 0f) ? Mathf.Clamp01(current / max) : 0f;

            _currentFast = Mathf.MoveTowards(_currentFast, _targetValue, deltaTime * FastBarSpeed);

            if (_targetValue < _currentSlow)
                _currentSlow = Mathf.MoveTowards(_currentSlow, _targetValue, deltaTime * SlowDecaySpeed);
            else
                _currentSlow = Mathf.MoveTowards(_currentSlow, _targetValue, deltaTime * SlowGainSpeed);

            _fastBarImage.fillAmount = _currentFast;
            _slowBarImage.fillAmount = _currentSlow;

            _valueText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        public void SetVisible(bool visible) => _root.SetActive(visible);

        public void DestroyElement()
        {
            if (_root != null) Object.Destroy(_root);
        }

        public void SetPosition(Vector2 pos)
        {
            _root.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        }

        /// <summary>
        /// Resizes the bar, background, and fills. Call from PositionElements when slot layout is known.
        /// </summary>
        public void SetSize(Vector2 size)
        {
            _rootRT.sizeDelta = size;
            SetBgSize(size);

            var fillSize = FillSize(size);
            _slowBarRT.sizeDelta = fillSize;
            _fastBarRT.sizeDelta = fillSize;

            PositionText(_valueText.rectTransform, size);
        }

        // ── helpers ────────────────────────────────────────────────────────

        private Vector2 FillSize(Vector2 size) =>
            new Vector2(size.x - FillInset * 2f, size.y - FillInset * 2f);

        private void SetBgSize(Vector2 size)
        {
            if (_isHorizontal)
            {
                _bgRT.sizeDelta = size;
                _bgRT.localRotation = Quaternion.identity;
            }
            else
            {
                _bgRT.sizeDelta = new Vector2(size.y, size.x); // swap so 90° rotation covers the bar
                _bgRT.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        private void PositionText(RectTransform textRT, Vector2 size)
        {
            if (_isHorizontal)
            {
                // Show value centered inside the horizontal bar
                textRT.sizeDelta = new Vector2(size.x - 4f, size.y + 4f);
                textRT.anchoredPosition = Vector2.zero;
                _valueText.fontSize = 12f;
                _valueText.fontStyle = TMPro.FontStyles.Bold;
            }
            else
            {
                // Show value below the vertical bar
                textRT.sizeDelta = new Vector2(60f, 16f);
                textRT.anchoredPosition = new Vector2(0f, -(size.y * 0.5f + 10f));
                _valueText.fontSize = 11f;
                _valueText.fontStyle = TMPro.FontStyles.Normal;
            }
        }

        private static Image CreateFilledImage(Transform parent, string name, Vector2 size,
            Color color, bool isHorizontal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.sprite = GradientSprite;
            img.type = Image.Type.Filled;
            img.color = color;
            img.raycastTarget = false;

            if (isHorizontal)
            {
                img.fillMethod = Image.FillMethod.Horizontal;
                img.fillOrigin = (int)Image.OriginHorizontal.Left;
            }
            else
            {
                img.fillMethod = Image.FillMethod.Vertical;
                img.fillOrigin = (int)Image.OriginVertical.Bottom;
            }

            img.fillAmount = 0f;
            return img;
        }
    }
}
