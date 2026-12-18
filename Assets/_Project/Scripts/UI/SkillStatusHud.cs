using System.Collections.Generic;
using Game.Characters;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Movement status row, shown inside the skills page (<see cref="SkillPanel"/>). Each slot shows a key badge, a status ring and a short value:
    ///   Sprint  - lit while Shift-running, value = current speed
    ///   Jump    - ready (grounded) or in the air
    ///   Terrain - speed boost (green) / slow (red) from floor zones, value = multiplier
    ///   Guide   - how many NPCs are currently following the player (E)
    /// New skills (e.g. from a future leveling system) can be added by adding another AddSlot call in Awake.
    /// The widget is created in code by SkillPanel, so no scene setup is needed.
    /// </summary>
    public class SkillStatusHud : MonoBehaviour
    {
        private class Slot
        {
            public RectTransform Root;
            public Image Bg, Ring, RingBack;
            public TMP_Text Value, Key, Caption;
            public float Pulse = 1f;
            public bool WasActive;
        }

        private readonly List<Slot> _slots = new List<Slot>();
        private Slot _sprint, _jump, _terrain, _guide;
        private PlayerMotor _motor;
        private readonly List<IRescueTarget> _targets = new List<IRescueTarget>();
        private float _nextScan;

        private static readonly Color Idle = new Color(0.55f, 0.62f, 0.75f);

        private void Awake()
        {
            var bar = RuntimeUi.Rect("SkillBar", transform);
            RuntimeUi.Anchor(bar, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 132f), new Vector2(0.5f, 0.5f));
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false; layout.childControlHeight = false;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;

            _sprint = AddSlot(bar, "SHIFT", "SPRINT");
            _jump = AddSlot(bar, "R", "JUMP");
            _terrain = AddSlot(bar, "FLOOR", "TERRAIN");
            _guide = AddSlot(bar, "E", "FOLLOWING");
        }

        private Slot AddSlot(Transform parent, string key, string caption)
        {
            var s = new Slot();
            s.Bg = RuntimeUi.Box("Slot_" + caption, parent, RuntimeUi.Panel);
            s.Root = s.Bg.rectTransform;
            s.Root.sizeDelta = new Vector2(118f, 132f);
            var le = s.Bg.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 118f; le.preferredHeight = 132f;

            var badge = RuntimeUi.Box("KeyBadge", s.Root, new Color(0f, 0f, 0f, 0.45f));
            RuntimeUi.Anchor(badge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(76f, 24f), new Vector2(0.5f, 1f));
            s.Key = RuntimeUi.Label("Key", badge.transform, key, 17, RuntimeUi.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Stretch(s.Key.rectTransform);

            s.RingBack = RuntimeUi.Box("RingBack", s.Root, new Color(1f, 1f, 1f, 0.12f), false);
            s.RingBack.sprite = RuntimeUi.Circle;
            RuntimeUi.Anchor(s.RingBack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(72f, 72f));

            s.Ring = RuntimeUi.Box("Ring", s.RingBack.transform, Idle, false);
            s.Ring.sprite = RuntimeUi.Circle;
            s.Ring.type = Image.Type.Filled;
            s.Ring.fillMethod = Image.FillMethod.Radial360;
            s.Ring.fillOrigin = (int)Image.Origin360.Top;
            s.Ring.fillClockwise = true;
            RuntimeUi.Stretch(s.Ring.rectTransform);

            var hole = RuntimeUi.Box("Hole", s.RingBack.transform, new Color(0.06f, 0.09f, 0.14f, 1f), false);
            hole.sprite = RuntimeUi.Circle;
            RuntimeUi.Stretch(hole.rectTransform, 7f);

            s.Value = RuntimeUi.Label("Value", hole.transform, "--", 22, RuntimeUi.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Stretch(s.Value.rectTransform);

            s.Caption = RuntimeUi.Label("Caption", s.Root, caption, 16, RuntimeUi.TextDim, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Anchor(s.Caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(112f, 22f), new Vector2(0.5f, 0f));

            _slots.Add(s);
            return s;
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + 1f;
                if (_motor == null) _motor = FindFirstObjectByType<PlayerMotor>();
                _targets.Clear();
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (mb is IRescueTarget t) _targets.Add(t);
            }

            if (_motor != null)
            {
                float speed = _motor.Velocity.magnitude;
                Set(_sprint, _motor.IsRunning ? RuntimeUi.Accent : Idle, _motor.IsRunning ? 1f : Mathf.Clamp01(speed / 5f),
                    speed.ToString("0.0"), _motor.IsRunning);

                bool grounded = _motor.IsGrounded;
                Set(_jump, grounded ? RuntimeUi.Good : Idle, grounded ? 1f : 0.25f, grounded ? "OK" : "AIR", !grounded);

                float m = _motor.SpeedMultiplier;
                bool boost = m > 1.01f, slow = m < 0.99f;
                Set(_terrain, boost ? RuntimeUi.Good : slow ? RuntimeUi.Bad : Idle,
                    boost || slow ? Mathf.Clamp01(m / 2f) : 0f,
                    boost || slow ? "x" + m.ToString("0.#") : "--", boost || slow);
            }

            int following = 0, remaining = 0;
            foreach (var t in _targets)
            {
                if (t == null) continue;
                if (t.State == RescueState.Following) following++;
                if (t.State != RescueState.Arrived) remaining++;
            }
            Set(_guide, following > 0 ? RuntimeUi.Accent : Idle, remaining > 0 ? following / (float)remaining : 0f,
                following.ToString(), following > 0);

            foreach (var s in _slots)
            {
                s.Pulse = Mathf.MoveTowards(s.Pulse, 1f, 4f * Time.unscaledDeltaTime);
                s.Root.localScale = Vector3.one * s.Pulse;
            }
        }

        private static void Set(Slot s, Color color, float fill, string value, bool active)
        {
            s.Ring.color = color;
            s.Ring.fillAmount = Mathf.MoveTowards(s.Ring.fillAmount, fill, 4f * Time.unscaledDeltaTime);
            s.Value.text = value;
            s.Value.color = active ? color : RuntimeUi.Text;
            s.Bg.color = Color.Lerp(s.Bg.color, active ? new Color(color.r * 0.25f, color.g * 0.25f, color.b * 0.25f, 0.92f) : RuntimeUi.Panel, 10f * Time.unscaledDeltaTime);
            s.Caption.color = active ? color : RuntimeUi.TextDim;
            if (active && !s.WasActive) s.Pulse = 1.12f;
            s.WasActive = active;
        }
    }
}
