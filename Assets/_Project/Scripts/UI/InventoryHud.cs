using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Minecraft-style inventory: a 9-slot hotbar along the bottom (keys 1-9 select), and a full inventory
    /// panel (3x9 storage + hotbar) opened with I or Tab. Click a slot to pick its stack up, click another to move / swap / merge.
    /// Built in code by <see cref="GameHud"/>.
    /// </summary>
    public class InventoryHud : MonoBehaviour
    {
        private class SlotView
        {
            public Image Bg;
            public Outline Frame;
            public TMP_Text Glyph, Count;
        }

        private const float SlotSize = 64f, Gap = 6f;

        private PlayerInventory _inv;
        private readonly SlotView[] _hotbar = new SlotView[PlayerInventory.HotbarSize];
        private readonly SlotView[] _panelSlots = new SlotView[PlayerInventory.Size];
        private TMP_Text _selectedName, _info, _title;
        private GameObject _panel;
        private int _held = -1;
        private int _infoSlot = -1;
        private float _nameUntil;
        private bool _dirty = true;

        private void Awake()
        {
            BuildHotbar();
            BuildPanel();
        }

        private void OnDisable()
        {
            if (_inv != null) _inv.Changed -= MarkDirty;
        }

        private void MarkDirty() => _dirty = true;

        private void Update()
        {
            if (_inv == null)
            {
                _inv = PlayerInventory.Instance;
                if (_inv == null) return;
                _inv.Changed += MarkDirty;
            }

            var gm = GameManager.Instance;
            var kb = Keyboard.current;
            bool playing = gm != null && gm.State == GameState.Playing;

            if (_panel.activeSelf && !playing && gm != null && gm.State != GameState.Paused) ClosePanel();

            if (kb != null)
            {
                if (_panel.activeSelf)
                {
                    if (kb.escapeKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) ClosePanel();
                }
                else if (playing && (kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame))
                {
                    OpenPanel();
                }

                if (playing || _panel.activeSelf)
                    for (int i = 0; i < PlayerInventory.HotbarSize; i++)
                    {
                        var key = kb[(Key)((int)Key.Digit1 + i)];
                        if (key.wasPressedThisFrame) { _inv.Select(i); ShowName(); }
                    }
            }

            if (_dirty) Refresh();
            _selectedName.alpha = Mathf.Clamp01((_nameUntil - Time.unscaledTime) * 2f);
        }

        private void OpenPanel()
        {
            _held = -1; _infoSlot = -1;
            _panel.SetActive(true);
            UiModal.Open(ClosePanel);
            Refresh();
        }

        private void ClosePanel()
        {
            if (!_panel.activeSelf) return;
            _panel.SetActive(false);
            UiModal.Closed();
        }

        private void ShowName()
        {
            var st = _inv.Get(_inv.Selected);
            _selectedName.text = st.IsEmpty ? "" : ItemDb.Get(st.Id).Name;
            _nameUntil = Time.unscaledTime + 1.6f;
        }

        private void Refresh()
        {
            _dirty = false;
            for (int i = 0; i < PlayerInventory.HotbarSize; i++)
                Paint(_hotbar[i], _inv.Get(i), i == _inv.Selected);

            if (!_panel.activeSelf) return;
            for (int i = 0; i < PlayerInventory.Size; i++)
                Paint(_panelSlots[i], _inv.Get(i), i == _held);

            if (_infoSlot >= 0)
            {
                var st = _inv.Get(_infoSlot);
                if (st.IsEmpty) _info.text = "<color=#9AA7BD>Empty slot</color>";
                else
                {
                    var d = ItemDb.Get(st.Id);
                    _info.text = $"<b>{d.Name}</b>  x{st.Count}\n<size=80%><color=#9AA7BD>{d.Description}</color></size>";
                }
            }
            else _info.text = "<color=#9AA7BD>Click a slot to pick up a stack, click another to move it.</color>";
        }

        private static void Paint(SlotView v, PlayerInventory.Stack st, bool highlight)
        {
            v.Frame.enabled = highlight;
            if (st.IsEmpty) { v.Glyph.text = ""; v.Count.text = ""; v.Bg.color = new Color(0.09f, 0.12f, 0.18f, 0.8f); return; }
            var d = ItemDb.Get(st.Id);
            v.Glyph.text = d.Glyph; v.Glyph.color = d.Color;
            v.Count.text = st.Count > 1 ? st.Count.ToString() : "";
            v.Bg.color = new Color(d.Color.r * 0.22f + 0.08f, d.Color.g * 0.22f + 0.1f, d.Color.b * 0.22f + 0.14f, 0.92f);
        }

        private void OnSlotClicked(int i)
        {
            _infoSlot = i;
            if (_held < 0)
            {
                if (!_inv.Get(i).IsEmpty) _held = i;
            }
            else
            {
                if (_held != i) _inv.MoveOrSwap(_held, i);
                _held = -1;
            }
            _dirty = true;
        }

        // ---------- build ----------

        private SlotView MakeSlot(Transform parent, string name, Vector2 pos, bool clickable, int index, string keyLabel)
        {
            var v = new SlotView();
            v.Bg = RuntimeUi.Box(name, parent, new Color(0.09f, 0.12f, 0.18f, 0.8f));
            var rt = v.Bg.rectTransform;
            RuntimeUi.Anchor(rt, new Vector2(0f, 1f), pos, new Vector2(SlotSize, SlotSize));

            v.Frame = v.Bg.gameObject.AddComponent<Outline>();   // selection highlight
            v.Frame.effectColor = RuntimeUi.Accent;
            v.Frame.effectDistance = new Vector2(3f, 3f);
            v.Frame.enabled = false;

            v.Glyph = RuntimeUi.Label("Glyph", rt, "", 34, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Stretch(v.Glyph.rectTransform);
            v.Count = RuntimeUi.Label("Count", rt, "", 20, Color.white, TextAlignmentOptions.BottomRight, FontStyles.Bold);
            RuntimeUi.Stretch(v.Count.rectTransform, 5f);
            if (!string.IsNullOrEmpty(keyLabel))
            {
                var k = RuntimeUi.Label("Key", rt, keyLabel, 15, RuntimeUi.TextDim, TextAlignmentOptions.TopLeft, FontStyles.Bold);
                RuntimeUi.Stretch(k.rectTransform, 5f);
            }

            if (clickable)
            {
                v.Bg.raycastTarget = true;
                var btn = v.Bg.gameObject.AddComponent<Button>();
                btn.targetGraphic = v.Bg;
                var c = btn.colors; c.highlightedColor = new Color(1.3f, 1.3f, 1.3f); c.selectedColor = Color.white; c.fadeDuration = 0.06f; btn.colors = c;
                btn.onClick.AddListener(() => OnSlotClicked(index));
            }
            return v;
        }

        private void BuildHotbar()
        {
            float width = PlayerInventory.HotbarSize * SlotSize + (PlayerInventory.HotbarSize - 1) * Gap;
            var bar = RuntimeUi.Rect("Hotbar", transform);
            RuntimeUi.Anchor(bar, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(width + 16f, SlotSize + 16f), new Vector2(0.5f, 0f));
            var bg = bar.gameObject.AddComponent<Image>();
            bg.sprite = RuntimeUi.Rounded; bg.type = Image.Type.Sliced; bg.color = RuntimeUi.Panel; bg.raycastTarget = false;

            for (int i = 0; i < PlayerInventory.HotbarSize; i++)
            {
                var v = MakeSlot(bar, "Slot" + (i + 1), new Vector2(8f + i * (SlotSize + Gap), -8f), false, i, (i + 1).ToString());
                _hotbar[i] = v;
            }

            _selectedName = RuntimeUi.Label("SelectedName", transform, "", 26, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Anchor(_selectedName.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 24f + SlotSize + 24f), new Vector2(500f, 36f), new Vector2(0.5f, 0f));
            _selectedName.alpha = 0f;
        }

        private void BuildPanel()
        {
            var root = RuntimeUi.Rect("InventoryPanel", transform);
            RuntimeUi.Stretch(root);
            _panel = root.gameObject;
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);

            float cardW = PlayerInventory.HotbarSize * SlotSize + (PlayerInventory.HotbarSize - 1) * Gap + 80f;
            float cardH = 150f + (PlayerInventory.Rows + 1) * (SlotSize + Gap) + 40f + 90f;
            var card = RuntimeUi.Box("Card", root, RuntimeUi.Panel);
            RuntimeUi.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardW, cardH));
            var bar = RuntimeUi.Box("AccentBar", card.transform, RuntimeUi.Accent);
            RuntimeUi.Anchor(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(100f, 5f));

            _title = RuntimeUi.Label("Title", card.transform, "INVENTORY", 42, RuntimeUi.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Anchor(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(500f, 56f), new Vector2(0.5f, 1f));
            var hint = RuntimeUi.Label("Hint", card.transform, "I / Tab / Esc to close", 18, RuntimeUi.TextDim);
            RuntimeUi.Anchor(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(500f, 26f), new Vector2(0.5f, 1f));

            float x0 = 40f, y0 = -130f;
            for (int r = 0; r < PlayerInventory.Rows; r++)
                for (int c = 0; c < PlayerInventory.HotbarSize; c++)
                {
                    int idx = PlayerInventory.HotbarSize + r * PlayerInventory.HotbarSize + c;
                    _panelSlots[idx] = MakeSlot(card.transform, "S" + idx, new Vector2(x0 + c * (SlotSize + Gap), y0 - r * (SlotSize + Gap)), true, idx, null);
                }
            float hotY = y0 - PlayerInventory.Rows * (SlotSize + Gap) - 18f;
            for (int c = 0; c < PlayerInventory.HotbarSize; c++)
                _panelSlots[c] = MakeSlot(card.transform, "H" + c, new Vector2(x0 + c * (SlotSize + Gap), hotY), true, c, (c + 1).ToString());

            _info = RuntimeUi.Label("Info", card.transform, "", 24, RuntimeUi.Text, TextAlignmentOptions.TopLeft);
            _info.textWrappingMode = TextWrappingModes.Normal;
            RuntimeUi.Anchor(_info.rectTransform, new Vector2(0f, 0f), new Vector2(40f, 18f), new Vector2(cardW - 80f, 72f), new Vector2(0f, 0f));

            // the dim covers the whole screen and blocks clicks to the game; only slots / buttons react
            dim.raycastTarget = true;
            _panel.SetActive(false);
        }
    }
}
