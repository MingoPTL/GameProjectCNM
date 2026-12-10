using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    public class ForestRound : MonoBehaviour
    {
        public static ForestRound Active;
        [Min(10)] public float daySeconds = 180;
        [HideInInspector] public float nightSeconds = 120; // Legacy scene field; victory now requires the boss.
        public FirstNightConfig firstNightConfig;
        public FirstNightDirector NightDirector { get; private set; }
        public NightAudio Soundscape { get; private set; }
        [Header("Forest map")]
        [Range(180, 500)] public float mapSize = 320;
        [Range(300, 2500)] public int treeCount = 1500;
        [Range(2000, 40000)] public int grassCount = 24000;
        [Range(50, 600)] public int rockCount = 300;
        public int RocksPlaced { get; private set; }
        public ForestLandscape Landscape { get; private set; }
        public SpawnCabin Cabin { get; private set; }
        public EmmaLabExpedition Expedition { get; private set; }
        public bool WonWithFragment { get; private set; }
        public Survivor player;
        public bool finished;
        public GameMenu Menu { get; private set; }
        public bool IsPlaying => Menu != null && Menu.IsPlaying;
        Camera menuCamera;
        Light sun;
        CelestialSky sky;
        float nightSkyTime;
        float lightingBlend;
        [Header("Story opening")]
        public bool crashSiteOpening = true;
        readonly List<Material> materials = new List<Material>();
        Material bark, foliage, stone, enemyMaterial, tracerMaterial;

        Material[] lootColors;
        public string PhaseLabel => NightDirector == null || NightDirector.CurrentPhase == FirstNightDirector.Phase.Day ? "PREPARE" : NightDirector.CurrentPhase == FirstNightDirector.Phase.Boss ? (NightDirector.IsSpiderBoss ? "SPIDER BOSS" : "ANTLERED BOSS") : NightDirector.IsNight ? "COMBAT" : "DAWN";
        public float SecondsLeft => NightDirector != null && NightDirector.CurrentPhase == FirstNightDirector.Phase.Day ? Mathf.Max(0, daySeconds - NightDirector.PhaseTime) : 0;
        public bool SimulationRunning => !(Expedition!=null && Expedition.Writing) && IsPlaying && !finished && player.health > 0 && !player.InventoryOpen && GameplayInput.Captured;
        void Awake()
        {
            Active = this;
            bool deferWorld = Application.platform == RuntimePlatform.Android && crashSiteOpening;
            if (deferWorld)
            {
                menuCamera = new GameObject("Mobile menu camera").AddComponent<Camera>();
                menuCamera.transform.SetParent(transform, false);
                menuCamera.clearFlags = CameraClearFlags.SolidColor;
                menuCamera.backgroundColor = Color.black;
                menuCamera.cullingMask = 0;
                menuCamera.allowHDR = false;
                menuCamera.allowMSAA = false;
            }
            else BuildRound();
            Menu = gameObject.AddComponent<GameMenu>();
            if (!deferWorld) AddExpedition();
        }

        public void PrepareWorld()
        {
            if (player != null) return;
            BuildRound();
            AddExpedition();
            if (menuCamera != null) menuCamera.enabled = false;
        }

        public void ShowRemoteView(bool active)
        {
            if (menuCamera == null || player == null) return;
            menuCamera.enabled = active;
            player.view.enabled = !active;
        }

        void BuildRound()
        {
            // Keep procedural placement reproducible without changing other systems' random state.
            Random.State previous = Random.state;
            Random.InitState(1206);
            BuildWorld();
            Random.state = previous;
            ForestEnemy.BossArrivalAnnounced = false;
            NightDirector = gameObject.AddComponent<FirstNightDirector>();
            NightDirector.Initialize(this, firstNightConfig);
            Soundscape = gameObject.AddComponent<NightAudio>(); Soundscape.Initialize(this);
            sky = gameObject.AddComponent<CelestialSky>(); sky.Initialize(player.view, sun);
            if (crashSiteOpening) lightingBlend=.9f;
            UpdateLighting();
        }

        void AddExpedition()
        {
            if(crashSiteOpening) { Expedition = gameObject.AddComponent<EmmaLabExpedition>(); gameObject.AddComponent<MissionControl>(); }
        }

        Material Mat(Color color)
        {
            Material result = new Material(Shader.Find("Standard"));
            result.color = color; materials.Add(result); return result;
        }

        GameObject Shape(string label, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool solid = true)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = label; obj.transform.SetParent(transform);
            obj.transform.position = position; obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) { obj.GetComponent<Collider>().enabled = false; Destroy(obj.GetComponent<Collider>()); }
            return obj;
        }

        void BuildWorld()
        {
            bark = Mat(new Color(.22f, .12f, .07f));
            foliage = Mat(new Color(.12f, .3f, .15f));
            stone = Mat(new Color(.28f, .32f, .34f));
            enemyMaterial = Mat(new Color(.55f, .08f, .1f));

            tracerMaterial = new Material(Shader.Find("Sprites/Default")); materials.Add(tracerMaterial);
            GameObject terrainRoot = new GameObject("Expanded forest"); terrainRoot.transform.SetParent(transform, false);
            Landscape = terrainRoot.AddComponent<ForestLandscape>();
            Landscape.Generate(mapSize, treeCount, grassCount, Mat(new Color(.25f, .32f, .16f)),
                Mat(new Color(.3f, .24f, .15f)), stone, bark, foliage, Mat(new Color(.32f, .43f, .17f)));
            Physics.SyncTransforms();
            GameObject cabinRoot = new GameObject("Spawn cabin"); cabinRoot.transform.SetParent(transform, false);
            Cabin = cabinRoot.AddComponent<SpawnCabin>(); Cabin.Build(Landscape.Height(0, 14));
            var rockPositions = new List<Vector3>();
            for (int i = 0; !Landscape.UsesOriginalForest && i < rockCount * 16 && RocksPlaced < rockCount; i++)
            {
                float x = Random.Range(-Landscape.PlayLimit, Landscape.PlayLimit), z = Random.Range(-Landscape.PlayLimit, Landscape.PlayLimit);
                if (Random.value < .25f) { x = Random.Range(-50f, 50f); z = Random.Range(-50f, 50f); }
                if (new Vector2(x, z).magnitude < 10 || ForestLandscape.IsTrail(x, z) || Landscape.Slope(x, z) > 30) continue;
                float size = Random.Range(1f, 4.5f);
                if (SpawnCabin.InFootprint(x, z, size * 1.5f)) continue;
                Vector3 p = new Vector3(x, Landscape.Height(x, z) + size * .22f, z);
                bool crowded = false;
                foreach (Vector3 existing in rockPositions)
                    if (new Vector2(existing.x - x, existing.y - z).magnitude < (existing.z + size) * 1.2f) { crowded = true; break; }
                if (crowded) continue;
                // Keep the entire rock clear of the path, not only its origin.
                if (ForestLandscape.IsTrail(x + size, z) || ForestLandscape.IsTrail(x - size, z) ||
                    ForestLandscape.IsTrail(x, z + size) || ForestLandscape.IsTrail(x, z - size)) continue;
                if (Physics.CheckSphere(p + Vector3.up * 2, size * .6f, ~(1 << 2))) continue;
                rockPositions.Add(new Vector3(x, z, size)); RocksPlaced++;
                if (Landscape.Nature.Available)
                {
                    Landscape.Nature.RockAt(new Vector3(x, Landscape.Height(x, z) - .15f, z), size * .65f);
                    continue;
                }
                GameObject rock = Shape("Rock cover", PrimitiveType.Sphere, p, new Vector3(size * 1.2f, size, size * .85f), stone);
                rock.transform.rotation = Quaternion.Euler(Random.Range(-12, 12), Random.Range(0, 360), Random.Range(-12, 12));
            }
            sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform); sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(45, -35, 0); sun.shadows = LightShadows.Soft;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

            GameObject hero = new GameObject("Survivor"); hero.transform.SetParent(transform);
            hero.layer = 2; hero.transform.position = new Vector3(0, Landscape.Height(0, -3) + .1f, -3);
            CharacterController motor = hero.AddComponent<CharacterController>();
            motor.height = 1.8f; motor.radius = .35f; motor.center = Vector3.up * .9f;
            player = hero.AddComponent<Survivor>();
            player.Map = hero.AddComponent<SurvivalMap>();
            hero.AddComponent<SurvivalHud>();
            GameObject characterPrefab = Resources.Load<GameObject>("Characters/Survivor");
            GameObject mesh;
            if (characterPrefab != null)
            {
                mesh = Instantiate(characterPrefab, hero.transform, false);
                mesh.name = "Player model";
                foreach (Transform child in mesh.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
            }
            else
            {
                Debug.LogWarning("Survivor prefab missing; using the prototype body.");
                mesh = Shape("Player body", PrimitiveType.Capsule, hero.transform.position + Vector3.up * .9f, new Vector3(.65f, .9f, .65f), Mat(new Color(.15f, .6f, .7f)), false);
                mesh.transform.SetParent(hero.transform, true); mesh.layer = 2;
            }
            player.SetBody(mesh);
            Camera camera = new GameObject("Player camera").AddComponent<Camera>();
            camera.transform.SetParent(transform); camera.tag = "MainCamera"; camera.nearClipPlane = .03f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.fieldOfView = 70;
            if (GameplayInput.Mobile)
            {
                camera.renderingPath = RenderingPath.Forward;
                camera.farClipPlane = 125f;
                camera.allowHDR = false;
                camera.allowMSAA = false;
                SketchfabForestScene.ConfigureMobileVisibility(camera);
            }
            camera.gameObject.AddComponent<AudioListener>(); player.view = camera;
            Light lamp = new GameObject("Flashlight beam").AddComponent<Light>();
            lamp.transform.SetParent(camera.transform, false); lamp.type = LightType.Spot;
            lamp.range = 28; lamp.spotAngle = 55; lamp.intensity = 5; lamp.shadows = LightShadows.Soft;
            lamp.enabled = false; player.flashlight = lamp;
            player.Equipment = hero.AddComponent<SurvivorEquipment>();
            player.Equipment.Initialize(player, mesh);
            hero.AddComponent<PlayerAppearance>().Initialize(player, mesh);
            lootColors = new[] { Mat(Color.yellow), Mat(new Color(1, .5f, 0)), Mat(Color.green), Mat(Color.cyan), Mat(Color.magenta) };
            Physics.SyncTransforms();
            LootItem.Kind[] starterItems = { LootItem.Kind.Gun, LootItem.Kind.Ammo, LootItem.Kind.Food, LootItem.Kind.Battery };
            for (int i = 0; i < starterItems.Length; i++)
                PlaceLoot(starterItems[i], new Vector3((i - 1.5f) * 1.5f, Landscape.Height((i - 1.5f) * 1.5f, 1) + .45f, 1), lootColors[(int)starterItems[i]]);
            PlaceLoot(LootItem.Kind.Rifle, new Vector3(3.5f, Landscape.Height(3.5f, 1) + .45f, 1), lootColors[0]);
            PlaceLoot(LootItem.Kind.Knife, new Vector3(5f, Landscape.Height(5f, 1) + .45f, 1), lootColors[0]);
            Physics.SyncTransforms();
            int placed = 0;
            for (int attempt = 0; attempt < 600 && placed < 110; attempt++)
            {
                float x = Random.Range(-Landscape.PlayLimit + 3, Landscape.PlayLimit - 3), z = Random.Range(-Landscape.PlayLimit + 3, Landscape.PlayLimit - 3);
                if (new Vector2(x, z).magnitude < 10 || Landscape.Slope(x, z) > 25) continue;
                Vector3 p = new Vector3(x, Landscape.Height(x, z) + .48f, z);
                if (Physics.CheckSphere(p, .38f, ~(1 << 2))) continue;
                LootItem.Kind[] supplies = { LootItem.Kind.Ammo, LootItem.Kind.Food, LootItem.Kind.Battery };
                LootItem.Kind kind = supplies[Random.Range(0, supplies.Length)]; PlaceLoot(kind, p, lootColors[(int)kind]);
                placed++;
            }
        }

        LootItem PlaceLoot(LootItem.Kind kind, Vector3 p, Material material, int amount = 0, RaycastHit? support = null)
        {
            GameObject item = new GameObject(kind.ToString());
            item.transform.SetParent(transform); item.transform.position = p;
            LootItem loot = item.AddComponent<LootItem>(); loot.kind = kind;
            loot.amount = amount;
            loot.BuildVisual(material);
            if (loot.UsesSalvageModel)
            {
                if (!support.HasValue && FindLootSurface(p + Vector3.up * .12f, out RaycastHit ground)) support = ground;
                if (support.HasValue) loot.RestOnSurface(support.Value.point, support.Value.normal);
                else loot.RestOnSurface(new Vector3(p.x, Landscape.Height(p.x, p.z), p.z), Vector3.up);
            }
            return loot;
        }

        static bool FindLootSurface(Vector3 probe, out RaycastHit support)
        {
            return Physics.Raycast(probe, Vector3.down, out support, 1.65f, ~(1 << 2), QueryTriggerInteraction.Ignore)
                && support.normal.y > .82f;
        }

        public bool DropSupply(SupplyKind kind, int count)
        {
            if (count <= 0) return false;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector3 direction = Quaternion.Euler(0, (attempt / 2 + 1) * (attempt % 2 == 0 ? 20 : -20), 0) * player.transform.forward;
                Vector3 p = player.transform.position + direction * 1.5f;
                if (Mathf.Abs(p.x) > Landscape.PlayLimit || Mathf.Abs(p.z) > Landscape.PlayLimit) continue;
                p.y = player.transform.position.y + .65f;
                if (!FindLootSurface(p, out RaycastHit support)) continue;
                p = support.point + Vector3.up * .48f;
                if (Physics.CheckSphere(p, .38f, ~(1 << 2)) || Physics.Linecast(player.transform.position + Vector3.up, p, ~(1 << 2))) continue;
                LootItem.Kind lootKind = kind == SupplyKind.Ammo ? LootItem.Kind.Ammo : kind == SupplyKind.Food ? LootItem.Kind.Food : LootItem.Kind.Battery;
                PlaceLoot(lootKind, p, lootColors[(int)lootKind], count, support);
                return true;
            }
            return false;
        }

        // The cabin puzzle is an alternate victory route alongside the night/boss route.
        public void WinWithFragment()
        {
            if (finished || player.health <= 0 || !Cabin.Progress.FragmentRecovered) return;
            WonWithFragment = true;
            NightDirector.CompleteWithFragment();
        }

        void Update()
        {
            if (!SimulationRunning) return;
            if(Expedition==null||!Expedition.Inside) NightDirector.Tick(Time.deltaTime);
            if (NightDirector.IsNight) nightSkyTime += Time.deltaTime;
            UpdateLighting();
        }

        void UpdateLighting()
        {
            float target = NightDirector != null && NightDirector.IsNight ? 1 : 0;
            if (NightDirector != null && NightDirector.CurrentPhase == FirstNightDirector.Phase.Day)
                target = Mathf.InverseLerp(daySeconds - 12, daySeconds, NightDirector.PhaseTime);
            // Preparation still lasts the full configured interval, but the crash occurs before dawn.
            if (crashSiteOpening && NightDirector != null && NightDirector.CurrentPhase == FirstNightDirector.Phase.Day)
                target = Mathf.Max(.9f, target);
            lightingBlend = Mathf.MoveTowards(lightingBlend, target, Time.deltaTime / 5);
            sun.intensity = Mathf.Lerp(1.1f, .12f, lightingBlend);
            sun.color = Color.Lerp(Color.white, new Color(.6f, .72f, 1), lightingBlend);
            RenderSettings.ambientLight = Color.Lerp(new Color(.55f, .6f, .65f), new Color(.075f, .09f, .13f), lightingBlend);
            RenderSettings.fogColor = Color.Lerp(new Color(.5f, .65f, .65f), new Color(.025f, .035f, .065f), lightingBlend);
            RenderSettings.fogDensity = Mathf.Lerp(.0035f, NightDirector != null ? NightDirector.Config.nightFogDensity : .012f, lightingBlend);
            player.view.backgroundColor = RenderSettings.fogColor;
            // Combat can last beyond the legacy night timer: hold the moon above the horizon until the boss is defeated.
            float skyTime = NightDirector.CurrentPhase == FirstNightDirector.Phase.Day ? NightDirector.PhaseTime
                : NightDirector.IsNight ? daySeconds + Mathf.Min(nightSkyTime, nightSeconds * .75f)
                : daySeconds + Mathf.Lerp(nightSeconds * .75f, nightSeconds, Mathf.Clamp01(NightDirector.PhaseTime / 5));
            if (crashSiteOpening && NightDirector.CurrentPhase == FirstNightDirector.Phase.Day) skyTime=daySeconds+30;
            sky.SetTime(skyTime, daySeconds, nightSeconds, lightingBlend);
        }
        public void SetPracticeNightLighting()
        {
            lightingBlend=1;nightSkyTime=30;UpdateLighting();
        }

        public ForestEnemy SpawnNightEnemy(bool boss, Vector3? gatePosition=null)
        {
            Vector3 position=gatePosition.GetValueOrDefault();
            if (!gatePosition.HasValue&&!NightDirector.Navigation.TrySpawn(this, NightDirector.Config, out position)) return null;
            FirstNightConfig config = NightDirector.Config;
            // Alternate successful spawns so every wave includes both ordinary creatures.
            CreatureKind kind = boss ? CreatureKind.DeerBoss : ordinarySpawnCount % 2 == 0 ? CreatureKind.Wolf : CreatureKind.Reaper;
            GameObject prefab = boss ? config.hunterPrefab : kind == CreatureKind.Wolf ? config.wolfPrefab : config.zombiePrefab;
            if (prefab == null) prefab = Resources.Load<GameObject>("Creatures/" + (boss ? "BossNai" : kind == CreatureKind.Wolf ? "Soi" : "ThayMa2"));
            if (prefab == null) { Debug.LogError("Missing Night 1 creature prefab for " + kind); return null; }
            GameObject enemy = new GameObject(boss ? "Antlered Boss" : kind == CreatureKind.Wolf ? "Soi" : "Thay ma 2");
            enemy.transform.SetParent(transform); enemy.transform.position = position;
            Instantiate(prefab, enemy.transform, false);
            ForestEnemy result = enemy.AddComponent<ForestEnemy>();
            result.Initialize(NightDirector, kind);
            if (!boss) ordinarySpawnCount++;
            return result;
        }
        int ordinarySpawnCount;

        public void SpawnSupplyCache(Vector3 center, int ammunition, bool includeRecovery = true)
        {
            LootItem.Kind[] kinds = includeRecovery ? new[] { LootItem.Kind.Ammo, LootItem.Kind.Food, LootItem.Kind.Battery } : new[] { LootItem.Kind.Ammo };
            for (int i = 0; i < kinds.Length; i++)
            {
                for (int attempt = 0; attempt < 32; attempt++)
                {
                    float angle = (attempt * 137.5f + i * 120) * Mathf.Deg2Rad;
                    Vector3 p = center + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (2 + attempt * .15f);
                    if (Mathf.Abs(p.x) > Landscape.PlayLimit || Mathf.Abs(p.z) > Landscape.PlayLimit || Landscape.Slope(p.x, p.z) > 30) continue;
                    p.y = Landscape.Height(p.x, p.z) + .5f;
                    if (Physics.CheckSphere(p, .35f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    PlaceLoot(kinds[i], p, lootColors[(int)kinds[i]], kinds[i] == LootItem.Kind.Ammo ? ammunition : 0);
                    break;
                }
            }
        }
        public void Tracer(Vector3 from, Vector3 to)
        {
            const float muzzleClearance = .35f;
            const float maxStreakDistance = 3.2f;
            Vector3 streak = Vector3.ClampMagnitude(to - from, maxStreakDistance);
            float streakDistance = streak.magnitude;
            if (streakDistance <= muzzleClearance) return;

            var trail = new GameObject("Shot trail");
            trail.transform.SetParent(transform, false);
            var line = trail.AddComponent<LineRenderer>();
            line.sharedMaterial = tracerMaterial;
            line.startColor = new Color(.84f, .82f, .78f, 0f);
            line.endColor = new Color(1f, .94f, .84f, .48f);
            line.startWidth = .003f;
            line.endWidth = .011f;
            line.positionCount = 2;
            line.SetPosition(0, from + streak * (muzzleClearance / streakDistance));
            line.SetPosition(1, from + streak);
            Destroy(trail, .045f);
        }

        void OnDestroy()
        {
            foreach (Material material in materials) if (material != null) Destroy(material);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (Active == this) Active = null;
        }
    }
}
