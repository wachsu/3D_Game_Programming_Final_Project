// Written by Claude (AI assistant).
using UnityEngine;

namespace Game.Characters.Fx
{
    /// <summary>
    /// 護送 NPC 的粒子系統，全部用程式建立 (不需要 prefab)。B (NPC &amp; Player) 的 Particle Systems：
    ///   1. Sparkle      開始護送的閃光 (一次)
    ///   2. DistractPop  小孩分心，頭上噴出黃色星星 (一次)
    ///   3. Confetti     小孩在玩玩具，彩色紙花 (持續)
    ///   4. Sweat        老人落後 / 休息，頭上滴汗 (持續)
    ///   5. BreathPuff   老人喘氣，嘴前一團團白霧 (持續)
    ///   6. RunDust      跑步 / 側身讓路時腳邊的灰塵 (持續)
    /// </summary>
    public static class NpcParticles
    {
        private static Material _material;

        public static ParticleSystem Sparkle(Transform parent, float height)
        {
            var ps = Create("Fx_Sparkle", parent, new Vector3(0f, height * 0.6f, 0f), loop: false);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.5f, 0.9f, 1f));
            main.gravityModifier = -0.2f;   // 微微往上飄
            Burst(ps, 28);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.45f;
            FadeOut(ps);
            return ps;
        }

        public static ParticleSystem DistractPop(Transform parent, float height)
        {
            var ps = Create("Fx_DistractPop", parent, new Vector3(0f, height + 0.15f, 0f), loop: false);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.2f), new Color(1f, 0.55f, 0.1f));
            main.gravityModifier = 0.6f;
            Burst(ps, 16);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.05f;
            shape.rotation = new Vector3(-90f, 0f, 0f);   // 往上噴
            FadeOut(ps);
            return ps;
        }

        public static ParticleSystem Confetti(Transform parent, float height)
        {
            var ps = Create("Fx_Confetti", parent, new Vector3(0f, height * 0.8f, 0f), loop: true);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = RandomColors(new Color(1f, 0.3f, 0.4f), new Color(0.3f, 0.6f, 1f), new Color(0.4f, 1f, 0.4f), new Color(1f, 0.9f, 0.3f));
            main.gravityModifier = 0.7f;
            var emission = ps.emission;
            emission.rateOverTime = 14f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 40f;
            shape.radius = 0.1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            FadeOut(ps);
            return ps;
        }

        public static ParticleSystem Sweat(Transform parent, float height)
        {
            var ps = Create("Fx_Sweat", parent, new Vector3(0f, height - 0.05f, 0f), loop: true);
            var main = ps.main;
            main.startLifetime = 0.6f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.08f);
            main.startColor = new Color(0.55f, 0.85f, 1f, 0.9f);
            main.gravityModifier = 1f;
            var emission = ps.emission;
            emission.rateOverTime = 5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.14f;
            FadeOut(ps);
            return ps;
        }

        public static ParticleSystem BreathPuff(Transform parent, float height)
        {
            var ps = Create("Fx_BreathPuff", parent, new Vector3(0f, height - 0.15f, 0.2f), loop: true);
            var main = ps.main;
            main.startLifetime = 0.9f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            main.startSize = 0.12f;
            main.startColor = new Color(1f, 1f, 1f, 0.55f);
            main.gravityModifier = -0.05f;
            var emission = ps.emission;
            emission.rateOverTime = 3f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 15f;
            shape.radius = 0.02f;   // 預設朝 +Z，就是 NPC 面向的方向
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 3f));   // 越飄越大
            FadeOut(ps);
            return ps;
        }

        public static ParticleSystem RunDust(Transform parent)
        {
            var ps = Create("Fx_RunDust", parent, new Vector3(0f, 0.05f, -0.1f), loop: true);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            main.startColor = new Color(0.75f, 0.68f, 0.58f, 0.6f);
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;   // 灰塵留在原地，跑過去會拖出一條
            var emission = ps.emission;
            emission.rateOverTime = 20f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            FadeOut(ps);
            return ps;
        }

        // ---------------- 共用 ----------------

        private static ParticleSystem Create(string name, Transform parent, Vector3 localPosition, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = loop;
            main.playOnAwake = false;
            main.duration = loop ? 1f : 0.2f;
            main.maxParticles = 100;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GetMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        private static void Burst(ParticleSystem ps, int count)
        {
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        // 透明度隨時間淡出
        private static void FadeOut(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        private static ParticleSystem.MinMaxGradient RandomColors(params Color[] colors)
        {
            var g = new Gradient();
            var keys = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++)
                keys[i] = new GradientColorKey(colors[i], i / (float)(colors.Length - 1));
            g.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            g.mode = GradientMode.Fixed;   // 每個粒子從裡面隨機挑一個純色
            return new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
        }

        // 圓形柔邊的透明材質 (URP Particles/Unlit + 程式畫的圓點貼圖)
        private static Material GetMaterial()
        {
            if (_material != null)
                return _material;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            _material = new Material(shader) { name = "NpcFx_Particle (runtime)" };

            Texture2D dot = SoftDot(32);
            if (_material.HasProperty("_BaseMap")) _material.SetTexture("_BaseMap", dot);
            _material.mainTexture = dot;
            if (_material.HasProperty("_Surface"))
            {
                _material.SetFloat("_Surface", 1f);   // Transparent
                _material.SetFloat("_Blend", 0f);     // Alpha
                _material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _material.SetFloat("_ZWrite", 0f);
                _material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            return _material;
        }

        private static Texture2D SoftDot(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "NpcFx_Dot", wrapMode = TextureWrapMode.Clamp };
            float r = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            return tex;
        }
    }
}
