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
            public float shootDuration;
            public int[] idle, shoot, reload1, reload2, draw, attack, attack2, heal, inspect, holster;
            public int[] reload1SoundFrames, reload2SoundFrames;
            public int attackHitFrame, attack2HitFrame;
            public int deflectFrame;
            public float[] aimPosition;
            public float[] muzzleLocal, worldMuzzle, support, grip;
            public float[] bladeTipLocal;
            public Surface[] materials;
        }
        public Definition Data { get; private set; }
        public Transform Muzzle { get; private set; }
        Vector3 muzzleForward;
        public Vector3 MuzzleForward => Muzzle.TransformDirection(muzzleForward).normalized;
        public Vector3 BladeTip => Data.bladeTipLocal != null ? Muzzle.parent.TransformPoint(Vector(Data.bladeTipLocal)) : Muzzle.position;
        public Transform RightHand { get; private set; }
        public Transform LeftHand { get; private set; }
        public Vector3 IdleRightHand { get; private set; }
        Transform[] bones;
        float[] frames;
        int frameCount;
        Vector3[] blendPositions, blendScales;
        Quaternion[] blendRotations;
        Vector3[] bareHandPositions;
        Quaternion[] bareFingerRotations;
        int motionId = int.MinValue;
        float blendTime;
        FirstPersonArmStyle armStyle;
        SkinnedMeshRenderer characterArms;
        Renderer[] originalArmSurfaces;
        Matrix4x4[] armBindposes;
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
        public static float ShotDuration(Definition data) => data.shootDuration > 0 ? data.shootDuration : Duration(data, data.shoot);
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
                armBindposes = bindposes;
            }
            var tip = new GameObject("Muzzle"); tip.layer = 2; Muzzle = tip.transform;
            Muzzle.SetParent(world ? transform : bones[Data.muzzleNode], false);
            Muzzle.localPosition = Vector(world ? Data.worldMuzzle : Data.muzzleLocal);
            if (!world) { Sample(Data.idle[0]); IdleRightHand = transform.InverseTransformPoint(RightHand.position); }
            // The exported weapon bones use different axes. Calibrate the barrel once at rest,
            // then let the animated bone carry that direction through recoil and reloads.
            muzzleForward = Muzzle.InverseTransformDirection(transform.forward);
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
                    if (renderer.name != Data.weaponMesh && renderer != characterArms) arms.Add(renderer);
                armStyle = new FirstPersonArmStyle(arms);
            }
            armStyle.SetVenom(enabled);
        }
        public void SetStrongmanArms(bool enabled)
        {
            if (originalArmSurfaces == null)
                originalArmSurfaces = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), r => r.name != Data.weaponMesh && r != characterArms);
            if (enabled && characterArms == null)
            {
                var data = Resources.Load<TextAsset>("StrongmanArms/" + Data.key);
                var material = Resources.Load<Material>("StrongmanArms/Surface");
                var handMaterial = Resources.Load<Material>("StrongmanArms/Hands");
                if (data == null || material == null || handMaterial == null) throw new InvalidOperationException("Missing character FPS arms: " + Data.key);
                using (var reader = new BinaryReader(new MemoryStream(data.bytes)))
                {
                    if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "SFA2") throw new InvalidDataException("Strongman FPS arms");
                    int count = reader.ReadInt32(), vertices = reader.ReadInt32(), sleeveIndices = reader.ReadInt32(), handIndices = reader.ReadInt32();
                    int indices = sleeveIndices + handIndices;
                    if (count != bones.Length) throw new InvalidDataException("FPS arm bone count: " + Data.key);
                    for (int i = 0; i < count; i++)
                        if (ReadString(reader) != bones[i].name) throw new InvalidDataException("FPS arm bone order: " + Data.key);
                    var positions = new Vector3[vertices]; var normals = new Vector3[vertices];
                    var uv = new Vector2[vertices]; var weights = new BoneWeight[vertices];
                    for (int i = 0; i < vertices; i++)
                    {
                        positions[i] = ReadVector(reader); normals[i] = ReadVector(reader);
                        uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                        weights[i] = new BoneWeight { boneIndex0 = reader.ReadInt32(), boneIndex1 = reader.ReadInt32(), boneIndex2 = reader.ReadInt32(), boneIndex3 = reader.ReadInt32(),
                            weight0 = reader.ReadSingle(), weight1 = reader.ReadSingle(), weight2 = reader.ReadSingle(), weight3 = reader.ReadSingle() };
                    }
                    var triangles = new int[indices];
                    for (int i = 0; i < indices; i++) triangles[i] = reader.ReadInt32();
                    if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException("Trailing FPS arm data");
                    var mesh = new Mesh { name = "Strongman " + Data.key + " arms", indexFormat = IndexFormat.UInt32,
                        vertices = positions, normals = normals, uv = uv, boneWeights = weights, bindposes = armBindposes, subMeshCount = 2 };
                    var sleeveTriangles = new int[sleeveIndices]; var handTriangles = new int[handIndices];
                    System.Array.Copy(triangles, sleeveTriangles, sleeveIndices);
                    System.Array.Copy(triangles, sleeveIndices, handTriangles, 0, handIndices);
                    mesh.SetTriangles(sleeveTriangles, 0); mesh.SetTriangles(handTriangles, 1);
                    mesh.RecalculateBounds(); mesh.RecalculateTangents(); owned.Add(mesh);
                    var surface = new GameObject("Strongman FPS arms"); surface.layer = 2;
                    surface.transform.SetParent(transform, false);
                    characterArms = surface.AddComponent<SkinnedMeshRenderer>();
                    characterArms.sharedMesh = mesh; characterArms.bones = bones; characterArms.rootBone = transform;
                    characterArms.sharedMaterials = new[] { material, handMaterial }; characterArms.updateWhenOffscreen = true;
                    characterArms.localBounds = new Bounds(Vector3.zero, Vector3.one * 8);
                    characterArms.quality = SkinQuality.Bone4; characterArms.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            foreach (var surface in originalArmSurfaces) surface.enabled = !enabled;
            if (characterArms != null) characterArms.enabled = enabled;
        }
        public void HideWeapon()
        {
            foreach (var surface in GetComponentsInChildren<Renderer>(true))
                if (surface.name == Data.weaponMesh) surface.enabled = false;
        }
        public void PoseBareHands(Vector3 rightTarget, Vector3 leftTarget, Transform view, float fingerFlex,
            float lightGrip, Quaternion lightRotation, float rightFist = 0, float leftFist = 0)
        {
            Sample(Data.idle[0]);
            MoveBareArm(RightHand, rightTarget, "Right");
            MoveBareArm(LeftHand, leftTarget, "Left");
            for (int i = 0; i < bones.Length; i++)
            {
                string name = bones[i].name;
                if (!name.Contains("Hand") || bones[i] == RightHand || bones[i] == LeftHand) continue;
                int parent = System.Array.IndexOf(bones, bones[i].parent);
                if (parent >= 0) bones[i].localRotation = (armBindposes[parent] * armBindposes[i].inverse).rotation;
            }
            RelaxFingers(RightHand, view, 1, fingerFlex, 0, Quaternion.identity, rightFist);
            RelaxFingers(LeftHand, view, -1, fingerFlex, lightGrip, lightRotation, leftFist);
        }

        internal void GuideLeftHand(Vector3 wrist, Transform view, Quaternion rotation, float weight)
        {
            if (weight <= 0) return;
            MoveBareArm(LeftHand, Vector3.Lerp(LeftHand.position, wrist, weight), "Left");
            Quaternion wristPose = LeftHand.rotation;
            // Blend back into the sampled knife or firearm pose as the hand releases.
            if (bareFingerRotations == null) bareFingerRotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == LeftHand || !bones[i].name.Contains("LeftHand")) continue;
                int parent = System.Array.IndexOf(bones, bones[i].parent);
                if (parent < 0) continue;
                bareFingerRotations[i] = bones[i].localRotation;
                bones[i].localRotation = (armBindposes[parent] * armBindposes[i].inverse).rotation;
            }
            RelaxFingers(LeftHand, view, -1, .86f, 1, rotation);
            LeftHand.rotation = Quaternion.Slerp(wristPose, LeftHand.rotation, weight);
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != LeftHand && bones[i].name.Contains("LeftHand"))
                    bones[i].localRotation = Quaternion.Slerp(bareFingerRotations[i], bones[i].localRotation, weight);
        }

        internal Vector3 LeftFlashlightGrip
        {
            get
            {
                Transform index = LeftHand.Find(LeftHand.name + "Index1");
                Transform middle = LeftHand.Find(LeftHand.name + "Middle1");
                Transform pinky = LeftHand.Find(LeftHand.name + "Pinky1");
                if (index == null || middle == null || pinky == null) return LeftHand.position;
                Vector3 palm = Vector3.Cross(middle.position - LeftHand.position, pinky.position - index.position).normalized;
                return Vector3.Lerp(LeftHand.position, middle.position, .79f) + palm * .029f;
            }
        }

        void MoveBareArm(Transform hand, Vector3 target, string side)
        {
            Vector3 delta = target - hand.position;
            // The FK forearm and the wrist control live on different branches of the rig.
            if (bareHandPositions == null) bareHandPositions = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++) bareHandPositions[i] = bones[i].position;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i].name.Contains(side)) bones[i].position = bareHandPositions[i] + delta;
        }

        static void RelaxFingers(Transform hand, Transform view, float side, float flex, float lightGrip, Quaternion lightRotation, float fist = 0)
        {
            Transform index = hand.Find(hand.name + "Index1");
            Transform middle = hand.Find(hand.name + "Middle1");
            Transform pinky = hand.Find(hand.name + "Pinky1");
            if (index == null || middle == null || pinky == null) return;

            Vector3 fingers = (middle.position - hand.position).normalized;
            Vector3 forward = view.TransformDirection(new Vector3(-side * .12f, -.1f, 1));
            Quaternion straighten = Quaternion.FromToRotation(fingers, forward);
            hand.rotation = Quaternion.RotateTowards(Quaternion.identity, straighten, Mathf.Lerp(28f, 65f, fist)) * hand.rotation;
            fingers = (middle.position - hand.position).normalized;
            Vector3 palm = Vector3.Cross(fingers, pinky.position - index.position).normalized * -side;
            Vector3 inward = view.TransformDirection(new Vector3(-side, -.42f, 0));
            float twist = Vector3.SignedAngle(palm, Vector3.ProjectOnPlane(inward, fingers), fingers);
            Quaternion roll = Quaternion.AngleAxis(Mathf.Clamp(twist, -38f, 38f), fingers);
            hand.rotation = roll * hand.rotation;
            palm = roll * palm;
            if (lightGrip > 0)
            {
                // The left hand approaches the barrel from below and closes across its diameter.
                Quaternion palmFrame = Quaternion.LookRotation(fingers, palm);
                Quaternion gripFrame = lightRotation * Quaternion.LookRotation(new Vector3(0, .92f, .39f), new Vector3(.93f, -.28f, 0));
                Quaternion gripTurn = Quaternion.Slerp(Quaternion.identity, gripFrame * Quaternion.Inverse(palmFrame), lightGrip);
                hand.rotation = gripTurn * hand.rotation;
                palm = gripTurn * palm;
                flex = Mathf.Lerp(flex, .86f, lightGrip);
            }
            flex = Mathf.Lerp(flex, 1, fist);
            for (int i = 0; i < hand.childCount; i++)
            {
                Transform joint = hand.GetChild(i);
                bool thumb = joint.name.Contains("Thumb");
                for (int segment = 0; segment < 3 && joint.childCount > 0; segment++)
                {
                    Transform next = joint.GetChild(0);
                    Vector3 axis = Vector3.Cross(next.position - joint.position, palm).normalized;
                    float angle = thumb ? Mathf.Lerp(15f, 34f, lightGrip) : segment == 0 ? 38f : segment == 1 ? 56f : 30f;
                    angle = Mathf.Lerp(angle, thumb ? 27f : segment == 0 ? 70f : segment == 1 ? 84f : 48f, fist);
                    if (axis.sqrMagnitude > .01f) joint.rotation = Quaternion.AngleAxis(angle * flex, axis) * joint.rotation;
                    joint = next;
                }
            }
        }
        public void Sample(float frame)
        {
            Sample(frame, 1);
        }
        void Sample(float frame, float blend)
        {
            if (frameCount == 0) return;
            float f = Mathf.Clamp(frame - Data.firstFrame, 0, frameCount - 1); int a = Mathf.FloorToInt(f), b = Mathf.Min(a + 1, frameCount - 1); float t = f - a;
            for (int i = 0; i < bones.Length; i++)
            {
                int x = (a * bones.Length + i) * 10, y = (b * bones.Length + i) * 10;
                Vector3 position = Vector3.Lerp(ReadVector(frames, x), ReadVector(frames, y), t);
                Quaternion rotation = Quaternion.Slerp(new Quaternion(frames[x+3], frames[x+4], frames[x+5], frames[x+6]), new Quaternion(frames[y+3], frames[y+4], frames[y+5], frames[y+6]), t);
                Vector3 scale = Vector3.Lerp(ReadVector(frames, x+7), ReadVector(frames, y+7), t);
                bones[i].localPosition = Vector3.Lerp(bones[i].localPosition, position, blend);
                bones[i].localRotation = Quaternion.Slerp(bones[i].localRotation, rotation, blend);
                bones[i].localScale = Vector3.Lerp(bones[i].localScale, scale, blend);
            }
        }
        public void Play(int[] range, float progress) { Sample(Mathf.Lerp(range[0], range[1], Mathf.Clamp01(progress))); }
        public void PoseKnifeDeflect(float amount)
        {
            // Blend both authored rigs to the raised blade pose together, preserving skinning.
            if (amount > 0 && Data.deflectFrame > 0) Sample(Data.deflectFrame, Mathf.Clamp01(amount));
        }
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
