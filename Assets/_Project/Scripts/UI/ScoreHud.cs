using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class ScoreHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private TMP_Text _popupText;
        [SerializeField] private TMP_Text _tallyText;
        [SerializeField] private float _popupDuration = 1.2f;
        [SerializeField] private float _tallyDuration = 2.5f;

        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);

        private int _shownScore;
        private float _displayScore;
        private float _popupUntil = -1f;
        private float _tallyUntil = -1f;
        private bool _tallySticky;

        private void Awake()
        {
            if (_scoreText == null)
                _scoreText = NewText("ScoreText", 34, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(30f, -85f), new Vector2(600f, 50f), Gold);
            if (_popupText == null)
                _popupText = NewText("ScorePopup", 30, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(30f, -135f), new Vector2(600f, 44f), Gold);
            if (_tallyText == null)
                _tallyText = NewText("ScoreTally", 38, TextAlignmentOptions.Top, new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(1000f, 300f), Color.white);
            _popupText.text = "";
            _tallyText.text = "";
        }

        private void OnEnable()
        {
            GameEvents.ScoreChanged += OnScoreChanged;
            GameEvents.TreasureCollected += OnTreasureCollected;
            GameEvents.LevelScoreTallied += OnTallied;
            GameEvents.GameWon += OnGameEnded;
            GameEvents.GameLost += OnGameEnded;
        }

        private void OnDisable()
        {
            GameEvents.ScoreChanged -= OnScoreChanged;
            GameEvents.TreasureCollected -= OnTreasureCollected;
            GameEvents.LevelScoreTallied -= OnTallied;
            GameEvents.GameWon -= OnGameEnded;
            GameEvents.GameLost -= OnGameEnded;
        }

        private void Update()
        {
            var sm = ScoreManager.Instance;
            _scoreText.gameObject.SetActive(sm != null);
            if (sm != null)
            {
                _displayScore = Mathf.MoveTowards(_displayScore, _shownScore,
                    Mathf.Max(200f, Mathf.Abs(_shownScore - _displayScore) * 4f) * Time.unscaledDeltaTime);
                string treasures = sm.TreasuresTotal > 0 ? $"   <size=80%>Treasure {sm.TreasuresFound}/{sm.TreasuresTotal}</size>" : "";
                _scoreText.text = $"Score {Mathf.RoundToInt(_displayScore):N0}{treasures}";
            }

            if (_popupUntil > 0f)
            {
                float left = _popupUntil - Time.unscaledTime;
                var c = _popupText.color; c.a = Mathf.Clamp01(left / (_popupDuration * 0.5f)); _popupText.color = c;
                if (left <= 0f) { _popupUntil = -1f; _popupText.text = ""; }
            }

            if (_tallySticky && GameManager.Instance != null && GameManager.Instance.IsPlaying)
            {
                _tallySticky = false;
                _tallyText.text = "";
            }
            if (_tallyUntil > 0f && Time.unscaledTime >= _tallyUntil)
            {
                _tallyUntil = -1f;
                _tallyText.text = "";
            }
        }

        private void OnScoreChanged(int total, int delta)
        {
            _shownScore = total;
            if (delta == 0) _displayScore = total;
            else if (delta > 0 && _popupUntil < 0f) Popup($"+{delta}");
        }

        private void OnTreasureCollected(string id, int points, Vector3 pos) => Popup($"+{points}  Treasure!");

        private void OnTallied(LevelScoreBreakdown b)
        {
            string treasure = b.TreasuresTotal > 0 ? $"{b.TreasuresFound}/{b.TreasuresTotal}" : "-";
            _tallyText.text =
                $"Rescued x{b.Rescued}   +{b.RescuePoints:N0}\n" +
                $"Treasure {treasure}   +{b.TreasurePoints:N0}\n" +
                $"Time Bonus   +{b.TimeBonus:N0}\n" +
                $"<color=#FFD040>Level {b.Level}  {b.LevelTotal:N0}   ·   Total {b.GrandTotal:N0}</color>";
            _tallySticky = false;
            _tallyUntil = Time.unscaledTime + _tallyDuration;
        }

        private void OnGameEnded()
        {
            var sm = ScoreManager.Instance;
            if (sm == null) return;
            _tallyText.text = $"<color=#FFD040>Final Score  {sm.TotalScore:N0}</color>";
            _tallyUntil = -1f;
            _tallySticky = true;
        }

        private void Popup(string msg)
        {
            _popupText.text = msg;
            _popupUntil = Time.unscaledTime + _popupDuration;
        }

        private TMP_Text NewText(string name, float size, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 sizeDelta, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }
    }
}
