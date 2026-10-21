using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    // RunCommandLine uses an Editor with graphics so production cursor/pause rules remain active.
    [InitializeOnLoad]
    public static class QuanMergeRegression
    {
        const string Key = "Forest.QuanMergeRegression.Stage";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static int frames, checks;
        static double started;
        static QuanMergeRegression()
        {
            started = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }
        public static void Run()
        {
            SessionState.SetString(Key, "geometry");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            started = EditorApplication.timeSinceStartup; frames = 0;
            EditorApplication.isPlaying = true;
        }
        public static void RunCommandLine()
        {
            SessionState.SetBool(Key + ".Exit", true);
            Run();
        }
        public static void RunShortcutCommandLine()
        {
            SessionState.SetBool(Key + ".Exit", true);
            SessionState.SetString(Key, "shortcut-day");
            EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
            started = EditorApplication.timeSinceStartup; frames = 0;
            EditorApplication.isPlaying = true;
        }
        public static void RunParryCommandLine()
        {
            SessionState.SetBool(Key + ".Exit", true);
            SessionState.SetString(Key, "parry");
            EditorSceneManager.OpenScene("Assets/Scenes/SpiderBossArena.unity");
            started = EditorApplication.timeSinceStartup; frames = 0;
            EditorApplication.isPlaying = true;
        }
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("QUAN_REGRESSION: " + message);
            checks++;
        }
        static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
        static void Tick()
        {
            string stage = SessionState.GetString(Key, "");
            if (stage == "") return;
            if (EditorApplication.timeSinceStartup - started > 240) { Finish(false, "timeout at " + stage); return; }
            if (EditorApplication.isCompiling || EditorApplication.isPlaying != EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorApplication.isPlaying)
            {
                EditorSceneManager.OpenScene(stage == "arena" || stage == "parry" ? "Assets/Scenes/SpiderBossArena.unity" : "Assets/Scenes/ForestPrototype.unity");
                frames = 0; started = EditorApplication.timeSinceStartup; EditorApplication.isPlaying = true;
                return;
            }
            if (++frames < 20) return;
            if (frames <= 22)
            {
                EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
                Cursor.lockState = CursorLockMode.Locked;
                return;
            }
            try
            {
                if (stage == "geometry") GeometryAndMelee();
                else
                {
                    var round = ForestRound.Active;
                    if (round == null || round.Menu == null) return;
                    round.Menu.Resume();
                    Check(round.SimulationRunning, "production gameplay active, including cursor lock");
                    if (stage.StartsWith("shortcut-"))
                    {
                        FirstNightValidation.NightShortcut(stage == "shortcut-day");
                        if (stage == "shortcut-day")
                        {
                            SessionState.SetString(Key, "shortcut-waves");
                            EditorApplication.isPlaying = false;
                        }
                        else Finish(true, "double N from day/waves, expired taps, pause, no weapon, enemy cleanup and boss victory");
                        return;
                    }
                    if (stage == "arena" || stage == "parry")
                    {
                        round.enabled = false;
                        round.player.enabled = false;
                        var arena = UnityEngine.Object.FindFirstObjectByType<SpiderBossArena>();
                        arena.Boss.automaticAI = false;
                        SpiderParryValidation.Run();
                        SpiderBossArenaValidation.Run();
                        AcidRainValidation.Run();
                        Finish(true, stage == "parry" ? "spider projectile parry, existing arena combat and acid rain"
                            : "geometry, obstruction pursuit/melee, living/dead map markers, both complete night routes, spider parry, toxic combat and acid rain");
                        return;
                    }
                    if (stage == "spider") FirstNightValidation.FlowToSpider();
                    else FirstNightValidation.FlowToDeer();
                    var night = round.NightDirector;
                    Check(night.MapEnemies.Count() == 1 && night.MapEnemies.Single().isBoss, stage + " has one boss map marker");
                    if (night.IsSpiderBoss)
                    {
                        var agent = night.SpiderBoss.GetComponent<NavMeshAgent>();
                        Check(agent.isOnNavMesh && agent.agentTypeID == night.Navigation.SpiderAgentTypeID, "production spider uses its own mesh");
                    }
                    FirstNightValidation.BossAndVictory();
                    Check(!night.MapEnemies.Any(), stage + " dead boss marker removed");
                    Debug.Log("QUAN_ROUTE_PASS " + stage);
                }
                SessionState.SetString(Key, stage == "geometry" ? "spider" : stage == "spider" ? "deer" : "arena");
                EditorApplication.isPlaying = false;
            }
            catch (Exception error) { Debug.LogException(error); Finish(false, error.ToString()); }
        }
        static GameObject Box(string name, Vector3 center, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.position = center; go.transform.localScale = size;
            return go;
        }
        static void GeometryAndMelee()
        {
            // Inactive round avoids generating the forest; the real navigation code collects these colliders.
            var host = new GameObject("Regression round"); host.SetActive(false);
            var round = host.AddComponent<ForestRound>(); round.mapSize = 60;
            var hero = new GameObject("Regression survivor"); hero.SetActive(false); hero.layer = 2;
            var player = hero.AddComponent<Survivor>(); player.enabled = false;
            hero.transform.position = new Vector3(0, .05f, -5); hero.SetActive(true); round.player = player;
            var menu = host.AddComponent<GameMenu>();
            var page = typeof(GameMenu).GetField("page", Private);
            page.SetValue(menu, Enum.Parse(page.FieldType, "Playing"));
            Set(round, "<Menu>k__BackingField", menu); ForestRound.Active = round;
            var director = host.AddComponent<FirstNightDirector>(); Set(director, "round", round);
            Set(round, "<NightDirector>k__BackingField", director);
            var navigationHost = new GameObject("Regression navigation");
            var navigation = navigationHost.AddComponent<ForestNavigation>();
            Set(director, "<Navigation>k__BackingField", navigation);
            Box("Ground", new Vector3(0, -.1f, 0), new Vector3(60, .2f, 60));
            Box("Narrow left", new Vector3(-1.2f, 3, 0), new Vector3(1, 6, 18));
            Box("Narrow right", new Vector3(1.2f, 3, 0), new Vector3(1, 6, 18));
            Box("Low shelter", new Vector3(8, 2.6f, 0), new Vector3(6, .2f, 6));
            var wall = Box("Melee obstruction", new Vector3(-7, 2, -3.5f), new Vector3(4, 4, .15f));
            navigation.Build(round);
            Check(navigation.Ready, "ordinary mesh remains usable");
            Check(NavMesh.SamplePosition(Vector3.zero, out _, .3f, ForestNavigation.HumanoidFilter), "ordinary agent fits 1.4m corridor");
            Check(!navigation.TrySampleSpiderPosition(Vector3.zero, out _, .3f), "spider cannot enter 1.4m corridor");
            var shelter = new Vector3(8, 0, 0);
            Check(NavMesh.SamplePosition(shelter, out _, .3f, ForestNavigation.HumanoidFilter), "ordinary agent fits low shelter");
            Check(!navigation.TrySampleSpiderPosition(shelter, out _, .3f), "spider cannot enter low shelter");
            Check(navigation.TrySpiderDestination(shelter, out var outside) && Mathf.Abs(outside.position.y) < 1 &&
                (Mathf.Abs(outside.position.x - 8) > 3 || Mathf.Abs(outside.position.z) > 3), "pursuit chooses ground outside low cover, not its roof");
            Check(navigation.TrySampleSpiderPosition(new Vector3(-7, 0, -6), out var spawn, 1), "spider fits open ground");
            hero.SetActive(false); hero.transform.position = new Vector3(-7, .05f, -2.8f); hero.SetActive(true);
            var boss = UnityEngine.Object.Instantiate(Resources.Load<SpiderBossCombat>("SpiderBoss/BossNhenCombat"), spawn.position, Quaternion.identity);
            boss.enabled = false; boss.Initialize(round); boss.acidRain.enabled = false;
            Set(director, "<SpiderBoss>k__BackingField", boss);
            Cursor.lockState = CursorLockMode.Locked; Physics.SyncTransforms();
            Check(round.SimulationRunning, "fixture gameplay active: playing=" + round.IsPlaying + " health=" + player.health + " cursor=" + Cursor.lockState);
            var agent = boss.GetComponent<NavMeshAgent>();
            Check(agent.isOnNavMesh && agent.agentTypeID == navigation.SpiderAgentTypeID, "spider binds to its own agent type");
            Check(!CreatureCombat.ClearPath(boss.MouthPosition, player.transform.position + Vector3.up * .85f, boss.transform, player), "wall blocks attack sight");
            boss.Tick(.01f);
            Check(boss.CurrentState == SpiderBossCombat.State.Chase && !agent.isStopped, "nearby occluded target keeps pursuit active instead of repeating melee");
            wall.SetActive(false); Physics.SyncTransforms(); boss.Tick(.01f);
            Check(boss.CurrentState == SpiderBossCombat.State.Melee, "nearby visible target still triggers melee");
            Check(director.MapEnemies.Count() == 1 && director.MapEnemies.Single().isBoss &&
                director.MapEnemies.Single().position == boss.transform.position, "living spider contributes its real boss map marker");
            boss.TakeDamage(99999, boss.transform.position);
            Check(!director.MapEnemies.Any(), "dead spider disappears from map");
            Debug.Log("QUAN_GEOMETRY_MELEE_MAP_PASS checks=" + checks);
            ForestRound.Active = null;
        }
        static void Finish(bool pass, string message)
        {
            SessionState.EraseString(Key);
            Debug.Log((pass ? "QUAN_MERGE_REGRESSION_PASS " : "QUAN_MERGE_REGRESSION_FAIL ") + message);
            bool exit = Application.isBatchMode || SessionState.GetBool(Key + ".Exit", false);
            SessionState.EraseBool(Key + ".Exit");
            if (exit) EditorApplication.Exit(pass ? 0 : 1);
            else EditorApplication.isPlaying = false;
        }
    }
}
