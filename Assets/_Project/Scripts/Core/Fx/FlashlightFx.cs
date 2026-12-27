using UnityEngine;

namespace Game.Core.Fx
{
    /// <summary>
    /// 手電筒粒子特效：掛在手電筒的 Spot Light 上，跟著燈的開關播放。
    /// 1. 光束裡飄浮的灰塵  2. 燈頭的光暈  3. 開燈瞬間的小火花
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlashlightFx : MonoBehaviour
    {
        [SerializeField] private float _beamLength = 4f;          // 看得到灰塵的距離 (公尺)
        [SerializeField] private float _dustPerSecond = 35f;
        [SerializeField] private float _glowSize = 0.16f;

        private static Material _material;

        private Light _light;
        private ParticleSystem _dust, _glow, _spark;
        private bool _wasOn;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _dust = BuildDust();
            _glow = BuildGlow();
            _spark = BuildSpark();
        }

        // 手放下時整個手電筒會 SetActive(false)，下次拿起要重新播放
        private void OnDisable() => _wasOn = false;

        private void LateUpdate()
        {
            bool on = _light.enabled;
            if (on == _wasOn) return;
            _wasOn = on;

            if (on)
            {
                _dust.Play();
                _glow.Play();
                _spark.Play();
            }
            else
            {
                _dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _glow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private ParticleSystem BuildDust()
        {
            var ps = Create("BeamDust", new Color(_light.color.r, _light.color.g, _light.color.b, 0.55f));

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.rateOverTime = _dustPerSecond;

            // 從光束的圓錐體積裡生成 (z 軸 = 照射方向)
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.ConeVolume;
            shape.angle = _light.spotAngle * 0.4f;
            shape.radius = 0.04f;
            shape.length = _beamLength;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.4f;

            FadeInOut(ps);
            return ps;
        }

        private ParticleSystem BuildGlow()
        {
            var ps = Create("LensGlow", new Color(_light.color.r, _light.color.g, _light.color.b, 0.7f));

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 0.4f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(_glowSize * 0.85f, _glowSize);
            main.maxParticles = 8;

            var emission = ps.emission;
            emission.rateOverTime = 10f;

            var shape = ps.shape;
            shape.enabled = false;

            FadeInOut(ps);
            return ps;
        }

        private ParticleSystem BuildSpark()
        {
            var ps = Create("SwitchSpark", new Color(1f, 0.9f, 0.55f, 1f));

            var main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 40f;
            shape.radius = 0.03f;

            FadeInOut(ps);
            return ps;
        }

        // 建在燈的位置、跟著燈移動 (Local space)，玩家轉身時粒子不會留在光束外
        private ParticleSystem Create(string objName, Color color)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = color;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GetMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        private static void FadeInOut(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f),
                        new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
        }

        // 程式產生的柔邊圓點貼圖，避免粒子看起來是方塊
        private static Material GetMaterial()
        {
            if (_material != null) return _material;

            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * (size * 0.5f)) / (size * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            tex.Apply();

            _material = new Material(Shader.Find("Sprites/Default")) { name = "FlashlightFxMaterial (runtime)", mainTexture = tex };
            return _material;
        }
    }
}
