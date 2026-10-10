using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    // Reuses the nine vegetation samples supplied beside the Sketchfab diorama.
    // The original scene is only about 10 m wide, so its plants are scattered
    // over the existing playable terrain instead of stretching the whole diorama.
    public sealed class SketchfabForestNature
    {
        const int Chunks = 8;
        static readonly string[] Names = { "TreeTallA", "TreeTallB", "TreeSmallA", "TreeSmallB", "TreeSmallC",
            "ShrubA", "ShrubB", "ShrubC", "ShrubD" };

        struct Variant
        {
            public Mesh mesh;
            public Matrix4x4 local;
            public float height;
        }

        readonly Transform parent;
        readonly Variant[] variants = new Variant[Names.Length];
        readonly List<CombineInstance>[,] batches = new List<CombineInstance>[Chunks * Chunks, 2];
        readonly List<Material> ownedMaterials = new List<Material>();
        float mapSize;

        public bool Available { get; }
        public Material Ground { get; }
        public Material Road { get; }
        Material foliage, bark;

        public SketchfabForestNature(Transform parent, float size)
        {
            this.parent = parent;
            mapSize = size;
            Texture2D atlas = Resources.Load<Texture2D>("ForestRoad/Textures/VegetationAtlas");
            Texture2D barkTexture = Resources.Load<Texture2D>("ForestRoad/Textures/Bark");
            Texture2D groundTexture = Resources.Load<Texture2D>("ForestRoad/Textures/ForestGround");
            Texture2D roadTexture = Resources.Load<Texture2D>("ForestRoad/Textures/RoadDirt");
            if (atlas == null || barkTexture == null || groundTexture == null || roadTexture == null) return;

            for (int i = 0; i < Names.Length; i++)
            {
                GameObject model = Resources.Load<GameObject>("ForestRoad/Models/" + Names[i]);
                MeshFilter filter = model == null ? null : model.GetComponentInChildren<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) return;
                variants[i].mesh = filter.sharedMesh;
                variants[i].local = model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Bounds bounds = filter.sharedMesh.bounds;
                Vector3 low = variants[i].local.MultiplyPoint3x4(bounds.min);
                Vector3 high = variants[i].local.MultiplyPoint3x4(bounds.max);
                variants[i].height = Mathf.Max(.01f, Mathf.Abs(high.y - low.y));
            }

            foliage = NewMaterial("ForestSurvival/Foliage", atlas);
            foliage.SetTexture("_AlphaTex", Texture2D.whiteTexture);
            foliage.SetFloat("_Cutoff", .35f);
            bark = NewMaterial("Standard", barkTexture);
            Ground = NewMaterial("Standard", groundTexture);
            Road = NewMaterial("Standard", roadTexture);
            Available = true;
        }

        Material NewMaterial(string shaderName, Texture texture)
        {
            Material material = new Material(Shader.Find(shaderName));
            material.mainTexture = texture;
            material.enableInstancing = true;
            material.SetFloat("_Glossiness", .08f);
            ownedMaterials.Add(material);
            return material;
        }

        int Chunk(Vector3 foot)
        {
            int x = Mathf.Clamp((int)((foot.x / mapSize + .5f) * Chunks), 0, Chunks - 1);
            int z = Mathf.Clamp((int)((foot.z / mapSize + .5f) * Chunks), 0, Chunks - 1);
            return x + z * Chunks;
        }

        void Place(int variantIndex, Vector3 foot, float height, bool trunk)
        {
            Variant variant = variants[variantIndex];
            float scale = height / variant.height;
            Matrix4x4 transform = Matrix4x4.TRS(foot, Quaternion.Euler(0, Random.Range(0, 360), 0),
                new Vector3(scale, scale, scale)) * variant.local;
            int chunk = Chunk(foot);
            for (int submesh = 0; submesh < variant.mesh.subMeshCount; submesh++)
            {
                int material = submesh == 0 ? 0 : 1;
                if (batches[chunk, material] == null) batches[chunk, material] = new List<CombineInstance>();
                batches[chunk, material].Add(new CombineInstance
                {
                    mesh = variant.mesh, subMeshIndex = submesh, transform = transform
                });
            }
            if (trunk)
            {
                GameObject obstacle = new GameObject("Tree trunk");
                obstacle.transform.SetParent(parent, false);
                obstacle.transform.localPosition = foot;
                CapsuleCollider collider = obstacle.AddComponent<CapsuleCollider>();
                collider.radius = Mathf.Clamp(height * .035f, .18f, .5f);
                collider.height = height * .75f;
                collider.center = Vector3.up * collider.height * .5f;
            }
        }

        public void Tree(Vector3 foot)
        {
            int index = Random.value < .55f ? Random.Range(0, 2) : Random.Range(2, 5);
            float height = index < 2 ? Random.Range(10f, 17f) : Random.Range(5f, 10f);
            Place(index, foot, height, true);
        }

        public void Shrub(Vector3 foot)
        {
            Place(Random.Range(5, 9), foot, Random.Range(.7f, 1.7f), false);
        }

        public void Grass(Vector3 foot)
        {
            Place(Random.Range(6, 9), foot, Random.Range(.3f, .8f), false);
        }

        public void Bake(List<Mesh> ownedMeshes)
        {
            for (int chunk = 0; chunk < Chunks * Chunks; chunk++)
            for (int material = 0; material < 2; material++)
            {
                List<CombineInstance> instances = batches[chunk, material];
                if (instances == null || instances.Count == 0) continue;
                Mesh mesh = new Mesh { name = "Sketchfab forest " + chunk + " material " + material,
                    indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(instances.ToArray(), true, true);
                mesh.RecalculateBounds();
                ownedMeshes.Add(mesh);
                GameObject part = new GameObject(mesh.name);
                part.transform.SetParent(parent, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material == 0 ? foliage : bark;
                renderer.shadowCastingMode = material == 0 ? ShadowCastingMode.Off : ShadowCastingMode.On;
                mesh.UploadMeshData(true);
                instances.Clear();
            }
        }

        public void Dispose()
        {
            foreach (Material material in ownedMaterials) if (material != null) Object.Destroy(material);
        }
    }
}
