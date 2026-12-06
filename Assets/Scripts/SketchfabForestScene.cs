using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    // Repeat the complete authored scene, including its original road UVs.
    public sealed class SketchfabForestScene
    {
        const int FoliageChunkCount = 4;
        const string MobileFoliageLayer = "Mobile Forest Foliage";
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
            bool mobile = GameplayInput.Mobile;
            var foliage = Material(mobile ? Resources.Load<Shader>("ForestRoad/MobileForestFoliage") : Shader.Find("ForestSurvival/Foliage"), "VegetationAtlas");
            if (!mobile) foliage.SetTexture("_AlphaTex", Texture2D.whiteTexture);
            foliage.SetFloat("_Cutoff", .35f);
            var bark = Material(Shader.Find("Standard"), "Bark");
            var soil = Material(Resources.Load<Shader>(mobile ? "ForestRoad/MobileForestGround" : "ForestRoad/ForestSceneGround"), "SceneGround");
            if (!mobile)
            {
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
            }
            var foliageChunks = new Dictionary<Mesh, List<Mesh>>();
            foreach (var filter in filters)
            {
                // Each named mesh contains only one semantic material, independent of FBX slot order.
                var renderer = filter.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = filter.name == "Ground" ? soil : filter.name.StartsWith("Bark") ? bark : foliage;
                if (filter.name == "Ground") renderer.enabled = false;
                if (filter.name.StartsWith("Bark")) filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                if (mobile && filter.name.StartsWith("Foliage") && !foliageChunks.ContainsKey(filter.sharedMesh))
                    foliageChunks.Add(filter.sharedMesh, BuildFoliageChunks(filter.sharedMesh, meshes));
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
                        if (filter.gameObject.activeSelf && filter.sharedMesh != null && foliageChunks.TryGetValue(filter.sharedMesh, out var chunks))
                            AttachFoliageChunks(filter, foliage, chunks);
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
                        if (mobile)
                        {
                            var surface = new GameObject("Forest tile ground");
                            surface.transform.SetParent(parent, false);
                            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
                            surface.AddComponent<MeshRenderer>().sharedMaterial = soil;
                        }
                    }
                }
            }
            prototype.SetActive(false);
            if (Application.isPlaying) Object.Destroy(prototype); else Object.DestroyImmediate(prototype);
            var combined = new Mesh { name = "Original forest tiled ground", indexFormat = IndexFormat.UInt32 };
            combined.CombineMeshes(tiles.ToArray(), true, true); meshes.Add(combined);
            if (!mobile) combined.RecalculateTangents();
            var floor = new GameObject("Original forest ground collider"); floor.transform.SetParent(parent, false);
            if (!mobile)
            {
                floor.AddComponent<MeshFilter>().sharedMesh = combined;
                floor.AddComponent<MeshRenderer>().sharedMaterial = soil;
            }
            Ground = floor.AddComponent<MeshCollider>(); Ground.sharedMesh = combined;
            Physics.SyncTransforms();
            Available = true;
        }

        public static void ConfigureMobileVisibility(Camera camera)
        {
            int layer = LayerMask.NameToLayer(MobileFoliageLayer);
            if (layer < 0) return;
            var ranges = camera.layerCullDistances;
            ranges[layer] = 64f;
            camera.layerCullDistances = ranges;
            camera.layerCullSpherical = true;
        }

        static void AttachFoliageChunks(MeshFilter source, Material foliage, List<Mesh> chunks)
        {
            if (chunks.Count == 0) return;
            int layer = LayerMask.NameToLayer(MobileFoliageLayer);
            foreach (Mesh mesh in chunks)
            {
                var chunk = new GameObject(mesh.name);
                if (layer >= 0) chunk.layer = layer;
                chunk.transform.SetParent(source.transform, false);
                chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = chunk.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = foliage;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            source.sharedMesh = null;
            source.GetComponent<MeshRenderer>().enabled = false;
        }

        static List<Mesh> BuildFoliageChunks(Mesh source, List<Mesh> owned)
        {
            var result = new List<Mesh>();
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector2[] uv = source.uv;
            if (uv.Length != vertices.Length || normals.Length != vertices.Length) return result;
            int[] triangles = source.triangles;
            var groups = new List<int>[FoliageChunkCount * FoliageChunkCount];
            Bounds bounds = source.bounds;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 center = (vertices[triangles[i]] + vertices[triangles[i + 1]] + vertices[triangles[i + 2]]) / 3f;
                int column = Mathf.Min(FoliageChunkCount - 1, (int)(Mathf.InverseLerp(bounds.min.x, bounds.max.x, center.x) * FoliageChunkCount));
                int row = Mathf.Min(FoliageChunkCount - 1, (int)(Mathf.InverseLerp(bounds.min.z, bounds.max.z, center.z) * FoliageChunkCount));
                int cell = column + row * FoliageChunkCount;
                var group = groups[cell] ?? (groups[cell] = new List<int>());
                group.Add(triangles[i]);
                group.Add(triangles[i + 1]);
                group.Add(triangles[i + 2]);
            }
            for (int cell = 0; cell < groups.Length; cell++)
            {
                var group = groups[cell];
                if (group == null) continue;
                var remap = new Dictionary<int, int>();
                var positions = new List<Vector3>();
                var directions = new List<Vector3>();
                var coords = new List<Vector2>();
                var indices = new List<int>(group.Count);
                foreach (int index in group)
                {
                    if (!remap.TryGetValue(index, out int mapped))
                    {
                        mapped = positions.Count;
                        remap.Add(index, mapped);
                        positions.Add(vertices[index]);
                        directions.Add(normals[index]);
                        coords.Add(uv[index]);
                    }
                    indices.Add(mapped);
                }
                var mesh = new Mesh { name = $"Foliage chunk {cell}", indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(positions);
                mesh.SetNormals(directions);
                mesh.SetUVs(0, coords);
                mesh.SetTriangles(indices, 0);
                owned.Add(mesh);
                result.Add(mesh);
            }
            return result;
        }

        Material Material(Shader shader, string texture)
        {
            var material = new Material(shader);
            material.mainTexture = Resources.Load<Texture2D>("ForestRoad/Textures/" + texture);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .05f);
            material.enableInstancing = true;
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
