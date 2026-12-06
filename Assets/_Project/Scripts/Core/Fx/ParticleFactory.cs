using UnityEngine;

namespace Game.Core.Fx
{
    /// <summary>用程式建立粒子系統（閃光 / 灰塵），避免依賴別人的 prefab。</summary>
    public static class ParticleFactory
    {
        private static Material _sharedMaterial;

        /// <summary>找到廁所：金黃色星光向上噴發並淡出。</summary>
        public static ParticleSystem CreateFlash(Vector3 position, Material material = null)
        {
            var go = new GameObject("RestroomFoundFlash");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.gravityModifier = -0.15f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.5f), new Color(0.6f, 1f, 1f));
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, 40),
                new ParticleSystem.Burst(0.15f, 20),
            });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.4f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // 向上

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = grad;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            Apply(go, material);
            return ps;
        }

        /// <summary>起跳 / 落地的灰塵，count 越多代表落得越重。</summary>
        public static ParticleSystem CreateDust(Vector3 position, int count, Material material = null)
        {
            var go = new GameObject("FootDust");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.startColor = new Color(0.85f, 0.82f, 0.75f, 0.6f);
            main.gravityModifier = 0.05f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 3, 30)) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.radiusThickness = 0f; // 從圓周向外擴散

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = grad;

            Apply(go, material);
            return ps;
        }

        private static void Apply(GameObject go, Material material)
        {
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material != null ? material : GetDefaultMaterial();
        }

        private static Material GetDefaultMaterial()
        {
            if (_sharedMaterial != null) return _sharedMaterial;
            // URP 粒子 shader；找不到時退回 Sprites/Default（兩者都支援頂點色與透明）
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            _sharedMaterial = new Material(shader) { name = "FxParticleMaterial (runtime)" };
            if (_sharedMaterial.HasProperty("_Surface")) _sharedMaterial.SetFloat("_Surface", 1f); // Transparent
            if (_sharedMaterial.HasProperty("_BaseColor")) _sharedMaterial.SetColor("_BaseColor", Color.white);
            return _sharedMaterial;
        }
    }
}
