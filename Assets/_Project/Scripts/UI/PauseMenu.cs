using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// In-game pause menu (Esc / P): Resume, Settings (master / music / SFX volume, mute, fullscreen),
    /// Save, Load and Back to Main Menu. Drives the Playing ⇄ Paused transition of <see cref="GameManager"/>.
    /// The whole UI is built in code, so it is added by GameManager at runtime and needs no scene setup.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public const string MenuSceneName = "E_MainMenu_Demo";

        private GameObject _root;
        private GameObject _mainPage, _settingsPage;
        private TMP_Text _hint;
        private Slider _master, _music, _sfx;
        private Toggle _mute, _fullscreen;

        private void Awake() => Build();

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            var kb = Keyboard.current;
            if (gm == null) return;

            bool paused = gm.State == GameState.Paused;
            if (_root.activeSelf != paused)
            {
                _root.SetActive(paused);
                if (paused) ShowMain();
            }
            if (paused && (Cursor.lockState != CursorLockMode.None || !Cursor.visible))
            {
                Cursor.lockState = CursorLockMode.None;   // 暫停期間游標一律保持可見、可點擊
                Cursor.visible = true;
            }

            if (kb == null) return;
            if ((kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) && !UiModal.BlocksPause)
            {
                if (paused)
                {
                    if (_settingsPage.activeSelf) ShowMain();
                    else Resume();
                }
                else if (gm.Pause())
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
        }

        private void Resume()
        {
            if (GameManager.Instance == null || !GameManager.Instance.Resume()) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void ShowMain()
        {
            _mainPage.SetActive(true);
            _settingsPage.SetActive(false);
            _hint.text = "";
        }

        private void ShowSettings()
        {
            _master.SetValueWithoutNotify(GameSettings.Volume);
            _music.SetValueWithoutNotify(GameSettings.MusicVolume);
            _sfx.SetValueWithoutNotify(GameSettings.SfxVolume);
            _mute.SetIsOnWithoutNotify(GameSettings.Mute);
            _fullscreen.SetIsOnWithoutNotify(GameSettings.Fullscreen);
            _mainPage.SetActive(false);
            _settingsPage.SetActive(true);
        }

        private void OnSave()
        {
            var gm = GameManager.Instance;
            _hint.text = gm != null && gm.SaveGame(true) ? "Game saved." : "Could not save.";
        }

        private void OnLoad()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.LoadSavedGame())
            {
                _root.SetActive(false);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else _hint.text = "No save file found.";
        }

        private void OnMainMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(MenuSceneName))
            {
                _hint.text = $"Scene \"{MenuSceneName}\" is not in Build Settings.";
                return;
            }
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(MenuSceneName);
        }

        // ---------- UI ----------

        private void Build()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            _root = new GameObject("PauseMenu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = _root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = _root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var dim = RuntimeUi.Box("Dim", _root.transform, new Color(0f, 0f, 0f, 0.6f), false);
            RuntimeUi.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var card = RuntimeUi.Box("Card", _root.transform, RuntimeUi.Panel);
            RuntimeUi.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 800f));
            var accent = RuntimeUi.Box("AccentBar", card.transform, RuntimeUi.Accent);
            RuntimeUi.Anchor(accent.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(120f, 6f));

            var title = RuntimeUi.Label("Title", card.transform, "PAUSED", 64, RuntimeUi.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            RuntimeUi.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(600f, 90f), new Vector2(0.5f, 1f));

            _hint = RuntimeUi.Label("Hint", card.transform, "", 28, RuntimeUi.Accent);
            RuntimeUi.Anchor(_hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(680f, 40f), new Vector2(0.5f, 0f));

            // main page
            _mainPage = Page("MainPage", card.transform, 20f);
            Btn(_mainPage.transform, "RESUME", Resume);
            Btn(_mainPage.transform, "SETTINGS", ShowSettings);
            Btn(_mainPage.transform, "SAVE GAME   (F5)", OnSave);
            Btn(_mainPage.transform, "LOAD GAME   (F9)", OnLoad);
            Btn(_mainPage.transform, "MAIN MENU", OnMainMenu);

            // settings page
            _settingsPage = Page("SettingsPage", card.transform, 14f);
            _master = SliderRow(_settingsPage.transform, "Master Volume", GameSettings.Volume, v => GameSettings.Volume = v);
            _music = SliderRow(_settingsPage.transform, "Music Volume", GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);
            _sfx = SliderRow(_settingsPage.transform, "SFX Volume", GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);
            _mute = RuntimeUi.MakeToggle("Mute", _settingsPage.transform, "Mute all", GameSettings.Mute, on => GameSettings.Mute = on);
            _fullscreen = RuntimeUi.MakeToggle("Fullscreen", _settingsPage.transform, "Fullscreen", GameSettings.Fullscreen, on => GameSettings.Fullscreen = on);
            Btn(_settingsPage.transform, "BACK", ShowMain);

            _root.SetActive(false);
        }

        private static GameObject Page(string name, Transform parent, float spacing)
        {
            var rt = RuntimeUi.Rect(name, parent);
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(50f, 90f); rt.offsetMax = new Vector2(-50f, -170f);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = false; v.childControlHeight = false;
            v.childForceExpandWidth = false; v.childForceExpandHeight = false;
            return rt.gameObject;
        }

        private static void Btn(Transform parent, string label, UnityEngine.Events.UnityAction act)
            => RuntimeUi.MakeButton(label, parent, label, new Vector2(520f, 76f), act);

        private static Slider SliderRow(Transform parent, string label, float value, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var row = RuntimeUi.Rect(label + " Row", parent);
            row.sizeDelta = new Vector2(620f, 56f);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 620f; le.preferredHeight = 56f;
            var text = RuntimeUi.Label("Label", row, label, 28, RuntimeUi.Text, TextAlignmentOptions.MidlineLeft);
            RuntimeUi.Anchor(text.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(240f, 56f));
            var s = RuntimeUi.MakeSlider("Slider", row, new Vector2(360f, 44f), value, onChanged);
            RuntimeUi.Anchor((RectTransform)s.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(360f, 44f));
            return s;
        }
    }
}
