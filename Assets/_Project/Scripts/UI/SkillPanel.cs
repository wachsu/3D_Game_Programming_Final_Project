using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Bottom-centre skill orb (a circle with the number of unspent skill points) next to the hotbar.
    /// Press K (or click the orb) to open the skills page: player level, every upgrade with its level and a [+] button,
    /// plus the live movement status (sprint / jump / terrain / followers) from <see cref="SkillStatusHud"/>.
    /// </summary>
    public class SkillPanel : MonoBehaviour
    {
        private class Row
        {
            public PlayerProgress.SkillDef Def;
            public Image[] Pips;
            public TMP_Text Level;
            public Button Plus;
            public Image PlusBg;
        }

        private PlayerProgress _progress;
        private Image _orbRing;
        private TMP_Text _orbNumber;
        private RectTransform _orb;
        private GameObject _panel;
        private TMP_Text _levelText, _pointsText;
        private Image _levelFill;
        private readonly List<Row> _rows = new List<Row>();
        private bool _dirty = true;

        private void Awake()
        {
            BuildOrb();
            BuildPanel();
        }

        private void OnDisable()
        {
            if (_progress != null) _progress.Changed -= MarkDirty;
        }

        private void MarkDirty() => _dirty = true;

        private void Update()
        {
            if (_progress == null)
            {
                _progress = PlayerProgress.Instance;
                if (_progress == null) return;
                _progress.Changed += MarkDirty;
            }

            var gm = GameManager.Instance;
            var kb = Keyboard.current;
            bool playing = gm != null && gm.State == GameState.Playing;

            if (_panel.activeSelf && !playing && gm != null && gm.State != GameState.Paused) Close();

            if (kb != null)
            {
                if (_panel.activeSelf)
                {
                    if (kb.escapeKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame) Close();
                }
                else if (playing && kb.kKey.wasPressedThisFrame) Open();
            }

            if (_dirty) Refresh();

            // orb: gold + gentle pulse when there are points to spend
            bool has = _progress.Points > 0;
            _orbRing.color = has ? RuntimeUi.Accent : new Color(0.45f, 0.52f, 0.65f);
            _orbNumber.color = has ? RuntimeUi.Accent : RuntimeUi.TextDim;
            _orb.localScale = Vector3.one * (has ? 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4f) : 1f);
        }

        public void Open()
        {
            _panel.SetActive(true);
            UiModal.Open(Close);
            Refresh();
        }

        public void Close()
        {
            if (!_panel.activeSelf) return;
            _panel.SetActive(false);
            UiModal.Closed();
        }

        private void Refresh()
        {
            _dirty = false;
            _orbNumber.text = _progress.Points.ToString();

            _levelText.text = $"LEVEL {_progress.PlayerLevel}" + (_progress.PlayerLevel >= _progress.MaxPlayerLevel ? "  (MAX)" : "");
            _levelFill.fillAmount = _progress.LevelProgress;
            _pointsText.text = $"Skill points  <color=#FFC240><b>{_progress.Points}</b></color>";

            foreach (var r in _rows)
            {
                int lvl = _progress.GetLevel(r.Def.Id);
                for (int i = 0; i < r.Pips.Length; i++)
                    r.Pips[i].color = i < lvl ? r.Def.Color : new Color(1f, 1f, 1f, 0.15f);
                r.Level.text = lvl >= r.Def.MaxLevel ? "MAX" : $"Lv {lvl}/{r.Def.MaxLevel}";
                bool can = _progress.CanUpgrade(r.Def);
                r.Plus.interactable = can;
                r.PlusBg.color = can ? RuntimeUi.Accent : new Color(0.25f, 0.3f, 0.4f, 0.7f);
            }
        }

        // ---------- build ----------

        private void BuildOrb()
        {
            var back = RuntimeUi.Box("SkillOrb", transform, new Color(0.04f, 0.06f, 0.1f, 0.92f), false);
            back.sprite = RuntimeUi.CircleHi;
            _orb = back.rectTransform;
            RuntimeUi.Anchor(_orb, new Vector2(0.5f, 0f), new Vector2(-376f, 64f), new Vector2(80f, 80f), new Vector2(0.5f, 0.5f));
            back.raycastTarget = true;
            var btn = back.gameObject.AddComponent<Button>();
            btn.targetGraphic = back;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { if (_panel.activeSelf) Close(); else if (GameManager.Instance != null && GameManager.Instance.IsPlaying) Open(); });

            _orbRing = RuntimeUi.Box("Ring", _orb, RuntimeUi.Accent, false);
            _orbRing.sprite = RuntimeUi.RingOutline;
            RuntimeUi.Stretch(_orbRing.rectTransform);

            _orbNumber = RuntimeUi.Label("Points", _orb, "0", 38, RuntimeUi.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Stretch(_orbNumber.rectTransform);

            var badge = RuntimeUi.Box("KeyBadge", _orb, new Color(0.04f, 0.06f, 0.1f, 1f), false);
            badge.sprite = RuntimeUi.Circle;
            RuntimeUi.Anchor(badge.rectTransform, new Vector2(1f, 0f), new Vector2(-4f, 8f), new Vector2(28f, 28f), new Vector2(0.5f, 0.5f));
            var k = RuntimeUi.Label("K", badge.transform, "K", 16, RuntimeUi.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Stretch(k.rectTransform);
        }

        private void BuildPanel()
        {
            var root = RuntimeUi.Rect("SkillPanel", transform);
            RuntimeUi.Stretch(root);
            _panel = root.gameObject;
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);

            float rowH = 92f;
            float cardW = 780f;
            float cardH = 190f + PlayerProgress.Skills.Length * (rowH + 10f) + 170f;
            var card = RuntimeUi.Box("Card", root, RuntimeUi.Panel);
            RuntimeUi.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardW, cardH));
            var bar = RuntimeUi.Box("AccentBar", card.transform, RuntimeUi.Accent);
            RuntimeUi.Anchor(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(100f, 5f));

            var title = RuntimeUi.Label("Title", card.transform, "SKILLS", 42, RuntimeUi.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(500f, 56f), new Vector2(0.5f, 1f));

            // level + progress
            _levelText = RuntimeUi.Label("Level", card.transform, "LEVEL 1", 28, RuntimeUi.Accent, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            RuntimeUi.Anchor(_levelText.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -100f), new Vector2(260f, 36f), new Vector2(0f, 1f));
            _pointsText = RuntimeUi.Label("Points", card.transform, "", 26, RuntimeUi.Text, TextAlignmentOptions.MidlineRight);
            RuntimeUi.Anchor(_pointsText.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -100f), new Vector2(360f, 36f), new Vector2(1f, 1f));
            var barBg = RuntimeUi.Box("LevelBarBg", card.transform, new Color(0f, 0f, 0f, 0.55f));
            RuntimeUi.Anchor(barBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -144f), new Vector2(cardW - 80f, 12f), new Vector2(0.5f, 1f));
            _levelFill = RuntimeUi.Box("LevelBarFill", barBg.transform, RuntimeUi.Accent);
            _levelFill.type = Image.Type.Filled; _levelFill.fillMethod = Image.FillMethod.Horizontal;
            RuntimeUi.Stretch(_levelFill.rectTransform);

            // upgrade rows
            float y = -172f;
            foreach (var def in PlayerProgress.Skills)
            {
                BuildRow(card.transform, def, y, cardW - 80f, rowH);
                y -= rowH + 10f;
            }

            // movement status (the old HUD skill bar lives here now)
            var head = RuntimeUi.Label("StatusHead", card.transform, "STATUS", 20, RuntimeUi.TextDim, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            RuntimeUi.Anchor(head.rectTransform, new Vector2(0f, 0f), new Vector2(40f, 160f), new Vector2(300f, 26f), new Vector2(0f, 0f));
            var host = RuntimeUi.Rect("StatusHost", card.transform);
            RuntimeUi.Anchor(host, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(560f, 132f), new Vector2(0.5f, 0f));
            host.gameObject.AddComponent<SkillStatusHud>();

            var hint = RuntimeUi.Label("Hint", card.transform, "K / Esc to close", 18, RuntimeUi.TextDim, TextAlignmentOptions.BottomRight);
            RuntimeUi.Anchor(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-30f, 14f), new Vector2(240f, 24f), new Vector2(1f, 0f));

            dim.raycastTarget = true;
            _panel.SetActive(false);
        }

        private void BuildRow(Transform parent, PlayerProgress.SkillDef def, float y, float width, float height)
        {
            var row = new Row { Def = def, Pips = new Image[def.MaxLevel] };
            var bg = RuntimeUi.Box("Row_" + def.Id, parent, RuntimeUi.PanelLight);
            RuntimeUi.Anchor(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(width, height), new Vector2(0.5f, 1f));

            var icon = RuntimeUi.Box("Icon", bg.transform, def.Color, false);
            icon.sprite = RuntimeUi.Circle;
            RuntimeUi.Anchor(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(60f, 60f), new Vector2(0f, 0.5f));
            var inner = RuntimeUi.Box("Inner", icon.transform, new Color(0.06f, 0.09f, 0.14f), false);
            inner.sprite = RuntimeUi.Circle;
            RuntimeUi.Stretch(inner.rectTransform, 4f);
            var g = RuntimeUi.Label("Glyph", inner.transform, def.Glyph, 28, def.Color, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Stretch(g.rectTransform);

            var name = RuntimeUi.Label("Name", bg.transform, def.Name, 28, RuntimeUi.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            RuntimeUi.Anchor(name.rectTransform, new Vector2(0f, 1f), new Vector2(94f, -10f), new Vector2(320f, 34f), new Vector2(0f, 1f));
            var desc = RuntimeUi.Label("Desc", bg.transform, $"{def.Description}  <color=#9AA7BD>{def.PerLevel}</color>", 18, RuntimeUi.TextDim, TextAlignmentOptions.MidlineLeft);
            RuntimeUi.Anchor(desc.rectTransform, new Vector2(0f, 0f), new Vector2(94f, 12f), new Vector2(430f, 28f), new Vector2(0f, 0f));

            for (int i = 0; i < def.MaxLevel; i++)
            {
                var pip = RuntimeUi.Box("Pip" + i, bg.transform, new Color(1f, 1f, 1f, 0.15f), false);
                pip.sprite = RuntimeUi.Circle;
                RuntimeUi.Anchor(pip.rectTransform, new Vector2(1f, 0.5f), new Vector2(-190f + i * 26f, 12f), new Vector2(18f, 18f), new Vector2(1f, 0.5f));
                row.Pips[i] = pip;
            }
            row.Level = RuntimeUi.Label("Lv", bg.transform, "", 18, RuntimeUi.TextDim, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            RuntimeUi.Anchor(row.Level.rectTransform, new Vector2(1f, 0.5f), new Vector2(-110f, -14f), new Vector2(110f, 24f), new Vector2(1f, 0.5f));

            var plus = RuntimeUi.Box("Plus", bg.transform, RuntimeUi.Accent);
            plus.raycastTarget = true;
            RuntimeUi.Anchor(plus.rectTransform, new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(72f, 56f), new Vector2(1f, 0.5f));
            var plusLabel = RuntimeUi.Label("PlusLabel", plus.transform, "+", 40, new Color(0.08f, 0.1f, 0.15f), TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Stretch(plusLabel.rectTransform);
            var btn = plus.gameObject.AddComponent<Button>();
            btn.targetGraphic = plus;
            string id = def.Id;
            btn.onClick.AddListener(() => { if (_progress != null) _progress.TryUpgrade(id); });
            row.Plus = btn; row.PlusBg = plus;

            _rows.Add(row);
        }
    }
}
