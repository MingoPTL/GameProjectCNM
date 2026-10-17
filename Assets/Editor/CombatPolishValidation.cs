using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class CombatPolishValidation
    {
        static int checks;
        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static void Check(bool value, string message) { if (!value) throw new Exception(message); checks++; }

        [MenuItem("Forest Survival/Validate Combat Polish")]
        public static void Run()
        {
            BurnerPackValidation.Run();
            checks = 0;
            Scene scene = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Combat polish validation"); SceneManager.MoveGameObjectToScene(root, scene);
            var previous = ForestRound.Active; var random = UnityEngine.Random.state;
            Color ambient = RenderSettings.ambientLight; bool fog = RenderSettings.fog;
            try
            {
                var context = new GameObject("Context"); context.transform.SetParent(root.transform); context.SetActive(false);
                ForestRound.Active = context.AddComponent<ForestRound>();
                var actor = new GameObject("Actor"); actor.transform.SetParent(root.transform);
                var player = actor.AddComponent<Survivor>(); ForestRound.Active.player = player;
                player.hasGun = player.hasRifle = player.hasKnife = true;
                var cameraObject = new GameObject("Camera"); cameraObject.transform.SetParent(root.transform);
                var camera = cameraObject.AddComponent<Camera>(); player.view = camera;
                camera.enabled = false; camera.scene = scene; camera.nearClipPlane = .025f; camera.fieldOfView = 70;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.05f, .06f, .08f);
                camera.transform.position = Vector3.up * 1.65f;
                var body = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Characters/Survivor"), actor.transform);
                player.SetBody(body);
                player.flashlight = new GameObject("Lamp").AddComponent<Light>(); player.flashlight.transform.SetParent(actor.transform);
                player.flashlight.enabled = false;
                player.Equipment = actor.AddComponent<SurvivorEquipment>(); player.Equipment.Initialize(player, body);
                var light = new GameObject("Key light").AddComponent<Light>(); light.transform.SetParent(root.transform);
                light.type = LightType.Directional; light.intensity = 1; light.transform.rotation = Quaternion.Euler(35, -40, 0);
                RenderSettings.ambientLight = new Color(.5f, .5f, .5f); RenderSettings.fog = false;
                foreach (var renderer in body.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
                UnityEngine.Random.InitState(1710);

                foreach (int fps in new[] { 30, 60, 120 })
                {
                    typeof(Survivor).GetField("firstPerson", Private).SetValue(player, true);
                    player.SelectWeapon(false);
                    for (int i = 0; i < fps; i++) player.Equipment.Tick(1f / fps);
                    var pistol = camera.transform.Find("BerettaView").GetComponent<BurnerModel>();
                    Vector3 right = pistol.RightHand.position, left = pistol.LeftHand.position;
                    float next = 0, maximum = 0;
                    for (int i = 0; i < fps * 3; i++)
                    {
                        float elapsed = i / (float)fps;
                        if (elapsed + .00001f >= next) { player.Equipment.OnShot(); next += .22f; }
                        player.Equipment.Tick(1f / fps);
                        maximum = Mathf.Max(maximum, Vector3.Distance(right, pistol.RightHand.position), Vector3.Distance(left, pistol.LeftHand.position));
                        Check(maximum < .08f, "pistol hands must stay on the grip during repeated fire at " + fps + " FPS");
                    }
                    Debug.Log("PISTOL_RECOIL fps=" + fps + " maxHandTravel=" + maximum);
                    Check(BurnerModel.ShotDuration(pistol.Data) < .22f, "pistol recoil must finish within firing cadence");
                }

                var effect = actor.GetComponentInChildren<MuzzleFlashEffect>();
                Check(effect.GetComponentsInChildren<ParticleSystem>().Length == 1, "muzzle effect has sparks without smoke");
                foreach (bool rifle in new[] { false, true })
                foreach (bool fps in new[] { true, false })
                {
                    typeof(Survivor).GetField("firstPerson", Private).SetValue(player, fps);
                    player.SelectWeapon(rifle);
                    for (int i = 0; i < 60; i++) player.Equipment.Tick(1f / 60);
                    player.Equipment.OnShot();
                    for (int i = 0; i < 3; i++)
                    {
                        camera.transform.rotation = Quaternion.Euler(-10 + i * 5, i * 12, 0);
                        camera.transform.position += Vector3.right * .02f;
                        player.Equipment.Tick(1f / 120);
                        string key = rifle ? "AKM" : "Beretta";
                        var model = (fps ? camera.transform.Find(key + "View") : actor.transform.Find(key + "World")).GetComponent<BurnerModel>();
                        Check(Vector3.Distance(effect.transform.position, model.Muzzle.position) < .00001f, "flash must follow this frame's animated muzzle in FPS and TPS");
                        Check(Vector3.Dot(effect.transform.forward, model.MuzzleForward) > .9999f, "flash axis must follow the animated barrel");
                    }
                    Check(effect.transform.Find("MuzzleLight").GetComponent<Light>().enabled, "shot enables muzzle light");
                    // The effect owns its expiry, even when player equipment stops ticking.
                    effect.Tick(.05f);
                    Check(!effect.transform.Find("FlameBurst").gameObject.activeSelf && !effect.transform.Find("MuzzleLight").GetComponent<Light>().enabled, "flash expires without a player tick");
                }

                camera.transform.SetPositionAndRotation(Vector3.up * 1.65f, Quaternion.identity);
                typeof(Survivor).GetField("firstPerson", Private).SetValue(player, true);
                var sparks = effect.GetComponent<ParticleSystem>(); sparks.Clear();
                player.SelectWeapon(false); player.Equipment.Tick(1); Save(camera, "pistol-idle");
                player.Equipment.OnShot();
                player.Equipment.Tick(1f / 60); effect.Tick(1f / 60); sparks.Simulate(1f / 60, false, false, false);
                Save(camera, "pistol-recoil-and-fire");
                player.Equipment.Tick(.21f); effect.Tick(.21f); sparks.Simulate(.21f, false, false, false);
                Save(camera, "pistol-return");
                ValidateKnife(player);
                Debug.Log("COMBAT_POLISH_PASS checks=" + checks + " (pistol grip at 30/60/120 FPS, muzzle alignment in FPS/TPS, flash expiry, faster knife timing and one hit per swing). Captures: Logs/CombatPolish.");
            }
            finally
            {
                ForestRound.Active = previous; UnityEngine.Random.state = random;
                RenderSettings.ambientLight = ambient; RenderSettings.fog = fog;
                UnityEngine.Object.DestroyImmediate(root); EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static void ValidateKnife(Survivor player)
        {
            player.SelectKnife();
            var data = BurnerModel.GetDefinition("ButterflyKnife");
            float draw = BurnerModel.Duration(data, data.draw) / 2f;
            player.TickActions(draw - .001f); Check(player.KnifeFlourishing, "draw cannot end early");
            player.TickActions(.002f); Check(!player.KnifeFlourishing && player.KnifeEquipped, "draw completes at double speed");
            var pending = typeof(Survivor).GetField("pendingKnifeHit", Private);
            for (int variant = 0; variant < 2; variant++)
            {
                player.stamina.Reset(); player.BeginKnifeAttack();
                Check(player.KnifeAttackVariant == variant && player.KnifeAttacking, "both knife attacks start");
                Check(Mathf.Abs(player.KnifeDuration - (variant == 0 ? .68f : .52f)) < .00001f, "both swings play at double speed");
                pending.SetValue(player, false);
                float hitTime = player.KnifeDuration * player.KnifeHitProgress;
                player.TickActions(hitTime - .001f); Check(!(bool)pending.GetValue(player), "no damage before accelerated strike frame");
                player.TickActions(.002f); Check((bool)pending.GetValue(player), "damage crosses accelerated strike frame");
                pending.SetValue(player, false);
                player.TickActions(player.KnifeDuration - hitTime);
                Check(!player.KnifeAttacking && !(bool)pending.GetValue(player), "swing finishes without a duplicate hit");
                player.BeginKnifeAttack(); Check(!player.KnifeAttacking, "knife retains its scaled recovery");
                player.TickActions(.05f);
            }
            player.SelectKnife();
            float stow = BurnerModel.Duration(data, data.holster) / 2f;
            player.TickActions(stow - .001f); Check(player.KnifeEquipped && player.KnifeStowing, "stow retains the rig until completion");
            player.TickActions(.002f); Check(!player.KnifeEquipped && !player.KnifeStowing, "stow completes at double speed");
        }

        internal static void Save(Camera camera, string name)
        {
            var skins = camera.GetComponentsInChildren<SkinnedMeshRenderer>();
            var snapshots = new System.Collections.Generic.List<GameObject>();
            foreach (var skin in skins)
            {
                if (!skin.enabled) continue;
                var mesh = new Mesh(); skin.BakeMesh(mesh);
                var snapshot = new GameObject("Snapshot"); snapshot.transform.SetParent(skin.transform, false);
                snapshot.AddComponent<MeshFilter>().sharedMesh = mesh; snapshot.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                snapshots.Add(snapshot); skin.enabled = false;
            }
            var target = new RenderTexture(960, 540, 24); var previous = RenderTexture.active;
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); image.Apply();
            Directory.CreateDirectory("Logs/CombatPolish"); File.WriteAllBytes("Logs/CombatPolish/" + name + ".png", image.EncodeToPNG());
            RenderTexture.active = previous; camera.targetTexture = null; target.Release();
            UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image);
            foreach (var snapshot in snapshots) { UnityEngine.Object.DestroyImmediate(snapshot.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.DestroyImmediate(snapshot); }
            foreach (var skin in skins) skin.enabled = true;
        }
    }
}
