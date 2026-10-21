using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    public static class SpiderBossArenaValidation
    {
        static void Check(bool value,string message){if(!value)throw new Exception("SPIDER_ARENA_FAIL: "+message);}
        static void Move(Survivor p,Vector3 position){var c=p.GetComponent<CharacterController>();c.enabled=false;p.transform.position=position;c.enabled=true;Physics.SyncTransforms();}
        [MenuItem("Forest Survival/Spider Boss/Validate Arena Combat (Play Mode)")]
        public static void Run()
        {
            var arena=UnityEngine.Object.FindFirstObjectByType<SpiderBossArena>();Check(Application.isPlaying&&arena!=null,"Open arena in Play Mode");
            var round=arena.Round;round.Menu.Resume();var player=round.player;var oldPosition=player.transform.position;float oldHP=player.health;bool oldGod=player.PracticeInvulnerable,oldEnabled=player.enabled;
            SpiderBossCombat boss=null;GameObject floor=null;var origin=new Vector3(500,.05f,500);
            try
            {
                player.enabled=false;player.PracticeInvulnerable=false;player.health=100;
                var feedback=player.GetComponent<SurvivorHitFeedback>();feedback.Clear();int pulses=feedback.PulseCount;
                floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(500,-.1f,505);floor.transform.localScale=new Vector3(30,.2f,30);
                boss=UnityEngine.Object.Instantiate(Resources.Load<SpiderBossCombat>("SpiderBoss/BossNhenCombat"),arena.Boss.transform.position,Quaternion.identity);
                boss.GetComponent<NavMeshAgent>().enabled=false;boss.transform.position=origin;boss.Initialize(round);boss.enabled=false;boss.automaticAI=false;
                Move(player,origin+Vector3.forward*10);Physics.SyncTransforms();
                Check(boss.rig.bones.Length==36,"36 bones / six four-joint legs");
                for(int i=0;i<6;i++)Check(SpiderBossRig.SupportsGround(i),"Leg must be grounded "+i);
                Check(boss.StartToxic(),"Start charge");var ball=boss.HeldBall;Check(ball!=null&&ball.IsCharging,"Held projectile");
                Check(Mathf.Abs(ball.speed-16.2f)<.001f,"Projectile speed x1.8");
                float before=ball.ChargeProgress;Time.timeScale=0;boss.Tick(.5f);ball.Tick(.5f);Check(ball.ChargeProgress==before&&boss.ShotsFired==0,"Pause freezes charge");Time.timeScale=1;
                for(int i=0;i<121;i++){ball.Tick(1f/60);boss.Tick(1f/60);}
                Check(boss.ShotsFired==1&&!ball.IsCharging,"One release after 2s");
                Check(ball.transform.parent==round.transform,"Detached from boss on launch");
                for(int i=0;i<180&&!ball.Spent;i++)ball.Tick(1f/60);
                Check(ball.Spent&&Mathf.Abs(player.health-82)<.01f,"Direct hit must deal 18");
                Check(Mathf.Abs(player.KnockbackVelocity.magnitude-6)<.01f&&player.KnockbackVelocity.z>5.9f,"Direct hit pushes along projectile flight");
                Check(player.DamageFlash>=.69f,"Direct hit triggers camera/red feedback");
                var pool=ball.SpawnedPool;Check(pool!=null,"Hit spawns grounded pool");
                pool.Tick(.5f);Check(Mathf.Abs(player.health-78)<.01f,"Pool deals 4 per half-second");
                Check(feedback.PulseCount==pulses+1&&player.PoisonFlash>.99f,"Poison pulse begins with damage");
                Vector3 knockback=player.KnockbackVelocity;feedback.Tick(.49f);pool.Tick(.5f);
                Check(feedback.PulseCount==pulses+1&&player.PoisonFlash==0,"No rapid flash from half-second damage ticks");
                feedback.Tick(.51f);pool.Tick(.5f);Check(feedback.PulseCount==pulses+2&&player.PoisonFlash>.99f,"Green pulses once per second");
                Check(player.KnockbackVelocity==knockback,"DoT does not repeatedly knock back");
                Time.timeScale=0;feedback.Tick(1);Check(player.PoisonFlash>.99f,"Pause freezes green pulse");Time.timeScale=1;feedback.Tick(.4f);Check(player.PoisonFlash==0,"Green fades out");
                Move(player,origin+new Vector3(5,0,10));pool.Tick(.5f);Check(Mathf.Abs(player.health-70)<.01f,"Leaving pool stops damage");
                // Aim locks for the last quarter of charge: strafing then must miss.
                Move(player,origin+Vector3.forward*10);Check(boss.StartToxic(),"Second charge");var miss=boss.HeldBall;
                for(int i=0;i<96;i++){miss.Tick(1f/60);boss.Tick(1f/60);}
                Move(player,origin+new Vector3(5,0,10));
                for(int i=0;i<26;i++){miss.Tick(1f/60);boss.Tick(1f/60);}
                float hp=player.health;for(int i=0;i<150&&!miss.Spent;i++)miss.Tick(1f/60);Check(player.health==hp,"Strafe after aim lock avoids direct hit");
                UnityEngine.Object.DestroyImmediate(miss.gameObject);
                // Tip sweep must hit only once in a swing; alternate front legs.
                for(int side=0;side<2;side++)
                {
                    player.health=100;Move(player,origin+Vector3.forward*2.68f);Check(boss.StartMelee(),"Start melee");int hits=boss.MeleeHits;
                    for(int i=0;i<114;i++)boss.Tick(1f/60);
                    Check(boss.MeleeHits==hits+1,"Exactly one contact per swing "+side);
                    // Survivor has a real-time hit grace period; check damage on the first swing.
                    if(side==0)Check(player.health<100,"Melee damages production player");
                }
                Move(player,origin+Vector3.forward*10);boss.StartMelee();int prior=boss.MeleeHits;for(int i=0;i<114;i++)boss.Tick(1f/60);Check(boss.MeleeHits==prior,"Melee misses outside range");
                // Gun/knife paths both query IDamageable from collider parents.
                var target=boss.GetComponent<Collider>().GetComponentInParent<IDamageable>();float health=boss.Health;target.TakeDamage(25,boss.transform.position);Check(boss.Health==health-25,"Player weapon damage receiver");
                boss.StartToxic();var held=boss.HeldBall;target.TakeDamage(99999,boss.transform.position);Check(boss.CurrentState==SpiderBossCombat.State.Dead&&boss.HeldBall==null,"Death cancels held skill");
                Check(!boss.GetComponent<Collider>().enabled,"Dead boss stops blocking");boss.Tick(3);Check(boss.ShotsFired==2,"No shots after death");
                Debug.Log("SPIDER_ARENA_PASS six legs; charge/pause/release; speed=16.2; hit=18 + knockback=6 + red/shake; DoT=4; green=1Hz; dodge; melee both sides once; weapon damage; death cancel");
            }
            finally
            {
                Time.timeScale=1;player.health=oldHP;player.PracticeInvulnerable=oldGod;Move(player,oldPosition);player.enabled=oldEnabled;
                player.GetComponent<SurvivorHitFeedback>().Clear();
                foreach(var b in UnityEngine.Object.FindObjectsByType<ToxicBallController>(FindObjectsSortMode.None))if(b.transform.position.x>400)UnityEngine.Object.DestroyImmediate(b.gameObject);
                foreach(var p in UnityEngine.Object.FindObjectsByType<AcidPool>(FindObjectsSortMode.None))if(p.transform.position.x>400)UnityEngine.Object.DestroyImmediate(p.gameObject);
                if(boss!=null)UnityEngine.Object.DestroyImmediate(boss.gameObject);if(floor!=null)UnityEngine.Object.DestroyImmediate(floor);
            }
        }
    }
}
