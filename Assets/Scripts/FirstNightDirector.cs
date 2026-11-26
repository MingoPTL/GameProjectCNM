using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    public class FirstNightDirector : MonoBehaviour
    {
        public enum Phase { Day, Waves, Boss, Dawn, Complete, Defeat }
        public enum BossKind { Deer, Spider }
        public BossKind SelectedBoss { get; private set; }
        public bool IsSpiderBoss => SelectedBoss == BossKind.Spider;
        public string BossName => IsSpiderBoss ? "Spider Boss" : "Antlered Boss";
        string BossBanner => IsSpiderBoss ? "SPIDER BOSS" : "ANTLERED BOSS";
        public Phase CurrentPhase { get; private set; } = Phase.Day;
        public FirstNightConfig Config { get; private set; }
        public ForestNavigation Navigation { get; private set; }
        public ForestEnemy Boss { get; private set; }
        public SpiderBossCombat SpiderBoss {get;private set;}
        public bool IsSpiderPractice {get;private set;}
        public int WaveNumber { get; private set; }
        public int Kills { get; private set; }
        public int AliveCount => enemies.Count+(SpiderBoss!=null&&SpiderBoss.Health>0?1:0);
        public int WaveCount => Config.waveSizes.Length;
        public float PhaseTime { get; private set; }
        public string Banner { get; private set; }
        public float BannerRemaining { get; private set; }
        public bool IsNight => CurrentPhase == Phase.Waves || CurrentPhase == Phase.Boss;
        public bool IsBossPractice { get; private set; }
        public event Action<Phase> PhaseChanged;
        public event Action<int> WaveStarted;
        public event Action<ForestEnemy> EnemyKilled;
        public event Action BossDefeated;
        readonly HashSet<ForestEnemy> enemies = new HashSet<ForestEnemy>();
        public IEnumerable<ForestEnemy> Enemies => enemies;
        public IEnumerable<(Vector3 position, bool isBoss)> MapEnemies
        {
            get
            {
                foreach (var enemy in enemies)
                    if (enemy != null && enemy.Health > 0) yield return (enemy.transform.position, enemy.IsBoss);
                if (SpiderBoss != null && SpiderBoss.Health > 0) yield return (SpiderBoss.transform.position, true);
            }
        }
        ForestRound round;
        float spawnWait, rest;
        int spawned;
        bool ownsConfig;
        bool bossSpawned,bossDeathRegistered;
        public const float BossShortcutDoubleTapWindow = .4f;
        float lastNightShortcut = float.NegativeInfinity;

        public static BossKind ChooseBoss(float roll) => roll < .5f ? BossKind.Deer : BossKind.Spider;

        public void Initialize(ForestRound owner, FirstNightConfig config)
        {
            round = owner;
            Config = config != null ? config : Resources.Load<FirstNightConfig>("FirstNight");
            if (Config == null) { Config = ScriptableObject.CreateInstance<FirstNightConfig>(); ownsConfig = true; }
            Navigation = gameObject.AddComponent<ForestNavigation>();
            Navigation.Build(round);
            Announce("NIGHT 1 / SALVAGE AND PREPARE");
        }

        public string Objective => IsSpiderPractice ? "BOSS NHEN  |  F6: danh gan  |  F7: cau doc  |  F9: mua axit  |  F5: choi lai"
            : IsBossPractice ? "BOSS LAB  |  F6: dam dat  |  F7: cau lua  |  F5: choi lai"
            : round.WonWithFragment ? "Fragment recovered. Night 1 demo complete."
            : CurrentPhase == Phase.Day ? (round.Expedition!=null && round.Expedition.Ready ? GameLanguage.Choose("Recover weapons. Follow Emma's forest relays.","Lấy vũ khí. Đi theo các trạm tiếp sóng Emma chỉ dẫn.") : "Recover cargo supplies. [N] Start waves; [N x2] Skip to boss.")
            : CurrentPhase == Phase.Waves ? "Wave " + WaveNumber + "/" + WaveCount + "  |  Remaining: " +
                (enemies.Count + Mathf.Max(0, Config.waveSizes[WaveNumber - 1] - spawned)) + " wolves and infected"
            : CurrentPhase == Phase.Boss ? (IsSpiderBoss ? "Defeat the spider. Dodge acid projectiles, rain and pools!" : "Defeat the antlered boss. Dodge fireballs and ground slams!")
            : round.Expedition!=null && round.Expedition.GateOpen ? (round.Expedition.Inside
                ? GameLanguage.Choose("Reach Emma in isolation.", "Tìm Emma trong khu cách ly.")
                : GameLanguage.Choose("Guardian down. Enter B-17.", "Đã hạ quái giữ cửa. Vào B-17."))
            : CurrentPhase == Phase.Dawn || CurrentPhase == Phase.Complete ? "Defeated " + BossBanner + ". Night 1 complete."
            : "You have fallen.";

        public void Tick(float dt)
        {
            if (round.finished || CurrentPhase == Phase.Complete || CurrentPhase == Phase.Defeat) return;
            if (round.player.health <= 0) { if (CurrentPhase != Phase.Defeat) ChangePhase(Phase.Defeat); return; }
            PhaseTime += dt;
            BannerRemaining = Mathf.Max(0, BannerRemaining - dt);
            if (IsBossPractice) return;
            if (Input.GetKeyDown(KeyCode.N)) HandleNightShortcut(Time.unscaledTime);
            if (CurrentPhase == Phase.Day)
            {
                if (PhaseTime >= round.daySeconds) BeginNight();
                return;
            }
            if (CurrentPhase == Phase.Waves)
            {
                if (rest > 0) { rest = Mathf.Max(0, rest - dt); return; }
                spawnWait -= dt;
                if (spawned < Config.waveSizes[WaveNumber - 1] && enemies.Count < Config.maxAlive && spawnWait <= 0)
                {
                    ForestEnemy enemy = round.SpawnNightEnemy(false);
                    if (enemy != null) { enemies.Add(enemy); spawned++; spawnWait = Config.spawnInterval; }
                    else spawnWait = 1;
                }
                if (spawned >= Config.waveSizes[WaveNumber - 1] && enemies.Count == 0)
                {
                    if (WaveNumber < WaveCount)
                    {
                        round.SpawnSupplyCache(round.player.transform.position, 24);
                        StartWave(WaveNumber + 1);
                        rest = Config.waveRest;
                    }
                    else
                    {
                        BeginBossEncounter(2);
                    }
                }
            }
            else if (CurrentPhase == Phase.Boss && !bossSpawned)
            {
                spawnWait -= dt;
                bool guarding=round.Expedition!=null && round.Expedition.Ready;
                Vector3 gateSpawn=default;
                if (spawnWait <= 0 && (!guarding || round.Expedition.GuardPosition(IsSpiderBoss,out gateSpawn)))
                {
                    if(IsSpiderBoss)
                    {
                        var prefab=Resources.Load<GameObject>("SpiderBoss/BossNhenCombat");
                        Vector3 position=gateSpawn;
                        if(prefab!=null&&(guarding||Navigation.TrySpawn(round,Config,out position,spider:true)))
                        {SpiderBoss=Instantiate(prefab,position,Quaternion.identity,round.transform).GetComponent<SpiderBossCombat>();SpiderBoss.Initialize(round);bossSpawned=true;}
                    }
                    else
                    {
                        Boss=round.SpawnNightEnemy(true,guarding?(Vector3?)gateSpawn:null);
                        if(Boss!=null){enemies.Add(Boss);bossSpawned=true;}
                    }
                    if(bossSpawned){Announce(BossBanner);round.GetComponent<MissionControl>()?.Encounter();}else spawnWait=1;
                }
            }
            else if (CurrentPhase == Phase.Dawn && PhaseTime >= 5)
            {
                ChangePhase(Phase.Complete);
                // The forest now continues into the B-17 exploration chapter.
                round.finished = round.Expedition==null || !round.Expedition.Ready;
            }
        }

        public void BeginNight()
        {
            if (CurrentPhase != Phase.Day || !Navigation.Ready) return;
            ChangePhase(Phase.Waves);
            StartWave(1);
        }

        internal bool TrySkipToAfterGuardian()
        {
            if (CurrentPhase != Phase.Day || IsBossPractice) return false;
            bossDeathRegistered = true;
            ChangePhase(Phase.Complete);
            return true;
        }

        public void HandleNightShortcut(float pressedAt)
        {
            if (IsBossPractice || !round.SimulationRunning || !Navigation.Ready ||
                (CurrentPhase != Phase.Day && CurrentPhase != Phase.Waves)) return;
            if (!round.player.HasAnyWeapon)
            {
                lastNightShortcut = float.NegativeInfinity;
                round.player.Notify("Find a gun before starting the waves early.");
                return;
            }
            bool doubleTap = pressedAt >= lastNightShortcut && pressedAt - lastNightShortcut <= BossShortcutDoubleTapWindow;
            lastNightShortcut = pressedAt;
            if (doubleTap && !(round.Expedition!=null&&round.Expedition.Ready))
            {
                // Skipping a wave must not count its enemies as kills or drop supplies.
                foreach (var enemy in enemies)
                    if (enemy != null) { enemy.gameObject.SetActive(false); Destroy(enemy.gameObject); }
                enemies.Clear(); rest = 0;
                BeginBossEncounter(0);
            }
            else if (CurrentPhase == Phase.Day) BeginNight();
        }

        void BeginBossEncounter(float delay)
        {
            lastNightShortcut = float.NegativeInfinity;
            SelectedBoss = ChooseBoss(UnityEngine.Random.value);
            ChangePhase(Phase.Boss); spawnWait = delay; Announce(BossBanner + " APPROACHING");
        }
        public ForestEnemy BeginBossPractice(Vector3 position)
        {
            if (CurrentPhase != Phase.Day || !Navigation.Ready || enemies.Count != 0) return null;
            SelectedBoss=BossKind.Deer;bossSpawned=true;IsBossPractice = true; ChangePhase(Phase.Boss);
            var prefab = Config.hunterPrefab != null ? Config.hunterPrefab : Resources.Load<GameObject>("Creatures/BossNai");
            var root = new GameObject("BossNai - Practice");root.transform.SetParent(round.transform);root.transform.position=position;
            Instantiate(prefab,root.transform,false);Boss=root.AddComponent<ForestEnemy>();Boss.Initialize(this,CreatureKind.DeerBoss);
            enemies.Add(Boss);Announce("BOSS LAB  /  F6 DAM DAT - F7 CAU LUA");return Boss;
        }

        public void PlayerDefeated()
        {
            if (CurrentPhase != Phase.Complete) ChangePhase(Phase.Defeat);
        }
        public SpiderBossCombat BeginSpiderPractice(Vector3 position)
        {
            if(CurrentPhase!=Phase.Day||!Navigation.Ready||enemies.Count!=0)return null;
            var prefab=Resources.Load<SpiderBossCombat>("SpiderBoss/BossNhenCombat");
            if(prefab==null){Debug.LogError("Missing BossNhenCombat prefab");return null;}
            if(!Navigation.TrySampleSpiderPosition(position,out var spawn)){Debug.LogError("No spider-sized NavMesh at practice spawn");return null;}
            SelectedBoss=BossKind.Spider;bossSpawned=true;IsSpiderPractice=IsBossPractice=true;ChangePhase(Phase.Boss);
            SpiderBoss=Instantiate(prefab,spawn.position,Quaternion.identity,round.transform);SpiderBoss.Initialize(round);Announce("BOSS NHEN / NE CAU DOC VA VUNG ACID");return SpiderBoss;
        }
        public void RegisterSpiderDeath(SpiderBossCombat boss)
        {
            if(boss==null||boss!=SpiderBoss||boss.Health>0||bossDeathRegistered)return;
            Kills++;FinishBossEncounter();
        }

        void FinishBossEncounter()
        {
            if(bossDeathRegistered)return;
            bossDeathRegistered=true;
            // Never turn defeat or a fragment victory into another result.
            if(CurrentPhase==Phase.Boss&&!round.finished&&round.player.health>0)
            {
                if(IsBossPractice)Announce("DEFEATED "+BossBanner+" / F5 RETRY");
                else {ChangePhase(Phase.Dawn);Announce("DAWN / DEFEATED "+BossBanner);}
            }
            BossDefeated?.Invoke();
        }

        void StartWave(int number)
        {
            WaveNumber = number; spawned = 0; spawnWait = 1;
            Announce("NIGHT 1 / WAVE " + number + " - WOLVES + INFECTED");
            WaveStarted?.Invoke(number);
        }

        public void RegisterDeath(ForestEnemy enemy)
        {
            if (!enemies.Remove(enemy)) return;
            Kills++;
            EnemyKilled?.Invoke(enemy);
            if (enemy == Boss)
            {
                FinishBossEncounter();
            }
            else if (Kills % 3 == 0) round.SpawnSupplyCache(enemy.transform.position, 12, false);
        }

        public void CompleteWithFragment()
        {
            if (round.finished || round.player.health <= 0 || !round.Cabin.Progress.FragmentRecovered) return;
            ChangePhase(Phase.Complete);
            round.finished = true;
            Announce("FRAGMENT RECOVERED / NIGHT 1 COMPLETE");
        }

        void ChangePhase(Phase phase) { CurrentPhase = phase; PhaseTime = 0; PhaseChanged?.Invoke(phase); }
        void Announce(string message) { Banner = message; BannerRemaining = 4; }
        void OnDestroy() { if (ownsConfig && Config != null) Destroy(Config); }
    }
}
