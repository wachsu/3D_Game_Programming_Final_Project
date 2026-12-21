using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>計時條：填滿比例 = 剩餘時間；顏色由綠漸變到紅，剩 25% 以下開始脈動。</summary>
    public class TimerBar : MonoBehaviour
    {
        [SerializeField] private Image _fill;                 // Image Type = Filled, Horizontal
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Gradient _colors = DefaultGradient();
        [SerializeField, Range(0f, 1f)] private float _warnRatio = 0.25f;
        [SerializeField] private float _pulseSpeed = 8f;

        private RectTransform _rect;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _baseScale = _rect.localScale;
            Restyle();
        }

        // Rounded pill with a gold rim, a rectangle-driven fill (so the ends stay rounded), a gloss strip and a clock badge.
        private Image _bg, _glow;
        private void Restyle()
        {
            _bg = GetComponent<Image>();
            if (_bg != null)
            {
                _bg.sprite = RuntimeUi.Rounded; _bg.type = Image.Type.Sliced;
                _bg.color = new Color(0.04f, 0.06f, 0.1f, 0.85f);
                var rim = gameObject.AddComponent<Outline>();
                rim.effectColor = new Color(1f, 0.76f, 0.25f, 0.9f);
                rim.effectDistance = new Vector2(2f, -2f);
                gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.45f);
            }
            _rect.sizeDelta = new Vector2(640f, 46f);

            if (_fill != null)
            {
                _fill.sprite = RuntimeUi.Rounded;
                _fill.type = Image.Type.Sliced;
                var fr = _fill.rectTransform;
                fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
                fr.offsetMin = new Vector2(5f, 5f); fr.offsetMax = new Vector2(-5f, -5f);

                var gloss = RuntimeUi.Box("Gloss", fr, new Color(1f, 1f, 1f, 0.22f));
                gloss.rectTransform.anchorMin = new Vector2(0f, 0.5f); gloss.rectTransform.anchorMax = new Vector2(1f, 1f);
                gloss.rectTransform.offsetMin = new Vector2(6f, 0f); gloss.rectTransform.offsetMax = new Vector2(-6f, -3f);
            }

            if (_label != null)
            {
                _label.fontSize = 30; _label.fontStyle = FontStyles.Bold;
                _label.color = Color.white;
                _label.outlineWidth = 0.2f; _label.outlineColor = new Color32(0, 0, 0, 200);
                _label.transform.SetAsLastSibling();
            }

            // clock badge on the left
            var badge = RuntimeUi.Box("ClockBadge", transform, new Color(1f, 0.76f, 0.25f));
            badge.sprite = RuntimeUi.Circle; badge.type = Image.Type.Simple;
            RuntimeUi.Anchor(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(-4f, 0f), new Vector2(58f, 58f), new Vector2(0.5f, 0.5f));
            var face = RuntimeUi.Box("Face", badge.transform, new Color(0.08f, 0.1f, 0.16f));
            face.sprite = RuntimeUi.Circle; face.type = Image.Type.Simple;
            RuntimeUi.Stretch(face.rectTransform, 5f);
            var hand1 = RuntimeUi.Box("Hand1", face.transform, new Color(1f, 0.9f, 0.6f), false);
            RuntimeUi.Anchor(hand1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 7f), new Vector2(4f, 16f), new Vector2(0.5f, 0.5f));
            var hand2 = RuntimeUi.Box("Hand2", face.transform, new Color(1f, 0.9f, 0.6f), false);
            RuntimeUi.Anchor(hand2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(6f, 0f), new Vector2(12f, 4f), new Vector2(0.5f, 0.5f));
        }

        /// <param name="limit">≤ 0 表示無限時。</param>
        public void SetTime(float timeLeft, float limit)
        {
            if (limit <= 0f)
            {
                SetRatio(1f);
                if (_label != null) _label.text = "--:--";
                return;
            }

            timeLeft = Mathf.Clamp(timeLeft, 0f, limit);
            SetRatio(timeLeft / limit);
            if (_label != null)
            {
                int total = Mathf.CeilToInt(timeLeft);
                _label.text = $"{total / 60:00}:{total % 60:00}";
            }
        }

        private void SetRatio(float ratio)
        {
            if (_fill != null)
            {
                var fr = _fill.rectTransform;
                fr.anchorMax = new Vector2(Mathf.Max(0.02f, ratio), 1f);
                _fill.color = _colors.Evaluate(1f - ratio);
                if (_bg != null)
                    _bg.color = ratio <= _warnRatio
                        ? Color.Lerp(new Color(0.04f, 0.06f, 0.1f, 0.85f), new Color(0.5f, 0.05f, 0.05f, 0.9f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _pulseSpeed))
                        : new Color(0.04f, 0.06f, 0.1f, 0.85f);
            }

            if (_rect == null) return;
            if (ratio <= _warnRatio && ratio > 0f)
            {
                float pulse = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * _pulseSpeed);
                _rect.localScale = _baseScale * pulse;
            }
            else
            {
                _rect.localScale = _baseScale;
            }
        }

        private static Gradient DefaultGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.30f, 0.85f, 0.40f), 0f),
                    new GradientColorKey(new Color(0.98f, 0.80f, 0.20f), 0.55f),
                    new GradientColorKey(new Color(0.92f, 0.22f, 0.20f), 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }
}
