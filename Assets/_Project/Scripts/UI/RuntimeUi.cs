using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Small code-only UI toolkit (rounded sprites, text, buttons, sliders) shared by the pause menu and HUD widgets.</summary>
    public static class RuntimeUi
    {
        public static readonly Color Panel = new Color(0.06f, 0.09f, 0.14f, 0.88f);
        public static readonly Color PanelLight = new Color(0.14f, 0.19f, 0.27f, 0.95f);
        public static readonly Color Accent = new Color(1f, 0.76f, 0.25f);
        public static readonly Color Text = new Color(0.94f, 0.96f, 1f);
        public static readonly Color TextDim = new Color(0.62f, 0.68f, 0.78f);
        public static readonly Color Good = new Color(0.35f, 0.9f, 0.55f);
        public static readonly Color Bad = new Color(1f, 0.4f, 0.35f);

        private static Sprite _rounded, _circle, _circleHi, _ring;

        public static Sprite Rounded => _rounded != null ? _rounded : _rounded = MakeSprite(64, 22, true);
        public static Sprite Circle => _circle != null ? _circle : _circle = MakeSprite(64, 32, false);

        /// <summary>256px circle: smooth enough to be used as a Mask shape.</summary>
        public static Sprite CircleHi => _circleHi != null ? _circleHi : _circleHi = MakeSprite(256, 128, false);

        /// <summary>Thin anti-aliased ring (outline only), drawn over a mask edge to hide its stair-stepping.</summary>
        public static Sprite RingOutline
        {
            get
            {
                if (_ring != null) return _ring;
                const int size = 256; const float outer = 127f, inner = 117f;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude;
                        float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                tex.SetPixels32(px); tex.Apply();
                return _ring = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        private static Sprite MakeSprite(int size, float radius, bool sliced)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float dy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float dist = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    byte a = (byte)(Mathf.Clamp01(0.5f - dist) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            var border = sliced ? new Vector4(radius, radius, radius, radius) : Vector4.zero;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static Image Box(string name, Transform parent, Color color, bool round = true)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = round ? Rounded : null;
            img.type = round ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.fontStyle = style;
            t.raycastTarget = false; t.richText = true; t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        public static Button MakeButton(string name, Transform parent, string label, Vector2 size, UnityAction onClick)
        {
            var img = Box(name, parent, PanelLight);
            img.raycastTarget = true;
            var rt = img.rectTransform;
            rt.sizeDelta = size;
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size.x; le.preferredHeight = size.y;

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.2f, 1f);
            colors.selectedColor = new Color(1.25f, 1.2f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            var t = Label("Label", rt, label, size.y * 0.42f, Text, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(t.rectTransform);
            return btn;
        }

        public static Slider MakeSlider(string name, Transform parent, Vector2 size, float value, UnityAction<float> onChanged)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = size;
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size.x; le.preferredHeight = size.y;

            var bg = Box("Background", rt, new Color(0f, 0f, 0f, 0.55f));
            bg.rectTransform.anchorMin = new Vector2(0f, 0.5f); bg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            bg.rectTransform.sizeDelta = new Vector2(0f, size.y * 0.32f);

            var fillArea = Rect("Fill Area", rt);
            fillArea.anchorMin = new Vector2(0f, 0.5f); fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-size.y * 0.8f, size.y * 0.32f);
            var fill = Box("Fill", fillArea, Accent);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = new Vector2(size.y * 0.4f, 0f);

            var handleArea = Rect("Handle Slide Area", rt);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(size.y * 0.4f, 0f); handleArea.offsetMax = new Vector2(-size.y * 0.4f, 0f);
            var handle = Box("Handle", handleArea, Color.white, false);
            handle.sprite = Circle; handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(size.y * 0.8f, size.y * 0.8f);

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f; slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        public static Toggle MakeToggle(string name, Transform parent, string label, bool value, UnityAction<bool> onChanged)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(320f, 44f);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 320f; le.preferredHeight = 44f;

            var box = Box("Box", rt, new Color(0f, 0f, 0f, 0.55f));
            box.raycastTarget = true;
            Anchor(box.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
            var check = Box("Check", box.rectTransform, Accent);
            Stretch(check.rectTransform, 7f);

            var text = Label("Label", rt, label, 28f, Text, TextAlignmentOptions.MidlineLeft);
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(54f, 0f); text.rectTransform.offsetMax = Vector2.zero;

            var toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.SetIsOnWithoutNotify(value);
            toggle.onValueChanged.AddListener(onChanged);
            return toggle;
        }
    }
}
