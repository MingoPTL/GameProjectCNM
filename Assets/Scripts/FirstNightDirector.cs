using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    public class FirstNightDirector : MonoBehaviour
    {
        public enum Phase { Day, Waves, Boss, Dawn, Complete, Defeat }
        public Phase CurrentPhase { get; private set; } = Phase.Day;
        public FirstNightConfig Config { get; private set; }
        public ForestNavigation Navigation { get; private set; }
        public ForestEnemy Boss { get; private set; }
        public int WaveNumber { get; private set; }
        public int Kills { get; private set; }
        public int AliveCount => enemies.Count;
        public int WaveCount => Config.waveSizes.Length;
        public float PhaseTime { get; private set; }
        public string Banner { get; private set; }
        public float BannerRemaining { get; private set; }
        public bool IsNight => CurrentPhase == Phase.Waves || CurrentPhase == Phase.Boss;
        public event Action<Phase> PhaseChanged;
        public event Action<int> WaveStarted;
        public event Action<ForestEnemy> EnemyKilled;
        public event Action BossDefeated;
        readonly HashSet<ForestEnemy> enemies = new HashSet<ForestEnemy>();
        public IEnumerable<ForestEnemy> Enemies => enemies;
        ForestRound round;
        float spawnWait, rest;
        int spawned;
        bool ownsConfig, cabinReward;

        public void Initialize(ForestRound owner, FirstNightConfig config)
        {
            round = owner;
            Config = config != null ? config : Resources.Load<FirstNightConfig>("FirstNight");
            if (Config == null) { Config = ScriptableObject.CreateInstance<FirstNightConfig>(); ownsConfig = true; }
            Navigation = gameObject.AddComponent<ForestNavigation>();
            Navigation.Build(round);
            Announce("NGAY 1  /  CHUAN BI TRUOC KHI TROI TOI");
        }

        public string Objective => CurrentPhase == Phase.Day ? "Nhat sung, dan, mau va pin. [N] bat dau dem khi san sang."
            : CurrentPhase == Phase.Waves ? "Dot " + WaveNumber + "/" + WaveCount + "  |  Con " +
                (enemies.Count + Mathf.Max(0, Config.waveSizes[WaveNumber - 1] - spawned)) + " soi va thay ma 2"
            : CurrentPhase == Phase.Boss ? "Ha Boss Nai. Ne dan tu gac va don quat gan!"
            : CurrentPhase == Phase.Dawn || CurrentPhase == Phase.Complete ? "Da ha Boss Nai. Dem 1 hoan thanh."
            : "Ban da bi ha guc.";

        public void Tick(float dt)
        {
            if (round.player.health <= 0) { if (CurrentPhase != Phase.Defeat) ChangePhase(Phase.Defeat); return; }
            PhaseTime += dt;
            BannerRemaining = Mathf.Max(0, BannerRemaining - dt);
            if (CurrentPhase == Phase.Day)
            {
                if (PhaseTime >= round.daySeconds || (Input.GetKeyDown(KeyCode.N) && round.player.HasAnyWeapon)) BeginNight();
                else if (Input.GetKeyDown(KeyCode.N)) round.player.Notify("Hay nhat sung truoc khi bat dau dem som.");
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
                    else { ChangePhase(Phase.Boss); spawnWait = 2; Announce("BOSS NAI DANG DEN"); }
                }
            }
            else if (CurrentPhase == Phase.Boss && Boss == null)
            {
                spawnWait -= dt;
                if (spawnWait <= 0)
                {
                    Boss = round.SpawnNightEnemy(true);
                    if (Boss != null) { enemies.Add(Boss); Announce("BOSS NAI  /  NE DAN TU GAC - LUI KHI QUAT TAY"); }
                    else spawnWait = 1;
                }
            }
            else if (CurrentPhase == Phase.Dawn && PhaseTime >= 5)
            {
                ChangePhase(Phase.Complete);
                round.finished = true;
            }
        }

        public void BeginNight()
        {
            if (CurrentPhase != Phase.Day || !Navigation.Ready) return;
            ChangePhase(Phase.Waves);
            StartWave(1);
        }

        public void PlayerDefeated()
        {
            if (CurrentPhase != Phase.Complete) ChangePhase(Phase.Defeat);
        }

        void StartWave(int number)
        {
            WaveNumber = number; spawned = 0; spawnWait = 1;
            Announce("DEM 1  /  DOT " + number + " - SOI + THAY MA 2");
            WaveStarted?.Invoke(number);
        }

        public void RegisterDeath(ForestEnemy enemy)
        {
            if (!enemies.Remove(enemy)) return;
            Kills++;
            EnemyKilled?.Invoke(enemy);
            if (enemy == Boss)
            {
                BossDefeated?.Invoke();
                ChangePhase(Phase.Dawn);
                Announce("BINH MINH  /  DA HA BOSS NAI");
            }
            else if (Kills % 3 == 0) round.SpawnSupplyCache(enemy.transform.position, 12, false);
        }

        public void RewardCabin()
        {
            if (cabinReward) return;
            cabinReward = true;
            round.SpawnSupplyCache(new Vector3(0, 0, -1), 36);
            round.player.Notify("Da lay manh chia! Tiep te o truoc nha. Can ha Boss Nai de qua dem.");
        }

        void ChangePhase(Phase phase) { CurrentPhase = phase; PhaseTime = 0; PhaseChanged?.Invoke(phase); }
        void Announce(string message) { Banner = message; BannerRemaining = 4; }
        void OnDestroy() { if (ownsConfig && Config != null) Destroy(Config); }
    }
}
