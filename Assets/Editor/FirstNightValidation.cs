using System;
using System.Collections.Generic;
using System.Linq;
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

        public static void NightShortcut(bool fromDay)
        {
            var round = ForestRound.Active;
            var night = round.NightDirector;
            var player = round.player;
            checks = 0; round.Menu.Resume();
            round.enabled = player.enabled = round.Menu.enabled = false;
            Check(night.CurrentPhase == FirstNightDirector.Phase.Day, "shortcut starts on fresh day");
            player.hasGun = player.hasRifle = false;
            night.HandleNightShortcut(1); night.HandleNightShortcut(1.1f);
            Check(night.CurrentPhase == FirstNightDirector.Phase.Day && night.AliveCount == 0, "double N without a gun does not start combat");
            player.hasGun = true;
            night.HandleNightShortcut(2);
            Check(night.CurrentPhase == FirstNightDirector.Phase.Waves && night.WaveNumber == 1, "one N still starts ordinary waves");
            var skipped = new List<ForestEnemy>();
            if (fromDay) night.HandleNightShortcut(2.2f);
            else
            {
                for (int i = 0; i < 10 && night.AliveCount == 0; i++) night.Tick(1.1f);
                Check(night.AliveCount > 0, "wave has live enemies before shortcut");
                skipped.AddRange(night.Enemies);
                night.HandleNightShortcut(3);
                Check(night.CurrentPhase == FirstNightDirector.Phase.Waves, "late second N only arms the shortcut");
                night.HandleNightShortcut(3.5f);
                Check(night.CurrentPhase == FirstNightDirector.Phase.Waves, "expired double-tap window never skips waves");
                player.SetInventory(true); night.HandleNightShortcut(3.6f);
                Check(night.CurrentPhase == FirstNightDirector.Phase.Waves, "inventory/pause blocks the shortcut");
                player.SetInventory(false); night.HandleNightShortcut(4.1f); night.HandleNightShortcut(4.3f);
            }
            Check(night.CurrentPhase == FirstNightDirector.Phase.Boss && !night.IsBossPractice && !round.finished, "double N enters a real boss encounter");
            Check(night.AliveCount == 0 && night.Kills == 0, "skipped enemies removed without fake kills");
            foreach (var enemy in skipped) Check(enemy == null || !enemy.gameObject.activeSelf, "skipped enemy stops attacking immediately");
            var selected = night.SelectedBoss;
            night.HandleNightShortcut(4.35f);
            Check(night.SelectedBoss == selected, "repeated N does not reroll the boss");
            for (int i = 0; i < 15 && night.AliveCount == 0; i++) night.Tick(.1f);
            Check(night.AliveCount == 1 && night.MapEnemies.Count() == 1, "one boss spawns immediately without wave delay");
            IDamageable boss = night.IsSpiderBoss ? (IDamageable)night.SpiderBoss : night.Boss;
            boss.TakeDamage(10000, night.MapEnemies.Single().position);
            Check(night.CurrentPhase == FirstNightDirector.Phase.Dawn && night.Kills == 1, "shortcut boss death enters normal dawn");
            night.Tick(5.1f);
            Check(round.finished && night.CurrentPhase == FirstNightDirector.Phase.Complete, "shortcut still ends in a normal victory");
            Debug.Log("NIGHT_SHORTCUT_PASS from=" + (fromDay ? "day" : "waves") + " boss=" + selected + " checks=" + checks);
        }

        [MenuItem("Forest Survival/Validate Night 1/Flow to Boss (Play Mode)")]
        public static void FlowToBoss()=>Flow(null);
        [MenuItem("Forest Survival/Validate Night 1/Flow to Deer (Fresh Play Mode)")]
        public static void FlowToDeer()=>Flow(FirstNightDirector.BossKind.Deer);
        [MenuItem("Forest Survival/Validate Night 1/Flow to Spider (Fresh Play Mode)")]
        public static void FlowToSpider()=>Flow(FirstNightDirector.BossKind.Spider);
        static void Flow(FirstNightDirector.BossKind? forced)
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
                Check(NavMesh.SamplePosition(sample, out NavMeshHit onMesh, 6, ForestNavigation.HumanoidFilter), "player sample on NavMesh");
                round.player.transform.position = onMesh.position;
                round.player.view.transform.position = onMesh.position + Vector3.up * 1.65f;
                for (int i = 0; i < 12; i++)
                {
                    Check(night.Navigation.TrySpawn(round, night.Config, out Vector3 spawn), "reachable spawn at " + location);
                    Check(Vector3.Distance(spawn, onMesh.position) >= night.Config.minSpawnDistance, "spawn distance");
                    var path = new NavMeshPath();
                    Check(NavMesh.CalculatePath(spawn, onMesh.position, ForestNavigation.HumanoidFilter, path) && path.status == NavMeshPathStatus.PathComplete, "complete path from spawn");
                }
            }
            round.player.transform.position = originalPosition; controller.enabled = true;
            round.player.view.transform.position = originalPosition + Vector3.up * 1.65f;
            round.WinWithFragment();
            Check(!round.finished && night.CurrentPhase == FirstNightDirector.Phase.Day, "missing fragment cannot skip combat");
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
                    Check(enemy.Health == 25, "ordinary creature survives two shots");
                    enemy.TakeHit(); enemy.TakeHit();
                    Check(enemy.Health == 0, "third shot kills, repeated damage ignored");
                }
            }
            Check(night.Kills == 18, "exactly 18 ordinary enemies killed");
            Check(night.CurrentPhase == FirstNightDirector.Phase.Boss, "boss only after all waves cleared");
            Check(FirstNightDirector.ChooseBoss(0)==FirstNightDirector.BossKind.Deer&&FirstNightDirector.ChooseBoss(.49999f)==FirstNightDirector.BossKind.Deer&&
                FirstNightDirector.ChooseBoss(.5f)==FirstNightDirector.BossKind.Spider&&FirstNightDirector.ChooseBoss(1)==FirstNightDirector.BossKind.Spider,"50/50 selection boundary");
            // Test-only override exercises each complete encounter on separate fresh sessions.
            if(forced.HasValue)Set(night,"<SelectedBoss>k__BackingField",forced.Value);
            var selected=night.SelectedBoss;
            for (int i = 0; i < 15 && night.Boss == null&&night.SpiderBoss==null; i++) night.Tick(3);
            Check(night.SelectedBoss==selected,"spawn attempts do not reroll boss");
            Check(!night.IsBossPractice&&!night.IsSpiderPractice,"real encounter is not a practice session");
            if(night.IsSpiderBoss)
            {
                Check(night.SpiderBoss!=null&&night.Boss==null,"only spider spawned");
                night.SpiderBoss.enabled=false;
                Check(night.SpiderBoss.Health==night.SpiderBoss.maxHealth,"spider full health");
            }
            else
            {
                Check(night.Boss!=null&&night.SpiderBoss==null&&night.Boss.IsBoss,"only deer spawned");
                night.Boss.enabled=false;Check(night.Boss.Health==night.Config.hunterHealth,"deer full health");
            }
            Check(night.AliveCount==1,"exactly one boss");
            night.Tick(10000);
            Check(night.AliveCount == 1 && !round.finished, "boss cannot be skipped or duplicated by timer");
            Debug.Log("NIGHT1_FLOW_TO_BOSS_PASS checks=" + checks + " kills=" + night.Kills);
        }

        [MenuItem("Forest Survival/Validate Night 1/Boss and Victory (Play Mode)")]
        public static void BossAndVictory()
        {
            ForestRound round = ForestRound.Active;
            FirstNightDirector night = round.NightDirector;
            IDamageable boss=night.IsSpiderBoss?(IDamageable)night.SpiderBoss:night.Boss;
            Check(boss != null && night.CurrentPhase == FirstNightDirector.Phase.Boss, "boss test setup");
            round.Menu.Resume();
            Vector3 point=night.IsSpiderBoss?night.SpiderBoss.transform.position:night.Boss.transform.position;
            float full=night.IsSpiderBoss?night.SpiderBoss.maxHealth:night.Config.hunterHealth;
            int events=0;Action onDefeat=()=>events++;night.BossDefeated+=onDefeat;
            // Detailed attack, wall and projectile checks live in CreatureCombatValidation.
            boss.TakeDamage(25, point);
            Check((night.IsSpiderBoss?night.SpiderBoss.Health:night.Boss.Health)==full-25,"boss takes damage");
            boss.TakeDamage(10000, point);boss.TakeDamage(10000,point);
            if(night.IsSpiderBoss)night.RegisterSpiderDeath(night.SpiderBoss);else night.RegisterDeath(night.Boss);
            Check(events==1,"boss victory callback is idempotent");night.BossDefeated-=onDefeat;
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
