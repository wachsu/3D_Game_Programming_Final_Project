// Written by Claude (AI assistant).
using System.Collections.Generic;
using UnityEngine;

namespace Game.Characters.Fx
{
    /// <summary>
    /// 護送 NPC 的音效。B (NPC &amp; Player) 的 Sound Effects。
    /// Accept、AdultExcuse 用程式合成；KidWow、ElderHuff、Footstep 用 Audio/Resources/NpcSfx 裡的音檔 (Pixabay)。
    /// 每種音效第一次用到時才產生，之後重複使用同一個 AudioClip。
    /// </summary>
    public static class NpcAudio
    {
        private const int SampleRate = 44100;
        private static readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();

        /// <summary>按 E 開始護送：兩個上行的短音 (叮-叮↑)。</summary>
        public static AudioClip Accept() => Cached("npc_accept", () =>
        {
            var data = new float[Samples(0.22f)];
            AddTone(data, 0.00f, 0.09f, 660f, 0.35f);
            AddTone(data, 0.10f, 0.12f, 990f, 0.35f);
            return data;
        });

        /// <summary>小孩分心：看到玩具的笑聲。</summary>
        public static AudioClip KidWow() => Cached("npc_kid_wow", () =>
            FromFile("virtual_vibes-little-kid-chuckle-383732"));

        /// <summary>老人喘氣：急促的呼吸聲，可以循環播放。只取前面喘得比較明顯的一段。</summary>
        public static AudioClip ElderHuff() => Cached("npc_elder_huff", () =>
            FromFile("hasin2004-breathing-fast-247449", 0.4f, 5.9f));

        /// <summary>大人讓路：「不好意思」的兩個下行短音 (嘟-嘟↓)。</summary>
        public static AudioClip AdultExcuse() => Cached("npc_adult_excuse", () =>
        {
            var data = new float[Samples(0.26f)];
            AddTone(data, 0.00f, 0.10f, 523f, 0.3f, triangle: true);
            AddTone(data, 0.13f, 0.12f, 440f, 0.3f, triangle: true);
            return data;
        });

        /// <summary>小孩跑步的腳步聲：一整段連續的跑步聲，要循環播放。</summary>
        public static AudioClip Footstep() => Cached("npc_footstep", () =>
            FromFile("freesound_community-running-6358"));

        // ---------------- 讀音檔 ----------------

        // 從 Resources/NpcSfx 讀音檔，取出其中一段，轉成單聲道並調到差不多的音量
        // (下載的音檔大小聲差很多，喘氣聲原本幾乎聽不到)。
        private static float[] FromFile(string file, float start = 0f, float length = float.MaxValue)
        {
            var clip = Resources.Load<AudioClip>("NpcSfx/" + file);
            if (clip == null)
            {
                Debug.LogError($"[NpcAudio] 找不到音檔 Resources/NpcSfx/{file}");
                return new float[Samples(0.1f)];
            }

            var source = new float[clip.samples * clip.channels];
            if (!clip.GetData(source, 0))
            {
                Debug.LogError($"[NpcAudio] 讀不到 {file} 的內容，Import Settings 的 Load Type 要是 Decompress On Load");
                return new float[Samples(0.1f)];
            }

            length = Mathf.Min(length, clip.length - start);
            var data = new float[Samples(length)];
            float peak = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                // 取樣率不一定是 44100，用時間換算成原始音檔的位置，再做線性內插
                float at = (start + i / (float)SampleRate) * clip.frequency;
                int a = Mathf.Min((int)at, clip.samples - 1);
                int b = Mathf.Min(a + 1, clip.samples - 1);
                float sum = 0f;
                for (int c = 0; c < clip.channels; c++)
                    sum += Mathf.Lerp(source[a * clip.channels + c], source[b * clip.channels + c], at - a);
                data[i] = sum / clip.channels;
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }

            float gain = peak > 0.0001f ? 0.8f / peak : 1f;
            int fade = Samples(0.01f);   // 頭尾各淡入淡出 0.01 秒，循環時才不會有爆音
            for (int i = 0; i < data.Length; i++)
                data[i] *= gain * Mathf.Clamp01(Mathf.Min(i, data.Length - 1 - i) / (float)fade);
            return data;
        }

        // ---------------- 合成工具 ----------------

        private static AudioClip Cached(string name, System.Func<float[]> build)
        {
            if (_cache.TryGetValue(name, out AudioClip clip) && clip != null)
                return clip;
            float[] data = build();
            clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            _cache[name] = clip;
            return clip;
        }

        private static int Samples(float seconds) => Mathf.CeilToInt(seconds * SampleRate);

        // 起音 attack、收尾 release (都是佔整段長度的比例)，避免爆音
        private static float Envelope(float k, float attack, float release)
        {
            if (k < attack) return k / attack;
            if (k > 1f - release) return Mathf.Clamp01((1f - k) / release);
            return 1f;
        }

        private static void AddTone(float[] data, float start, float length, float hz, float volume, bool triangle = false)
        {
            int from = Samples(start), count = Samples(length);
            for (int i = 0; i < count && from + i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float p = (t * hz) % 1f;
                float s = triangle ? 4f * Mathf.Abs(p - 0.5f) - 1f : Mathf.Sin(2f * Mathf.PI * p);
                data[from + i] += s * volume * Envelope(i / (float)count, 0.05f, 0.5f);
            }
        }
    }
}
