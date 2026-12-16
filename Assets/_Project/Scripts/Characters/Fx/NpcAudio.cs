// Written by Claude (AI assistant).
using System.Collections.Generic;
using UnityEngine;

namespace Game.Characters.Fx
{
    /// <summary>
    /// 護送 NPC 的音效，全部用程式合成 (不需要音檔)。B (NPC &amp; Player) 的 Sound Effects。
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

        /// <summary>小孩分心：「哇～」上揚滑音，帶一點顫音。</summary>
        public static AudioClip KidWow() => Cached("npc_kid_wow", () =>
        {
            float length = 0.4f;
            var data = new float[Samples(length)];
            double phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float k = t / length;
                float hz = Mathf.Lerp(380f, 950f, Mathf.Sqrt(k)) * (1f + 0.04f * Mathf.Sin(2f * Mathf.PI * 9f * t));
                phase += 2 * Mathf.PI * hz / SampleRate;
                float s = Mathf.Sin((float)phase) + 0.3f * Mathf.Sin((float)phase * 2f);   // 加一點泛音，比較像人聲
                data[i] = s * 0.3f * Envelope(k, 0.08f, 0.35f);
            }
            return data;
        });

        /// <summary>老人喘氣：兩下「呼…哈…」的濾波雜訊。</summary>
        public static AudioClip ElderHuff() => Cached("npc_elder_huff", () =>
        {
            var data = new float[Samples(0.75f)];
            AddBreath(data, 0.00f, 0.28f, 0.10f, 0.45f);   // 吸
            AddBreath(data, 0.38f, 0.34f, 0.06f, 0.55f);   // 吐 (比較低沉)
            return data;
        });

        /// <summary>大人讓路：「不好意思」的兩個下行短音 (嘟-嘟↓)。</summary>
        public static AudioClip AdultExcuse() => Cached("npc_adult_excuse", () =>
        {
            var data = new float[Samples(0.26f)];
            AddTone(data, 0.00f, 0.10f, 523f, 0.3f, triangle: true);
            AddTone(data, 0.13f, 0.12f, 440f, 0.3f, triangle: true);
            return data;
        });

        /// <summary>小孩跑步的腳步聲：很短的「啪」。</summary>
        public static AudioClip Footstep() => Cached("npc_footstep", () =>
        {
            var data = new float[Samples(0.06f)];
            AddBreath(data, 0f, 0.06f, 0.35f, 0.5f);
            return data;
        });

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

        // 雜訊經過簡單的低通濾波 (smoothing 越小越悶)，聽起來像吐氣
        private static void AddBreath(float[] data, float start, float length, float smoothing, float volume)
        {
            int from = Samples(start), count = Samples(length);
            var rng = new System.Random(count);
            float filtered = 0f;
            for (int i = 0; i < count && from + i < data.Length; i++)
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                filtered += (noise - filtered) * smoothing;
                data[from + i] += filtered * volume * 3f * Envelope(i / (float)count, 0.3f, 0.5f);
            }
        }
    }
}
