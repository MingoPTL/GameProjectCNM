using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class EquipmentValidation
    {
        [MenuItem("Forest Survival/Validate Equipment Poses")]
        public static void Run()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            try
            {
                var root = new GameObject("Equipment check");
                Survivor player = root.AddComponent<Survivor>();
                var model = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Characters/Survivor"), root.transform);
                player.SetBody(model);
                Camera camera = new GameObject("Pose camera").AddComponent<Camera>();
                player.view = camera; camera.nearClipPlane = .02f; camera.fieldOfView = 60;
                camera.transform.position = new Vector3(0, 1.65f, 0);
                camera.backgroundColor = new Color(.12f, .16f, .19f); camera.clearFlags = CameraClearFlags.SolidColor;
                player.flashlight = new GameObject("Lamp light").AddComponent<Light>();
                player.flashlight.type = LightType.Spot; player.flashlight.enabled = false;
                var equipment = root.AddComponent<SurvivorEquipment>(); equipment.Initialize(player, model); player.Equipment = equipment;
                var light = new GameObject("Key light").AddComponent<Light>(); light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(35, -140, 0); light.intensity = 1.2f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.gray;
                RenderSettings.fog = false;
                player.hasGun = true;
                equipment.UpdatePose(0, false, false, 0, 0);
                foreach (string side in new[] { "R", "L" })
                foreach (var names in new[] { new[] { "UpperArm.", "up_arm_" }, new[] { "LowerArm.", "low_arm_" }, new[] { "Hand.", "hand_" } })
                    if (!model.GetComponentsInChildren<Transform>().Any(t => t.name == names[0] + side || t.name == names[1] + side))
                        throw new Exception("Missing rig bone: " + names[0] + side);
                Transform gun = root.transform.Find("Pistol"), lamp = root.transform.Find("Flashlight");
                Bounds bounds = gun.GetComponentInChildren<Renderer>().bounds;
                if (bounds.size.magnitude > .6f || bounds.size.magnitude < .1f) throw new Exception("Gun scale invalid " + bounds.size);
                if (gun.GetComponentsInChildren<Collider>().Length != 0) throw new Exception("Gun must not block raycasts");
                foreach (bool fps in new[] {false, true})
                foreach (bool torch in new[] {false, true})
                foreach (float aiming in new[] {0f, 1f})
                {
                    camera.transform.SetPositionAndRotation(new Vector3(0, 1.65f, 0), Quaternion.identity);
                    camera.fieldOfView = fps ? (aiming > 0 ? 48 : 70) : 60;
                    player.flashlight.enabled = torch;
                    foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.enabled = !fps;
                    equipment.UpdatePose(aiming, fps, false, 0, 0);
                    if (gun.gameObject.activeSelf == fps || lamp.gameObject.activeSelf == fps) throw new Exception("Third person visibility mismatch");
                    Transform viewGun = camera.transform.Find("Pistol");
                    if (viewGun.gameObject.activeSelf != fps) throw new Exception("First person visibility mismatch");
                    Transform skeleton = fps ? camera.transform.Find("FirstPersonArms") : model.transform;
                    Transform right = skeleton.GetComponentsInChildren<Transform>().First(t => t.name == "Hand.R" || t.name == "hand_R");
                    float error = Vector3.Distance(right.position, fps ? viewGun.position : gun.position);
                    Debug.Log("POSE wrist error " + fps + " " + aiming + " " + error);
                    if (error > .09f) throw new Exception("Unreachable weapon grip: " + error);
                    if (!fps)
                    {
                        camera.transform.position = new Vector3(1.35f, 1.8f, 2.1f);
                        camera.transform.LookAt(new Vector3(0, 1.25f, .12f));
                    }
                    Render(camera, (fps ? "fps" : "third") + (torch ? "_lamp" : "_gun") + (aiming > 0 ? "_aim" : "_hold"));
                }
                camera.transform.SetPositionAndRotation(new Vector3(0, 1.65f, 0), Quaternion.identity);
                equipment.UpdatePose(0, true, true, .5f, 0); Render(camera, "fps_reload");
                player.hasGun = false; equipment.UpdatePose(0, true, false, 0, 0);
                if (camera.transform.Find("Pistol").gameObject.activeSelf) throw new Exception("Gun visible before pickup");
                Debug.Log("EQUIPMENT_VALIDATION_PASS: scales, bones, IK reach, pickup visibility, FPS/TPS/aim/torch/reload poses.");
            }
            finally { if (!Application.isBatchMode) EditorSceneManager.CloseScene(scene, true); }
        }

        static void Render(Camera camera, string name)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            string directory = Path.GetFullPath("../../../../CharacterLab/Equipment/Previews");
            // Explicit workspace artifact directory; never write generated renders into Assets.
            directory = "D:/Dow/GameProject/CharacterLab/Equipment/Previews";
            Directory.CreateDirectory(directory);
            // Camera.Render in edit mode does not tick the skinning update after an IK pose.
            // Bake visible skins solely for the screenshot, using scale-free renderer transforms.
            var skins = UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled).ToArray();
            var snapshots = new System.Collections.Generic.List<GameObject>();
            foreach (var skin in skins)
            {
                var mesh = new Mesh(); skin.BakeMesh(mesh);
                var snapshot = new GameObject("Baked preview");
                snapshot.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                snapshot.AddComponent<MeshFilter>().sharedMesh = mesh;
                snapshot.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                var vertices = mesh.vertices;
                var used = mesh.triangles.Select(i => snapshot.transform.TransformPoint(vertices[i])).ToArray();
                var drawn = new Bounds(used[0], Vector3.zero); foreach (var point in used) drawn.Encapsulate(point);
                snapshots.Add(snapshot); skin.enabled = false;
            }
            var target = new RenderTexture(960, 720, 24); camera.targetTexture = target;
            camera.Render(); RenderTexture.active = target;
            var image = new Texture2D(960, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0,0,960,720),0,0); image.Apply(); File.WriteAllBytes(directory + "/" + name + ".png", image.EncodeToPNG());
            camera.targetTexture = null; RenderTexture.active = null; target.Release();
            UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image);
            foreach (var snapshot in snapshots) { UnityEngine.Object.DestroyImmediate(snapshot.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.DestroyImmediate(snapshot); }
            foreach (var skin in skins) skin.enabled = true;
        }
    }
}
