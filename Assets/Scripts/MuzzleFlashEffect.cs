using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    /// <summary>Short barrel flash and world-space sparks; no lingering smoke.</summary>
    public sealed class MuzzleFlashEffect : MonoBehaviour
    {
        const float FlashDuration = .045f;
        ParticleSystem sparks;
        Light flashLight;
        Transform flame;
        Material material;
        Texture2D texture;
        Mesh mesh;
        float remaining, lightIntensity;

        public static MuzzleFlashEffect Create(Transform parent)
        {
            var root = new GameObject("MuzzleFlashEffect"); root.layer = 2;
            root.transform.SetParent(parent, false);
            var effect = root.AddComponent<MuzzleFlashEffect>();
            effect.Initialize();
            return effect;
        }

        void Initialize()
        {
            material = new Material(Shader.Find("ForestSurvival/Fireball/Particle") ?? Shader.Find("Sprites/Default")) { name = "Muzzle fire" };
            texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "Soft muzzle glow", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[32 * 32];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float radius = new Vector2((x + .5f) / 16 - 1, (y + .5f) / 16 - 1).magnitude;
                pixels[y * 32 + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - radius), .7f));
            }
            texture.SetPixels(pixels); texture.Apply(); material.mainTexture = texture;

            sparks = gameObject.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = .85f; main.maxParticles = 150;
            var emission = sparks.emission; emission.enabled = false;
            var shape = sparks.shape; shape.enabled = false;
            var fade = sparks.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.8f; renderer.velocityScale = .006f;
            renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.Off;

            var lamp = new GameObject("MuzzleLight"); lamp.layer = 2; lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = Vector3.forward * .025f;
            flashLight = lamp.AddComponent<Light>(); flashLight.type = LightType.Point;
            flashLight.color = new Color(1, .62f, .22f); flashLight.shadows = LightShadows.None; flashLight.enabled = false;

            mesh = BuildFlameMesh();
            var burst = new GameObject("FlameBurst"); burst.layer = 2; burst.transform.SetParent(transform, false);
            burst.AddComponent<MeshFilter>().sharedMesh = mesh;
            var fireRenderer = burst.AddComponent<MeshRenderer>(); fireRenderer.sharedMaterial = material;
            fireRenderer.shadowCastingMode = ShadowCastingMode.Off;
            flame = burst.transform; burst.SetActive(false);
            sparks.Play();
        }

        static Mesh BuildFlameMesh()
        {
            var vertices = new List<Vector3>(); var uvs = new List<Vector2>();
            var colors = new List<Color>(); var triangles = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 45 * Mathf.Deg2Rad;
                Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                int index = vertices.Count;
                vertices.Add(Vector3.zero);
                vertices.Add(radial * .035f + Vector3.forward * .035f);
                vertices.Add(Vector3.forward * .14f);
                vertices.Add(-radial * .035f + Vector3.forward * .035f);
                uvs.Add(new Vector2(.5f, .05f)); uvs.Add(new Vector2(.95f, .4f));
                uvs.Add(new Vector2(.5f, .95f)); uvs.Add(new Vector2(.05f, .4f));
                colors.Add(new Color(1, .9f, .7f, 1)); colors.Add(new Color(1, .5f, .12f, .75f));
                colors.Add(new Color(.9f, .25f, .05f, .25f)); colors.Add(new Color(1, .5f, .12f, .75f));
                // The particle shader is double sided; avoid duplicate additive faces.
                triangles.AddRange(new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
            }
            var result = new Mesh { name = "Muzzle flame" };
            result.SetVertices(vertices); result.SetUVs(0, uvs); result.SetColors(colors);
            result.SetTriangles(triangles, 0); result.RecalculateNormals(); result.RecalculateBounds();
            return result;
        }

        public void Follow(Vector3 position, Vector3 forward)
        {
            if (forward.sqrMagnitude < .001f) forward = transform.forward;
            Vector3 up = Mathf.Abs(Vector3.Dot(forward.normalized, Vector3.up)) > .99f ? Vector3.right : Vector3.up;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, up));
        }

        public void Fire(Vector3 position, Vector3 forward, bool rifle)
        {
            Follow(position, forward); forward = transform.forward;
            remaining = FlashDuration;
            flame.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            flame.localScale = Vector3.one * (rifle ? Random.Range(.8f, 1.1f) : Random.Range(.6f, .85f));
            flame.gameObject.SetActive(true);
            lightIntensity = rifle ? .6f : .4f;
            flashLight.range = rifle ? 3 : 2.2f; flashLight.intensity = lightIntensity; flashLight.enabled = true;
            int count = rifle ? Random.Range(18, 28) : Random.Range(12, 18);
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = (forward + Random.insideUnitSphere * Random.Range(.12f, .35f)).normalized;
                var particle = new ParticleSystem.EmitParams
                {
                    position = position + forward * .02f + Random.insideUnitSphere * .005f,
                    velocity = direction * (rifle ? Random.Range(12f, 26f) : Random.Range(9f, 20f)),
                    startLifetime = Random.Range(.06f, .12f), startSize = Random.Range(.006f, .014f),
                    startColor = Random.value > .35f ? new Color(1, .88f, .35f, 1) : new Color(1, .5f, .1f, 1)
                };
                sparks.Emit(particle, 1);
            }
        }

        // Expire even if the player's LateUpdate stops for inventory, pause, or death.
        void Update() { Tick(Time.deltaTime); }
        public void Tick(float dt)
        {
            if (remaining <= 0) return;
            remaining = Mathf.Max(0, remaining - dt);
            if (remaining <= 0) Hide();
            else flashLight.intensity = lightIntensity * remaining / FlashDuration;
        }
        public void Hide()
        {
            remaining = 0;
            if (flame != null) flame.gameObject.SetActive(false);
            if (flashLight != null) flashLight.enabled = false;
        }
        void OnDestroy()
        {
            Release(material); Release(texture); Release(mesh);
        }
        static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }
    }
}
