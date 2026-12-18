using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ScoreHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private TMP_Text _treasureText;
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
        private RectTransform _card;
        private GameObject _tallyCard;
        private Image _treasureFill;
        private float _pulse;

        private void Awake()
        {
            if (_scoreText == null) BuildScoreCard();
            if (_popupText == null)
                _popupText = NewText("ScorePopup", 34, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(430f, -150f), new Vector2(300f, 50f), Gold);
            if (_tallyText == null)
            {
                var card = RuntimeUi.Box("ScoreTallyCard", transform, new Color(0.05f, 0.08f, 0.13f, 0.9f));
                RuntimeUi.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(820f, 290f));
                _tallyCard = card.gameObject;
                _tallyText = NewText("ScoreTally", 38, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(800f, 270f), Color.white);
            }
            _popupText.text = "";
            _tallyText.text = "";
            if (_tallyCard != null) _tallyCard.SetActive(false);
        }

        // Score card (top-left, under the "Remaining" line): coin badge, big animated number, treasure progress bar.
        private void BuildScoreCard()
        {
            var card = RuntimeUi.Box("ScoreCard", transform, RuntimeUi.Panel);
            _card = card.rectTransform;
            RuntimeUi.Anchor(_card, new Vector2(0f, 1f), new Vector2(30f, -90f), new Vector2(400f, 150f));

            var strip = RuntimeUi.Box("Strip", _card, Gold);
            RuntimeUi.Anchor(strip.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(6f, 110f));

            var coin = RuntimeUi.Box("Coin", _card, Gold, false);
            coin.sprite = RuntimeUi.Circle;
            RuntimeUi.Anchor(coin.rectTransform, new Vector2(0f, 1f), new Vector2(26f, -18f), new Vector2(54f, 54f));
            var inner = RuntimeUi.Box("CoinInner", coin.transform, new Color(0.85f, 0.6f, 0.1f), false);
            inner.sprite = RuntimeUi.Circle;
            RuntimeUi.Stretch(inner.rectTransform, 8f);
            var star = RuntimeUi.Label("CoinMark", coin.transform, "S", 28, new Color(1f, 0.93f, 0.6f), TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Stretch(star.rectTransform);

            var cap = RuntimeUi.Label("ScoreCaption", _card, "SCORE", 20, RuntimeUi.TextDim, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            RuntimeUi.Anchor(cap.rectTransform, new Vector2(0f, 1f), new Vector2(94f, -14f), new Vector2(200f, 26f));

            _scoreText = RuntimeUi.Label("ScoreText", _card, "0", 48, Gold, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            RuntimeUi.Anchor(_scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(92f, -32f), new Vector2(290f, 58f));

            _treasureText = RuntimeUi.Label("TreasureText", _card, "", 20, RuntimeUi.Text, TextAlignmentOptions.BottomLeft);
            RuntimeUi.Anchor(_treasureText.rectTransform, new Vector2(0f, 0f), new Vector2(26f, 36f), new Vector2(340f, 26f));

            var barBg = RuntimeUi.Box("TreasureBarBg", _card, new Color(0f, 0f, 0f, 0.55f));
            RuntimeUi.Anchor(barBg.rectTransform, new Vector2(0f, 0f), new Vector2(26f, 16f), new Vector2(348f, 12f));
            _treasureFill = RuntimeUi.Box("TreasureBarFill", barBg.transform, Gold);
            _treasureFill.type = Image.Type.Filled;
            _treasureFill.fillMethod = Image.FillMethod.Horizontal;
            RuntimeUi.Stretch(_treasureFill.rectTransform);
            _treasureFill.fillAmount = 0f;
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
            if (_card != null) _card.gameObject.SetActive(sm != null);
            else _scoreText.gameObject.SetActive(sm != null);
            if (sm != null)
            {
                _displayScore = Mathf.MoveTowards(_displayScore, _shownScore,
                    Mathf.Max(200f, Mathf.Abs(_shownScore - _displayScore) * 4f) * Time.unscaledDeltaTime);
                if (_card != null)
                {
                    _scoreText.text = Mathf.RoundToInt(_displayScore).ToString("N0");
                    bool has = sm.TreasuresTotal > 0;
                    _treasureText.text = has ? $"TREASURE  <b>{sm.TreasuresFound}/{sm.TreasuresTotal}</b>" : "NO TREASURE ON THIS FLOOR";
                    _treasureText.color = has ? RuntimeUi.Text : RuntimeUi.TextDim;
                    float target = has ? sm.TreasuresFound / (float)sm.TreasuresTotal : 0f;
                    _treasureFill.fillAmount = Mathf.MoveTowards(_treasureFill.fillAmount, target, 2f * Time.unscaledDeltaTime);

                    // little bump whenever the score changes
                    _pulse = Mathf.MoveTowards(_pulse, 0f, 3f * Time.unscaledDeltaTime);
                    _card.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(_pulse * Mathf.PI));
                }
                else
                {
                    string treasures = sm.TreasuresTotal > 0 ? $"   <size=80%>Treasure {sm.TreasuresFound}/{sm.TreasuresTotal}</size>" : "";
                    _scoreText.text = $"Score {Mathf.RoundToInt(_displayScore):N0}{treasures}";
                }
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
            if (_tallyCard != null) _tallyCard.SetActive(!string.IsNullOrEmpty(_tallyText.text));
        }

        private void OnScoreChanged(int total, int delta)
        {
            _shownScore = total;
            if (delta > 0) _pulse = 1f;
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
            _popupText.color = Gold;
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
