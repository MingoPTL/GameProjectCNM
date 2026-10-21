using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    /// <summary>Run explicitly in SpiderBossArena Play Mode; no automatic scene mutation.</summary>
    public static class AcidRainValidation
    {
        [MenuItem("Forest Survival/Spider Boss/Export Rain Meshes for Graph")]
        public static void ExportMeshes()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Stop Play Mode before exporting meshes");
            const string folder="Assets/Art/AcidRain";
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Art","AcidRain");
            // GenerateUniqueAssetPath preserves meshes already referenced by an artist's graph.
            AssetDatabase.CreateAsset(AcidRainVisual.DropMesh(),AssetDatabase.GenerateUniqueAssetPath(folder+"/RainNeedle.asset"));
            AssetDatabase.CreateAsset(AcidRainVisual.RootMesh(),AssetDatabase.GenerateUniqueAssetPath(folder+"/RainRoots.asset"));
            AssetDatabase.SaveAssets();Debug.Log("Rain meshes exported to "+folder);
        }
        static void Check(bool valid,string message){if(!valid)throw new Exception("ACID_RAIN_FAIL: "+message);}
        static void Move(Survivor player,Vector3 point)
        {var motor=player.GetComponent<CharacterController>();motor.enabled=false;player.transform.position=point;motor.enabled=true;Physics.SyncTransforms();}
        [MenuItem("Forest Survival/Spider Boss/Validate Acid Rain (Play Mode)")]
        public static void Run()
        {
            var arena=UnityEngine.Object.FindFirstObjectByType<SpiderBossArena>();
            Check(Application.isPlaying&&arena!=null,"Open SpiderBossArena in Play Mode");
            arena.Round.Menu.Resume();var player=arena.Round.player;
            Check(arena.Boss.acidRain!=null&&arena.Boss.acidRain.abdomenSocket==arena.Boss.rig.bones[2],"Production skill must bind to the abdomen, not the mouth");
            Vector3 previousPosition=player.transform.position;float previousHealth=player.health;
            bool previousEnabled=player.enabled,previousGod=player.PracticeInvulnerable;
            var owned=new List<GameObject>();var origin=new Vector3(700,0,700);
            BossAcidRain rain=null;
            try
            {
                player.enabled=false;player.PracticeInvulnerable=false;player.health=100;Move(player,origin);
                var floor=Cube("Rain validation floor",origin+Vector3.down*.1f,new Vector3(60,.2f,60));owned.Add(floor);
                var caster=new GameObject("Rain validation caster");owned.Add(caster);caster.transform.position=origin+Vector3.left*8;
                rain=caster.AddComponent<BossAcidRain>();rain.impactPrefab=Resources.Load<GameObject>("ToxicBall/AcidExplosion");rain.poolPrefab=Resources.Load<GameObject>("ToxicBall/AcidPool").GetComponent<AcidPool>();
                Physics.SyncTransforms();
                Check(rain.TryCast(player),"Start first barrage");Check(!rain.TryCast(player),"Reject overlapping casts");
                rain.Tick(.84f);Check(rain.ShotsLaunched==0,"Windup must precede the first shot");
                rain.Tick(.011f);Check(rain.ShotsLaunched==1,"First launch at .85 s");
                for(int i=1;i<10;i++){rain.Tick(.28f);Check(rain.ShotsLaunched==i+1,"Staggered launch "+(i+1));}
                rain.Tick(.61f);Check(!rain.IsCasting&&rain.ShotsLaunched==10,"Exactly ten launches, then recovery");
                var drops=UnityEngine.Object.FindObjectsByType<AcidRaindrop>(FindObjectsSortMode.None).Where(d=>(d.transform.position-origin).sqrMagnitude<10000).ToArray();
                Check(drops.Length==10,"Ten projectiles, ten warnings");
                foreach(var d in drops){owned.Add(d.gameObject);Check(d.Warning!=null&&Mathf.Abs(d.Warning.Radius-rain.blastRadius)<.001f,"Warning uses actual damage radius");}
                var direct=drops.First(d=>(d.TargetPoint-origin).sqrMagnitude<.01f);
                Vector3 locked=direct.TargetPoint;direct.Tick(.3f);float age=direct.Age;Vector3 position=direct.transform.position;
                Time.timeScale=0;direct.Tick(2);rain.Tick(2);Check(direct.Age==age&&direct.transform.position==position,"Pause freezes flight");Time.timeScale=1;
                Move(player,origin+Vector3.right*5);direct.Tick(.4f);Check(direct.TargetPoint==locked,"Warning must not follow a dodging player");
                direct.Tick(.46f);Check(direct.Falling,"Flight switches to descent");
                direct.Tick(.1f);Check(Mathf.Abs(direct.Velocity.x)<.001f&&Mathf.Abs(direct.Velocity.z)<.001f&&direct.Velocity.y<-27.9f,"Descent is strictly vertical at 28 m/s");
                Check(player.health==100&&direct.Warning!=null,"No damage before impact");
                Move(player,origin);
                var extra=new GameObject("Extra player hitbox");owned.Add(extra);extra.transform.SetParent(player.transform,false);extra.AddComponent<SphereCollider>().radius=.45f;Physics.SyncTransforms();
                Finish(direct);Check(direct.ImpactCount==1&&Mathf.Abs(player.health-78)<.01f,"One 22-damage hit despite multiple colliders");
                Check(direct.Warning==null,"Impact removes its warning");Check(player.KnockbackVelocity.magnitude>4.4f,"Impact knockback");
                float hp=player.health;direct.Tick(10);Check(player.health==hp,"No repeated impact damage");
                Check(direct.SpawnedPool!=null,"Impact creates pool");owned.Add(direct.SpawnedPool.gameObject);
                direct.SpawnedPool.Tick(1);Check(Mathf.Abs(player.health-70)<.01f,"Pool applies 8 DPS once per target");
                Move(player,origin+Vector3.right*8);direct.SpawnedPool.Tick(1);Check(Mathf.Abs(player.health-70)<.01f,"Stepping out ends DoT");
                rain.Cancel();Check(rain.ActiveDrops==0&&drops.All(d=>d.Spent&&d.Warning==null),"Caster cancellation removes all unfinished drops and warnings");

                // A solid wall between blast and capsule must block the explosion.
                player.health=100;Move(player,origin+Vector3.right*1.2f);
                var wall=Cube("Blast occluder",origin+new Vector3(.6f,1.5f,0),new Vector3(.16f,3,5));owned.Add(wall);Physics.SyncTransforms();
                var blocked=Drop(rain,origin,owned);Finish(blocked);Check(player.health==100,"AoE cannot pass through a wall");
                if(blocked.SpawnedPool!=null)owned.Add(blocked.SpawnedPool.gameObject);wall.SetActive(false);

                // A low roof is inside the blast radius: its collider must protect the player below.
                Move(player,origin);var roof=Cube("Rain interception roof",origin+Vector3.up*2.05f,new Vector3(5,.1f,5));owned.Add(roof);Physics.SyncTransforms();
                var intercepted=Drop(rain,origin,owned);Finish(intercepted);
                Check(intercepted.ImpactCount==1&&player.health==100,"Roof intercepts rain and blocks damage below");
                Check(intercepted.SpawnedPool!=null&&intercepted.SpawnedPool.transform.position.y>2,"Pool stays on roof");owned.Add(intercepted.SpawnedPool.gameObject);roof.SetActive(false);
                Physics.SyncTransforms();
                var cancelled=Drop(rain,origin,owned);var warning=cancelled.Warning;cancelled.Cancel();
                Check(cancelled.Spent&&cancelled.ImpactCount==0&&!warning.gameObject.activeSelf,"Cancellation removes warning without exploding");
                var expired=Drop(rain,origin,owned);expired.maxLifetime=1.3f;expired.Tick(2);
                Check(expired.Spent&&expired.ImpactCount==0&&expired.Warning==null,"Lifetime expiry removes its warning without damage");

                // Compare actual knockback integrator at normal and severely reduced frame rates.
                foreach(float dt in new[]{1f/120,1f/30,.25f})
                {
                    player.ReceiveToxicImpact(1,Vector3.forward,6);float distance=0;
                    for(int i=0;i<Mathf.CeilToInt(1/dt);i++)distance+=player.ConsumeKnockbackStep(dt).z;
                    Check(Mathf.Abs(distance-36f/26)<.001f,"Frame-independent knockback distance at dt="+dt);
                }
                Debug.Log("ACID_RAIN_PASS: 10 staggered abdomen launches; locked warnings; vertical descent; pause; one AoE hit; DoT; wall/roof; cancel; knockback integration");
            }
            finally
            {
                Time.timeScale=1;if(rain!=null)rain.Cancel();
                foreach(var go in owned)if(go!=null)UnityEngine.Object.DestroyImmediate(go);
                foreach(var pool in UnityEngine.Object.FindObjectsByType<AcidPool>(FindObjectsSortMode.None))if((pool.transform.position-origin).sqrMagnitude<10000)UnityEngine.Object.DestroyImmediate(pool.gameObject);
                foreach(var effect in UnityEngine.Object.FindObjectsByType<ToxicEffectLifetime>(FindObjectsSortMode.None))if((effect.transform.position-origin).sqrMagnitude<10000)UnityEngine.Object.DestroyImmediate(effect.gameObject);
                foreach(var trail in UnityEngine.Object.FindObjectsByType<AcidRainTrailLifetime>(FindObjectsSortMode.None))if((trail.transform.position-origin).sqrMagnitude<10000)UnityEngine.Object.DestroyImmediate(trail.gameObject);
                player.ConsumeKnockbackStep(1);player.GetComponent<SurvivorHitFeedback>()?.Clear();
                player.health=previousHealth;player.PracticeInvulnerable=previousGod;Move(player,previousPosition);player.enabled=previousEnabled;
            }
        }
        static AcidRaindrop Drop(BossAcidRain rain,Vector3 point,List<GameObject> owned)
        {
            // Probe below the possible roof so this test proves that descent handles new obstructions.
            Check(AcidPool.TryGround(point+Vector3.up*.5f,1,rain.groundMask,out var ground),"Test floor exists");
            var go=new GameObject("Manual rain validation");owned.Add(go);go.transform.position=rain.LaunchPosition;
            var drop=go.AddComponent<AcidRaindrop>();drop.Launch(rain,ground,1.15f,18,28);return drop;
        }
        static void Finish(AcidRaindrop drop){for(int i=0;i<50&&!drop.Spent;i++)drop.Tick(.1f);Check(drop.Spent,"Projectile must resolve");}
        static GameObject Cube(string label,Vector3 position,Vector3 scale)
        {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=label;go.transform.position=position;go.transform.localScale=scale;return go;}
    }
}
