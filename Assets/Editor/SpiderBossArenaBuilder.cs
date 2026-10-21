using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class SpiderBossArenaBuilder
    {
        public const string ScenePath="Assets/Scenes/SpiderBossArena.unity";
        [MenuItem("Forest Survival/Spider Boss/Build Combat Prefab and Arena")]
        public static void Build()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Stop Play Mode first");
            var root=new GameObject("BossNhenCombat");
            try
            {
                var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SpiderBossLabBuilder.Output+"/BossNhen.prefab"));visual.transform.SetParent(root.transform,false);
                var combat=root.AddComponent<SpiderBossCombat>();combat.rig=visual.GetComponent<SpiderBossRig>();combat.rig.autoAnimate=false;
                combat.acidRain=root.AddComponent<BossAcidRain>();combat.acidRain.abdomenSocket=combat.rig.bones[2];
                combat.projectile=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/ToxicBall/ToxicBall.prefab").GetComponent<ToxicBallController>();
                var capsule=root.GetComponent<CapsuleCollider>();capsule.center=Vector3.up*2;capsule.height=3.7f;capsule.radius=.85f;
                // Each visible knee can be shot; all colliders resolve to the same health owner.
                for(int leg=0;leg<6;leg++){var hit= new GameObject("Leg hitbox "+leg);hit.transform.SetParent(combat.rig.bones[14+leg*4],false);hit.AddComponent<SphereCollider>().radius=.23f;}
                PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/SpiderBoss/BossNhenCombat.prefab");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene("Assets/Scenes/BossNaiPractice.unity",OpenSceneMode.Additive);
            try
            {
                var old=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<BossPracticeArena>()).Single();var host=old.gameObject;UnityEngine.Object.DestroyImmediate(old);host.name="Spider Boss Arena";host.AddComponent<SpiderBossArena>();
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
            finally{EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);}
            var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(s=>s.path==ScenePath)){scenes.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=scenes.ToArray();}
            AssetDatabase.SaveAssets();Debug.Log("SPIDER_ARENA_BUILT combat prefab + production player arena");
        }
        [MenuItem("Forest Survival/Spider Boss/Open Combat Arena")]
        public static void Open()=>EditorSceneManager.OpenScene(ScenePath);
    }
}
