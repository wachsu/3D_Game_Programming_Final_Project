using UnityEngine;

namespace Game.Level
{
    internal static class LevelInteractionFx
    {
        internal enum Effect { Sprint, BallPit, Bounce, Popcorn, Soda }

        private static Material _roundMaterial;
        private static Material _starMaterial;

        internal static Vector3 Feet(Collider player)
        {
            Bounds bounds = player.bounds;
            return new Vector3(bounds.center.x, bounds.min.y + 0.08f, bounds.center.z);
        }

        internal static void Play(Transform owner, Effect effect, AudioClip clip, Vector3 position, Vector3 direction)
        {
            var emitter = new GameObject(effect + " FX");
            emitter.transform.SetParent(owner, false);
            emitter.transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.forward, direction));

            var particles = emitter.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.duration = 0.15f;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.15f;

            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GetMaterial(effect == Effect.Bounce);

            short count;
            switch (effect)
            {
                case Effect.Sprint:
                    count = 10;
                    main.startLifetime = 0.25f;
                    main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4f);
                    main.startSize = 0.075f;
                    main.startColor = new Color(0.55f, 0.95f, 1f);
                    shape.angle = 13f;
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.lengthScale = 3f;
                    renderer.velocityScale = 0.12f;
                    break;
                case Effect.BallPit:
                    count = 14;
                    main.startLifetime = 0.48f;
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.1f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Gradient
                    {
                        mode = GradientMode.Fixed,
                        colorKeys = new[]
                        {
                            new GradientColorKey(new Color(1f, 0.32f, 0.45f), 0f),
                            new GradientColorKey(new Color(1f, 0.82f, 0.18f), 0.33f),
                            new GradientColorKey(new Color(0.22f, 0.8f, 1f), 0.66f),
                            new GradientColorKey(new Color(0.46f, 1f, 0.48f), 1f)
                        },
                        alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
                    }) { mode = ParticleSystemGradientMode.RandomColor };
                    main.gravityModifier = 0.65f;
                    shape.angle = 55f;
                    break;
                case Effect.Bounce:
                    count = 16;
                    main.startLifetime = 0.65f;
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.4f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.23f);
                    main.startColor = new Color(1f, 0.8f, 0.22f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    shape.radius = 0.35f;
                    shape.angle = 40f;
                    break;
                case Effect.Popcorn:
                    count = 12;
                    main.startLifetime = 0.65f;
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.3f, 3f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.7f, 0.24f), new Color(1f, 0.97f, 0.78f));
                    main.gravityModifier = 1f;
                    shape.angle = 45f;
                    break;
                default:
                    count = 10;
                    main.startLifetime = 0.6f;
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.09f);
                    main.startColor = new Color(0.55f, 0.28f, 0.12f);
                    main.gravityModifier = 1.25f;
                    shape.angle = 30f;
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.lengthScale = 1.6f;
                    var collision = particles.collision;
                    collision.enabled = true;
                    collision.type = ParticleSystemCollisionType.World;
                    collision.enableDynamicColliders = false;
                    collision.lifetimeLoss = 1f;
                    break;
            }

            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
            particles.Play();

            float duration = 1f;
            if (clip != null)
            {
                var audio = emitter.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 1f;
                audio.minDistance = 2f;
                audio.maxDistance = 12f;
                audio.PlayOneShot(clip, 0.65f * Game.UI.GameSettings.SfxVolume);
                duration = Mathf.Max(duration, clip.length);
            }
            Object.Destroy(emitter, duration);
        }

        private static Material GetMaterial(bool star)
        {
            Material material = star ? _starMaterial : _roundMaterial;
            if (material != null)
                return material;

            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2(x + 0.5f, y + 0.5f) * (2f / size) - Vector2.one;
                float sector = Mathf.Repeat((Mathf.Atan2(point.y, point.x) - Mathf.PI * 0.5f) / (Mathf.PI * 0.4f), 1f);
                float radius = star ? Mathf.Lerp(0.95f, 0.4f, 1f - Mathf.Abs(sector * 2f - 1f)) : 0.9f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((radius - point.magnitude) * 16f)));
            }
            texture.Apply(false, true);
            material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture };
            if (star)
                _starMaterial = material;
            else
                _roundMaterial = material;
            return material;
        }
    }
}
