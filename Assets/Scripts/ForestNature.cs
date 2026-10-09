using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace ForestSurvival
{
    // All shipped assets are local Resources; no downloads or importer plug-ins at runtime.
    public sealed class ForestNature
    {
        readonly Transform parent;
        readonly GameObject[] trees, rocks, grass;
        readonly GameObject fern, cliff;
        readonly Dictionary<Vector2Int, List<CombineInstance>[]> grassPatches = new Dictionary<Vector2Int, List<CombineInstance>[]>();
        public bool Available => trees.Length == 4 && rocks.Length == 3 && grass.Length == 2 && fern != null && cliff != null && Ground != null && Rock != null;
        public Material Ground { get; }
        public Material Rock { get; }

        public ForestNature(Transform parent)
        {
            this.parent = parent;
            trees = Resources.LoadAll<GameObject>("Nature/Trees");
            rocks = Resources.LoadAll<GameObject>("Nature/Rocks");
            grass = Resources.LoadAll<GameObject>("Nature/Grass");
            fern = Resources.Load<GameObject>("Nature/Fern");
            cliff = Resources.Load<GameObject>("Nature/Cliff");
            Ground = Resources.Load<Material>("Nature/Ground");
            Rock = Resources.Load<Material>("Nature/MountainGround");
        }

        GameObject Place(GameObject prefab, Vector3 foot, float height, float angle)
        {
            GameObject obj = Object.Instantiate(prefab, parent);
            obj.transform.localPosition = foot;
            obj.transform.localRotation = Quaternion.Euler(0, angle, 0);
            // Prefabs store the model's native height in the LOD group's local bounds.
            float originalHeight = prefab.GetComponent<LODGroup>().size;
            obj.transform.localScale = Vector3.one * (height / Mathf.Max(.01f, originalHeight));
            return obj;
        }

        public void Tree(Vector3 foot)
        {
            // LoadAll order is not guaranteed, so select by semantic name for distribution.
            // Layer low, full crowns beneath the taller canopy to break eye-level sight lines.
            bool young = Random.value < .42f;
            string name = young ? (Random.value < .25f ? "YoungPine" : "YoungFir") : (Random.value < .25f ? "Pine" : "Fir");
            foreach (GameObject prefab in trees) if (prefab.name == name)
            {
                GameObject tree = Place(prefab, foot, young ? Random.Range(3.5f, 8f) : Random.Range(14f, 22f), Random.Range(0, 360));
                float crownWidth = young ? Random.Range(1.4f, 1.8f) : Random.Range(1.55f, 1.95f);
                Vector3 scale = tree.transform.localScale;
                tree.transform.localScale = new Vector3(scale.x * crownWidth, scale.y, scale.z * crownWidth);
                break;
            }
        }
        public void Grass(Vector3 foot)
        {
            GameObject prefab = grass[Random.Range(0, grass.Length)];
            Vector2Int key = new Vector2Int(Mathf.FloorToInt(foot.x / 20), Mathf.FloorToInt(foot.z / 20));
            if (!grassPatches.TryGetValue(key, out var lists))
            { lists = new[] { new List<CombineInstance>(), new List<CombineInstance>() }; grassPatches.Add(key, lists); }
            float scale = Random.Range(.4f, .8f) / prefab.GetComponent<LODGroup>().size;
            Matrix4x4 placement = Matrix4x4.TRS(foot, Quaternion.Euler(0, Random.Range(0, 360), 0), new Vector3(scale * 1.5f, scale, scale * 1.5f));
            LOD[] lods = prefab.GetComponent<LODGroup>().GetLODs();
            for (int i = 0; i < 2; i++)
            {
                MeshFilter filter = lods[i].renderers[0].GetComponent<MeshFilter>();
                lists[i].Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = 0,
                    transform = placement * prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix });
            }
        }

        public void BakeGrass(List<Mesh> ownedMeshes)
        {
            Material material = grass[0].GetComponent<LODGroup>().GetLODs()[0].renderers[0].sharedMaterial;
            foreach (var patch in grassPatches)
            {
                GameObject root = new GameObject("Grass patch " + patch.Key); root.transform.SetParent(parent, false);
                Renderer[] renderers = new Renderer[2];
                for (int level = 0; level < 2; level++)
                {
                    Mesh mesh = new Mesh { name = root.name + " LOD" + level, indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(patch.Value[level].ToArray(), true, true); mesh.RecalculateBounds();
                    ownedMeshes.Add(mesh);
                    GameObject obj = new GameObject("LOD" + level); obj.transform.SetParent(root.transform, false);
                    obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                    MeshRenderer renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off; renderers[level] = renderer;
                    mesh.UploadMeshData(true);
                }
                LODGroup group = root.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(.35f, new[] { renderers[0] }), new LOD(.16f, new[] { renderers[1] }) });
                group.RecalculateBounds();
            }
            grassPatches.Clear();
        }

        public void Fern(Vector3 foot) { Place(fern, foot, Random.Range(.85f, 1.6f), Random.Range(0, 360)); }
        public void RockAt(Vector3 foot, float height) { Place(rocks[Random.Range(0, rocks.Length)], foot, height, Random.Range(0, 360)); }
        public void Cliff(Vector3 foot, float height, float angle) { Place(cliff, foot, height, angle); }
    }
}
