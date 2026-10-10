using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    // Repeat the complete authored scene, including its original road UVs.
    public sealed class SketchfabForestScene
    {
        public bool Available { get; private set; }
        public MeshCollider Ground { get; private set; }
        readonly List<Material> materials = new List<Material>();

        public SketchfabForestScene(Transform parent, float size, List<Mesh> meshes)
        {
            var prefab = Resources.Load<GameObject>("ForestRoad/Models/ForestScene");
            if (prefab == null) return;
            var prototype = Object.Instantiate(prefab, parent, false);
            var filters = prototype.GetComponentsInChildren<MeshFilter>();
            MeshFilter ground = null;
            foreach (var filter in filters) if (filter.name == "Ground") ground = filter;
            if (ground == null) { Object.Destroy(prototype); return; }
            Matrix4x4 groundMatrix = parent.worldToLocalMatrix * ground.transform.localToWorldMatrix;
            Bounds bounds = new Bounds(groundMatrix.MultiplyPoint3x4(ground.sharedMesh.vertices[0]), Vector3.zero);
            foreach (var vertex in ground.sharedMesh.vertices) bounds.Encapsulate(groundMatrix.MultiplyPoint3x4(vertex));
            float scale = size / (3 * Mathf.Min(bounds.size.x, bounds.size.z));
            float width = bounds.size.x * scale, depth = bounds.size.z * scale;
            var foliage = Material("ForestSurvival/Foliage", "VegetationAtlas");
            foliage.SetTexture("_AlphaTex", Texture2D.whiteTexture);
            foliage.SetFloat("_Cutoff", .35f);
            var bark = Material("Standard", "Bark");
            var soil = Material("ForestSurvival/SceneGround", "SceneGround");
            soil.SetTexture("_BumpMap", Resources.Load<Texture2D>("ForestRoad/Textures/SceneGroundNormal"));
            soil.EnableKeyword("_NORMALMAP");
            var detail = Resources.Load<Material>("Nature/Ground");
            if (detail != null && detail.GetTexture("_BumpMap") != null)
            {
                soil.SetTexture("_DetailAlbedoMap", detail.mainTexture);
                soil.SetTexture("_DetailNormalMap", detail.GetTexture("_BumpMap"));
                soil.SetTextureScale("_DetailAlbedoMap", new Vector2(32, 32));
                soil.SetFloat("_DetailNormalMapScale", .5f);
                soil.EnableKeyword("_DETAIL_MULX2");
            }
            foreach (var filter in filters)
            {
                // Each named mesh contains only one semantic material, independent of FBX slot order.
                var renderer = filter.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = filter.name == "Ground" ? soil : filter.name.StartsWith("Bark") ? bark : foliage;
                if (filter.name == "Ground") renderer.enabled = false;
                if (filter.name.StartsWith("Bark")) filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }
            var tiles = new List<CombineInstance>();
            for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++)
            {
                var tile = Object.Instantiate(prototype, parent, false);
                tile.name = "Original forest tile " + x + "," + z;
                // Reflection makes each adjoining edge use the same authored height profile.
                tile.transform.localScale = new Vector3(x == 0 ? scale : -scale, scale, z == 0 ? scale : -scale);
                tile.transform.localPosition = new Vector3(x * width, 0, z * depth);
                foreach (var filter in tile.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter.name != "Ground")
                    {
                        bool cleared = filter.name.EndsWith("Clear");
                        filter.gameObject.SetActive(cleared == (x == 0 && z == 0));
                    }
                    if (filter.name == "Ground")
                    {
                        var matrix = parent.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                        var mesh = Object.Instantiate(filter.sharedMesh);
                        // Bake reflections and correct winding explicitly for terrain collision.
                        var vertices = mesh.vertices;
                        for (int i = 0; i < vertices.Length; i++)
                        {
                            vertices[i] = matrix.MultiplyPoint3x4(vertices[i]);
                            // Flat house foundation and a gradual approach from the spawn point.
                            float approachDistance = Mathf.Max(Mathf.Abs(vertices[i].x) - 5,
                                Mathf.Max(-12 - vertices[i].z, vertices[i].z));
                            float approach = Mathf.SmoothStep(0, 1, Mathf.Clamp01(approachDistance / 6));
                            vertices[i].y *= Mathf.Min(SpawnCabin.CabinFlatFactor(vertices[i].x, vertices[i].z), approach);
                        }
                        mesh.vertices = vertices;
                        if (matrix.determinant < 0)
                        {
                            var indices = mesh.triangles;
                            for (int i = 0; i < indices.Length; i += 3) { int swap = indices[i]; indices[i] = indices[i + 1]; indices[i + 1] = swap; }
                            mesh.triangles = indices;
                        }
                        mesh.RecalculateNormals(); mesh.RecalculateBounds(); meshes.Add(mesh);
                        tiles.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
                    }
                }
            }
            prototype.SetActive(false);
            if (Application.isPlaying) Object.Destroy(prototype); else Object.DestroyImmediate(prototype);
            var combined = new Mesh { name = "Original forest tiled ground", indexFormat = IndexFormat.UInt32 };
            combined.CombineMeshes(tiles.ToArray(), true, true); meshes.Add(combined);
            combined.RecalculateTangents();
            var floor = new GameObject("Original forest ground collider"); floor.transform.SetParent(parent, false);
            floor.AddComponent<MeshFilter>().sharedMesh = combined;
            floor.AddComponent<MeshRenderer>().sharedMaterial = soil;
            Ground = floor.AddComponent<MeshCollider>(); Ground.sharedMesh = combined;
            Physics.SyncTransforms();
            Available = true;
        }

        Material Material(string shader, string texture)
        {
            var material = new Material(Shader.Find(shader));
            material.mainTexture = Resources.Load<Texture2D>("ForestRoad/Textures/" + texture);
            material.SetFloat("_Glossiness", .05f); material.enableInstancing = true;
            materials.Add(material); return material;
        }

        public float Height(float x, float z)
        {
            RaycastHit hit;
            return Ground.Raycast(new Ray(new Vector3(x, 1000, z), Vector3.down), out hit, 2000) ? hit.point.y : 0;
        }

        public void Dispose() { foreach (var material in materials) Object.Destroy(material); }
    }
}
