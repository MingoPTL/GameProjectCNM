using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    // Runtime low-poly landscape. Chunked vegetation shares meshes/materials;
    // only trunks and rocks need physical colliders, grass remains walk-through.
    public class ForestLandscape : MonoBehaviour
    {
        const int Resolution = 192;
        const int Chunks = 8;
        public float Size { get; private set; }
        public float PlayLimit => Size * .5f - 24f;
        public int TreesPlaced { get; private set; }
        public int GrassPlaced { get; private set; }
        public ForestNature Nature { get; private set; }
        public SketchfabForestScene OriginalForest { get; private set; }
        public bool UsesOriginalForest => OriginalForest != null && OriginalForest.Available;
        public Collider GroundCollider { get; private set; }
        float[,] heights;
        readonly List<Mesh> ownedMeshes = new List<Mesh>();
        readonly List<Vector2> trees = new List<Vector2>();

        public float Height(float x, float z)
        {
            if (UsesOriginalForest) return OriginalForest.Height(x, z);
            float gx = Mathf.Clamp((x / Size + .5f) * Resolution, 0, Resolution - .001f);
            float gz = Mathf.Clamp((z / Size + .5f) * Resolution, 0, Resolution - .001f);
            int ix = Mathf.FloorToInt(gx), iz = Mathf.FloorToInt(gz);
            float u = gx - ix, v = gz - iz;
            // Match the exact two triangles of the collision mesh, not a bilinear approximation.
            float a = heights[ix, iz], b = heights[ix + 1, iz], c = heights[ix, iz + 1], d = heights[ix + 1, iz + 1];
            return u + v <= 1 ? a + u * (b - a) + v * (c - a) : d + (1 - u) * (c - d) + (1 - v) * (b - d);
        }

        public float Slope(float x, float z)
        {
            float dx = (Height(x + 1, z) - Height(x - 1, z)) * .5f;
            float dz = (Height(x, z + 1) - Height(x, z - 1)) * .5f;
            return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
        }

        float RawHeight(float x, float z)
        {
            float distance = new Vector2(x, z).magnitude;
            float rolling = (Mathf.PerlinNoise(x * .013f + 20, z * .013f + 30) - .5f) * 15;
            rolling += (Mathf.PerlinNoise(x * .035f + 70, z * .035f + 50) - .5f) * 3;
            // Broad, climbable hills and a lower valley with distinct long sight lines.
            rolling += 17 * Mathf.Exp(-((x - 60) * (x - 60) + (z - 38) * (z - 38)) / 1800f);
            rolling += 12 * Mathf.Exp(-((x + 65) * (x + 65) + (z + 52) * (z + 52)) / 1300f);
            rolling -= 5 * Mathf.Exp(-((x + 30) * (x + 30) + (z - 55) * (z - 55)) / 1400f);
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            float rim = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Size * .5f - 26, Size * .5f, edge));
            float raw = rolling * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(12, 30, distance))
                + rim * (30 + 12 * Mathf.PerlinNoise(x * .045f + 90, z * .045f + 90));
            return raw * SpawnCabin.CabinFlatFactor(x, z);
        }

        public static bool IsTrail(float x, float z)
        {
            return Mathf.Abs(x - Mathf.Sin(z * .025f) * 14) < 2.3f
                || Mathf.Abs(z - Mathf.Sin(x * .032f) * 10) < 2.1f;
        }

        public void Generate(float size, int treeCount, int grassCount, Material ground, Material dirt, Material rock, Material bark, Material leaves, Material grass)
        {
            Size = Mathf.Clamp(size, 180, 500);
            OriginalForest = new SketchfabForestScene(transform, Size, ownedMeshes);
            if (UsesOriginalForest)
            {
                GroundCollider = OriginalForest.Ground;
                Nature = new ForestNature(transform);
                BuildMountainRing(Nature.Rock != null ? Nature.Rock : rock);
                for (int side = 0; side < 4; side++)
                {
                    var boundary = new GameObject("Forest boundary"); boundary.transform.SetParent(transform, false);
                    boundary.transform.localRotation = Quaternion.Euler(0, side * 90, 0);
                    boundary.transform.localPosition = boundary.transform.localRotation * new Vector3(0, 30, Size * .5f - 2);
                    boundary.AddComponent<BoxCollider>().size = new Vector3(Size + 4, 140, 4);
                }
                Debug.Log("Using nine copies of the complete Sketchfab forest scene.");
                return;
            }
            Nature = new ForestNature(transform);
            if (Nature.Available)
            {
                ground = Nature.Ground; rock = Nature.Rock;
            }
            heights = new float[Resolution + 1, Resolution + 1];
            var vertices = new Vector3[(Resolution + 1) * (Resolution + 1)];
            var uv = new Vector2[vertices.Length];
            for (int z = 0; z <= Resolution; z++) for (int x = 0; x <= Resolution; x++)
            {
                float px = (x / (float)Resolution - .5f) * Size, pz = (z / (float)Resolution - .5f) * Size;
                heights[x, z] = RawHeight(px, pz);
                vertices[z * (Resolution + 1) + x] = new Vector3(px, heights[x, z], pz);
                uv[z * (Resolution + 1) + x] = new Vector2(px / 6f, pz / 6f);
            }
            var triangles = new[] { new List<int>(), new List<int>(), new List<int>() };
            for (int z = 0; z < Resolution; z++) for (int x = 0; x < Resolution; x++)
            {
                int a = z * (Resolution + 1) + x, b = a + 1, c = a + Resolution + 1, d = c + 1;
                Vector3 p = (vertices[a] + vertices[d]) * .5f;
                int type = Slope(p.x, p.z) > 38 ? 2 : IsTrail(p.x, p.z) || Mathf.PerlinNoise(p.x * .06f + 5, p.z * .06f + 5) > .65f ? 1 : 0;
                triangles[type].AddRange(new[] { a, c, b, b, c, d });
            }
            Mesh terrain = new Mesh { name = "Rolling forest terrain", vertices = vertices, uv = uv, subMeshCount = 3 };
            for (int i = 0; i < 3; i++) terrain.SetTriangles(triangles[i], i);
            terrain.RecalculateNormals(); terrain.RecalculateBounds(); ownedMeshes.Add(terrain);
            GameObject floor = new GameObject("Hills, valley and mountain rim"); floor.transform.SetParent(transform, false);
            floor.AddComponent<MeshFilter>().sharedMesh = terrain;
            floor.AddComponent<MeshRenderer>().sharedMaterials = new[] { ground, dirt, rock };
            var groundCollider = floor.AddComponent<MeshCollider>();
            groundCollider.sharedMesh = terrain;
            GroundCollider = groundCollider;
            for (int side = 0; side < 4; side++)
            {
                GameObject boundary = new GameObject("Outer mountain boundary"); boundary.transform.SetParent(transform, false);
                boundary.transform.localRotation = Quaternion.Euler(0, side * 90, 0);
                boundary.transform.localPosition = boundary.transform.localRotation * new Vector3(0, 45, Size * .5f - 2);
                boundary.AddComponent<BoxCollider>().size = new Vector3(Size + 4, 130, 4);
            }
            Batch[] trunks = MakeBatches(), crowns = MakeBatches(), grasses = MakeBatches();
            for (int attempt = 0; attempt < treeCount * 12 && TreesPlaced < treeCount; attempt++)
            {
                float x = Random.Range(-PlayLimit, PlayLimit), z = Random.Range(-PlayLimit, PlayLimit);
                if (Nature.Available && trees.Count > 0 && Random.value < .5f)
                {
                    // Small groves let crowns overlap while retaining walkable gaps between trunks.
                    Vector2 anchor = trees[Random.Range(0, trees.Count)];
                    float angle = Random.Range(0, Mathf.PI * 2), distance = Random.Range(3.2f, 8f);
                    x = anchor.x + Mathf.Cos(angle) * distance;
                    z = anchor.y + Mathf.Sin(angle) * distance;
                }
                Vector2 p = new Vector2(x, z);
                if (Mathf.Abs(x) > PlayLimit || Mathf.Abs(z) > PlayLimit || p.magnitude < (Nature.Available ? 9 : 12) || SpawnCabin.InFootprint(x, z, 2f) || IsTrail(x, z) || Slope(x, z) > 31) continue;
                float density = Mathf.PerlinNoise(x * .025f + 120, z * .025f + 140);
                if (Random.value > Mathf.Lerp(.45f, 1, density)) continue;
                bool crowded = false;
                foreach (Vector2 tree in trees) if ((tree - p).sqrMagnitude < 9) { crowded = true; break; }
                if (crowded) continue;
                trees.Add(p); TreesPlaced++;
                Vector3 foot = new Vector3(x, Height(x, z) - .12f, z);
                if (Nature.Available) { Nature.Tree(foot); continue; }
                float height = Random.Range(7f, 13f), radius = Random.Range(.35f, .65f);
                int chunk = Chunk(x, z);
                trunks[chunk].Frustum(foot, height, radius, radius * .45f, 7);
                bool pine = Random.value < .65f;
                if (pine)
                {
                    crowns[chunk].Frustum(foot + Vector3.up * (height * .38f), height * .55f, height * .3f, 0, 8);
                    crowns[chunk].Frustum(foot + Vector3.up * (height * .65f), height * .45f, height * .22f, 0, 8);
                }
                else
                {
                    crowns[chunk].Frustum(foot + Vector3.up * (height * .57f), height * .26f, .3f, height * .34f, 9);
                    crowns[chunk].Frustum(foot + Vector3.up * (height * .83f), height * .32f, height * .34f, .2f, 9);
                }
                GameObject trunk = new GameObject("Tree cover"); trunk.transform.SetParent(transform, false); trunk.transform.localPosition = foot;
                CapsuleCollider collider = trunk.AddComponent<CapsuleCollider>(); collider.radius = radius;
                collider.height = height; collider.center = Vector3.up * (height * .5f);
            }
            for (int i = 0; i < (Nature.Available ? 2200 : 1400); i++)
            {
                float x = Random.Range(-PlayLimit, PlayLimit), z = Random.Range(-PlayLimit, PlayLimit);
                if (Nature.Available && Random.value < .3f) { x = Random.Range(-45f, 45f); z = Random.Range(-45f, 45f); }
                if (new Vector2(x, z).magnitude < 6 || SpawnCabin.InFootprint(x, z, 2f) || IsTrail(x, z) || Slope(x, z) > 32) continue;
                Vector3 foot = new Vector3(x, Height(x, z), z);
                if (Nature.Available) { Nature.Fern(foot); continue; }
                float h = Random.Range(.65f, 1.6f);
                crowns[Chunk(x, z)].Frustum(foot, h * .6f, .3f, h * .8f, 6);
                crowns[Chunk(x, z)].Frustum(foot + Vector3.up * h * .6f, h * .4f, h * .8f, .05f, 6);
            }
            int vegetationCount = grassCount;
            for (int i = 0; i < vegetationCount; i++)
            {
                float x = Random.Range(-PlayLimit, PlayLimit), z = Random.Range(-PlayLimit, PlayLimit);
                if (Nature.Available && Random.value < .3f) { x = Random.Range(-45f, 45f); z = Random.Range(-45f, 45f); }
                if (new Vector2(x, z).magnitude < 5 || SpawnCabin.InFootprint(x, z, 2f) || IsTrail(x, z) || Slope(x, z) > 32) continue;
                Vector3 foot = new Vector3(x, Height(x, z), z);
                if (Nature.Available)
                {
                    // A cluster has real tufts, each placed on the slope independently.
                    for (int tuft = 0; tuft < 3; tuft++)
                    {
                        Vector2 offset = Random.insideUnitCircle * .65f;
                        float tx = x + offset.x, tz = z + offset.y;
                        if (new Vector2(tx, tz).magnitude < 5 || SpawnCabin.InFootprint(tx, tz, 2f) || IsTrail(tx, tz) || Slope(tx, tz) > 32) continue;
                        Nature.Grass(new Vector3(tx, Height(tx, tz), tz)); GrassPlaced++;
                    }
                    continue;
                }
                grasses[Chunk(x, z)].Grass(foot, Random.Range(.3f, .85f), Random.Range(0, 360)); GrassPlaced++;
            }
            for (int i = 0; i < Chunks * Chunks; i++)
            {
                Bake(trunks[i], "Trunks " + i, bark, true);
                Bake(crowns[i], "Leaves and bushes " + i, leaves, true);
                Bake(grasses[i], "Grass " + i, grass, false);
            }
            if (Nature.Available)
            {
                Nature.BakeGrass(ownedMeshes);
                for (int side = 0; side < 4; side++) for (int i = -2; i <= 2; i++)
                {
                    Quaternion rotation = Quaternion.Euler(0, side * 90, 0);
                    Vector3 p = rotation * new Vector3(i * Size / 6, 0, Size * .5f - 12);
                    p.y = Height(p.x, p.z) - 8;
                    Nature.Cliff(p, Random.Range(22f, 32f), side * 90 + Random.Range(-12f, 12f));
                }
            }
        }

        Batch[] MakeBatches() { var result = new Batch[Chunks * Chunks]; for (int i = 0; i < result.Length; i++) result[i] = new Batch(); return result; }
        void BuildMountainRing(Material material)
        {
            const int segments = 256, rings = 5;
            var vertices = new Vector3[(segments + 1) * rings];
            var uv = new Vector2[vertices.Length];
            var triangles = new List<int>();
            for (int ring = 0; ring < rings; ring++) for (int i = 0; i <= segments; i++)
            {
                float angle = (i % segments) * Mathf.PI * 2 / segments;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                direction /= Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
                float radius = Size * .5f - 7 + ring * 19;
                float x = direction.x * radius, z = direction.y * radius;
                float peak = 42 + 27 * Mathf.PerlinNoise(direction.x * 4 + 21, direction.y * 4 + 32);
                float h = ring == 0 ? Height(x, z) - .25f : ring == 1 ? peak * .45f : ring == 2 ? peak : ring == 3 ? peak * .8f : 5;
                int index = ring * (segments + 1) + i;
                vertices[index] = new Vector3(x, h, z); uv[index] = new Vector2(x / 9, z / 9);
                if (ring < rings - 1 && i < segments)
                {
                    int a = index, b = a + 1, c = a + segments + 1, d = c + 1;
                    triangles.AddRange(new[] { a, b, c, b, d, c });
                }
            }
            var mesh = new Mesh { name = "Surrounding mountain ridge", vertices = vertices, uv = uv, triangles = triangles.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); ownedMeshes.Add(mesh);
            var ridge = new GameObject("Surrounding mountains"); ridge.transform.SetParent(transform, false);
            ridge.AddComponent<MeshFilter>().sharedMesh = mesh;
            ridge.AddComponent<MeshRenderer>().sharedMaterial = material;
            ridge.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
        int Chunk(float x, float z) => Mathf.Clamp((int)((x / Size + .5f) * Chunks), 0, Chunks - 1) + Chunks * Mathf.Clamp((int)((z / Size + .5f) * Chunks), 0, Chunks - 1);
        void Bake(Batch batch, string label, Material material, bool shadows)
        {
            if (batch.vertices.Count == 0) return;
            Mesh mesh = new Mesh { name = label, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(batch.vertices); mesh.SetTriangles(batch.triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); ownedMeshes.Add(mesh);
            GameObject obj = new GameObject(label); obj.transform.SetParent(transform, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        class Batch
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<int> triangles = new List<int>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c, bool doubleSided = false)
            {
                int start = vertices.Count; vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                // Separate back-face vertices keep opposite normals from cancelling out.
                if (doubleSided) Triangle(c, b, a);
            }
            public void Frustum(Vector3 foot, float height, float bottom, float top, int sides)
            {
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides;
                    Vector3 u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), v = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                    Vector3 p = foot + u * bottom, q = foot + v * bottom, r = foot + Vector3.up * height + u * top, s = foot + Vector3.up * height + v * top;
                    Triangle(p, r, q); if (top > 0) Triangle(q, r, s);
                    Triangle(foot, p, q);
                    if (top > 0) Triangle(foot + Vector3.up * height, s, r);
                }
            }
            public void Grass(Vector3 foot, float height, float angle)
            {
                for (int i = 0; i < 3; i++)
                {
                    float a = (angle + i * 60) * Mathf.Deg2Rad;
                    Vector3 side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * height * .3f;
                    Triangle(foot - side, foot + Vector3.up * height + side * .4f, foot + side, true);
                }
            }
        }
        void OnDestroy()
        {
            foreach (Mesh mesh in ownedMeshes) if (mesh != null) Destroy(mesh);
            if (OriginalForest != null) OriginalForest.Dispose();
        }
    }
}
