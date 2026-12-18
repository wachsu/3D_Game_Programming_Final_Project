using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Binds the settings controls to <see cref="GameSettings"/>: master volume, music volume,
    /// sound-effect volume, mute and fullscreen. The music / SFX rows are cloned from the master row at
    /// runtime when the scene does not provide them, so older scenes keep working.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider _volumeSlider;
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private Slider _sfxSlider;
        [SerializeField] private Toggle _muteToggle;
        [SerializeField] private Toggle _fullscreenToggle;

        private void Awake()
        {
            if (_musicSlider != null && _sfxSlider != null) return;

            var label = FindLabel(_volumeSlider.transform.parent, "VolumeLabel");
            var parent = _volumeSlider.transform.parent;
            _musicSlider = CloneRow(parent, label, "Music Volume", "MusicSlider", 120f);
            _sfxSlider = CloneRow(parent, label, "SFX Volume", "SfxSlider", 40f);

            Shift(_volumeSlider.transform, label != null ? label.transform : null, 200f);
            Shift(_muteToggle.transform, null, -50f);
            Shift(_fullscreenToggle.transform, null, -130f);
        }

        private Slider CloneRow(Transform parent, TMP_Text label, string text, string sliderName, float y)
        {
            var slider = Instantiate(_volumeSlider.gameObject, parent).GetComponent<Slider>();
            slider.name = sliderName;
            Shift(slider.transform, null, y);
            if (label != null)
            {
                var l = Instantiate(label.gameObject, parent).GetComponent<TMP_Text>();
                l.name = sliderName.Replace("Slider", "Label");
                l.text = text;
                Shift(l.transform, null, y);
            }
            return slider;
        }

        private static void Shift(Transform a, Transform b, float y)
        {
            foreach (var t in new[] { a, b })
            {
                if (t == null) continue;
                var rt = (RectTransform)t;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
            }
        }

        private static TMP_Text FindLabel(Transform parent, string name)
        {
            var t = parent.Find(name);
            return t != null ? t.GetComponent<TMP_Text>() : null;
        }

        private void OnEnable()
        {
            _volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
            _musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            _sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            _muteToggle.SetIsOnWithoutNotify(GameSettings.Mute);
            _fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);

            _volumeSlider.onValueChanged.AddListener(OnVolume);
            _musicSlider.onValueChanged.AddListener(OnMusic);
            _sfxSlider.onValueChanged.AddListener(OnSfx);
            _muteToggle.onValueChanged.AddListener(OnMute);
            _fullscreenToggle.onValueChanged.AddListener(OnFullscreen);
        }

        private void OnDisable()
        {
            _volumeSlider.onValueChanged.RemoveListener(OnVolume);
            _musicSlider.onValueChanged.RemoveListener(OnMusic);
            _sfxSlider.onValueChanged.RemoveListener(OnSfx);
            _muteToggle.onValueChanged.RemoveListener(OnMute);
            _fullscreenToggle.onValueChanged.RemoveListener(OnFullscreen);
        }

        private static void OnVolume(float v) => GameSettings.Volume = v;
        private static void OnMusic(float v) => GameSettings.MusicVolume = v;
        private static void OnSfx(float v)
        {
            GameSettings.SfxVolume = v;
            if (MenuSfx.Instance != null) MenuSfx.Instance.PlayHover();   // audible feedback while dragging
        }
        private static void OnMute(bool on) => GameSettings.Mute = on;
        private static void OnFullscreen(bool on) => GameSettings.Fullscreen = on;
    }
}
