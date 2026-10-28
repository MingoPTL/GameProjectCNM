using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class StrongmanSkinValidation
    {
        static int checks;
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("STRONGMAN: " + message);
            checks++;
        }

        [MenuItem("Forest Survival/Skins/Validate Strongman")]
        public static void Run()
        {
            checks = 0;
            Directory.CreateDirectory("Logs/Strongman");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StrongmanSkinBuilder.PrefabPath);
            Check(prefab != null, "prefab exists");
            var definition = AssetDatabase.LoadAssetAtPath<CharacterSkin>("Assets/Resources/Skins/Strongman.asset");
            Check(definition != null && definition.id == "strongman" && definition.modelPrefab == prefab, "catalog entry points to prefab");
            var scene = EditorSceneManager.NewPreviewScene();
            var model = UnityEngine.Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(model, scene);
            var originalAmbient = RenderSettings.ambientLight;
            bool originalFog = RenderSettings.fog;
            var cameraObject = new GameObject("Strongman validation camera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.scene = scene;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.075f, .08f, .09f);
            camera.nearClipPlane = .01f;
            camera.farClipPlane = 20;
            camera.fieldOfView = 36;
            camera.transform.position = new Vector3(2.3f, 1.5f, 3.4f);
            camera.transform.LookAt(new Vector3(0, .92f, 0));
            var lightObject = new GameObject("Strongman validation light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.transform.rotation = Quaternion.Euler(40, -145, 0);
            try
            {
                RenderSettings.ambientLight = new Color(.55f, .55f, .55f);
                RenderSettings.fog = false;
                var animator = model.GetComponentInChildren<Animator>();
                Check(animator != null && animator.runtimeAnimatorController != null && animator.avatar != null, "animator, controller and avatar exist");
                Check(!animator.applyRootMotion, "controller owns locomotion");
                var controller = (AnimatorController)animator.runtimeAnimatorController;
                var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
                Check(skins.Length == 1, "one skinned renderer");
                var skin = skins.Single();
                Debug.Log("STRONGMAN_DIAGNOSTIC bounds=" + skin.bounds + " rendererScale=" + skin.transform.lossyScale + " root=" + skin.rootBone.lossyScale);
                foreach (var transform in model.GetComponentsInChildren<Transform>().Where(t => t.name == "hips" || t.name == "foot_L" || t.name == "rig"))
                    Debug.Log("STRONGMAN_DIAGNOSTIC " + transform.name + " pos=" + transform.position + " scale=" + transform.lossyScale);
                Check(skin.sharedMesh.triangles.Length / 3 >= 1300000 && skin.sharedMesh.triangles.Length / 3 <= 1360000, "mesh preserves about 90 percent of source triangles");
                Check(skin.bones.Length >= 20 && skin.bones.All(b => b != null), "skin bones resolve");
                Check(skin.sharedMesh.boneWeights.All(w => Mathf.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1) < .002f), "all vertices normalized and weighted");
                Check(skin.sharedMaterials.All(m => m != null && m.mainTexture != null && m.GetTexture("_BumpMap") != null), "materials include color and normal maps");
                Check(skin.sharedMaterial.mainTexture.width == 4096 && skin.sharedMaterial.GetTexture("_BumpMap").width == 4096
                    && skin.sharedMaterial.GetTexture("_MetallicGlossMap").width == 4096, "all PBR textures retain 4K resolution");
                int headIndex = Array.FindIndex(skin.bones, b => b.name == "head");
                Check(headIndex >= 0, "head bone exists");
                var bindVertices = skin.sharedMesh.vertices;
                var weights = skin.sharedMesh.boneWeights;
                float HeadWeight(BoneWeight w) => (w.boneIndex0 == headIndex ? w.weight0 : 0) + (w.boneIndex1 == headIndex ? w.weight1 : 0)
                    + (w.boneIndex2 == headIndex ? w.weight2 : 0) + (w.boneIndex3 == headIndex ? w.weight3 : 0);
                // FBX preserves the mesh's local axes separately from its transformed world axes.
                var restVertices = bindVertices.Select(v => model.transform.InverseTransformPoint(skin.transform.TransformPoint(v))).ToArray();
                Debug.Log("STRONGMAN_FACE_DIAGNOSTIC mesh=" + skin.sharedMesh.bounds + " restMin=" + restVertices.Min(v => v.y) + " restMax=" + restVertices.Max(v => v.y));
                var faceIndices = Enumerable.Range(0, restVertices.Length).Where(i => Mathf.Abs(restVertices[i].x) < .13f
                    && restVertices[i].y > 1.36f && restVertices[i].y < 1.68f && restVertices[i].z > .12f).ToArray();
                Check(faceIndices.Length > 1000, "face region identified count=" + faceIndices.Length);
                Check(faceIndices.All(i => HeadWeight(weights[i]) > .999f), "face and jaw are rigidly bound to the head");
                var faceSamples = Enumerable.Range(0, 32).Select(i => faceIndices[i * (faceIndices.Length - 1) / 31]).ToArray();
                Vector3[] faceReference = null;
                var all = model.GetComponentsInChildren<Transform>();
                foreach (string name in new[] { "hips", "spine", "chest", "head", "up_arm_L", "low_arm_L", "hand_L", "up_arm_R", "low_arm_R", "hand_R", "thigh_L", "leg_L", "foot_L", "thigh_R", "leg_R", "foot_R" })
                    Check(all.Count(t => t.name == name) == 1, "unique gameplay bone " + name);
                var foot = all.Single(t => t.name == "foot_L");
                foreach (string name in StrongmanSkinBuilder.Motions)
                {
                    var state = controller.layers[0].stateMachine.states.Select(s => s.state).Single(s => s.name == name);
                    var clip = state.motion as AnimationClip;
                    Check(clip != null && clip.length > .1f, name + " is animated");
                    Vector3 firstFoot = default;
                    for (int sample = 0; sample < 8; sample++)
                    {
                        clip.SampleAnimation(animator.gameObject, clip.length * sample / 8f);
                        var baked = new Mesh();
                        skin.BakeMesh(baked);
                        Check(baked.vertexCount == skin.sharedMesh.vertexCount, name + " preserves vertices");
                        var points = baked.vertices.Select(v => skin.transform.TransformPoint(v)).ToArray();
                        var localFace = faceSamples.Select(i => skin.bones[headIndex].InverseTransformPoint(points[i])).ToArray();
                        if (faceReference == null) faceReference = localFace;
                        Check(localFace.Select((p, i) => Vector3.Distance(p, faceReference[i])).Max() < .0005f,
                            name + " preserves facial shape within 0.5 mm");
                        Check(points.All(v => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z)), name + " finite deformation");
                        float bottom = points.Min(v => v.y), top = points.Max(v => v.y);
                        Check(bottom > -.08f && top < 2.6f && top - bottom > 1.1f, name + " grounded and bounded: " + bottom + ", " + top);
                        if (sample == 1) firstFoot = foot.position;
                        if (sample == 5 && (name == "Walk" || name == "Run"))
                            Check(Vector3.Distance(firstFoot, foot.position) > .04f, name + " moves feet");
                        UnityEngine.Object.DestroyImmediate(baked);
                    }
                    clip.SampleAnimation(animator.gameObject, clip.length * .3f);
                    Capture(camera, skin, "Logs/Strongman/" + name + ".png");
                }
                Debug.Log("STRONGMAN_VALIDATION_PASS checks=" + checks);
                File.WriteAllText("Logs/Strongman/validation.txt", "STRONGMAN_VALIDATION_PASS checks=" + checks + "\n");
            }
            finally
            {
                RenderSettings.ambientLight = originalAmbient;
                RenderSettings.fog = originalFog;
                UnityEngine.Object.DestroyImmediate(model);
                UnityEngine.Object.DestroyImmediate(cameraObject);
                UnityEngine.Object.DestroyImmediate(lightObject);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static void Capture(Camera camera, SkinnedMeshRenderer skin, string path)
        {
            var mesh = new Mesh();
            skin.BakeMesh(mesh);
            var surface = new GameObject("Pose snapshot");
            surface.transform.SetParent(skin.transform, false);
            surface.layer = skin.gameObject.layer;
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            bool enabled = skin.enabled;
            skin.enabled = false;
            var target = new RenderTexture(800, 900, 24);
            var image = new Texture2D(800, 900, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 800, 900), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                skin.enabled = enabled;
                UnityEngine.Object.DestroyImmediate(surface);
                UnityEngine.Object.DestroyImmediate(mesh);
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
