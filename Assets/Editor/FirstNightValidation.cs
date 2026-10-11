using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    // Play Mode integration checks against the actual generated forest. Run on a fresh play session.
    public static class FirstNightValidation
    {
        static int checks;
        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("NIGHT1 FAIL: " + message);
            checks++;
        }
        static void Set(object target, string field, object value) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);

        [MenuItem("Forest Survival/Validate Night 1/Flow to Boss (Play Mode)")]
        public static void FlowToBoss()
        {
            ForestRound round = ForestRound.Active;
            if (!Application.isPlaying || round == null) throw new Exception("Start ForestPrototype in Play Mode first.");
            FirstNightDirector night = round.NightDirector;
            Check(night.CurrentPhase == FirstNightDirector.Phase.Day, "fresh day");
            checks = 1;
            round.Menu.Resume();
            round.enabled = false; round.player.enabled = false; round.Menu.enabled = false;
            Time.timeScale = 0;
            Check(night.Navigation.Ready, "runtime NavMesh ready");
            Check(night.AliveCount == 0, "no enemies during day");
            var originalPosition = round.player.transform.position;
            var controller = round.player.GetComponent<CharacterController>(); controller.enabled = false;
            Vector3[] locations = { new Vector3(0, 0, -3), new Vector3(35, 0, -25), new Vector3(-48, 0, 30) };
            foreach (Vector3 location in locations)
            {
                Vector3 sample = new Vector3(location.x, round.Landscape.Height(location.x, location.z), location.z);
                Check(NavMesh.SamplePosition(sample, out NavMeshHit onMesh, 6, NavMesh.AllAreas), "player sample on NavMesh");
                round.player.transform.position = onMesh.position;
                round.player.view.transform.position = onMesh.position + Vector3.up * 1.65f;
                for (int i = 0; i < 12; i++)
                {
                    Check(night.Navigation.TrySpawn(round, night.Config, out Vector3 spawn), "reachable spawn at " + location);
                    Check(Vector3.Distance(spawn, onMesh.position) >= night.Config.minSpawnDistance, "spawn distance");
                    var path = new NavMeshPath();
                    Check(NavMesh.CalculatePath(spawn, onMesh.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, "complete path from spawn");
                }
            }
            round.player.transform.position = originalPosition; controller.enabled = true;
            round.player.view.transform.position = originalPosition + Vector3.up * 1.65f;
            round.Cabin.Progress.PickKey(); round.Cabin.Progress.Unlock(); round.Cabin.Progress.TakeFragment();
            int lootBefore = LootItem.Items.Count;
            round.WinWithFragment();
            Check(!round.finished && night.CurrentPhase == FirstNightDirector.Phase.Day, "fragment no longer skips boss");
            Check(LootItem.Items.Count > lootBefore, "cabin grants supplies");
            int rewarded = LootItem.Items.Count; round.WinWithFragment();
            Check(LootItem.Items.Count == rewarded, "cabin rewards only once");
            night.Tick(round.daySeconds);
            Check(night.CurrentPhase == FirstNightDirector.Phase.Waves && night.WaveNumber == 1, "day transitions into wave 1");
            night.Tick(10000);
            Check(!round.finished, "elapsed night timer cannot win");
            for (int guard = 0; guard < 150 && night.CurrentPhase == FirstNightDirector.Phase.Waves; guard++)
            {
                night.Tick(10);
                Check(night.AliveCount <= night.Config.maxAlive, "alive cap");
                if (night.AliveCount == 0) continue;
                var enemies = new List<ForestEnemy>(night.Enemies);
                foreach (ForestEnemy enemy in enemies)
                {
                    enemy.enabled = false;
                    Check(enemy.GetComponent<NavMeshAgent>().isOnNavMesh, "enemy agent placed on mesh");
                    Check(!enemy.IsBoss, "ordinary waves contain no boss");
                    enemy.TakeHit(); enemy.TakeHit();
                    Check(enemy.Health == 25, "wood zombie survives two shots");
                    enemy.TakeHit(); enemy.TakeHit();
                    Check(enemy.Health == 0, "third shot kills, repeated damage ignored");
                }
            }
            Check(night.Kills == 18, "exactly 18 ordinary enemies killed");
            Check(night.CurrentPhase == FirstNightDirector.Phase.Boss, "boss only after all waves cleared");
            for (int i = 0; i < 15 && night.Boss == null; i++) night.Tick(3);
            Check(night.Boss != null && night.Boss.IsBoss, "hunter spawned");
            night.Boss.enabled = false;
            Check(night.Boss.Health == night.Config.hunterHealth && night.AliveCount == 1, "one full-health boss");
            night.Tick(10000);
            Check(night.AliveCount == 1 && !round.finished, "boss cannot be skipped or duplicated by timer");
            Debug.Log("NIGHT1_FLOW_TO_BOSS_PASS checks=" + checks + " kills=" + night.Kills);
        }

        [MenuItem("Forest Survival/Validate Night 1/Boss and Victory (Play Mode)")]
        public static void BossAndVictory()
        {
            ForestRound round = ForestRound.Active;
            FirstNightDirector night = round.NightDirector;
            ForestEnemy boss = night.Boss;
            Check(boss != null && night.CurrentPhase == FirstNightDirector.Phase.Boss, "boss test setup");
            var playerController = round.player.GetComponent<CharacterController>(); playerController.enabled = false;
            var agent = boss.GetComponent<NavMeshAgent>();
            // Opposite sides of the cabin's solid side wall: neither melee nor dash may damage through it.
            Vector3 outer = new Vector3(6, round.Landscape.Height(6, 5), 5);
            Check(NavMesh.SamplePosition(outer, out NavMeshHit point, 3, NavMesh.AllAreas) && agent.Warp(point.position), "boss by cabin wall");
            round.player.transform.position = new Vector3(2, round.Landscape.Height(2, 5) + .2f, 5);
            Physics.SyncTransforms();
            Check(!(bool)Call(boss, "HasSight"), "cabin wall blocks enemy line of sight");
            Set(boss, "dashDirection", Vector3.left);
            Set(boss, "stateRemaining", .85f);
            Call(boss, "ChangeState", ForestEnemy.State.Dash, .85f);
            float hp = round.player.health;
            Call(boss, "Dash", .4f);
            Check(boss.CurrentState == ForestEnemy.State.Stunned, "dash collision causes stun");
            Check(round.player.health == hp, "dash cannot hit through cabin wall");
            Check(agent.nextPosition.x >= 4.3f, "dash stays outside cabin wall");
            Check((float)typeof(ForestEnemy).GetField("stateRemaining", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(boss) == night.Config.wallStun, "two-second wall stun");
            // Flat clearing in front of the cabin, with the player within a single swept dash step.
            Vector3 clear = new Vector3(0, round.Landscape.Height(0, -7), -7);
            Check(NavMesh.SamplePosition(clear, out point, 2, NavMesh.AllAreas) && agent.Warp(point.position), "boss in clearing");
            round.player.transform.position = point.position + Vector3.forward * .8f;
            Physics.SyncTransforms();
            Ray headShot = new Ray(point.position + new Vector3(0, 2.4f, 3), Vector3.back);
            Check(Physics.Raycast(headShot, out RaycastHit headHit, 4, ~(1 << 2), QueryTriggerInteraction.Ignore) &&
                headHit.collider.GetComponentInParent<IDamageable>() == boss, "hitscan reaches the tall boss head hitbox");
            Set(boss, "dashDirection", Vector3.forward); Set(boss, "dashHit", false);
            Call(boss, "ChangeState", ForestEnemy.State.Dash, .85f);
            Call(boss, "Dash", .1f);
            Check(round.player.health == hp - night.Config.dashDamage, "dash causes configured damage");
            Call(boss, "Dash", .02f);
            Check(round.player.health == hp - night.Config.dashDamage, "one damage event per dash");
            round.player.transform.position = new Vector3(0, round.Landscape.Height(0, -3) + .1f, -3);
            playerController.enabled = true;
            boss.TakeDamage(25, boss.transform.position);
            Check(boss.Health == night.Config.hunterHealth - 25, "boss damage and health bar fraction");
            boss.TakeDamage(10000, boss.transform.position);
            Check(night.CurrentPhase == FirstNightDirector.Phase.Dawn && !round.finished, "boss defeat enters dawn");
            night.Tick(4);
            Check(!round.finished, "dawn transition remains visible");
            night.Tick(1.1f);
            Check(round.finished && night.CurrentPhase == FirstNightDirector.Phase.Complete, "victory after dawn");
            Check(night.Kills == 19 && night.AliveCount == 0, "all kills registered once");
            Debug.Log("NIGHT1_ALL_PASS checks=" + checks + " kills=" + night.Kills);
            round.Menu.enabled = true;
        }

        [MenuItem("Forest Survival/Validate Night 1/Defeat (Fresh Play Mode)")]
        public static void Defeat()
        {
            ForestRound round = ForestRound.Active;
            Check(!round.finished && round.player.health == 100, "fresh defeat setup");
            round.player.Damage(100);
            Check(round.player.health == 0 && !round.finished && round.NightDirector.CurrentPhase == FirstNightDirector.Phase.Defeat, "lethal damage means defeat, never victory");
            round.NightDirector.Tick(10000);
            Check(round.NightDirector.CurrentPhase == FirstNightDirector.Phase.Defeat, "dead player cannot advance night");
            Debug.Log("NIGHT1_DEFEAT_PASS");
        }
    }
}
