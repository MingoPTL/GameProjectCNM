using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForestSurvival.Editor
{
    [InitializeOnLoad]
    public static class CharacterSkinValidation
    {
        const string Pending = "CharacterSkinValidation.Pending";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static int frames, checks, captureFrame;
        static double started;
        static bool capturing;
        static CharacterSkinValidation() { started = EditorApplication.timeSinceStartup; EditorApplication.update += Tick; }
        [MenuItem("Forest Survival/Validate Player/Wardrobe (Fresh Play Mode)")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
            frames = checks = 0; capturing = false; started = EditorApplication.timeSinceStartup;
            SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
        }
        static void Check(bool ok, string message) { if (!ok) throw new Exception("WARDROBE: " + message); checks++; }
        static void Tick()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (EditorApplication.timeSinceStartup - started > 150) { Finish(false, "timeout"); return; }
            if (capturing)
            {
                if (Time.frameCount < captureFrame + 8) return;
                Finish(true, "checks=" + checks); return;
            }
            var round = ForestRound.Active;
            if (!EditorApplication.isPlaying || round == null || round.Menu == null || ++frames < 15) return;
            try
            {
                var player = round.player; var appearance = player.GetComponent<PlayerAppearance>();
                Check(appearance != null && appearance.Model != null, "appearance initialized");
                Check(CharacterSkins.All.Count >= 1 && CharacterSkins.All.Select(c => c.Id).Distinct().Count() == CharacterSkins.All.Count, "catalog has default and unique ids");
                Check(CharacterSkins.Find("missing-skin").Id == CharacterSkins.DefaultId, "removed skin falls back safely");
                var equipment = player.Equipment; int models = player.GetComponentsInChildren<BurnerModel>(true).Length;
                player.health = 63; player.Inventory.TryAdd(SupplyKind.Ammo, 48); player.stamina.TrySpend(20);
                player.hasRifle = player.hasGun = player.hasKnife = true; player.SelectWeapon(true); player.LoadMagazine(17);
                int ammo = player.Magazine, reserve = player.ammo; float stamina = player.stamina.Current;
                var test = new CharacterSkins.Choice("validation-only", "Test", "Test visual swap", CharacterSkins.Find(CharacterSkins.DefaultId).Prefab);
                var old = appearance.Model;
                Check(appearance.Apply(test) && !old.activeSelf && appearance.Model != old, "swaps model and disables old rig immediately");
                Check(player.health == 63 && player.Magazine == ammo && player.ammo == reserve && player.stamina.Current == stamina, "preserves health, magazine, inventory and stamina");
                Check(player.Equipment == equipment && player.GetComponentsInChildren<BurnerModel>(true).Length == models, "keeps equipment instance without duplicate weapon rigs");
                Check(appearance.Model.GetComponentsInChildren<Transform>(true).All(t => t.gameObject.layer == 2), "body stays excluded from own raycasts");
                typeof(Survivor).GetField("firstPerson", Private).SetValue(player, true);
                appearance.Apply(CharacterSkins.Find(CharacterSkins.DefaultId));
                Check(appearance.Model.GetComponentsInChildren<Renderer>(true).All(r => !r.enabled), "replacement body stays hidden in FPS");
                typeof(Survivor).GetField("firstPerson", Private).SetValue(player, false); player.SetBody(appearance.Model);
                Check(appearance.Model.GetComponentsInChildren<Renderer>(true).All(r => r.enabled), "body returns in TPS");
                player.Equipment.UpdatePose(0, false, false, 0, 0);
                Check(player.Magazine == ammo && player.GunEquipped, "rebound equipment poses without changing weapon");
                var venom = CharacterSkins.All.FirstOrDefault(c => c.Id == "venom");
                if (venom != null)
                {
                    Check(appearance.Apply(venom), "Venom equips");
                    var animator = appearance.Model.GetComponentInChildren<Animator>();
                    foreach (string state in new[] { "Idle", "Walk", "Run", "Air" })
                    {
                        Check(animator.HasState(0, Animator.StringToHash(state)), "Venom has " + state);
                        animator.Play(state, 0, .4f); animator.Update(0);
                        foreach (var skin in appearance.Model.GetComponentsInChildren<SkinnedMeshRenderer>())
                        {
                            var baked = new Mesh(); skin.BakeMesh(baked);
                            Check(baked.vertexCount > 0 && !float.IsNaN(baked.bounds.center.x) && baked.bounds.size.magnitude < 5, "Venom " + state + " skin bounds");
                            UnityEngine.Object.Destroy(baked);
                        }
                    }
                    foreach (bool rifle in new[] { true, false })
                    {
                        player.SelectWeapon(rifle); animator.Play("Idle", 0, .2f); animator.Update(0);
                        equipment.UpdatePose(0, false, false, 0, 0);
                        var burner = (BurnerEquipment)typeof(SurvivorEquipment).GetField("burner", Private).GetValue(equipment);
                        var bones = appearance.Model.GetComponentsInChildren<Transform>();
                        Check(Vector3.Distance(bones.First(t => t.name == "hand_R").position, burner.RightHand) < .16f, "Venom right hand reaches " + (rifle ? "AKM" : "Beretta"));
                        Check(Vector3.Distance(bones.First(t => t.name == "hand_L").position, burner.LeftHand) < .16f, "Venom left hand reaches " + (rifle ? "AKM" : "Beretta"));
                        CapturePlayer(player, rifle ? "venom-akm" : "venom-beretta");
                    }
                    Check(player.health == 63 && player.ammo == reserve && player.stamina.Current == stamina, "Venom does not change gameplay state");
                    appearance.Apply(CharacterSkins.Find(CharacterSkins.DefaultId));
                }
                var strongman = CharacterSkins.All.FirstOrDefault(c => c.Id == "strongman");
                if (strongman != null)
                {
                    Check(appearance.Apply(strongman), "Strongman equips");
                    var animator = appearance.Model.GetComponentInChildren<Animator>();
                    var bones = appearance.Model.GetComponentsInChildren<Transform>();
                    var foot = bones.Single(t => t.name == "foot_L");
                    foreach (string state in new[] { "Idle", "Walk", "Run", "Air" })
                    {
                        Check(animator.HasState(0, Animator.StringToHash(state)), "Strongman has " + state);
                        animator.Play(state, 0, .1f); animator.Update(0); Vector3 before = foot.position;
                        animator.Play(state, 0, .6f); animator.Update(0);
                        if (state == "Walk" || state == "Run")
                            Check(Vector3.Distance(before, foot.position) > .04f, "Strongman " + state + " moves feet");
                        var skin = appearance.Model.GetComponentInChildren<SkinnedMeshRenderer>();
                        var baked = new Mesh(); skin.BakeMesh(baked);
                        Check(baked.vertexCount > 600000 && baked.bounds.size.magnitude < 4, "Strongman " + state + " preserves detailed skin without exploding");
                        UnityEngine.Object.Destroy(baked);
                    }
                    animator.Play("Idle", 0, .2f); animator.Update(0);
                    var crouch = new SurvivorCrouchPose(appearance.Model.transform, player.transform);
                    Vector3 standingFoot = foot.position;
                    var hips = bones.Single(t => t.name == "hips");
                    Vector3 standingHips = hips.position;
                    crouch.Apply(1);
                    Check(hips.position.y > foot.position.y + .1f, "Strongman crouch keeps hips above short legs");
                    Check(Vector3.Distance(standingFoot, foot.position) < .015f, "Strongman crouch keeps planted foot");
                    crouch.Restore();
                    Check(Vector3.Distance(standingHips, hips.position) < .001f, "Strongman crouch restores pose");
                    foreach (bool rifle in new[] { true, false })
                    {
                        player.SelectWeapon(rifle); animator.Play("Idle", 0, .2f); animator.Update(0);
                        equipment.UpdatePose(0, false, false, 0, 0);
                        var burner = (BurnerEquipment)typeof(SurvivorEquipment).GetField("burner", Private).GetValue(equipment);
                        Check(Vector3.Distance(bones.Single(t => t.name == "hand_R").position, burner.RightHand) < .16f, "Strongman right hand reaches " + (rifle ? "AKM" : "Beretta"));
                        Check(Vector3.Distance(bones.Single(t => t.name == "hand_L").position, burner.LeftHand) < .16f, "Strongman left hand reaches " + (rifle ? "AKM" : "Beretta"));
                        CapturePlayer(player, rifle ? "strongman-akm" : "strongman-beretta", true);
                    }
                    Check(player.health == 63 && player.ammo == reserve && player.stamina.Current == stamina, "Strongman preserves gameplay state");
                    appearance.Apply(CharacterSkins.Find(CharacterSkins.DefaultId));
                }
                round.Menu.OpenSkins();
                Check(!round.Menu.IsPlaying && Time.timeScale == 0, "wardrobe pauses gameplay");
                var preview = (SkinPreview)typeof(GameMenu).GetField("skinPreview", Private).GetValue(round.Menu);
                Check(preview != null && preview.Texture.IsCreated(), "3D preview renders to a texture");
                preview.Rotate(30); preview.Rotate(-30);
                if (strongman != null)
                {
                    typeof(GameMenu).GetMethod("SelectSkin", Private).Invoke(round.Menu, new object[] { CharacterSkins.All.ToList().FindIndex(c => c.Id == "strongman") });
                    preview.Rotate(0); SaveTexture(preview.Texture, "strongman-preview");
                    const string preference = "ForestSurvival.CharacterSkin";
                    bool hadPreference = PlayerPrefs.HasKey(preference); string previousPreference = PlayerPrefs.GetString(preference, "");
                    try
                    {
                        Check(round.Menu.ApplySkin("strongman") && CharacterSkins.Selected.Id == "strongman", "menu equips and persists Strongman");
                        Check(round.Menu.ApplySkin(CharacterSkins.DefaultId), "menu restores soldier after Strongman");
                    }
                    finally
                    {
                        if (hadPreference) PlayerPrefs.SetString(preference, previousPreference); else PlayerPrefs.DeleteKey(preference);
                        PlayerPrefs.Save();
                    }
                }
                if (venom != null)
                {
                    typeof(GameMenu).GetMethod("SelectSkin", Private).Invoke(round.Menu, new object[] { CharacterSkins.All.ToList().FindIndex(c => c.Id == "venom") });
                    var previewModel = (GameObject)typeof(SkinPreview).GetField("model", Private).GetValue(preview);
                    var previewAnimator = previewModel.GetComponentInChildren<Animator>();
                    var foot = previewModel.GetComponentsInChildren<Transform>().First(t => t.name == "foot_L");
                    previewAnimator.Play("Run", 0, .1f); previewAnimator.Update(0); Vector3 before = foot.position;
                    previewAnimator.Play("Run", 0, .6f); previewAnimator.Update(0);
                    Check(Vector3.Distance(before, foot.position) > .04f, "retargeted running moves the feet");
                    foreach (string motion in new[] { "Idle", "Walk", "Run", "Air" })
                    {
                        var controller = (UnityEditor.Animations.AnimatorController)previewAnimator.runtimeAnimatorController;
                        var clip = (AnimationClip)controller.layers[0].stateMachine.states.First(s => s.state.name == motion).state.motion;
                        clip.SampleAnimation(previewAnimator.gameObject, clip.length * .3f); preview.Rotate(0);
                        SaveTexture(preview.Texture, "venom-" + motion.ToLowerInvariant());
                    }
                    previewAnimator.Play("Idle", 0, .2f); previewAnimator.Update(0); preview.Rotate(0);
                    const string prefKey = "ForestSurvival.CharacterSkin";
                    bool had = PlayerPrefs.HasKey(prefKey); string previous = PlayerPrefs.GetString(prefKey, "");
                    try
                    {
                        Check(round.Menu.ApplySkin("venom") && CharacterSkins.Selected.Id == "venom", "menu equips and persists Venom");
                        Check(round.Menu.ApplySkin(CharacterSkins.DefaultId) && CharacterSkins.Selected.Id == CharacterSkins.DefaultId, "menu restores soldier and preference");
                    }
                    finally { if (had) PlayerPrefs.SetString(prefKey, previous); else PlayerPrefs.DeleteKey(prefKey); PlayerPrefs.Save(); }
                }
                Directory.CreateDirectory("Logs/Wardrobe");
                var prior = RenderTexture.active; RenderTexture.active = preview.Texture;
                var image = new Texture2D(preview.Texture.width, preview.Texture.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0); image.Apply();
                File.WriteAllBytes("Logs/Wardrobe/preview.png", image.EncodeToPNG()); UnityEngine.Object.Destroy(image); RenderTexture.active = prior;
                // Do not alter the user's saved skin during validation.
                typeof(GameMenu).GetMethod("CloseSkins", Private).Invoke(round.Menu, null);
                Check(typeof(GameMenu).GetField("skinPreview", Private).GetValue(round.Menu) == null && !round.Menu.IsPlaying, "back releases preview and restores title");
                round.Menu.Resume();
                Check(round.Menu.IsPlaying && Time.timeScale == 1, "resume restores simulation");
                typeof(GameMenu).GetMethod("Update", Private).Invoke(round.Menu, null);
                typeof(GameMenu).GetMethod("Show", Private).Invoke(round.Menu, new[] { Enum.Parse(typeof(GameMenu).GetNestedType("Page", BindingFlags.NonPublic), "Pause") });
                round.Menu.OpenSkins();
                Check(!round.Menu.IsPlaying, "wardrobe also opens from pause");
                typeof(GameMenu).GetMethod("CloseSkins", Private).Invoke(round.Menu, null);
                Check(!round.Menu.IsPlaying, "back from pause wardrobe does not resume combat");
                round.Menu.OpenSkins();
                ScreenCapture.CaptureScreenshot("Logs/Wardrobe/menu.png"); captureFrame = Time.frameCount; capturing = true;
            }
            catch (Exception error) { Debug.LogException(error); Finish(false, error.ToString()); }
        }
        static void Finish(bool pass, string message)
        {
            SessionState.SetBool(Pending, false); Debug.Log((pass ? "WARDROBE_PASS " : "WARDROBE_FAIL ") + message);
            if (Application.isBatchMode) EditorApplication.Exit(pass ? 0 : 1); else EditorApplication.isPlaying = false;
        }
        static void CapturePlayer(Survivor player, string name, bool snapshotBody = false)
        {
            var otherLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var lightMasks = otherLights.Select(l => l.cullingMask).ToArray();
            var ambientMode = RenderSettings.ambientMode; var ambient = RenderSettings.ambientLight;
            var surfaces = new System.Collections.Generic.List<GameObject>();
            var meshes = new System.Collections.Generic.List<Mesh>();
            var frozenSkins = new System.Collections.Generic.List<SkinnedMeshRenderer>();
            if (snapshotBody)
            {
                // IK and several animation samples run in one frame; capture the actual CPU pose.
                foreach (var skin in player.GetComponent<PlayerAppearance>().Model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled) continue;
                    var mesh = new Mesh(); skin.BakeMesh(mesh); meshes.Add(mesh);
                    var surface = new GameObject("Validation pose snapshot"); surfaces.Add(surface);
                    surface.transform.SetParent(skin.transform, false); surface.layer = skin.gameObject.layer;
                    surface.AddComponent<MeshFilter>().sharedMesh = mesh;
                    surface.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                    frozenSkins.Add(skin); skin.enabled = false;
                }
            }
            var camera = new GameObject("Wardrobe QA camera").AddComponent<Camera>();
            camera.enabled = false; camera.cullingMask = 1 << 2; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.06f, .06f, .07f); camera.fieldOfView = 40;
            camera.transform.position = player.transform.position + new Vector3(2.2f, 1.6f, 2.2f);
            camera.transform.LookAt(player.transform.position + Vector3.up * 1.0f);
            var light = new GameObject("Wardrobe QA light").AddComponent<Light>();
            light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(35, -150, 0); light.intensity = 1;
            var target = new RenderTexture(960, 960, 24); var prior = RenderTexture.active;
            var image = new Texture2D(960, 960, TextureFormat.RGB24, false);
            try
            {
                if (snapshotBody)
                {
                    foreach (var other in otherLights) other.cullingMask &= ~(1 << 2);
                    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                    RenderSettings.ambientLight = new Color(.35f, .35f, .35f);
                    light.intensity = .85f;
                }
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 960, 960), 0, 0); image.Apply();
                Directory.CreateDirectory("Logs/Wardrobe"); File.WriteAllBytes("Logs/Wardrobe/" + name + ".png", image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null; RenderTexture.active = prior;
                UnityEngine.Object.Destroy(camera.gameObject); UnityEngine.Object.Destroy(light.gameObject);
                UnityEngine.Object.Destroy(target); UnityEngine.Object.Destroy(image);
                foreach (var skin in frozenSkins) skin.enabled = true;
                foreach (var surface in surfaces) { surface.SetActive(false); UnityEngine.Object.Destroy(surface); }
                foreach (var mesh in meshes) UnityEngine.Object.Destroy(mesh);
                for (int i = 0; i < otherLights.Length; i++) if (otherLights[i] != null) otherLights[i].cullingMask = lightMasks[i];
                RenderSettings.ambientMode = ambientMode; RenderSettings.ambientLight = ambient;
            }
        }
        static void SaveTexture(RenderTexture texture, string name)
        {
            Directory.CreateDirectory("Logs/Wardrobe");
            var prior = RenderTexture.active; RenderTexture.active = texture;
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            try { image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0); image.Apply(); File.WriteAllBytes("Logs/Wardrobe/" + name + ".png", image.EncodeToPNG()); }
            finally { RenderTexture.active = prior; UnityEngine.Object.Destroy(image); }
        }
    }
}
