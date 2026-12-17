using UnityEngine;

namespace Game.Core.Fx
{
    /// <summary>
    /// 以程式合成短音效（起跳、落地、開門、叮咚），不需要任何音檔；
    /// 之後若有正式音檔，只要在 EffectsManager / CharacterJumpFx 指定 AudioClip 就會優先使用。
    /// </summary>
    public static class ProceduralAudio
    {
        private const int SampleRate = 44100;

        /// <summary>起跳：音高快速上揚的 boing。</summary>
        public static AudioClip Jump() => Sweep("fx_jump", 220f, 520f, 0.18f, 0.45f, 0.15f);

        public static AudioClip Pickup() => Sweep("fx_pickup", 880f, 1760f, 0.16f, 0.4f, 0f);

        /// <summary>落地：低頻悶響 + 一點雜訊，intensity 越大越重。</summary>
        public static AudioClip Land(float intensity = 1f)
        {
            intensity = Mathf.Clamp01(intensity);
            return Thud("fx_land", Mathf.Lerp(0.09f, 0.18f, intensity), Mathf.Lerp(0.3f, 0.7f, intensity));
        }

        /// <summary>開門：滑動的嘎吱聲加上最後的喀嗒聲。</summary>
        public static AudioClip DoorOpen()
        {
            float length = 0.55f;
            int n = Mathf.CeilToInt(SampleRate * length);
            var data = new float[n];
            var rng = new System.Random(7);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float hz = Mathf.Lerp(140f, 200f, t);
                phase += 2f * Mathf.PI * hz / SampleRate;
                float creak = Mathf.Sign(Mathf.Sin(phase)) * 0.12f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.6f));
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.08f * (1f - t);
                float click = t > 0.88f ? ((float)rng.NextDouble() * 2f - 1f) * 0.5f * Mathf.Exp(-(t - 0.88f) * 80f) : 0f;
                data[i] = creak + noise + click;
            }
            return Make("fx_door", data);
        }

        /// <summary>找到廁所的成功提示：上行三音 (C-E-G)。</summary>
        public static AudioClip Chime()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f };
            float noteLen = 0.14f;
            int n = Mathf.CeilToInt(SampleRate * (noteLen * notes.Length + 0.25f));
            var data = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int start = Mathf.CeilToInt(SampleRate * noteLen * k);
                for (int i = start; i < n; i++)
                {
                    float t = (i - start) / (float)SampleRate;
                    float env = Mathf.Exp(-t * 7f);
                    if (env < 0.002f) break;
                    data[i] += Mathf.Sin(2f * Mathf.PI * notes[k] * t) * env * 0.3f
                             + Mathf.Sin(4f * Mathf.PI * notes[k] * t) * env * 0.08f;
                }
            }
            return Make("fx_chime", data);
        }

        private static AudioClip Sweep(string name, float startHz, float endHz, float length, float volume, float noiseAmount)
        {
            int n = Mathf.CeilToInt(SampleRate * length);
            var data = new float[n];
            var rng = new System.Random(3);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                phase += 2f * Mathf.PI * Mathf.Lerp(startHz, endHz, t) / SampleRate;
                float env = Mathf.Min(1f, t * 20f) * (1f - t);
                float noise = ((float)rng.NextDouble() * 2f - 1f) * noiseAmount;
                data[i] = (Mathf.Sin(phase) + noise) * env * volume;
            }
            return Make(name, data);
        }

        private static AudioClip Thud(string name, float length, float volume)
        {
            int n = Mathf.CeilToInt(SampleRate * length);
            var data = new float[n];
            var rng = new System.Random(5);
            float phase = 0f;
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                phase += 2f * Mathf.PI * Mathf.Lerp(130f, 55f, t) / SampleRate;
                float env = Mathf.Exp(-t * 6f);
                low = Mathf.Lerp(low, (float)rng.NextDouble() * 2f - 1f, 0.15f); // 低通雜訊
                data[i] = (Mathf.Sin(phase) * 0.8f + low * 0.9f) * env * volume;
            }
            return Make(name, data);
        }

        private static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
