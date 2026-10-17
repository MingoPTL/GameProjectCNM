using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    // Baked directly from the supplied FBX rigs. Samples both original hand/weapon rigs together.
    // Assets contain meshes, bind poses and local bone transforms, with no native importer dependency.
    public sealed class BurnerModel : MonoBehaviour
    {
        [Serializable] public class Surface { public string name, @base, normal, metallic; public float metal, smoothness; }
        [Serializable] public class Definition
        {
            public string key, weaponMesh;
            public int firstFrame, fps, muzzleNode;
            public int[] idle, shoot, reload1, reload2, draw, attack, attack2, heal, inspect, holster;
            public int attackHitFrame, attack2HitFrame;
            public float[] aimPosition;
            public float[] muzzleLocal, worldMuzzle, support, grip;
            public Surface[] materials;
        }
        public Definition Data { get; private set; }
        public Transform Muzzle { get; private set; }
        public Transform RightHand { get; private set; }
        public Transform LeftHand { get; private set; }
        public Vector3 IdleRightHand { get; private set; }
        Transform[] bones;
        float[] frames;
        int frameCount;
        Vector3[] blendPositions, blendScales;
        Quaternion[] blendRotations;
        int motionId = int.MinValue;
        float blendTime;
        FirstPersonArmStyle armStyle;
        static readonly Dictionary<string, Definition> definitions = new Dictionary<string, Definition>();
        public static Definition GetDefinition(string key)
        {
            if (!definitions.TryGetValue(key, out var data))
            {
                data = JsonUtility.FromJson<Definition>(Resources.Load<TextAsset>("BurnerPack/" + key + "/Definition").text);
                definitions.Add(key, data);
            }
            return data;
        }
        public static float Duration(Definition data, int[] range) => Mathf.Max(0, range[1] - range[0]) / (float)data.fps;
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        public static Vector3 Vector(float[] a) => a != null && a.Length >= 3 ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;

        public static BurnerModel Create(string key, Transform parent, bool world = false)
        {
            var root = new GameObject(key + (world ? "World" : "View")); root.layer = 2;
            root.transform.SetParent(parent, false);
            var result = root.AddComponent<BurnerModel>(); result.Load(key, world); return result;
        }
        void Load(string key, bool world)
        {
            var definition = Resources.Load<TextAsset>("BurnerPack/" + key + "/Definition");
            if (definition == null) throw new InvalidOperationException("Missing Burner definition: " + key);
            Data = GetDefinition(key);
            var materials = new Material[Data.materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                Surface surface = Data.materials[i];
                var material = new Material(Shader.Find("Standard")) { name = key + " " + surface.name, color = Color.white };
                material.mainTexture = Resources.Load<Texture2D>(surface.@base);
                material.SetFloat("_Metallic", surface.metal); material.SetFloat("_Glossiness", surface.smoothness);
                if (surface.name.Equals("TEXTURA", StringComparison.OrdinalIgnoreCase) || surface.name == "Ch21_hair")
                {
                    material.SetFloat("_Metallic", 0); material.SetFloat("_Glossiness", .12f);
                    material.SetFloat("_SpecularHighlights", 0); material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                }
                if (!string.IsNullOrEmpty(surface.normal))
                { material.SetTexture("_BumpMap", Resources.Load<Texture2D>(surface.normal)); material.EnableKeyword("_NORMALMAP"); }
                if (!string.IsNullOrEmpty(surface.metallic))
                { material.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>(surface.metallic)); material.EnableKeyword("_METALLICGLOSSMAP"); material.SetFloat("_GlossMapScale", .65f); }
                materials[i] = material; owned.Add(material);
            }
            var asset = Resources.Load<TextAsset>("BurnerPack/" + key + (world ? "/World" : "/View"));
            if (asset == null) throw new InvalidOperationException("Missing Burner mesh: " + key);
            using (var reader = new BinaryReader(new MemoryStream(asset.bytes)))
            {
                if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "BWV1") throw new InvalidDataException(key);
                int count = reader.ReadInt32(); frameCount = reader.ReadInt32(); int meshes = reader.ReadInt32();
                bones = new Transform[count]; var bindposes = new Matrix4x4[count];
                blendPositions = new Vector3[count]; blendScales = new Vector3[count]; blendRotations = new Quaternion[count];
                for (int i = 0; i < count; i++)
                {
                    var bone = new GameObject(ReadString(reader)); bone.layer = 2; int parent = reader.ReadInt32();
                    bones[i] = bone.transform; bones[i].SetParent(parent >= 0 ? bones[parent] : transform, false);
                    if (bone.name.EndsWith("RightHand")) RightHand = bone.transform;
                    if (bone.name.EndsWith("LeftHand")) LeftHand = bone.transform;
                    for (int row = 0; row < 4; row++) for (int col = 0; col < 4; col++) bindposes[i][row, col] = reader.ReadSingle();
                }
                frames = new float[count * frameCount * 10];
                for (int i = 0; i < frames.Length; i++) frames[i] = reader.ReadSingle();
                for (int n = 0; n < meshes; n++)
                {
                    string name = ReadString(reader); int vertices = reader.ReadInt32(), submeshes = reader.ReadInt32();
                    var positions = new Vector3[vertices]; var normals = new Vector3[vertices]; var uv = new Vector2[vertices]; var weights = new BoneWeight[vertices];
                    for (int i = 0; i < vertices; i++)
                    {
                        positions[i] = ReadVector(reader); normals[i] = ReadVector(reader); uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                        weights[i] = new BoneWeight { boneIndex0 = reader.ReadInt32(), boneIndex1 = reader.ReadInt32(), boneIndex2 = reader.ReadInt32(), boneIndex3 = reader.ReadInt32(),
                            weight0 = reader.ReadSingle(), weight1 = reader.ReadSingle(), weight2 = reader.ReadSingle(), weight3 = reader.ReadSingle() };
                    }
                    var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, vertices = positions, normals = normals, uv = uv, subMeshCount = submeshes };
                    var assigned = new Material[submeshes];
                    for (int s = 0; s < submeshes; s++)
                    {
                        assigned[s] = materials[reader.ReadInt32()]; int length = reader.ReadInt32(); var indices = new int[length];
                        for (int i = 0; i < length; i++) indices[i] = reader.ReadInt32(); mesh.SetTriangles(indices, s);
                    }
                    mesh.RecalculateBounds(); mesh.RecalculateTangents(); owned.Add(mesh);
                    var obj = new GameObject(name); obj.layer = 2; obj.transform.SetParent(transform, false); Renderer renderer;
                    if (count > 0)
                    {
                        mesh.bindposes = bindposes; mesh.boneWeights = weights;
                        var skin = obj.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = mesh; skin.bones = bones;
                        skin.rootBone = transform; skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 8); skin.updateWhenOffscreen = true; renderer = skin;
                    }
                    else { obj.AddComponent<MeshFilter>().sharedMesh = mesh; renderer = obj.AddComponent<MeshRenderer>(); }
                    renderer.sharedMaterials = assigned; renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException("Trailing Burner data: " + key);
            }
            var tip = new GameObject("Muzzle"); tip.layer = 2; Muzzle = tip.transform;
            Muzzle.SetParent(world ? transform : bones[Data.muzzleNode], false);
            Muzzle.localPosition = Vector(world ? Data.worldMuzzle : Data.muzzleLocal);
            if (!world) { Sample(Data.idle[0]); IdleRightHand = transform.InverseTransformPoint(RightHand.position); }
        }
        public void ShowWeaponOnly()
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>()) renderer.enabled = renderer.name == Data.weaponMesh;
        }
        public void SetVenomArms(bool enabled)
        {
            if (armStyle == null)
            {
                var arms = new List<Renderer>();
                foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                    if (renderer.name != Data.weaponMesh) arms.Add(renderer);
                armStyle = new FirstPersonArmStyle(arms);
            }
            armStyle.SetVenom(enabled);
        }
        public void Sample(float frame)
        {
            if (frameCount == 0) return;
            float f = Mathf.Clamp(frame - Data.firstFrame, 0, frameCount - 1); int a = Mathf.FloorToInt(f), b = Mathf.Min(a + 1, frameCount - 1); float t = f - a;
            for (int i = 0; i < bones.Length; i++)
            {
                int x = (a * bones.Length + i) * 10, y = (b * bones.Length + i) * 10;
                bones[i].localPosition = Vector3.Lerp(ReadVector(frames, x), ReadVector(frames, y), t);
                bones[i].localRotation = Quaternion.Slerp(new Quaternion(frames[x+3], frames[x+4], frames[x+5], frames[x+6]), new Quaternion(frames[y+3], frames[y+4], frames[y+5], frames[y+6]), t);
                bones[i].localScale = Vector3.Lerp(ReadVector(frames, x+7), ReadVector(frames, y+7), t);
            }
        }
        public void Play(int[] range, float progress) { Sample(Mathf.Lerp(range[0], range[1], Mathf.Clamp01(progress))); }
        // These source takes are demonstrations, not seamless idle loops. Hold the authored rest pose.
        public void Idle(float time) { Sample(Data.idle[0]); }
        public void Transition(float frame, int motion, float dt, float seconds = .18f)
        {
            if (motion != motionId)
            {
                for (int i = 0; i < bones.Length; i++)
                { blendPositions[i] = bones[i].localPosition; blendRotations[i] = bones[i].localRotation; blendScales[i] = bones[i].localScale; }
                blendTime = motionId == int.MinValue ? seconds : 0; motionId = motion;
            }
            blendTime += Mathf.Max(0, dt);
            Sample(frame);
            float blend = Mathf.SmoothStep(0, 1, seconds <= 0 ? 1 : blendTime / seconds);
            if (blend >= 1) return;
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].localPosition = Vector3.Lerp(blendPositions[i], bones[i].localPosition, blend);
                bones[i].localRotation = Quaternion.Slerp(blendRotations[i], bones[i].localRotation, blend);
                bones[i].localScale = Vector3.Lerp(blendScales[i], bones[i].localScale, blend);
            }
        }
        static string ReadString(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
        static Vector3 ReadVector(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        static Vector3 ReadVector(float[] values, int index) => new Vector3(values[index], values[index+1], values[index+2]);
        void OnDestroy() { armStyle?.Dispose(); foreach (var obj in owned) if (obj != null) { if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj); } }
    }
}
