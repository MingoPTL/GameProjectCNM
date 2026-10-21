using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    public static class BossFireballLiveProbe
    {
        static ForestRound round;
        static ForestEnemy boss;
        static float started, releaseAt, minScale, maxScale, rotation;
        static double wallStarted;
        static int startFrame;
        static readonly HashSet<int> released = new HashSet<int>();
        static readonly HashSet<int> impacts = new HashSet<int>();
        static readonly Dictionary<int,Quaternion> orientations = new Dictionary<int,Quaternion>();

        [MenuItem("Forest Survival/Fireball/Validate Boss Fireballs Live (Fresh Play Mode)")]
        public static void Begin()
        {
            round=ForestRound.Active;
            if(!Application.isPlaying || round==null)throw new System.Exception("Open ForestPrototype and enter fresh Play Mode.");
            EditorApplication.update-=Tick;
            released.Clear();impacts.Clear();orientations.Clear();releaseAt=-1;minScale=10;maxScale=rotation=0;
            round.Menu.Resume();round.Menu.enabled=false;round.enabled=false;round.player.enabled=false;
            round.player.health=10000;
            Vector3 p=new Vector3(0,round.Landscape.Height(0,-12),-12);
            if(!NavMesh.SamplePosition(p,out NavMeshHit hit,4,ForestNavigation.HumanoidFilter))throw new System.Exception("No boss QA NavMesh point.");
            p=hit.position;
            var motor=round.player.GetComponent<CharacterController>();motor.enabled=false;
            round.player.transform.position=p+Vector3.forward*9;motor.enabled=true;
            var root=new GameObject("Boss Fireball Live QA");root.transform.SetParent(round.transform);root.transform.position=p;
            Object.Instantiate(Resources.Load<GameObject>("Creatures/BossNai"),root.transform,false);
            boss=root.AddComponent<ForestEnemy>();boss.Initialize(round.NightDirector,CreatureKind.DeerBoss);
            round.player.view.transform.position=p+new Vector3(5,4,6);round.player.view.transform.LookAt(p+Vector3.up*2);
            Physics.SyncTransforms();Application.runInBackground=true;Time.timeScale=1;
            started=Time.time;wallStarted=EditorApplication.timeSinceStartup;startFrame=Time.frameCount;
            typeof(ForestEnemy).GetMethod("BeginRanged",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(boss,null);
            EditorApplication.update+=Tick;
        }
        static void Tick()
        {
            if(!Application.isPlaying || round==null){EditorApplication.update-=Tick;return;}
            if(!round.IsPlaying)round.Menu.Resume();Time.timeScale=1;
            foreach(var ball in Object.FindObjectsByType<FireballController>(FindObjectsSortMode.None))
            {
                if(ball.spinningCore!=null)
                {
                    int id=ball.GetInstanceID();
                    if(!orientations.ContainsKey(id))orientations.Add(id,ball.spinningCore.localRotation);
                    rotation=Mathf.Max(rotation,Quaternion.Angle(orientations[id],ball.spinningCore.localRotation));
                }
                if(ball.IsCharging){minScale=Mathf.Min(minScale,ball.transform.localScale.x);maxScale=Mathf.Max(maxScale,ball.transform.localScale.x);}
                else
                {
                    released.Add(ball.GetInstanceID());
                    if(releaseAt<0)releaseAt=Time.time-started;
                    boss.enabled=false; // One cast only; projectiles still use their real FixedUpdate.
                }
            }
            foreach(var fx in Object.FindObjectsByType<FireballImpact>(FindObjectsSortMode.None))impacts.Add(fx.GetInstanceID());
            if(Time.time-started<6.5f && EditorApplication.timeSinceStartup-wallStarted<30)return;
            int remaining=Object.FindObjectsByType<FireballController>(FindObjectsSortMode.None).Length;
            bool pass=released.Count==2 && impacts.Count==2 && releaseAt>=1.98f && releaseAt<=2.15f && minScale<.45f && maxScale>2 && rotation>45 && round.player.health<10000 && remaining==0;
            string report=(pass?"BOSS_FIREBALL_LIVE_PASS":"BOSS_FIREBALL_LIVE_FAIL")+" releaseAt="+releaseAt.ToString("F3")+" launched="+released.Count+" impacts="+impacts.Count+
                " scale="+minScale.ToString("F3")+".."+maxScale.ToString("F3")+" coreRotation="+rotation.ToString("F1")+" damage="+(10000-round.player.health)+" remaining="+remaining+" frames="+(Time.frameCount-startFrame);
            System.IO.Directory.CreateDirectory("Logs/Fireball");System.IO.File.WriteAllText("Logs/Fireball/boss-live.txt",report);Debug.Log(report);
            round.player.SetInventory(true);EditorApplication.update-=Tick;
        }
    }
}
