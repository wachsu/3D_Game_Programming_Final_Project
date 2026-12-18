using System;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Persists player options in PlayerPrefs and applies them.
    /// Master / Mute go to AudioListener; Music is applied by <see cref="MusicPlayer"/>;
    /// SFX is a multiplier that sound-effect call sites read through <see cref="SfxVolume"/>.
    /// </summary>
    public static class GameSettings
    {
        private const string VolumeKey = "settings.volume";
        private const string MusicKey = "settings.music";
        private const string SfxKey = "settings.sfx";
        private const string MuteKey = "settings.mute";
        private const string FullscreenKey = "settings.fullscreen";

        /// <summary>Raised after any option changes (sliders, toggles).</summary>
        public static event Action Changed;

        public static float Volume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); Apply(); }
        }

        /// <summary>Background music volume (0-1).</summary>
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicKey, 0.6f);
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); Apply(); }
        }

        /// <summary>Sound-effect volume multiplier (0-1).</summary>
        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxKey, 1f);
            set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); Apply(); }
        }

        public static bool Mute
        {
            get => PlayerPrefs.GetInt(MuteKey, 0) == 1;
            set { PlayerPrefs.SetInt(MuteKey, value ? 1 : 0); Apply(); }
        }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
            set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); Apply(); }
        }

        public static void Apply()
        {
            AudioListener.volume = Mute ? 0f : Volume;
            Screen.fullScreen = Fullscreen;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
