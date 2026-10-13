using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class AK74UValidation
    {
        public static void RebuildSoldierAndRun() { SoldierModelSetup.Build(); Run(); }
        [MenuItem("Forest Survival/Validate AK74U")]
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var root = new GameObject("Rifle validation");
            var player = root.AddComponent<Survivor>();
            var model = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Characters/Survivor"), root.transform);
            player.SetBody(model);
            Camera camera = new GameObject("Camera").AddComponent<Camera>(); player.view = camera;
            camera.transform.position = new Vector3(0, 1.65f, 0); camera.nearClipPlane = .02f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.12f,.16f,.19f);
            player.flashlight = new GameObject("Light").AddComponent<Light>(); player.flashlight.enabled = false;
            player.hasGun = player.hasRifle = true;
            var equipment = root.AddComponent<SurvivorEquipment>(); player.Equipment = equipment; equipment.Initialize(player, model);
            player.SelectWeapon(false); player.LoadMagazine(7);
            player.SelectWeapon(true); player.LoadMagazine(19);
            player.SelectWeapon(false); Check(player.Magazine == 7 && player.MagazineCapacity == 12, "pistol magazine preserved");
            player.SelectWeapon(true); Check(player.Magazine == 19 && player.MagazineCapacity == 30, "rifle magazine preserved");
            typeof(Survivor).GetField("reloadRemaining", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, 1f);
            player.SelectWeapon(false); Check(!player.Reloading && player.Magazine == 7, "switch cancels reload without adding rounds");
            player.SelectWeapon(false, true); Check(!player.GunEquipped && player.Magazine == 7, "same pistol key holsters");
            player.SelectWeapon(true, true); Check(player.GunEquipped && player.RifleSelected && player.Magazine == 19, "AK key draws from empty hands");
            player.SelectWeapon(true, true); Check(!player.GunEquipped && player.Magazine == 19, "same AK key holsters");
            player.SelectWeapon(false, true); Check(player.GunEquipped && !player.RifleSelected, "pistol key draws from empty hands");
            player.SelectWeapon(true, true); Check(player.GunEquipped && player.RifleSelected, "AK key replaces pistol");
            player.SelectWeapon(false, true); Check(player.GunEquipped && !player.RifleSelected, "pistol key replaces AK");
            var light = new GameObject("Key light").AddComponent<Light>(); light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(35,-140,0); light.intensity = 1.2f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.gray; RenderSettings.fog = false;
            foreach (bool rifle in new[] { false, true })
            foreach (bool fps in new[] { false, true })
            foreach (float aiming in new[] { 0f, 1f })
            foreach (bool torch in new[] { false, true })
            {
                player.SelectWeapon(rifle);
                camera.transform.SetPositionAndRotation(new Vector3(0,1.65f,0), Quaternion.identity);
                player.flashlight.enabled = torch;
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.enabled = !fps;
                equipment.UpdatePose(aiming, fps, false, 0, 0);
                Transform gun = rifle ? root.transform.Find("AK74UWorld") : root.transform.Find("Pistol");
                Check(gun.gameObject.activeSelf == !fps, "world gun visibility");
                if (!fps)
                {
                    Transform right = model.GetComponentsInChildren<Transform>().First(t => t.name == "hand_R" || t.name == "Hand.R");
                    Transform left = model.GetComponentsInChildren<Transform>().First(t => t.name == "hand_L" || t.name == "Hand.L");
                    Check(Vector3.Distance(right.position, rifle ? gun.TransformPoint(SurvivorEquipment.RifleGrip) : gun.position) < .035f, "right grip reach");
                    if (rifle) Check(Vector3.Distance(left.position, gun.TransformPoint(SurvivorEquipment.RifleSupport)) < .035f, "left support reach: " + Vector3.Distance(left.position, gun.TransformPoint(SurvivorEquipment.RifleSupport)));
                    camera.transform.position = new Vector3(1.9f,1.65f,-1.8f); camera.transform.LookAt(new Vector3(0,1.25f,.12f));
                }
                camera.fieldOfView = fps ? (aiming > 0 ? 48 : 70) : 60;
                if (!torch) Render(camera, (rifle ? "ak" : "pistol") + (fps ? "_fps" : "_tps") + (aiming > 0 ? "_aim" : "_hold"));
                if (rifle && !fps && !torch)
                {
                    camera.transform.SetPositionAndRotation(new Vector3(.65f,1.73f,-1.8f), Quaternion.Euler(12,0,0));
                    Render(camera, "ak_game" + (aiming > 0 ? "_aim" : "_hold"));
                    camera.transform.position = new Vector3(1.2f,1.52f,.3f); camera.transform.LookAt(new Vector3(.02f,1.43f,.20f));
                    Render(camera, "ak_grip" + (aiming > 0 ? "_aim" : "_hold"));
                }
            }
            player.SelectWeapon(true);
            camera.transform.SetPositionAndRotation(new Vector3(0,1.65f,0),Quaternion.identity);
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.enabled = false;
            for (int i = 0; i <= 4; i++)
            {
                equipment.UpdatePose(0,true,true,i / 4f,0); Render(camera,"ak_reload_" + i);
            }
            Check(root.transform.Find("AK74UWorld").GetComponentsInChildren<Collider>().Length == 0, "rifle has no raycast blockers");
            Debug.Log("AK74U_VALIDATION_PASS: independent magazines, reload cancellation, 1/2 holster and swap behavior, weapon visibility, both wrist targets, 16 equipment combinations and reload previews.");
        }
        static void Check(bool condition, string detail) { if (!condition) throw new Exception("AK validation: " + detail); }
        static void Render(Camera camera,string name)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            string directory = "D:/Dow/GameProject/CharacterLab/AK74U/Previews"; Directory.CreateDirectory(directory);
            var skins = UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            var snapshots = new System.Collections.Generic.List<GameObject>();
            foreach (var skin in skins)
            {
                Mesh mesh = new Mesh(); skin.BakeMesh(mesh);
                var obj = new GameObject("Baked"); obj.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);
                obj.AddComponent<MeshFilter>().sharedMesh = mesh; obj.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                snapshots.Add(obj); skin.enabled = false;
            }
            var target = new RenderTexture(960,720,24); camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            var image = new Texture2D(960,720,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,960,720),0,0); image.Apply();
            File.WriteAllBytes(directory + "/" + name + ".png",image.EncodeToPNG());
            camera.targetTexture = null; RenderTexture.active = null; target.Release();
            UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image);
            foreach (var obj in snapshots) { UnityEngine.Object.DestroyImmediate(obj.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.DestroyImmediate(obj); }
            foreach (var skin in skins) skin.enabled = true;
        }
    }
}
