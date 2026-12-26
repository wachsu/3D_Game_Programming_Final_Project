// Written by Claude (AI assistant).
using System.Collections.Generic;
using Game.Core;
using Game.Core.Fx;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 升級提示：收到 GameEvents.UpgradeUnlocked 時，在畫面上方顯示一張卡片並播放音效。
    /// 同時有好幾個升級就排隊，一個一個顯示。遊戲暫停 (包含打開技能頁) 時先藏起來，回到遊戲後再顯示。
    /// 由 GameHud 加上，不用在場景裡設定。
    /// </summary>
    public class UpgradeToast : MonoBehaviour
    {
        private struct Message { public string Title, Detail; }

        private const float Duration = 2.8f;
        private const float FadeTime = 0.25f;
        private const float SlideDistance = 30f;
        private static readonly Vector2 CardPosition = new Vector2(0f, -150f);   // 在計時條和樓層文字下面

        private readonly List<Message> _queue = new List<Message>();
        private CanvasGroup _group;
        private RectTransform _card;
        private TMP_Text _title, _detail;
        private AudioSource _audio;
        private bool _showing;
        private float _shownFor;

        private void Awake()
        {
            var card = RuntimeUi.Box("UpgradeToast", transform, RuntimeUi.Panel);
            _card = card.rectTransform;
            RuntimeUi.Anchor(_card, new Vector2(0.5f, 1f), CardPosition, new Vector2(560f, 104f));
            _group = card.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;

            var bar = RuntimeUi.Box("AccentBar", _card, RuntimeUi.Accent);
            RuntimeUi.Anchor(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(80f, 4f));

            _title = RuntimeUi.Label("Title", _card, "", 34, RuntimeUi.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Anchor(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(530f, 44f));
            _detail = RuntimeUi.Label("Detail", _card, "", 23, RuntimeUi.Text);
            RuntimeUi.Anchor(_detail.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(530f, 32f));

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            GameEvents.UpgradeUnlocked += OnUpgradeUnlocked;
            GameEvents.GameWon += Clear;
            GameEvents.GameLost += Clear;
        }

        private void OnDisable()
        {
            GameEvents.UpgradeUnlocked -= OnUpgradeUnlocked;
            GameEvents.GameWon -= Clear;
            GameEvents.GameLost -= Clear;
        }

        private void OnUpgradeUnlocked(string title, string detail)
        {
            var message = new Message { Title = title, Detail = detail };
            // 同一個技能連續升好幾級時，只留最新的一則
            int same = _queue.FindIndex(m => m.Title == title);
            if (same >= 0) _queue[same] = message;
            else _queue.Add(message);
        }

        private void Clear()
        {
            _queue.Clear();
            _showing = false;
            _group.alpha = 0f;
        }

        private void Update()
        {
            // 暫停選單、技能頁、背包打開時 timeScale 是 0
            if (Time.timeScale == 0f)
            {
                _group.alpha = 0f;
                return;
            }

            if (!_showing)
            {
                if (_queue.Count == 0) return;
                Show(_queue[0]);
                _queue.RemoveAt(0);
            }

            _shownFor += Time.unscaledDeltaTime;
            float fadeIn = Mathf.Clamp01(_shownFor / FadeTime);
            float fadeOut = Mathf.Clamp01((Duration - _shownFor) / FadeTime);
            _group.alpha = Mathf.Min(fadeIn, fadeOut);
            _card.anchoredPosition = CardPosition + Vector2.up * (SlideDistance * (1f - Mathf.SmoothStep(0f, 1f, fadeIn)));
            if (_shownFor >= Duration)
            {
                _showing = false;
                _group.alpha = 0f;
            }
        }

        private void Show(Message message)
        {
            _title.text = message.Title;
            _detail.text = message.Detail;
            _shownFor = 0f;
            _showing = true;
            _card.SetAsLastSibling();
            _audio.PlayOneShot(ProceduralAudio.Pickup(), 0.7f * GameSettings.SfxVolume);
        }
    }
}
