using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    /// <summary>
    /// Renders dynamic muzzle fire, sparks (tia lửa), smoke, and gunshot lighting when weapons fire.
    /// </summary>
    public sealed class MuzzleFlashEffect : MonoBehaviour
    {
        ParticleSystem sparks;
        ParticleSystem smoke;
        Light flashLight;
        Transform flameTransform;
        Material effectMaterial;
        Mesh flameMesh;
        float flashTime;
        float initialLightIntensity;

        public static MuzzleFlashEffect Create(Transform parent)
        {
            var root = new GameObject("MuzzleFlashEffect");
            root.layer = 2;
            root.transform.SetParent(parent, false);
            var effect = root.AddComponent<MuzzleFlashEffect>();
            effect.Initialize();
            return effect;
        }

        void Initialize()
        {
            var shader = Shader.Find("ForestSurvival/Fireball/Particle") ?? Shader.Find("Sprites/Default");
            effectMaterial = new Material(shader) { name = "MuzzleFX_Material" };

            // 1. High-velocity stretched sparks spraying outward ("tóe tia lửa")
            sparks = gameObject.AddComponent<ParticleSystem>();
            var sMain = sparks.main;
            sMain.simulationSpace = ParticleSystemSimulationSpace.World;
            sMain.playOnAwake = false;
            sMain.gravityModifier = 0.85f;
            sMain.maxParticles = 250;
            var sEmission = sparks.emission;
            sEmission.enabled = false;
            var sRenderer = GetComponent<ParticleSystemRenderer>();
            sRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            sRenderer.lengthScale = 2.4f;
            sRenderer.velocityScale = 0.035f;
            sRenderer.sharedMaterial = effectMaterial;
            sRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 2. Subtle smoke puff
            var smokeObj = new GameObject("MuzzleSmoke");
            smokeObj.layer = 2;
            smokeObj.transform.SetParent(transform, false);
            smoke = smokeObj.AddComponent<ParticleSystem>();
            var smMain = smoke.main;
            smMain.simulationSpace = ParticleSystemSimulationSpace.World;
            smMain.playOnAwake = false;
            smMain.gravityModifier = -0.1f;
            smMain.maxParticles = 60;
            var smEmission = smoke.emission;
            smEmission.enabled = false;
            var smRenderer = smokeObj.GetComponent<ParticleSystemRenderer>();
            smRenderer.sharedMaterial = effectMaterial;
            smRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 3. Dynamic flash light illuminating surrounding environment
            var lightObj = new GameObject("MuzzleLight");
            lightObj.layer = 2;
            lightObj.transform.SetParent(transform, false);
            flashLight = lightObj.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = new Color(1f, 0.62f, 0.22f);
            flashLight.shadows = LightShadows.None;
            flashLight.enabled = false;

            // 4. Procedural 3D muzzle flame star burst
            flameMesh = BuildFlameMesh();
            var flameObj = new GameObject("FlameBurst");
            flameObj.layer = 2;
            flameObj.transform.SetParent(transform, false);
            var mf = flameObj.AddComponent<MeshFilter>();
            mf.sharedMesh = flameMesh;
            var mr = flameObj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = effectMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flameTransform = flameObj.transform;
            flameObj.SetActive(false);

            sparks.Play();
            smoke.Play();
        }

        Mesh BuildFlameMesh()
        {
            var mesh = new Mesh { name = "MuzzleFlameMesh" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();

            // 4 intersecting fins along the barrel axis (Z) for multi-angle fire burst
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                int baseIdx = verts.Count;

                verts.Add(new Vector3(0, 0, 0.01f));
                verts.Add(radial * 0.035f + Vector3.forward * 0.035f);
                verts.Add(Vector3.forward * 0.11f);
                verts.Add(-radial * 0.035f + Vector3.forward * 0.035f);

                uvs.Add(new Vector2(0.5f, 0f));
                uvs.Add(new Vector2(1f, 0.5f));
                uvs.Add(new Vector2(0.5f, 1f));
                uvs.Add(new Vector2(0f, 0.5f));

                colors.Add(new Color(1f, 0.9f, 0.7f, 0.7f));
                colors.Add(new Color(1f, 0.5f, 0.12f, 0.55f));
                colors.Add(new Color(0.9f, 0.25f, 0.05f, 0.2f));
                colors.Add(new Color(1f, 0.5f, 0.12f, 0.55f));

                tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
                tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
                tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 1);
                tris.Add(baseIdx); tris.Add(baseIdx + 3); tris.Add(baseIdx + 2);
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        public void Fire(Vector3 muzzlePos, Vector3 forward, bool isRifle)
        {
            if (forward.sqrMagnitude < 0.001f) forward = transform.forward;
            forward.Normalize();

            // 1. Position and trigger flame burst
            flashTime = 0.045f;
            if (flameTransform != null)
            {
                flameTransform.position = muzzlePos;
                flameTransform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0, 0, Random.Range(0f, 360f));
                float scale = isRifle ? Random.Range(0.65f, 0.85f) : Random.Range(0.5f, 0.7f);
                flameTransform.localScale = Vector3.one * scale;
                flameTransform.gameObject.SetActive(true);
            }

            // 2. Light flash (softened intensity and range to avoid blinding glare)
            if (flashLight != null)
            {
                flashLight.transform.position = muzzlePos + forward * 0.05f;
                flashLight.range = isRifle ? 3.0f : 2.2f;
                initialLightIntensity = isRifle ? 0.85f : 0.65f;
                flashLight.intensity = initialLightIntensity;
                flashLight.enabled = true;
            }

            // 3. Emit sparks spraying out from muzzle ("tóe tia lửa")
            int sparkCount = isRifle ? Random.Range(18, 28) : Random.Range(12, 18);
            for (int i = 0; i < sparkCount; i++)
            {
                Vector3 spreadDir = forward + Random.insideUnitSphere * Random.Range(0.12f, 0.35f);
                float speed = isRifle ? Random.Range(12f, 26f) : Random.Range(9f, 20f);

                var ep = new ParticleSystem.EmitParams
                {
                    position = muzzlePos + forward * 0.02f + Random.insideUnitSphere * 0.01f,
                    velocity = spreadDir.normalized * speed,
                    startLifetime = Random.Range(0.06f, 0.16f),
                    startSize = Random.Range(0.016f, 0.038f),
                    startColor = Random.value > 0.35f 
                        ? new Color(1f, 0.88f, 0.35f, 1f) 
                        : new Color(1f, 0.5f, 0.1f, 1f)
                };
                sparks.Emit(ep, 1);
            }

            // 4. Subtle muzzle smoke puff
            int smokeCount = Random.Range(2, 4);
            for (int i = 0; i < smokeCount; i++)
            {
                Vector3 smokeDir = forward * Random.Range(1.2f, 2.8f) + Random.insideUnitSphere * 0.35f;
                var ep = new ParticleSystem.EmitParams
                {
                    position = muzzlePos + forward * 0.04f,
                    velocity = smokeDir,
                    startLifetime = Random.Range(0.2f, 0.35f),
                    startSize = Random.Range(0.03f, 0.07f),
                    startColor = new Color(0.85f, 0.8f, 0.75f, Random.Range(0.18f, 0.32f))
                };
                smoke.Emit(ep, 1);
            }
        }

        public void Tick(float dt, Vector3 muzzlePos)
        {
            if (flashTime > 0)
            {
                flashTime -= dt;
                if (flashTime <= 0)
                {
                    if (flameTransform != null) flameTransform.gameObject.SetActive(false);
                    if (flashLight != null) flashLight.enabled = false;
                }
                else
                {
                    if (flameTransform != null) flameTransform.position = muzzlePos;
                    if (flashLight != null)
                    {
                        flashLight.transform.position = muzzlePos;
                        flashLight.intensity = Mathf.Lerp(0f, initialLightIntensity, flashTime / 0.045f);
                    }
                }
            }
        }

        void OnDestroy()
        {
            if (effectMaterial != null) Destroy(effectMaterial);
            if (flameMesh != null) Destroy(flameMesh);
        }
    }
}
