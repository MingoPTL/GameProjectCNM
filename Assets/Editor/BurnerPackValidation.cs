using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class BurnerPackValidation
    {
        static int checks;
        static void Check(bool ok, string message) { if (!ok) throw new Exception("Burner pack: " + message); checks++; }
        [MenuItem("Forest Survival/Validate Burner Pack")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before validating the Burner pack.");
            checks = 0;
            Scene scene = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Burner pack validation"); SceneManager.MoveGameObjectToScene(root, scene);
            ForestRound previous = ForestRound.Active;
            try
            {
                foreach (string key in new[] { "AKM", "Beretta", "ButterflyKnife", "Syringe" })
                {
                    BurnerModel view = BurnerModel.Create(key, root.transform);
                    BurnerModel world = BurnerModel.Create(key, root.transform, true);
                    Check(world.GetComponentsInChildren<Collider>().Length == 0, key + " does not obstruct shots");
                    Check(world.GetComponentsInChildren<MeshRenderer>().Length > 0, key + " has a world mesh");
                    foreach (var surface in view.GetComponentsInChildren<Renderer>())
                        foreach (var material in surface.sharedMaterials) Check(material.mainTexture != null, key + " textured material");
                    foreach (int[] range in new[] { view.Data.idle, view.Data.shoot, view.Data.reload1, view.Data.reload2, view.Data.attack, view.Data.attack2, view.Data.heal })
                    {
                        if (range == null || range[1] == 0) continue;
                        foreach (float t in new[] { 0f, .5f, 1f })
                        {
                            view.Play(range, t);
                            foreach (var skin in view.GetComponentsInChildren<SkinnedMeshRenderer>())
                            {
                                var mesh = new Mesh(); skin.BakeMesh(mesh);
                                Check(mesh.vertexCount > 100 && !float.IsNaN(mesh.bounds.center.x) && mesh.bounds.size.magnitude < 6, key + " sampled skin bounds");
                                UnityEngine.Object.DestroyImmediate(mesh);
                            }
                        }
                    }
                    if (key == "AKM" || key == "Beretta") Check(view.Data.reload1[0] != view.Data.reload2[0], key + " has two distinct reload segments");
                    UnityEngine.Object.DestroyImmediate(view.gameObject); UnityEngine.Object.DestroyImmediate(world.gameObject);
                }
                var shadowObject = new GameObject("Inactive round context"); shadowObject.transform.SetParent(root.transform); shadowObject.SetActive(false);
                var context = shadowObject.AddComponent<ForestRound>(); ForestRound.Active = context;
                var actor = new GameObject("Actor"); actor.transform.SetParent(root.transform); var player = actor.AddComponent<Survivor>(); context.player = player;
                var camera = new GameObject("Camera"); camera.transform.SetParent(root.transform); player.view = camera.AddComponent<Camera>(); player.view.enabled = false;
                player.hasGun = player.hasRifle = player.hasKnife = true;
                var body = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Characters/Survivor"), actor.transform);
                player.SetBody(body); player.flashlight = new GameObject("Lamp").AddComponent<Light>(); player.flashlight.transform.SetParent(actor.transform); player.flashlight.enabled = false;
                player.Equipment = actor.AddComponent<SurvivorEquipment>(); player.Equipment.Initialize(player, body);
                player.view.transform.position = Vector3.up * 1.65f;
                foreach (bool rifle in new[] { true, false })
                foreach (bool fps in new[] { true, false })
                {
                    player.SelectWeapon(rifle); player.Equipment.UpdatePose(0, fps, false, 0, 0);
                    string key = rifle ? "AKM" : "Beretta";
                    Check(player.view.transform.Find(key + "View").gameObject.activeSelf == fps, key + " FPS visibility");
                    Check(actor.transform.Find(key + "World").gameObject.activeSelf != fps, key + " TPS visibility");
                    Vector3 muzzle = player.Equipment.MuzzlePosition;
                    Check(!float.IsNaN(muzzle.x) && Vector3.Distance(muzzle, actor.transform.position) < 3, key + " muzzle in FPS/TPS");
                    foreach (float progress in new[] { .1f, .5f, .9f }) player.Equipment.UpdatePose(0, fps, true, progress, 0);
                }
                player.Inventory.TryAdd(SupplyKind.Ammo, 48);
                var random = UnityEngine.Random.state;
                try
                {
                    UnityEngine.Random.InitState(1701);
                    foreach (bool rifle in new[] { true, false })
                    {
                        int seen = 0;
                        for (int i = 0; i < 40; i++)
                        {
                            player.SelectWeapon(!rifle); player.SelectWeapon(rifle); player.BeginReload();
                            Check(player.Reloading, "reload starts"); int variant = player.ReloadVariant; seen |= 1 << variant;
                            player.BeginReload(); Check(player.ReloadVariant == variant, "active reload does not reroll its animation");
                        }
                        Check(seen == 3, "both reload animations chosen for " + (rifle ? "AKM" : "Beretta"));
                    }
                }
                finally { UnityEngine.Random.state = random; }
                player.SelectWeapon(true); player.LoadMagazine(7); player.SelectWeapon(false); player.LoadMagazine(5); player.SelectWeapon(true);
                Check(player.Magazine == 7, "rifle magazine survives swapping"); player.SelectWeapon(false); Check(player.Magazine == 5, "pistol magazine survives swapping");
                player.SelectKnife(); Check(player.KnifeEquipped && !player.GunEquipped, "knife selection hides firearm");
                player.TickActions(20); player.SelectKnife();
                Check(player.KnifeEquipped && player.KnifeStowing, "stow retains knife until its animation finishes");
                player.TickActions(20); player.Equipment.UpdatePose(0,true,false,0,0);
                Check(!player.KnifeEquipped && !player.GunEquipped && player.view.transform.Find("FirstPersonArms").gameObject.activeSelf, "completed stow restores bare hands");
                Check(!player.view.transform.Find("ButterflyKnifeView").gameObject.activeSelf,"completed stow hides knife rig");
                player.SelectKnife();
                player.SelectWeapon(true); Check(!player.KnifeEquipped && player.GunEquipped, "rifle replaces knife");
                player.health = 50; player.Inventory.TryAdd(SupplyKind.Food, 1); player.UseFood();
                Check(player.Healing && player.health == 50 && player.food == 0, "healing reserves one syringe and starts animation before HP");
                player.UseFood(); Check(player.food == 0 && player.health == 50, "healing cannot be stacked");
                player.TickActions(player.HealDuration * .6f - .01f); Check(player.health == 50, "no early HP before injection point");
                player.TickActions(.02f); Check(player.health == 85, "injection grants 35 HP");
                player.TickActions(5); Check(player.health == 85 && !player.Healing, "healing is applied once and action completes");
                player.health = 100; player.Inventory.TryAdd(SupplyKind.Food, 1); player.UseFood(); Check(player.food == 1 && !player.Healing, "full HP does not consume a syringe");
                Debug.Log("BURNER_PACK_PASS checks=" + checks + " (models, textures, sampled skinning, two reloads, magazines, knife selection and timed healing)");
            }
            finally
            {
                ForestRound.Active = previous;
                UnityEngine.Object.DestroyImmediate(root); EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        public static void Capture()
        {
            Run();
            Scene scene = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Burner visual QA"); SceneManager.MoveGameObjectToScene(root, scene);
            var previousAmbient = RenderSettings.ambientLight; bool previousFog = RenderSettings.fog;
            try
            {
                var cameraObject = new GameObject("Camera"); cameraObject.transform.SetParent(root.transform);
                Camera camera = cameraObject.AddComponent<Camera>(); camera.enabled = false; camera.scene = scene;
                camera.fieldOfView = 70; camera.nearClipPlane = .025f; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.08f,.1f,.12f);
                var light = new GameObject("Key light").AddComponent<Light>(); light.transform.SetParent(root.transform);
                light.type = LightType.Directional; light.intensity = 1.1f; light.transform.rotation = Quaternion.Euler(35,-40,0);
                RenderSettings.fog = false; RenderSettings.ambientLight = new Color(.5f,.5f,.5f);
                System.IO.Directory.CreateDirectory("Logs/BurnerPack");
                foreach (string key in new[] { "AKM", "Beretta", "ButterflyKnife", "Syringe" })
                {
                    var model = BurnerModel.Create(key, camera.transform); model.transform.localPosition = new Vector3(0,-.015f,.04f);
                    foreach (string motion in key == "AKM" || key == "Beretta" ? new[] { "idle", "reload1", "reload2" } : new[] { key == "Syringe" ? "heal" : "idle" })
                    {
                        int[] range = motion == "reload1" ? model.Data.reload1 : motion == "reload2" ? model.Data.reload2 : motion == "heal" ? model.Data.heal : model.Data.idle;
                        model.Play(range, .5f);
                        // Editor Camera.Render can reuse the previous skinning buffer. Bake this pose explicitly.
                        var snapshots = new System.Collections.Generic.List<GameObject>();
                        var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
                        foreach (var skin in skins)
                        {
                            var baked = new Mesh(); skin.BakeMesh(baked);
                            var snapshot = new GameObject("Pose snapshot"); snapshot.transform.SetParent(skin.transform, false);
                            snapshot.AddComponent<MeshFilter>().sharedMesh = baked; snapshot.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                            snapshots.Add(snapshot); skin.enabled = false;
                        }
                        var texture = new RenderTexture(960,540,24); camera.targetTexture = texture; camera.Render();
                        RenderTexture old = RenderTexture.active; RenderTexture.active = texture;
                        var image = new Texture2D(960,540,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,960,540),0,0); image.Apply();
                        System.IO.File.WriteAllBytes("Logs/BurnerPack/" + key + "_" + motion + ".png",image.EncodeToPNG());
                        RenderTexture.active = old; camera.targetTexture = null; texture.Release();
                        UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(image);
                        foreach (var snapshot in snapshots) { UnityEngine.Object.DestroyImmediate(snapshot.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.DestroyImmediate(snapshot); }
                        foreach (var skin in skins) skin.enabled = true;
                    }
                    UnityEngine.Object.DestroyImmediate(model.gameObject);
                }
                foreach (string key in new[] { "AKM", "Beretta" })
                    Check(!System.IO.File.ReadAllBytes("Logs/BurnerPack/" + key + "_reload1.png").SequenceEqual(System.IO.File.ReadAllBytes("Logs/BurnerPack/" + key + "_reload2.png")), key + " reload variants render differently");
                Debug.Log("BURNER_CAPTURE_PASS: Unity-rendered first-person models and both reload variants.");
            }
            finally
            {
                RenderSettings.ambientLight = previousAmbient; RenderSettings.fog = previousFog;
                UnityEngine.Object.DestroyImmediate(root); EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
