using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class MonsterSpawnValidation
{
    const string Key = "MonsterSpawnValidation.Running";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static MonsterSpawnValidation() { if (SessionState.GetBool(Key, false)) EditorApplication.update += Poll; }
    public static void Begin()
    {
        SessionState.SetBool(Key, true);
        SessionState.SetFloat(Key + ".Deadline", (float)EditorApplication.timeSinceStartup + 150);
        EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
        EditorApplication.isPlaying = true;
    }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Key + ".Deadline", 0))
        { Finish(1, "Timed out entering the game scene"); return; }
        if (!EditorApplication.isPlaying || ForestSurvival.ForestRound.Active == null) return;
        try { Run(); Finish(0, "MONSTER_SPAWN_VALIDATION_PASS"); }
        catch (Exception e) { Debug.LogException(e); Finish(1, "MONSTER_SPAWN_VALIDATION_FAIL"); }
    }
    static void Finish(int code, string message)
    {
        SessionState.SetBool(Key, false); EditorApplication.update -= Poll;
        Debug.Log(message); EditorApplication.Exit(code);
    }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static ForestSurvival.ForestEnemy[] Enemies() => UnityEngine.Object.FindObjectsByType<ForestSurvival.ForestEnemy>(FindObjectsSortMode.None);
    static void Run()
    {
        var round = ForestSurvival.ForestRound.Active;
        var type = round.GetType();
        var elapsed = type.GetField("elapsed", Private);
        var next = type.GetField("spawnAt", Private);
        var tick = type.GetMethod("UpdateEnemySpawning", Private);
        Physics.SyncTransforms();
        UnityEngine.Random.InitState(2718);
        elapsed.SetValue(round, round.daySeconds - 1); next.SetValue(round, 0f);
        tick.Invoke(round, null); Check(Enemies().Length == 0, "Spawned during daytime");
        elapsed.SetValue(round, round.daySeconds); tick.Invoke(round, null);
        Check(Enemies().Length == 1, "No enemy spawned at nightfall");
        tick.Invoke(round, null); Check(Enemies().Length == 1, "Ignored spawn cooldown");
        var variants = new HashSet<string>(); int terrainRejections = 0;
        for (int i = 0; i < 45; i++)
        {
            foreach (var enemy in Enemies())
            {
                variants.Add(enemy.name);
                var renderers = enemy.GetComponentsInChildren<Renderer>();
                Check(renderers.Length > 0, "Invisible enemy: " + enemy.name);
                foreach (var renderer in renderers)
                    foreach (var material in renderer.sharedMaterials)
                        Check(material != null && material.mainTexture != null, "Missing texture: " + enemy.name);
                Check(enemy.GetComponentInChildren<Animator>().runtimeAnimatorController != null, "Missing animator controller");
                Vector3 foot = enemy.transform.position - Vector3.up * .1f;
                foreach (var hit in Physics.OverlapCapsule(foot + Vector3.up * .45f, foot + Vector3.up * 1.55f, .5f))
                    if (hit == round.Landscape.GroundCollider) terrainRejections++;
                UnityEngine.Object.DestroyImmediate(enemy.gameObject);
            }
            // Exercise the actual map around the cabin and two different hill locations.
            float x = i < 15 ? 0 : i < 30 ? 55 : -55;
            float z = i < 15 ? -3 : i < 30 ? 35 : -45;
            round.player.transform.position = new Vector3(x, round.Landscape.Height(x, z) + .1f, z);
            Physics.SyncTransforms();
            elapsed.SetValue(round, round.daySeconds + i * 10 + 10f);
            tick.Invoke(round, null);
            Check(Enemies().Length == 1, "Failed to spawn on map at trial " + i);
        }
        Check(variants.SetEquals(new[] { "BloodsacCrawler", "MycoCrawler", "GiantMutant", "InfectedSurvivor" }), "Did not instantiate all four model variants");
        Check(terrainRejections > 0, "Did not reproduce the old terrain overlap");
        for (int i = 0; i < 80 && Enemies().Length < 12; i++)
        {
            Physics.SyncTransforms(); elapsed.SetValue(round, round.daySeconds + 600 + i * 10f);
            tick.Invoke(round, null);
        }
        Check(Enemies().Length == 12, "Failed to populate the enemy cap");
        elapsed.SetValue(round, round.daySeconds + 2000); tick.Invoke(round, null);
        Check(Enemies().Length == 12, "Exceeded enemy cap");
        Debug.Log("SPAWN_EVIDENCE variants=" + string.Join(",", variants) + " oldTerrainRejections=" + terrainRejections + " trials=45 cap=12");
    }
}

