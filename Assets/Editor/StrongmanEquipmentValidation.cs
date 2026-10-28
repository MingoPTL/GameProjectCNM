using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class StrongmanEquipmentValidation
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static int checks;
        static void Check(bool value, string message)
        { if (!value) throw new Exception("Strongman equipment: " + message); checks++; }

        public static void BuildAndRunAll()
        {
            StrongmanSkinBuilder.BuildAndValidate();
            RunAndRegressions();
        }
        public static void RunAndRegressions()
        {
            Run();
            BurnerPackValidation.Run();
            CharacterSkinValidation.Run();
        }

        [MenuItem("Forest Survival/Skins/Validate Strongman Equipment")]
        public static void Run()
        {
            checks = 0; Directory.CreateDirectory("Logs/StrongmanEquipment");
            var scene = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Strongman equipment validation"); SceneManager.MoveGameObjectToScene(root, scene);
            var previous = ForestRound.Active;
            var ambientMode = RenderSettings.ambientMode; var ambient = RenderSettings.ambientLight;
            bool fog = RenderSettings.fog;
            try
            {
                var context = new GameObject("Context"); context.transform.SetParent(root.transform); context.SetActive(false);
                ForestRound.Active = context.AddComponent<ForestRound>();
                var actor = new GameObject("Actor"); actor.transform.SetParent(root.transform);
                var player = actor.AddComponent<Survivor>(); ForestRound.Active.player = player;
                player.hasGun = player.hasRifle = player.hasKnife = true;
                var viewObject = new GameObject("View camera"); viewObject.transform.SetParent(actor.transform);
                var view = viewObject.AddComponent<Camera>(); player.view = view;
                view.enabled = false; view.scene = scene; view.fieldOfView = 70; view.nearClipPlane = .025f;
                view.transform.localPosition = Vector3.up * 1.65f;
                view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = new Color(.08f, .09f, .11f);
                var body = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Characters/Strongman"), actor.transform);
                player.SetBody(body);
                player.flashlight = new GameObject("Lamp").AddComponent<Light>(); player.flashlight.transform.SetParent(actor.transform);
                player.flashlight.enabled = false;
                player.Equipment = actor.AddComponent<SurvivorEquipment>(); player.Equipment.Initialize(player, body);
                player.Equipment.SetFirstPersonSkin("strongman");
                var lightObject = new GameObject("Key light"); lightObject.transform.SetParent(root.transform);
                var light = lightObject.AddComponent<Light>(); light.type = LightType.Directional;
                light.intensity = .85f; light.transform.rotation = Quaternion.Euler(35, -35, 0);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.35f, .35f, .35f); RenderSettings.fog = false;
                typeof(Survivor).GetField("firstPerson", Private).SetValue(player, true); player.SetBody(body);
                foreach (string key in new[] { "AKM", "Beretta", "ButterflyKnife", "Syringe" })
                {
                    if (key == "AKM") player.SelectWeapon(true);
                    else if (key == "Beretta") player.SelectWeapon(false);
                    else if (key == "ButterflyKnife") { player.SelectKnife(); player.TickActions(20); }
                    else { player.SelectWeapon(false); player.health = 50; player.Inventory.TryAdd(SupplyKind.Food, 1); player.UseFood(); }
                    player.Equipment.UpdatePose(0, true, false, 0, 0);
                    var rig = view.transform.Find(key + "View").GetComponent<BurnerModel>();
                    var custom = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Strongman FPS arms");
                    Check(custom.enabled && rig.gameObject.activeSelf, key + " has visible character arms");
                    Check(rig.GetComponentsInChildren<Renderer>(true).Where(r => r.name != rig.Data.weaponMesh && r != custom).All(r => !r.enabled), key + " hides old arms");
                    Check(custom.sharedMesh.triangles.Length / 3 > 10000 && custom.sharedMesh.subMeshCount == 2, key + " padded sleeve and hand surfaces exist");
                    Check(custom.sharedMaterial.mainTexture.width == 4096, key + " uses character 4K texture");
                    Check(rig.GetComponentsInChildren<Renderer>(true).Any(r => r.name == rig.Data.weaponMesh && r.enabled), key + " keeps weapon visible");
                    foreach (var pose in new[] { ("idle", rig.Data.idle, 0f),
                        ("action", key == "ButterflyKnife" ? rig.Data.attack : key == "Syringe" ? rig.Data.heal : rig.Data.reload1, .5f) })
                    {
                        rig.Play(pose.Item2, pose.Item3);
                        var mesh = new Mesh(); custom.BakeMesh(mesh);
                        Check(mesh.vertices.All(p => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z)), key + " " + pose.Item1 + " finite skin");
                        Check(mesh.bounds.size.magnitude < 3, key + " " + pose.Item1 + " bounded skin");
                        UnityEngine.Object.DestroyImmediate(mesh);
                        Capture(view, root, key + "-fps-" + pose.Item1);
                    }
                    if (key == "AKM" || key == "Beretta")
                    {
                        player.Equipment.UpdatePose(1, true, false, 0, 0); Capture(view, root, key + "-fps-aim");
                    }
                    player.TickActions(20);
                }
                player.SelectWeapon(false); player.SelectWeapon(false, true);
                player.Equipment.UpdatePose(0, true, false, 0, 0);
                Check(!player.GunEquipped && !player.KnifeEquipped, "bare hands selected");
                Check(view.GetComponentsInChildren<Renderer>().Any(r => r.name == "Strongman FPS arms" && r.enabled), "bare hands use character sleeves");
                Capture(view, root, "bare-hands-fps");
                player.SelectWeapon(true);
                player.Equipment.SetFirstPersonSkin("soldier");
                Check(view.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name == "Strongman FPS arms").All(r => !r.enabled || !r.gameObject.activeInHierarchy), "soldier restores original FPS arms");
                player.Equipment.SetFirstPersonSkin("venom");
                player.Equipment.SetFirstPersonSkin("strongman");
                Check(view.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r => r.name == "Strongman FPS arms") == 5, "skin switching reuses five rigs");

                typeof(Survivor).GetField("firstPerson", Private).SetValue(player, false); player.SetBody(body);
                var cameraObject = new GameObject("Third person QA camera"); cameraObject.transform.SetParent(root.transform);
                var camera = cameraObject.AddComponent<Camera>(); camera.enabled = false; camera.scene = scene;
                camera.clearFlags = view.clearFlags; camera.backgroundColor = view.backgroundColor; camera.fieldOfView = 45;
                var fit = body.GetComponent<SurvivorEquipmentFit>();
                Check(fit != null && fit.keepGripOutsideBody, "broad torso weapon placement enabled");
                var burner = (BurnerEquipment)typeof(SurvivorEquipment).GetField("burner", Private).GetValue(player.Equipment);
                foreach (bool rifle in new[] { true, false })
                foreach (float pitch in new[] { 0f, 65f, -60f })
                {
                    player.SelectWeapon(rifle);
                    var animator = body.GetComponentInChildren<Animator>();
                    animator.Rebind(); animator.Update(0);
                    typeof(Survivor).GetField("pitch", Private).SetValue(player, pitch);
                    player.Equipment.BindModel(body);
                    player.Equipment.UpdatePose(0, false, false, 0, 0);
                    string key = rifle ? "AKM" : "Beretta";
                    var rig = actor.transform.Find(key + "World").GetComponent<BurnerModel>();
                    Check(rig.gameObject.activeSelf && rig.GetComponentsInChildren<Renderer>(true).Any(r => r.name == rig.Data.weaponMesh && r.enabled), key + " visible TPS renderer at pitch " + pitch);
                    var grip = actor.transform.InverseTransformPoint(burner.RightHand);
                    Check(grip.z > .3f, key + " grip outside torso at pitch " + pitch + ": " + grip);
                    var bones = body.GetComponentsInChildren<Transform>();
                    Check(Vector3.Distance(bones.Single(t => t.name == "hand_R").position, burner.RightHand) < .08f, key + " right hand reaches grip at pitch " + pitch);
                    Check(Vector3.Distance(bones.Single(t => t.name == "hand_L").position, burner.LeftHand) < .08f, key + " left hand reaches support at pitch " + pitch + " target=" + burner.LeftHand + " actual=" + bones.Single(t => t.name == "hand_L").position);
                    camera.transform.position = new Vector3(2.1f, 1.8f, 3.2f); camera.transform.LookAt(new Vector3(0, 1, .1f));
                    Capture(camera, root, key + "-tps-front-" + pitch);
                    camera.transform.position = new Vector3(.55f, 2.1f, -3.0f) + fit.thirdPersonCameraOffset; camera.transform.LookAt(new Vector3(0, 1, .5f));
                    Capture(camera, root, key + "-tps-player-" + pitch);
                    camera.transform.position = new Vector3(.4f, 3.5f, -.4f); camera.transform.LookAt(new Vector3(0, .8f, .1f));
                    Capture(camera, root, key + "-tps-above-" + pitch);
                    camera.fieldOfView = 70;
                    var look = Quaternion.Euler(pitch, 0, 0);
                    camera.transform.SetPositionAndRotation(Vector3.up * 1.65f + look * (new Vector3(.55f, .15f, -3.6f) + player.Equipment.ThirdPersonCameraOffset), look);
                    Capture(camera, root, key + "-tps-game-camera-" + pitch, rig.Data.weaponMesh);
                    camera.fieldOfView = 45;
                }
                Debug.Log("STRONGMAN_EQUIPMENT_PASS checks=" + checks);
                File.WriteAllText("Logs/StrongmanEquipment/validation.txt", "STRONGMAN_EQUIPMENT_PASS checks=" + checks);
            }
            finally
            {
                ForestRound.Active = previous;
                RenderSettings.ambientMode = ambientMode; RenderSettings.ambientLight = ambient; RenderSettings.fog = fog;
                UnityEngine.Object.DestroyImmediate(root); EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static void Capture(Camera camera, GameObject root, string name, string visibilityWeapon = null)
        {
            var surfaces = root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled).ToArray();
            var snapshots = new System.Collections.Generic.List<GameObject>();
            var meshes = new System.Collections.Generic.List<Mesh>();
            var target = new RenderTexture(1280, 720, 24); var previous = RenderTexture.active;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                foreach (var skin in surfaces)
                {
                    var mesh = new Mesh(); skin.BakeMesh(mesh); meshes.Add(mesh);
                    var surface = new GameObject(skin.name + " QA pose snapshot"); snapshots.Add(surface);
                    surface.transform.SetParent(skin.transform, false); surface.layer = skin.gameObject.layer;
                    surface.AddComponent<MeshFilter>().sharedMesh = mesh;
                    surface.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials; skin.enabled = false;
                }
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
                File.WriteAllBytes("Logs/StrongmanEquipment/" + name + ".png", image.EncodeToPNG());
                if (visibilityWeapon != null)
                {
                    var renderers = root.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
                    var originals = renderers.Select(r => r.sharedMaterials).ToArray();
                    var black = new Material(Shader.Find("Unlit/Color")) { color = Color.black };
                    var magenta = new Material(Shader.Find("Unlit/Color")) { color = Color.magenta };
                    var background = camera.backgroundColor;
                    try
                    {
                        foreach (var renderer in renderers)
                            renderer.sharedMaterials = Enumerable.Repeat(renderer.name.StartsWith(visibilityWeapon) ? magenta : black, renderer.sharedMaterials.Length).ToArray();
                        camera.backgroundColor = Color.black; camera.Render(); RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
                        int visible = image.GetPixels32().Count(c => c.r > 128 && c.b > 128 && c.g < 64);
                        File.WriteAllBytes("Logs/StrongmanEquipment/" + name + "-weapon-mask.png", image.EncodeToPNG());
                        foreach (var renderer in renderers) if (!renderer.name.StartsWith(visibilityWeapon)) renderer.enabled = false;
                        camera.Render(); RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
                        int unobstructed = image.GetPixels32().Count(c => c.r > 128 && c.b > 128 && c.g < 64);
                        foreach (var renderer in renderers) renderer.enabled = true;
                        Debug.Log("STRONGMAN_WEAPON_VISIBILITY " + name + " visible=" + visible + " unobstructed=" + unobstructed);
                        // A small pistol occupies only a few dozen pixels at this distance.
                        // Allow two edge pixels of rasterization variation at the 15% visibility boundary.
                        int minimumVisible = Mathf.Max(10, Mathf.FloorToInt(unobstructed * .15f) - 2);
                        Check(visible >= minimumVisible, name + " weapon visible in actual gameplay camera pixels=" + visible + "/" + unobstructed);
                    }
                    finally
                    {
                        camera.backgroundColor = background;
                        for (int i = 0; i < renderers.Length; i++) { renderers[i].sharedMaterials = originals[i]; renderers[i].enabled = true; }
                        UnityEngine.Object.DestroyImmediate(black); UnityEngine.Object.DestroyImmediate(magenta);
                    }
                }
            }
            finally
            {
                camera.targetTexture = null; RenderTexture.active = previous;
                foreach (var skin in surfaces) skin.enabled = true;
                foreach (var surface in snapshots) UnityEngine.Object.DestroyImmediate(surface);
                foreach (var mesh in meshes) UnityEngine.Object.DestroyImmediate(mesh);
                UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
