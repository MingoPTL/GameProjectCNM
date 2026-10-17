using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    public static class DeflectValidation
    {
        const string Pending = "Forest.Deflect.Validation";
        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly Vector3 Origin = new Vector3(1000, 500, 1000);
        static readonly List<GameObject> spawned = new List<GameObject>();
        static double started;
        static int checks, frames;
        static bool prepared;
        static Survivor player;
        static ForestEnemy boss;
        static ForestRound round;
        [InitializeOnLoadMethod]
        static void Hook() { EditorApplication.update += Tick; started = EditorApplication.timeSinceStartup; }
        [MenuItem("Forest Survival/Validate Knife Deflect (Fresh Play Mode)")]
        public static void Run()
        {
            CombatPolishValidation.Run();
            EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
            SessionState.SetBool(Pending, true); started = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
        }
        static void Check(bool value, string message) { if (!value) throw new Exception("DEFLECT: " + message); checks++; }
        static void Set(object target, string field, object value) { target.GetType().GetField(field, Private).SetValue(target, value); }
        static void Tick()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (EditorApplication.timeSinceStartup - started > 180) { Finish(false, "startup timeout"); return; }
            if (!EditorApplication.isPlaying || ForestRound.Active == null || ForestRound.Active.Menu == null || ++frames < 12) return;
            try
            {
                checks = 0; round = ForestRound.Active; player = round.player;
                if (!prepared)
                {
                    var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                    EditorWindow.GetWindow(gameView).Focus();
                    round.Menu.Resume(); round.enabled = player.enabled = round.Menu.enabled = false;
                    prepared = true; return;
                }
                Check(round.IsPlaying && player.CanAct, "gameplay state active; tests drive simulation without native mouse focus");
                Timing();
                FireballValidation.Run();
                player.GetComponent<CharacterController>().enabled = false;
                player.transform.SetPositionAndRotation(Origin, Quaternion.identity); player.gameObject.layer = 31;
                player.GetComponent<CharacterController>().enabled = true;
                player.hasKnife = player.hasGun = player.hasRifle = true;
                Set(player, "yaw", 0f); Set(player, "pitch", 0f);
                var source = new GameObject("Deflect boss"); spawned.Add(source); source.SetActive(false);
                source.layer = 31; source.transform.position = Origin + Vector3.forward * 8;
                boss = source.AddComponent<ForestEnemy>(); boss.enabled = false; source.GetComponent<NavMeshAgent>().enabled = false;
                source.SetActive(true); boss.Initialize(round.NightDirector, CreatureKind.DeerBoss);
                DrawSkip(); Melee(); Projectiles(); Capture();
                Debug.Log("KNIFE_DEFLECT_PASS checks=" + checks + " (timed melee, boss fireball reflection and damage, owner exclusion, walls, misses, pause/switch/heal/stun cancellation, metallic success audio). Captures in Logs/CombatPolish.");
                Finish(true, "all checks passed");
            }
            catch (Exception error) { Debug.LogException(error); Finish(false, error.Message); }
        }
        static void Timing()
        {
            foreach (int fps in new[] { 30, 60, 120 })
            {
                var timing = new KnifeDeflect(); Check(timing.Begin(), "first press accepted");
                Check(!timing.Begin(), "repeated press cannot restart a missed window");
                for (float time = 0; time < .2f; time += 1f / fps) timing.Tick(1f / fps);
                Check(!timing.Active && !timing.Consume(), "window expires at " + fps + " FPS");
                timing.Tick(1); Check(timing.Begin() && timing.Consume(), "timed contact succeeds");
                Check(!timing.Consume() && timing.Count == 1, "one contact per press");
                Check(timing.Begin() && timing.Consume() && timing.Count == 2, "success permits a new press for the next attack");
                timing.Cancel(); timing.Begin(); Check(timing.Consume(true), "first projectile clash");
                int count = timing.Count; timing.Tick(.02f);
                Check(timing.Consume(true) && timing.Count == count && !timing.Consume(), "twin volley shares one clang without melee invulnerability");
                timing.Tick(.03f); Check(!timing.Consume(true), "twin grace expires without extension");
            }
        }
        static void Prepare()
        {
            player.health = 100; player.stamina.Reset();
            Set(player, "stunRemaining", 0f); Set(player, "impactRecoveryUntil", -1f); Set(player, "impactVelocity", Vector3.zero);
            if (player.Healing) player.TickActions(player.HealDuration + 1);
            player.SetInventory(false); player.SetMenuPaused(false);
            player.SelectWeapon(false); player.SelectKnife(); player.TickActions(20);
            Physics.SyncTransforms();
        }
        static void DrawSkip()
        {
            foreach (bool firstPerson in new[] { true, false })
            foreach (float elapsed in new[] { .1f, 3.5f, 7.1f })
            {
                Prepare(); Set(player, "firstPerson", firstPerson); player.Equipment.Tick(1);
                var model = (firstPerson ? player.view.transform.Find("ButterflyKnifeView")
                    : player.transform.Find("ButterflyKnifeWorld")).GetComponent<BurnerModel>();
                Vector3 readyHand = model.transform.InverseTransformPoint(model.RightHand.position);
                Vector3 readyTip = model.transform.InverseTransformPoint(model.BladeTip);
                player.SelectWeapon(false); player.SelectKnife(); player.TickActions(elapsed); player.Equipment.Tick(1);
                player.stamina.TrySpend(player.stamina.Maximum);
                Check(player.SkipKnifeDraw(), "fresh attack press skips early/mid/late draw in either camera even when exhausted");
                Check(!player.KnifeFlourishing && !player.KnifeOpening && player.KnifeEquipped
                    && !player.KnifeAttacking && player.stamina.Current == 0, "skip readies knife without a slash or stamina charge");
                Check((bool)typeof(Survivor).GetField("blockFireUntilRelease", Private).GetValue(player), "skip consumes the click until release");
                for (int i = 0; i < 15; i++)
                {
                    player.Equipment.Tick(1f / 60);
                    Check(Vector3.Distance(readyHand, model.transform.InverseTransformPoint(model.RightHand.position)) < .0001f
                        && Vector3.Distance(readyTip, model.transform.InverseTransformPoint(model.BladeTip)) < .0001f,
                        "skipped rig stays in ready pose without blending back to flourish");
                }
                Check(player.BeginKnifeDeflect(), "skip permits an immediate guard");
            }
            Prepare(); player.SelectWeapon(false); player.SelectKnife();
            player.SetInventory(true); Check(!player.SkipKnifeDraw() && player.KnifeFlourishing, "inventory cannot skip draw");
            player.SetInventory(false);
            player.ReceiveGroundSmash(0, Origin + Vector3.forward, 0, .4f);
            Check(!player.SkipKnifeDraw(), "stunned player cannot skip draw");
            Prepare(); player.SelectKnife();
            Check(!player.SkipKnifeDraw() && player.KnifeStowing, "attack press cannot cancel stow");
            Prepare();
            for (int i = 0; i < 12; i++)
            {
                player.BeginKnifeAttack();
                Check(player.KnifeAttacking && Mathf.Abs(player.stamina.Current - (100 - 8 * (i + 1))) < .001f,
                    "each successful slash spends eight stamina");
                player.BeginKnifeAttack();
                Check(Mathf.Abs(player.stamina.Current - (100 - 8 * (i + 1))) < .001f, "blocked slash does not spend twice");
                player.TickActions(1);
            }
            player.BeginKnifeAttack();
            Check(!player.KnifeAttacking && player.stamina.Current == 4, "insufficient stamina prevents slash without consuming remainder");
        }
        static void Melee()
        {
            Prepare(); Check(player.BeginKnifeDeflect(), "ready knife starts a deflect");
            int count = player.DeflectCount;
            Check(player.ReceiveMeleeImpact(12, Origin + Vector3.forward * 2, 4), "front melee is deflected");
            Check(player.health == 100 && ((Vector3)typeof(Survivor).GetField("impactVelocity", Private).GetValue(player)).sqrMagnitude == 0, "deflect prevents damage and knockback");
            Check(player.DeflectCount == count + 1, "one success feedback event");
            Check(player.BeginKnifeDeflect(), "next deliberate press can deflect a combo");
            Check(player.ReceiveMeleeImpact(12, Origin + Vector3.forward * 2, 4), "second timed combo contact");
            Check(!player.ReceiveMeleeImpact(12, Origin + Vector3.forward * 2, 4) && player.health == 88, "holding after success gives no invulnerability");
            Prepare(); player.BeginKnifeDeflect(); player.TickActions(.19f);
            Check(!player.ReceiveMeleeImpact(12, Origin + Vector3.forward * 2, 4) && player.health == 88, "early press misses after window expires");
            Prepare(); player.BeginKnifeDeflect();
            Check(!player.ReceiveMeleeImpact(12, Origin - Vector3.forward * 2, 4) && player.health == 88, "cannot deflect a rear attack");
            Prepare(); player.BeginKnifeAttack(); Check(!player.BeginKnifeDeflect(), "cannot deflect during a committed slash");
            Prepare(); player.BeginKnifeDeflect(); player.BeginKnifeAttack(); Check(!player.KnifeAttacking, "cannot slash and deflect simultaneously");
            Prepare(); player.BeginKnifeDeflect(); player.SelectWeapon(false);
            Check(!player.TryDeflect(Origin + Vector3.forward), "switching weapon cancels window");
            Prepare(); player.BeginKnifeDeflect(); player.SetInventory(true); player.SetInventory(false);
            Check(!player.TryDeflect(Origin + Vector3.forward), "inventory cannot preserve an armed deflect");
            Prepare(); player.BeginKnifeDeflect(); player.SetMenuPaused(true); player.SetMenuPaused(false);
            Check(!player.TryDeflect(Origin + Vector3.forward), "pause cannot preserve an armed deflect");
            Prepare(); player.BeginKnifeDeflect(); player.health = 50; player.Inventory.TryAdd(SupplyKind.Food, 1); player.UseFood();
            Check(!player.TryDeflect(Origin + Vector3.forward), "healing cancels deflect");
            Prepare(); player.BeginKnifeDeflect(); player.ReceiveGroundSmash(0, Origin + Vector3.forward, 0, .4f);
            Check(player.IsStunned && !player.TryDeflect(Origin + Vector3.forward), "ground smash stays unblockable");
            Check(Resources.Load<AudioClip>("Audio/Weapons/KnifeDeflect") != null, "metallic success sound imported");
        }
        static FireballController Ball(bool behind = false, bool overlap = false)
        {
            var go = new GameObject("Deflect projectile"); spawned.Add(go); go.layer = 31;
            go.transform.position = Origin + Vector3.up * .95f + (overlap ? Vector3.zero : Vector3.forward * (behind ? -4 : 4));
            var ball = go.AddComponent<FireballController>(); ball.enabled = false;
            ball.speed = 100; ball.hitMask = 1 << 31; ball.playerImpactForce = 3; ball.cancelOnOwnerDeath = true;
            ball.respectGamePause = false;
            go.GetComponent<SphereCollider>().radius = .1f;
            ball.Initialize(boss.transform, behind ? Vector3.forward : Vector3.back);
            Physics.SyncTransforms(); return ball;
        }
        static GameObject Wall()
        {
            var wall = new GameObject("Deflect wall"); spawned.Add(wall); wall.layer = 31;
            wall.transform.position = Origin + Vector3.up + Vector3.forward * 2;
            wall.AddComponent<BoxCollider>().size = new Vector3(3, 4, .025f);
            Physics.SyncTransforms(); return wall;
        }
        static void Projectiles()
        {
            Prepare(); player.BeginKnifeDeflect(); var ball = Ball(); float health = boss.Health;
            ball.Tick(.1f);
            Check(ball.Deflected && !ball.Spent && player.health == 100 && boss.Health == health, "incoming boss fireball reflects without damage or explosion");
            int count = player.DeflectCount;
            typeof(FireballController).GetMethod("OnTriggerEnter", Private).Invoke(ball, new object[] { player.GetComponent<Collider>() });
            Check(!ball.Spent && player.DeflectCount == count, "trigger callback cannot double deflect or hit the defender");
            ball.Tick(.1f);
            Check(ball.Spent && Mathf.Abs(boss.Health - (health - 105)) < .001f && player.health == 100, "reflected fireball damages the original boss once at triple damage");
            ball.Tick(.1f); Check(Mathf.Abs(boss.Health - (health - 105)) < .001f, "spent fireball cannot damage twice");

            Prepare(); player.BeginKnifeDeflect(); var first = Ball(); var second = Ball(); count = player.DeflectCount;
            first.Tick(.1f); second.Tick(.1f);
            Check(first.Deflected && second.Deflected && player.health == 100 && player.DeflectCount == count + 1, "twin boss fireballs share one timed clash and one clang");
            first.Cancel(); second.Cancel();

            Prepare(); player.BeginKnifeDeflect(); ball = Ball(overlap: true); ball.Tick(.02f);
            Check(ball.Deflected && player.health == 100, "spawn overlap follows the same deflect path");
            ball.Tick(.02f); Check(!ball.Spent && player.health == 100, "reflected ball escapes the defender collider safely");
            ball.Cancel();

            Prepare(); player.BeginKnifeDeflect(); ball = Ball(); ball.Tick(.1f); health = boss.Health;
            var wall = Wall(); ball.Tick(.1f);
            Check(ball.Spent && boss.Health == health, "wall blocks the reflected return path");
            UnityEngine.Object.DestroyImmediate(wall); Physics.SyncTransforms();
            Prepare(); player.BeginKnifeDeflect(); wall = Wall(); count = player.DeflectCount; ball = Ball(); ball.Tick(.1f);
            Check(ball.Spent && !ball.Deflected && player.DeflectCount == count && player.health == 100, "incoming wall collision cannot award a deflect");
            UnityEngine.Object.DestroyImmediate(wall); Physics.SyncTransforms();

            Prepare(); player.BeginKnifeDeflect(); player.TickActions(.19f); ball = Ball(); ball.Tick(.1f);
            Check(ball.Spent && !ball.Deflected && player.health == 65, "late fireball hits for ordinary damage");
            Prepare(); player.BeginKnifeDeflect(); ball = Ball(behind: true); ball.Tick(.1f);
            Check(ball.Spent && !ball.Deflected && player.health == 65, "rear fireball is not deflected");
            Prepare(); player.BeginKnifeDeflect(); ball = Ball(); ball.respectGamePause = true; player.SetInventory(true); Vector3 start = ball.transform.position;
            ball.Tick(.1f); Check(ball.transform.position == start && !ball.Deflected, "paused projectile cannot contact a frozen guard");
            player.SetInventory(false); ball.respectGamePause = false; ball.Tick(.1f);
            Check(ball.Spent && !ball.Deflected && player.health == 65, "resume requires a fresh timed press");
        }
        static void Capture()
        {
            Prepare(); Set(player, "firstPerson", true);
            typeof(Survivor).GetMethod("SetBodyVisible", Private).Invoke(player, new object[] { false });
            var camera = player.view; camera.enabled = false; camera.nearClipPlane = .025f;
            camera.transform.SetPositionAndRotation(Origin + Vector3.up * 1.65f, Quaternion.identity);
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.05f, .06f, .08f);
            RenderSettings.fog = false; RenderSettings.ambientLight = new Color(.5f, .5f, .5f);
            var light = new GameObject("Deflect capture light"); spawned.Add(light);
            light.AddComponent<Light>().type = LightType.Directional; light.transform.rotation = Quaternion.Euler(35, -40, 0);
            var impact = player.GetComponentInChildren<DeflectImpactEffect>(); impact.GetComponent<ParticleSystem>().Clear(); impact.Tick(1);
            player.Equipment.Tick(1); CombatPolishValidation.Save(camera, "knife-ready");
            var knife = camera.transform.Find("ButterflyKnifeView").GetComponent<BurnerModel>();
            player.BeginKnifeDeflect(); player.TickActions(.055f); player.Equipment.Tick(.055f);
            Vector3 bladeOnScreen = camera.WorldToViewportPoint(knife.BladeTip);
            Check(bladeOnScreen.z > camera.nearClipPlane && bladeOnScreen.x > .1f && bladeOnScreen.x < .9f
                && bladeOnScreen.y > .1f && bladeOnScreen.y < .95f, "deflect blade remains visible in front of the camera");
            CombatPolishValidation.Save(camera, "knife-deflect-pose");
            player.ReceiveMeleeImpact(12, Origin + Vector3.forward, 3);
            player.Equipment.Tick(0);
            Check(Vector3.Distance(impact.transform.position, knife.BladeTip) < .0001f, "success sparks attach to the actual blade tip");
            impact.GetComponent<ParticleSystem>().Simulate(.02f, false, false, false); impact.Tick(.02f);
            CombatPolishValidation.Save(camera, "knife-deflect-success");
        }
        static void Finish(bool success, string message)
        {
            SessionState.SetBool(Pending, false);
            Debug.Log((success ? "DEFLECT_RUNNER_PASS: " : "DEFLECT_RUNNER_FAIL: ") + message);
            foreach (var go in spawned) if (go != null) UnityEngine.Object.DestroyImmediate(go);
            spawned.Clear();
            if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
            else EditorApplication.isPlaying = false;
        }
    }
}
