using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Persistent background music. Synthesises a calm looping pad + arpeggio in code (no audio assets),
    /// and follows <see cref="GameSettings.MusicVolume"/>. Starts automatically in every scene.
    /// Drop a real clip into <see cref="SetClip"/> later to replace the generated loop.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicPlayer : MonoBehaviour
    {
        public static MusicPlayer Instance { get; private set; }

        private const float MaxVolume = 0.35f;   // keeps music under the sound effects at slider = 1
        private AudioSource _source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("MusicPlayer");
            DontDestroyOnLoad(go);
            go.AddComponent<MusicPlayer>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.ignoreListenerPause = true;
            _source.clip = BuildLoop();
            GameSettings.Apply();
            GameSettings.Changed += ApplyVolume;
            ApplyVolume();
            _source.Play();
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= ApplyVolume;
            if (Instance == this) Instance = null;
        }

        public void SetClip(AudioClip clip)
        {
            _source.clip = clip;
            _source.Play();
        }

        private void ApplyVolume() => _source.volume = GameSettings.MusicVolume * MaxVolume;

        // C - Am - F - G, 4 bars at 84 bpm, soft pad with a plucked arpeggio.
        private static AudioClip BuildLoop()
        {
            const int rate = 44100;
            const float bpm = 84f;
            float beat = 60f / bpm;
            int bars = 4;
            int total = Mathf.RoundToInt(rate * beat * 4f * bars);
            var data = new float[total];

            float[][] chords =
            {
                new[] { 130.81f, 164.81f, 196.00f },   // C
                new[] { 110.00f, 130.81f, 164.81f },   // Am
                new[] { 87.31f, 110.00f, 130.81f },    // F
                new[] { 98.00f, 123.47f, 146.83f },    // G
            };

            for (int bar = 0; bar < bars; bar++)
            {
                int barStart = Mathf.RoundToInt(rate * beat * 4f * bar);
                int barLen = Mathf.RoundToInt(rate * beat * 4f);
                var chord = chords[bar];

                // pad
                foreach (float hz in chord)
                    for (int i = 0; i < barLen; i++)
                    {
                        float t = i / (float)barLen;
                        float env = Mathf.Min(1f, t * 8f) * Mathf.Min(1f, (1f - t) * 8f);
                        float s = Mathf.Sin(2f * Mathf.PI * hz * i / rate) + 0.3f * Mathf.Sin(4f * Mathf.PI * hz * i / rate);
                        data[(barStart + i) % total] += s * env * 0.05f;
                    }

                // arpeggio, eighth notes, one octave up
                for (int n = 0; n < 8; n++)
                {
                    float hz = chord[n % 3] * 2f * (n % 6 == 5 ? 2f : 1f);
                    int start = barStart + Mathf.RoundToInt(rate * beat * 0.5f * n);
                    int len = Mathf.RoundToInt(rate * beat * 0.9f);
                    for (int i = 0; i < len; i++)
                    {
                        float t = i / (float)rate;
                        float env = Mathf.Exp(-t * 5f) * Mathf.Min(1f, i / 200f);
                        data[(start + i) % total] += Mathf.Sin(2f * Mathf.PI * hz * t) * env * 0.09f;
                    }
                }
            }

            var clip = AudioClip.Create("bgm_loop", total, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
