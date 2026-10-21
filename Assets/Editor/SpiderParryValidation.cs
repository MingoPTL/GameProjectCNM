using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    public static class SpiderParryValidation
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly Vector3 Origin = new Vector3(1200, 500, 1200);
        static readonly List<GameObject> owned = new List<GameObject>();
        static Survivor player;
        static SpiderBossCombat boss;
        static BossAcidRain rain;
        static int checks;
        static void Check(bool ok, string reason)
        { if (!ok) throw new Exception("SPIDER_PARRY: " + reason); checks++; }
        static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
        static void Move(Vector3 position)
        {
            var motor = player.GetComponent<CharacterController>();
            motor.enabled = false; player.transform.position = position; motor.enabled = true;
            Physics.SyncTransforms();
        }
        static void Prepare(float yaw = 0)
        {
            player.health = 100; player.PracticeInvulnerable = false;
            player.hasGun = player.hasKnife = true; player.stamina.Reset();
            Set(player, "yaw", yaw); Set(player, "pitch", 0f);
            Set(player, "stunRemaining", 0f); Set(player, "impactVelocity", Vector3.zero);
            player.SelectWeapon(false); player.SelectKnife(); player.TickActions(30);
            ((KnifeDeflect)typeof(Survivor).GetField("deflect", Private).GetValue(player)).Cancel();
            Move(Origin);
        }
        static void Guard() => Check(player.BeginKnifeDeflect(), "ready knife opens the normal parry window");
        static void Layers(GameObject go)
        { foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31; }
        static GameObject Box(string name, Vector3 position, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); owned.Add(go);
            go.name = name; go.layer = 31; go.transform.position = position; go.transform.localScale = size;
            Physics.SyncTransforms(); return go;
        }
        static ToxicBallController Ball(bool rear = false)
        {
            var ball = UnityEngine.Object.Instantiate(Resources.Load<ToxicBallController>("ToxicBall/ToxicBall"),
                Origin + Vector3.up * .95f + Vector3.forward * (rear ? -4 : 4), Quaternion.identity);
            owned.Add(ball.gameObject); Layers(ball.gameObject); ball.enabled = false;
            ball.speed = 100; ball.airDrag = ball.gravityScale = 0;
            ball.hitMask = ball.groundMask = 1 << 31;
            ball.Initialize(boss.transform, rear ? Vector3.forward : Vector3.back);
            Physics.SyncTransforms(); return ball;
        }
        static AcidRaindrop Drop(float offset = 0)
        {
            rain.enabled = true;
            Check(AcidPool.TryGround(Origin + Vector3.right * offset + Vector3.up * .5f, 1, 1 << 31, out var ground), "rain test floor exists");
            var go = new GameObject("Parry rain fixture"); owned.Add(go); go.layer = 31;
            go.transform.position = rain.LaunchPosition;
            var drop = go.AddComponent<AcidRaindrop>(); drop.enabled = false;
            drop.Launch(rain, ground, 1.15f, 18, 28);
            drop.Tick(1.65f); Check(drop.Falling && !drop.Spent && !drop.Deflected, "rain approaches the player before the guard press");
            return drop;
        }
        [MenuItem("Forest Survival/Spider Boss/Validate Projectile Parry (Play Mode)")]
        public static void Run()
        {
            var arena = UnityEngine.Object.FindFirstObjectByType<SpiderBossArena>();
            Check(Application.isPlaying && arena != null, "open SpiderBossArena in Play Mode");
            var round = arena.Round; round.Menu.Resume(); player = round.player;
            var oldPosition = player.transform.position; float oldHealth = player.health;
            int oldLayer = player.gameObject.layer;
            bool oldEnabled = player.enabled, oldGod = player.PracticeInvulnerable, oldRifle = player.RifleSelected;
            bool oldGun = player.hasGun, oldKnife = player.hasKnife;
            checks = 0;
            try
            {
                player.enabled = false; player.gameObject.layer = 31;
                Box("Parry floor", Origin + Vector3.down * .1f + Vector3.forward * 4, new Vector3(30, .2f, 30));
                boss = UnityEngine.Object.Instantiate(Resources.Load<SpiderBossCombat>("SpiderBoss/BossNhenCombat"), arena.Boss.transform.position, Quaternion.identity);
                owned.Add(boss.gameObject); boss.enabled = false;
                boss.GetComponent<NavMeshAgent>().enabled = false;
                boss.transform.position = Origin + Vector3.forward * 8; Layers(boss.gameObject); boss.Initialize(round);
                rain = boss.acidRain; rain.groundMask = rain.targetMask = 1 << 31;
                var extra = new GameObject("Extra defender hitbox"); owned.Add(extra); extra.layer = 31;
                extra.transform.SetParent(player.transform, false); extra.transform.localPosition = Vector3.up * .9f;
                extra.AddComponent<SphereCollider>().radius = .4f;
                Toxic(); Rain(); DeerCompatibility();
                Debug.Log("SPIDER_PARRY_PASS checks=" + checks + " toxic=54 rain=66; timing/facing; owner transfer; duplicate contacts; walls/roof; pause; charge; caster cancel; no poison pool; deer compatibility");
            }
            finally
            {
                foreach (var go in owned) if (go != null) UnityEngine.Object.DestroyImmediate(go);
                owned.Clear();
                foreach (var pool in UnityEngine.Object.FindObjectsByType<AcidPool>(FindObjectsSortMode.None))
                    if ((pool.transform.position - Origin).sqrMagnitude < 10000) UnityEngine.Object.DestroyImmediate(pool.gameObject);
                foreach (var effect in UnityEngine.Object.FindObjectsByType<ToxicEffectLifetime>(FindObjectsSortMode.None))
                    if ((effect.transform.position - Origin).sqrMagnitude < 10000) UnityEngine.Object.DestroyImmediate(effect.gameObject);
                foreach (var trail in UnityEngine.Object.FindObjectsByType<AcidRainTrailLifetime>(FindObjectsSortMode.None))
                    if ((trail.transform.position - Origin).sqrMagnitude < 10000) UnityEngine.Object.DestroyImmediate(trail.gameObject);
                player.SelectWeapon(oldRifle); player.hasGun = oldGun; player.hasKnife = oldKnife;
                player.health = oldHealth; player.PracticeInvulnerable = oldGod; player.gameObject.layer = oldLayer;
                Set(player, "impactVelocity", Vector3.zero); player.GetComponent<SurvivorHitFeedback>()?.Clear();
                Move(oldPosition); player.enabled = oldEnabled;
            }
        }
        static void Toxic()
        {
            Prepare(); Guard(); float hp = boss.Health; int count = player.DeflectCount;
            var ball = Ball(); ball.Tick(.1f);
            Check(ball.Deflected && !ball.Spent && player.health == 100 && ball.SpawnedPool == null, "toxic contact reflects without damage or pool");
            Check(ball.Velocity.z > 0 && player.DeflectCount == count + 1, "return velocity survives the collision timestep and awards one clash");
            typeof(ToxicBallController).GetMethod("OnTriggerEnter", Private).Invoke(ball, new object[] { player.GetComponent<CharacterController>() });
            Check(!ball.Spent && player.DeflectCount == count + 1, "duplicate trigger cannot hit or parry the defender again");
            ball.Tick(.1f);
            Check(ball.Spent && Mathf.Abs(boss.Health - (hp - 54)) < .001f && ball.SpawnedPool == null, "toxic returns to its caster for triple damage without poison pool");
            ball.Tick(1); Check(Mathf.Abs(boss.Health - (hp - 54)) < .001f, "reflected toxic cannot damage twice");

            Prepare(); Guard(); ball = Ball(); ball.Tick(.1f); hp = boss.Health;
            var wall = Box("Return wall", Origin + new Vector3(0, 2, 2), new Vector3(4, 4, .05f));
            ball.Tick(.1f); Check(ball.Spent && boss.Health == hp && ball.SpawnedPool == null, "wall blocks reflected toxic without creating a hostile pool");
            UnityEngine.Object.DestroyImmediate(wall);
            Prepare(); Guard(); wall = Box("Incoming wall", Origin + new Vector3(0, 2, 2), new Vector3(4, 4, .05f));
            ball = Ball(); count = player.DeflectCount; ball.Tick(.1f);
            Check(ball.Spent && !ball.Deflected && player.health == 100 && player.DeflectCount == count, "incoming wall cannot award a toxic parry");
            UnityEngine.Object.DestroyImmediate(wall);

            Prepare(); Guard(); player.TickActions(.19f); ball = Ball(); ball.Tick(.1f);
            Check(ball.Spent && !ball.Deflected && player.health == 82 && ball.SpawnedPool != null, "expired toxic parry still deals normal damage and poison");
            Prepare(); Guard(); ball = Ball(true); ball.Tick(.1f);
            Check(ball.Spent && !ball.Deflected && player.health == 82, "rear toxic is not parried");
            Prepare(); Guard(); ball = Ball(); ball.BeginCharge(boss.transform); count = player.DeflectCount; ball.Tick(.1f);
            Check(ball.IsCharging && !ball.Deflected && player.DeflectCount == count, "held charge cannot be parried");
            UnityEngine.Object.DestroyImmediate(ball.gameObject);
            Prepare(); Guard(); ball = Ball(); player.SetInventory(true); var before = ball.transform.position;
            ball.Tick(.1f); Check(ball.transform.position == before && !ball.Deflected, "inventory freezes toxic before contact");
            player.SetInventory(false); ball.Tick(.1f);
            Check(!ball.Deflected && ball.Spent && player.health == 82, "resume requires a fresh toxic parry press");
        }
        static void Rain()
        {
            Prepare(); var drop = Drop(); Guard(); float hp = boss.Health; int count = player.DeflectCount;
            drop.Tick(.1f);
            Check(drop.Deflected && !drop.Spent && drop.Warning == null && drop.SpawnedPool == null && player.health == 100, "rain reflects at player contact and removes warning without explosion");
            Check(drop.Velocity.z > 0 && player.DeflectCount == count + 1, "vertical rain uses the caster bearing for the front guard");
            rain.Cancel(); rain.enabled = false; drop.Tick(.5f);
            Check(drop.Spent && drop.ImpactCount == 1 && Mathf.Abs(boss.Health - (hp - 66)) < .001f, "reflected rain survives caster cancel/disable and hits once for triple damage");
            Check(drop.SpawnedPool == null && player.health == 100, "returned rain does not poison the defender");
            drop.Tick(1); Check(Mathf.Abs(boss.Health - (hp - 66)) < .001f, "spent rain cannot damage twice");

            Prepare(); drop = Drop(); Guard(); drop.Tick(.1f); hp = boss.Health;
            var wall = Box("Rain return wall", Origin + new Vector3(0, 2, 3), new Vector3(4, 4, .05f));
            drop.Tick(.5f); Check(drop.Spent && boss.Health == hp && drop.SpawnedPool == null, "wall blocks reflected rain");
            UnityEngine.Object.DestroyImmediate(wall);
            Prepare(); drop = Drop(); Guard(); player.TickActions(.19f); drop.Tick(.3f);
            Check(drop.Spent && !drop.Deflected && player.health == 78 && drop.SpawnedPool != null, "expired rain guard keeps normal explosion and pool");
            Prepare(180); drop = Drop(); Guard(); drop.Tick(.3f);
            Check(!drop.Deflected && player.health == 78, "rain cannot be parried while facing away from its caster");

            Prepare(); drop = Drop(); Guard(); count = player.DeflectCount;
            var roof = Box("Rain interception roof", Origin + Vector3.up * 2.6f, new Vector3(5, .1f, 5));
            drop.Tick(.3f);
            Check(drop.Spent && !drop.Deflected && player.health == 100 && player.DeflectCount == count, "roof intercepts before parry and protects player below");
            UnityEngine.Object.DestroyImmediate(roof);
            Prepare(); drop = Drop(4); Guard(); count = player.DeflectCount; drop.Tick(.3f);
            Check(!drop.Deflected && player.health == 100 && player.DeflectCount == count, "missed rain cannot consume a guard");

            Prepare(); drop = Drop(); Guard(); var ball = Ball(); count = player.DeflectCount;
            ball.Tick(.1f); drop.Tick(.1f);
            Check(ball.Deflected && drop.Deflected && player.DeflectCount == count + 1, "near-simultaneous spider projectiles share the existing one-clash grace");
        }
        static void DeerCompatibility()
        {
            Prepare(); Guard(); float hp = boss.Health;
            var go = new GameObject("Existing fireball compatibility"); owned.Add(go); go.layer = 31;
            go.transform.position = Origin + Vector3.up * .95f + Vector3.forward * 4;
            var fireball = go.AddComponent<FireballController>(); fireball.enabled = false;
            fireball.speed = 100; fireball.damage = 18; fireball.hitMask = 1 << 31;
            go.GetComponent<SphereCollider>().radius = .1f;
            fireball.Initialize(boss.transform, Vector3.back); Physics.SyncTransforms();
            fireball.Tick(.1f); Check(fireball.Deflected && player.health == 100, "existing deer-style fireball still parries");
            fireball.Tick(.1f); Check(fireball.Spent && Mathf.Abs(boss.Health - (hp - 54)) < .001f, "existing fireball keeps triple return damage");
        }
    }
}
