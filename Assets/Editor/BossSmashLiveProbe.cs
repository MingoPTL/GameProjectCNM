using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    public static class BossSmashLiveProbe
    {
        static ForestRound round;static ForestEnemy boss;
        static float started, impactAt, minHandGap, maxStun;
        static Vector3 impactPosition;
        static float displacement;
        static int frames, maxDust, maxDebris;
        static bool windCaptured, hitCaptured, recovered, airCaptured;
        static double wallStart;
        [MenuItem("Forest Survival/Wendigo/Validate Smash Live (Fresh Play Mode)")]
        public static void Begin()
        {
            round=ForestRound.Active;if(!Application.isPlaying || round==null)throw new Exception("Enter fresh ForestPrototype Play Mode.");
            EditorApplication.update-=Tick;windCaptured=hitCaptured=recovered=airCaptured=false;impactAt=-1;minHandGap=100;maxStun=displacement=0;maxDust=maxDebris=0;
            round.Menu.Resume();round.Menu.enabled=false;round.enabled=false;round.player.enabled=false;round.player.health=100;
            round.NightDirector.BeginNight();
            typeof(ForestRound).GetField("lightingBlend",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(round,1f);
            typeof(ForestRound).GetField("nightSkyTime",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(round,30f);
            typeof(ForestRound).GetMethod("UpdateLighting",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(round,null);
            Vector3 p=new Vector3(0,round.Landscape.Height(0,-12),-12);NavMeshHit hit;
            if(!NavMesh.SamplePosition(p,out hit,4,ForestNavigation.HumanoidFilter))throw new Exception("No QA navigation point");p=hit.position;
            var motor=round.player.GetComponent<CharacterController>();motor.enabled=false;round.player.transform.position=p+Vector3.forward*7;motor.enabled=true;
            var root=new GameObject("Wendigo Smash Live QA");root.transform.SetParent(round.transform);root.transform.position=p;
            UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Creatures/BossNai"),root.transform,false);
            boss=root.AddComponent<ForestEnemy>();boss.Initialize(round.NightDirector,CreatureKind.DeerBoss);
            Physics.SyncTransforms();Application.runInBackground=true;Time.timeScale=1;
            started=Time.time;wallStart=EditorApplication.timeSinceStartup;frames=Time.frameCount;
            typeof(ForestEnemy).GetMethod("BeginGroundSmash",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(boss,null);
            Directory.CreateDirectory("Logs/Wendigo");EditorApplication.update+=Tick;
        }
        static void Tick()
        {
            if(!Application.isPlaying || round==null){EditorApplication.update-=Tick;return;}
            if(!round.IsPlaying)round.Menu.Resume();Time.timeScale=1;
            if(boss==null){EditorApplication.update-=Tick;return;}
            if(!windCaptured && boss.CurrentState==ForestEnemy.State.DashWarning && boss.AttackProgress>.72f)
            {Capture("windup.png");windCaptured=true;}
            if(!airCaptured && boss.IsAirborne && boss.AttackProgress>.48f){Capture("airborne.png");airCaptured=true;}
            if(boss.SmashImpactCount>0 && impactAt<0)
            {
                impactAt=Time.time-started;impactPosition=round.player.transform.position;
                round.player.enabled=true;Cursor.lockState=CursorLockMode.Locked;
            }
            if(impactAt>=0){Vector3 moved=round.player.transform.position-impactPosition;moved.y=0;displacement=Mathf.Max(displacement,moved.magnitude);}
            foreach(var effect in UnityEngine.Object.FindObjectsByType<BossSmashImpact>(FindObjectsSortMode.None))
            {
                maxDust=Mathf.Max(maxDust,effect.dust.particleCount);maxDebris=Mathf.Max(maxDebris,effect.debris.particleCount);
                if(!hitCaptured && effect.Age>.08f){Capture("impact.png");hitCaptured=true;}
            }
            if(boss.CurrentState==ForestEnemy.State.GroundSmash && boss.AttackProgress>=CreatureRig.SmashContactPhase)
            {
                var rig=boss.GetComponentInChildren<CreatureRig>();
                minHandGap=Mathf.Min(minHandGap,Mathf.Max(Mathf.Abs(rig.bones[11].position.y-boss.SmashPoint.y-.30f*boss.BossScale),Mathf.Abs(rig.bones[8].position.y-boss.SmashPoint.y-.30f*boss.BossScale)));
            }
            maxStun=Mathf.Max(maxStun,round.player.StunRemaining);
            if(!recovered && boss.CurrentState==ForestEnemy.State.SmashRecovery && boss.AttackProgress>.92f)
            {Capture("recovery.png");boss.enabled=false;recovered=true;}
            if(Time.time-started<7 && EditorApplication.timeSinceStartup-wallStart<30)return;
            bool pass=impactAt>2.8f && impactAt<3.6f && boss.LeapPeakHeight>3.0f && airCaptured && boss.SmashImpactCount==1 && round.player.health==58
                && maxStun>.5f && minHandGap<.2f && maxDust>=100 && maxDebris>=50 && recovered && displacement>.25f && !round.player.IsStunned
                && UnityEngine.Object.FindObjectsByType<BossSmashImpact>(FindObjectsSortMode.None).Length==0
                && UnityEngine.Object.FindObjectsByType<BossGroundCrack>(FindObjectsSortMode.None).Length==1;
            string report=(pass?"WENDIGO_SMASH_LIVE_PASS":"WENDIGO_SMASH_LIVE_FAIL")+" impactAt="+impactAt.ToString("F3")+" apex="+boss.LeapPeakHeight.ToString("F3")+" events="+boss.SmashImpactCount
                +" hp="+round.player.health+" stun="+maxStun+" handGap="+minHandGap.ToString("F3")+" dust="+maxDust+" debris="+maxDebris+" recovered="+recovered+" displacement="+displacement.ToString("F3")+" stunEnded="+(!round.player.IsStunned)+" frames="+(Time.frameCount-frames);
            File.WriteAllText("Logs/Wendigo/live.txt",report);Debug.Log(report);round.player.SetInventory(true);EditorApplication.update-=Tick;
        }
        static void Capture(string name)
        {
            Camera camera=round.player.view;Vector3 p=boss.transform.position;
            camera.transform.position=p+new Vector3(-7.5f,4.2f,8);camera.transform.LookAt(p+Vector3.up*2);camera.fieldOfView=48;
            var target=new RenderTexture(1280,720,24);var previous=camera.targetTexture;var active=RenderTexture.active;
            var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();File.WriteAllBytes("Logs/Wendigo/"+name,pixels.EncodeToPNG());}
            finally{camera.targetTexture=previous;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(target);}
        }
    }
}
