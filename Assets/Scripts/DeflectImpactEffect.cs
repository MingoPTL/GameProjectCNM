using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    public sealed class DeflectImpactEffect : MonoBehaviour
    {
        ParticleSystem sparks;
        Light flash;
        Material material;
        Texture2D texture;
        float remaining;

        public static DeflectImpactEffect Create(Transform parent)
        {
            var root = new GameObject("KnifeDeflectImpact"); root.layer = 2;
            root.transform.SetParent(parent, false);
            var effect = root.AddComponent<DeflectImpactEffect>(); effect.Initialize(); return effect;
        }
        void Initialize()
        {
            material = new Material(Shader.Find("ForestSurvival/Fireball/Particle") ?? Shader.Find("Sprites/Default")) { name = "Deflect sparks" };
            texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "Soft deflect spark", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[32 * 32];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float radius = new Vector2((x + .5f) / 16 - 1, (y + .5f) / 16 - 1).magnitude;
                pixels[y * 32 + x] = new Color(1, 1, 1, Mathf.Clamp01(1 - radius));
            }
            texture.SetPixels(pixels); texture.Apply(); material.mainTexture = texture;
            sparks = gameObject.AddComponent<ParticleSystem>(); sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 180; main.gravityModifier = 1.2f;
            var emission = sparks.emission; emission.enabled = false;
            var shape = sparks.shape; shape.enabled = false;
            var fade = sparks.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1, .6f, .2f), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var renderer = GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Stretch; renderer.lengthScale = 2; renderer.velocityScale = .009f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            flash = gameObject.AddComponent<Light>(); flash.type = LightType.Point; flash.range = 1.4f;
            flash.color = new Color(1, .78f, .4f); flash.shadows = LightShadows.None; flash.enabled = false;
            sparks.Play();
        }
        public void Play(Vector3 position, Vector3 forward)
        {
            transform.position = position;
            remaining = .09f; flash.intensity = .6f; flash.enabled = true;
            for (int i = 0; i < 30; i++)
            {
                Vector3 velocity = (forward * .25f + Random.insideUnitSphere).normalized * Random.Range(3f, 7f);
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = position, velocity = velocity, startLifetime = Random.Range(.09f, .2f),
                    startSize = Random.Range(.007f, .015f), startColor = new Color(1, .85f, .5f, 1)
                }, 1);
            }
        }
        void Update() { Tick(Time.deltaTime); }
        public void Tick(float dt)
        {
            remaining = Mathf.Max(0, remaining - dt);
            flash.enabled = remaining > 0; flash.intensity = .6f * remaining / .09f;
        }
        void OnDestroy() { Release(material); Release(texture); }
        static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }
    }
}
