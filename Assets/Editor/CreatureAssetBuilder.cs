using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class CreatureAssetBuilder
    {
        public static readonly string[] Sources = { "soi", "thayma2", "ImageToStl.com_bossnai" };
        const string Output = "Assets/Resources/Creatures";
        static readonly string[] Names = { "Soi", "ThayMa2", "BossNai" };
        static readonly int[] Parents = { -1, 0, 1, 2, 3, 0, 1, 6, 7, 1, 9, 10, 0, 12, 13, 0, 15, 16 };

        [MenuItem("Forest Survival/Rebuild Night 1 Creatures")]
        public static void Build()
        {
            Directory.CreateDirectory(Output);
            AssetDatabase.Refresh();
            for (int i = 0; i < 3; i++) BuildOne(i);
            var config = AssetDatabase.LoadAssetAtPath<FirstNightConfig>("Assets/Resources/FirstNight.asset");
            config.wolfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Output + "/Soi.prefab");
            config.zombiePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Output + "/ThayMa2.prefab");
            config.hunterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Output + "/BossNai.prefab");
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("CREATURE_BUILD_PASS: Soi, ThayMa2, BossNai; skinned meshes, two LODs, original GLB textures.");
        }

        [MenuItem("Forest Survival/Wendigo/Rebuild Boss Rig and Skin")]
        public static void RebuildBoss() { BuildOne(2); AssetDatabase.SaveAssets(); }
        static void BuildOne(int index)
        {
            string name = Names[index];
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Monsters/Models/" + Sources[index] + ".fbx");
            var filter = source.GetComponentInChildren<MeshFilter>();
            Mesh original = filter.sharedMesh;
            var points = original.vertices;
            var matrix = filter.transform.localToWorldMatrix;
            var bounds = new Bounds(matrix.MultiplyPoint3x4(points[0]), Vector3.zero);
            for (int i = 0; i < points.Length; i++) { points[i] = matrix.MultiplyPoint3x4(points[i]); bounds.Encapsulate(points[i]); }
            float height = index == 0 ? 1.45f : index == 1 ? 2.15f : 3.5f;
            Vector3 center = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            for (int i = 0; i < points.Length; i++) points[i] = (points[i] - center) * (height / bounds.size.y);
            var normals = original.normals;
            for (int i = 0; i < normals.Length; i++) normals[i] = matrix.inverse.transpose.MultiplyVector(normals[i]).normalized;
            var root = new GameObject(name);
            try
            {
                var rig = root.AddComponent<CreatureRig>(); rig.kind = (CreatureKind)index; rig.height = height;
                Vector3[] joints = JointPositions(index);
                rig.bones = new Transform[joints.Length];
                for (int i = 0; i < joints.Length; i++)
                {
                    var bone = new GameObject(((CreatureBone)i).ToString()).transform;
                    bone.SetParent(Parents[i] < 0 ? root.transform : rig.bones[Parents[i]], false);
                    bone.position = joints[i] * height; rig.bones[i] = bone;
                }
                if(index==2)BossRigUpgrade.Extend(rig);
                rig.CaptureRest();
                rig.mouth = Socket("Bite contact", rig.bones[3], new Vector3(0, .51f, .88f) * height);
                rig.leftBlade = Socket("Left blade tip", rig.bones[8], new Vector3(.31f, .38f, .37f) * height);
                rig.rightBlade = Socket("Right blade tip", rig.bones[11], new Vector3(-.31f, .38f, .37f) * height);
                rig.castPoint = Socket("Antler focus", rig.bones[3], new Vector3(0, .83f, .12f) * height);
                var material = BuildMaterial(name);
                var lods = new LOD[2];
                for (int lod = 0; lod < 2; lod++)
                {
                    Mesh mesh = Reduce(original, points, normals, height * (lod == 0 ? .009f : .02f));
                    mesh.name = name + "_LOD" + lod;
                    var weights = new BoneWeight[mesh.vertexCount];
                    var vertices = mesh.vertices;
                    for (int v = 0; v < vertices.Length; v++)
                    {
                        weights[v] = Weights(vertices[v] / height, joints, index);
                        if(index==2)weights[v]=BossRigUpgrade.Remap(weights[v],vertices[v]/height);
                    }
                    mesh.boneWeights = weights;
                    if(index==2)BossRigUpgrade.AddFistShape(mesh,height);
                    mesh.bindposes = rig.bones.Select(b => b.worldToLocalMatrix * root.transform.localToWorldMatrix).ToArray();
                    string path = Output + "/" + mesh.name + ".asset";
                    SaveAsset(mesh, path); mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    var go = new GameObject("Skin LOD" + lod); go.transform.SetParent(root.transform, false);
                    var skin = go.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = mesh;
                    skin.sharedMaterial = material; skin.bones = rig.bones; skin.rootBone = rig.bones[0];
                    skin.quality = SkinQuality.Bone4;
                    skin.localBounds = new Bounds(Vector3.up * height * .45f, Vector3.one * height * 2.6f);
                    lods[lod] = new LOD(lod == 0 ? .16f : .012f, new Renderer[] { skin });
                    Debug.Log(name + " LOD" + lod + " vertices=" + mesh.vertexCount + " triangles=" + mesh.triangles.Length / 3);
                }
                var group = root.AddComponent<LODGroup>(); group.SetLODs(lods); group.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(root, Output + "/" + name + ".prefab");
                Directory.CreateDirectory("Logs/Creatures");
                Preview(root, "Logs/Creatures/" + name + "_rigged", new Vector3(height * 1.5f, height * .8f, height * 2), Vector3.up * height * .5f);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        static Transform Socket(string name, Transform parent, Vector3 world)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = world; return t;
        }
        static void SaveAsset(UnityEngine.Object value, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            if (existing == null) AssetDatabase.CreateAsset(value, path);
            else
            {
                // CopySerialized does not reliably rebuild native Mesh buffers when the vertex
                // count changes. Assign buffers explicitly while preserving this asset's GUID.
                if (value is Mesh source && existing is Mesh target)
                {
                    target.Clear(); target.indexFormat = source.indexFormat;
                    target.vertices = source.vertices; target.normals = source.normals;
                    target.uv = source.uv; target.tangents = source.tangents;
                    target.triangles = source.triangles; target.boneWeights = source.boneWeights;
                    target.bindposes = source.bindposes; target.bounds = source.bounds;
                    target.ClearBlendShapes();
                    for(int shape=0;shape<source.blendShapeCount;shape++)
                    {
                        var dv=new Vector3[source.vertexCount];var dn=new Vector3[source.vertexCount];var dt=new Vector3[source.vertexCount];
                        source.GetBlendShapeFrameVertices(shape,0,dv,dn,dt);
                        target.AddBlendShapeFrame(source.GetBlendShapeName(shape),100,dv,dn,dt);
                    }
                }
                else EditorUtility.CopySerialized(value, existing);
                EditorUtility.SetDirty(existing); UnityEngine.Object.DestroyImmediate(value);
            }
        }
        static Material BuildMaterial(string name)
        {
            string folder = name == "BossNai" ? name : name.ToLowerInvariant();
            string dir = "Assets/Art/Monsters/Textures/" + folder + "/" + name;
            string normalPath = dir + "_0.png";
            var normalImporter = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            if (normalImporter != null && normalImporter.textureType != TextureImporterType.NormalMap)
            { normalImporter.textureType = TextureImporterType.NormalMap; normalImporter.maxTextureSize = 2048; normalImporter.SaveAndReimport(); }
            var baseImporter = (TextureImporter)AssetImporter.GetAtPath(dir + "_1.png");
            if (baseImporter != null && baseImporter.maxTextureSize != 2048) { baseImporter.maxTextureSize = 2048; baseImporter.SaveAndReimport(); }
            string path = Output + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, path); }
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "_1.png");
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", .55f);
            mat.SetFloat("_Glossiness", .22f); mat.SetFloat("_Metallic", .05f);
            EditorUtility.SetDirty(mat); return mat;
        }
        static Vector3[] JointPositions(int kind)
        {
            if (kind == 0) return new[] {
                new Vector3(0,.57f,-.4f), new Vector3(0,.61f,.16f), new Vector3(0,.64f,.38f), new Vector3(0,.68f,.53f),
                new Vector3(0,.53f,.60f), new Vector3(0,.56f,-.55f),
                new Vector3(.145f,.51f,.27f), new Vector3(.15f,.26f,.37f), new Vector3(.17f,.055f,.59f),
                new Vector3(-.145f,.51f,.27f), new Vector3(-.15f,.26f,.37f), new Vector3(-.17f,.055f,.59f),
                new Vector3(.16f,.53f,-.39f), new Vector3(.16f,.27f,-.47f), new Vector3(.17f,.055f,-.47f),
                new Vector3(-.16f,.53f,-.39f), new Vector3(-.16f,.27f,-.47f), new Vector3(-.17f,.055f,-.47f) };
            if (kind == 1) return new[] {
                new Vector3(0,.435f,-.16f), new Vector3(0,.67f,-.19f), new Vector3(0,.79f,-.12f), new Vector3(0,.855f,-.09f),
                new Vector3(0,.84f,-.07f), new Vector3(0,.43f,-.18f),
                new Vector3(.11f,.71f,-.19f), new Vector3(.20f,.57f,-.18f), new Vector3(.27f,.40f,-.01f),
                new Vector3(-.11f,.71f,-.19f), new Vector3(-.20f,.57f,-.18f), new Vector3(-.27f,.40f,-.01f),
                new Vector3(.075f,.43f,-.16f), new Vector3(.12f,.20f,-.14f), new Vector3(.115f,.025f,-.24f),
                new Vector3(-.075f,.43f,-.16f), new Vector3(-.12f,.20f,-.21f), new Vector3(-.115f,.04f,-.30f) };
            return new[] {
                new Vector3(0,.36f,-.08f), new Vector3(0,.49f,-.055f), new Vector3(0,.60f,.00f), new Vector3(0,.66f,.055f),
                new Vector3(0,.64f,.08f), new Vector3(0,.36f,-.12f),
                new Vector3(.17f,.60f,-.105f), new Vector3(.25f,.485f,-.105f), new Vector3(.30f,.35f,-.018f),
                new Vector3(-.17f,.60f,-.105f), new Vector3(-.25f,.485f,-.105f), new Vector3(-.30f,.35f,-.018f),
                new Vector3(.10f,.34f,-.12f), new Vector3(.135f,.205f,.005f), new Vector3(.17f,.045f,-.015f),
                new Vector3(-.10f,.34f,-.12f), new Vector3(-.135f,.205f,.005f), new Vector3(-.17f,.045f,-.015f) };
        }
        static BoneWeight Pair(int a, int b, float blend)
        {
            return new BoneWeight { boneIndex0 = a, boneIndex1 = b, weight0 = 1 - blend, weight1 = blend };
        }
        static BoneWeight Weights(Vector3 p, Vector3[] joints, int kind)
        {
            if (kind == 0)
            {
                var body = Pair(0, 1, Fade(-.32f, .26f, p.z));
                int first = p.z > -.02f ? (p.x > 0 ? 6 : 9) : (p.x > 0 ? 12 : 15);
                body = Blend(body, Limb(p, joints, first), Fade(.57f, .36f, p.y));
                body = Blend(body, Pair(5,5,0), Fade(-.52f, -.69f, p.z));
                var head = Pair(2,3,Fade(.39f,.58f,p.z));
                // Only the lower mandible and its hanging saliva follow the jaw. The muzzle
                // stays with the skull, even though the source mesh is a single object.
                head = Blend(head, Pair(4,4,0), Fade(.51f,.465f,p.y) * Fade(.57f,.65f,p.z));
                return Blend(body, head, Fade(.35f,.60f,p.z) * Mathf.Max(Fade(.32f,.48f,p.y), Fade(.55f,.68f,p.z)));
            }
            float neck = kind == 1 ? .79f : .61f;
            float hips = kind == 1 ? .435f : .36f;
            float shoulder = kind == 1 ? .71f : .60f;
            float torsoHalfWidth = kind == 1 ? Mathf.Lerp(.10f, .115f, Mathf.InverseLerp(hips, shoulder, p.y)) : Mathf.Lerp(.14f, .16f, Mathf.InverseLerp(hips, shoulder, p.y));
            var result = Pair(0,1,Fade(hips,shoulder-.03f,p.y));
            float legBlend=Fade(hips+.015f,hips-.07f,p.y);
            // The central hanging hide belongs to the pelvis, not alternately to
            // opposite thighs on either side of x=0 (which tears the rear seam).
            if(kind==2)legBlend*=Fade(.025f,.08f,Mathf.Abs(p.x));
            result = Blend(result, Limb(p,joints,p.x > 0 ? 12 : 15), legBlend);
            int arm = p.x > 0 ? 6 : 9;
            var armWeight = Limb(p,joints,arm);
            if (kind == 1)
                armWeight = Blend(armWeight,Pair(arm+2,arm+2,0), Fade(-.10f,-.025f,p.z) * Fade(.56f,.48f,p.y));
            float armBlend = Fade(torsoHalfWidth-.025f,torsoHalfWidth+.075f,Mathf.Abs(p.x)) * Fade(shoulder+.06f,shoulder-.02f,p.y);
            armBlend *= Mathf.Max(Fade(hips-.04f,hips+.06f,p.y), Fade(.21f,.26f,Mathf.Abs(p.x)));
            armBlend *= Fade(kind == 1 ? .22f : .12f, kind == 1 ? .29f : .20f, p.y);
            result = Blend(result,armWeight,armBlend);
            if (kind == 1)
                result = Blend(result,Pair(arm+2,arm+2,0),Fade(.005f,.035f,p.z)*Fade(.16f,.20f,Mathf.Abs(p.x))*Fade(.56f,.52f,p.y)*Fade(.20f,.24f,p.y));
            float headBlend = Fade(neck-.045f,neck+.025f,p.y);
            // Boss antlers carry dangling skulls in front of the shoulder line.
            if (kind == 2) headBlend = Mathf.Max(Fade(.65f,.73f,p.y),Fade(.55f,.62f,p.y)*Fade(-.09f,.02f,p.z));
            return Blend(result,Pair(2,3,Fade(neck-.035f,neck+.01f,p.y)),headBlend);
        }
        static float Fade(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static BoneWeight Blend(BoneWeight a, BoneWeight b, float t)
        {
            if (t <= 0) return a; if (t >= 1) return b;
            var weights = new Dictionary<int,float>();
            int[] ids = {a.boneIndex0,a.boneIndex1,a.boneIndex2,a.boneIndex3,b.boneIndex0,b.boneIndex1,b.boneIndex2,b.boneIndex3};
            float[] values = {a.weight0*(1-t),a.weight1*(1-t),a.weight2*(1-t),a.weight3*(1-t),b.weight0*t,b.weight1*t,b.weight2*t,b.weight3*t};
            for(int i=0;i<8;i++) { if (!weights.ContainsKey(ids[i])) weights[ids[i]]=0; weights[ids[i]]+=values[i]; }
            var best=weights.OrderByDescending(x=>x.Value).Take(4).ToArray();
            int[] indices=new int[4]; float[] w=new float[4]; float sum=best.Sum(x=>x.Value);
            for(int i=0;i<best.Length;i++){indices[i]=best[i].Key;w[i]=best[i].Value/sum;}
            return new BoneWeight {boneIndex0=indices[0],boneIndex1=indices[1],boneIndex2=indices[2],boneIndex3=indices[3],weight0=w[0],weight1=w[1],weight2=w[2],weight3=w[3]};
        }
        static BoneWeight Limb(Vector3 p, Vector3[] joints, int start)
        {
            float upper = (p - Closest(joints[start], joints[start + 1], p)).sqrMagnitude;
            float lower = (p - Closest(joints[start + 1], joints[start + 2], p)).sqrMagnitude;
            float t = Mathf.InverseLerp(joints[start + 1].y + .05f, joints[start + 1].y - .05f, p.y);
            if (p.y < joints[start + 2].y + .025f) return Pair(start + 1, start + 2, Mathf.InverseLerp(joints[start + 2].y + .025f, joints[start + 2].y, p.y));
            if (upper + lower > .05f) t = Mathf.Clamp01(t);
            return Pair(start, start + 1, Mathf.SmoothStep(0, 1, t));
        }
        static Vector3 Closest(Vector3 a, Vector3 b, Vector3 p) => a + (b - a) * Mathf.Clamp01(Vector3.Dot(p - a, b - a) / Mathf.Max(.00001f, (b - a).sqrMagnitude));
        sealed class Cell { public Vector3 position, normal; public Vector2 uv; public int count; }
        internal static Mesh Reduce(Mesh original, Vector3[] points, Vector3[] normals, float cellSize)
        {
            // Cluster in position AND UV space to keep disconnected texture islands separate.
            var map = new Dictionary<(int, int, int, int, int), int>(); var cells = new List<Cell>();
            var positions = new Dictionary<(int,int,int), Cell>();
            var remap = new int[points.Length]; var uv = original.uv;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i]; Vector2 t = uv[i];
                var spatial = (Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.y / cellSize), Mathf.FloorToInt(p.z / cellSize));
                if (!positions.TryGetValue(spatial, out Cell location)) { location = new Cell(); positions.Add(spatial, location); }
                location.position += p; location.count++;
                var key = (Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.y / cellSize), Mathf.FloorToInt(p.z / cellSize), Mathf.FloorToInt(t.x * 32), Mathf.FloorToInt(t.y * 32));
                if (!map.TryGetValue(key, out int index)) { index = cells.Count; map.Add(key, index); cells.Add(new Cell()); }
                var c = cells[index]; c.position += p; c.normal += normals[i]; c.uv += t; c.count++; remap[i] = index;
            }
            // UV seams have distinct UVs/normals but must share exactly the same geometric position.
            foreach (var entry in map)
            {
                var key = entry.Key; var location = positions[(key.Item1,key.Item2,key.Item3)];
                cells[entry.Value].position = location.position / location.count * cells[entry.Value].count;
            }
            var triangles = original.triangles; var reduced = new List<int>(); var seen = new HashSet<(int,int,int)>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = remap[triangles[i]], b = remap[triangles[i + 1]], c = remap[triangles[i + 2]];
                if (a == b || b == c || c == a) continue;
                var key = (Mathf.Min(a, Mathf.Min(b,c)), a+b+c-Mathf.Min(a,Mathf.Min(b,c))-Mathf.Max(a,Mathf.Max(b,c)), Mathf.Max(a,Mathf.Max(b,c)));
                if (!seen.Add(key)) continue;
                reduced.Add(a); reduced.Add(b); reduced.Add(c);
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(cells.Select(c => c.position / c.count).ToList());
            mesh.SetNormals(cells.Select(c => c.normal.normalized).ToList());
            mesh.SetUVs(0, cells.Select(c => c.uv / c.count).ToList()); mesh.SetTriangles(reduced, 0);
            mesh.RecalculateBounds(); mesh.RecalculateTangents(); return mesh;
        }
        public static void PreviewRaw()
        {
            Directory.CreateDirectory("Logs/Creatures");
            foreach (string name in Sources)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Monsters/Models/" + name + ".fbx");
                var root = UnityEngine.Object.Instantiate(source);
                var bounds = root.GetComponentInChildren<Renderer>().bounds;
                float scale = 3f / bounds.size.y;
                root.transform.localScale *= scale;
                root.transform.position = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
                Preview(root, "Logs/Creatures/" + name, new Vector3(4, 2.5f, 5), new Vector3(0, 1.5f, 0));
                Preview(root, "Logs/Creatures/" + name + "_side", new Vector3(6, 2, 0), new Vector3(0, 1.5f, 0));
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
        public static void Preview(GameObject root, string path, Vector3 eye, Vector3 target)
        {
            var preview = new PreviewRenderUtility();
            try
            {
                var instance = UnityEngine.Object.Instantiate(root);
                preview.AddSingleGO(instance);
                preview.camera.transform.position = eye;
                preview.camera.transform.LookAt(target);
                preview.camera.fieldOfView = 42;
                preview.camera.nearClipPlane = .01f; preview.camera.farClipPlane = 100;
                preview.camera.clearFlags = CameraClearFlags.Color;
                preview.camera.backgroundColor = new Color(.075f, .085f, .105f);
                preview.ambientColor = new Color(.35f, .35f, .4f);
                preview.lights[0].intensity = 1.2f;
                preview.lights[0].transform.rotation = Quaternion.Euler(35, -30, 0);
                preview.lights[1].intensity = .8f;
                preview.lights[1].transform.rotation = Quaternion.Euler(20, 150, 0);
                preview.BeginStaticPreview(new Rect(0, 0, 800, 800));
                preview.camera.Render();
                var texture = preview.EndStaticPreview();
                File.WriteAllBytes(path + ".png", texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }
            finally { preview.Cleanup(); }
        }
    }
}
