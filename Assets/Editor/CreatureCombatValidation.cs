using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    public static class CreatureCombatValidation
    {
        static int checks;
        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static void Check(bool ok, string message) { if (!ok) throw new Exception("CREATURE FAIL: " + message); checks++; }
        static void Set(object o,string name,object value) => o.GetType().GetField(name,Private).SetValue(o,value);
        static object Call(object o,string name,params object[] args) => o.GetType().GetMethod(name,Private).Invoke(o,args);

        [MenuItem("Forest Survival/Validate Creatures/Combat (Play Mode)")]
        public static void Run()
        {
            var round = ForestRound.Active;
            if (!Application.isPlaying || round == null) throw new Exception("Enter ForestPrototype Play Mode first.");
            checks = 0; round.Menu.Resume(); round.enabled = false; round.player.enabled = false; round.Menu.enabled = false;
            Time.timeScale = 0;
            var player = round.player; var controller = player.GetComponent<CharacterController>();
            Vector3 originalPosition = player.transform.position;
            controller.enabled = false;
            var spawned = new List<GameObject>();
            try
            {
                Check(round.SimulationRunning, "simulation enabled");
                Check(CreatureCombat.SegmentDistance(Vector3.zero,Vector3.forward,Vector3.right,Vector3.right+Vector3.forward) == 1, "parallel segment distance");
                Check(CreatureCombat.SegmentDistance(Vector3.left,Vector3.right,Vector3.back,Vector3.forward) < .0001f, "crossed segment distance");
                Vector3 clearing = new Vector3(0,round.Landscape.Height(0,-10),-10);
                Check(NavMesh.SamplePosition(clearing,out NavMeshHit point,3,ForestNavigation.HumanoidFilter),"test clearing navigable");
                string[] names = {"Soi","ThayMa2","BossNai"};
                for(int k=0;k<3;k++)
                {
                    var prefab=Resources.Load<GameObject>("Creatures/"+names[k]);
                    Check(prefab != null,names[k]+" prefab exists");
                    var root=new GameObject("Creature validation "+names[k]);spawned.Add(root);root.transform.position=point.position;
                    UnityEngine.Object.Instantiate(prefab,root.transform,false);
                    var enemy=root.AddComponent<ForestEnemy>();enemy.Initialize(round.NightDirector,(CreatureKind)k);enemy.enabled=false;
                    var agent=enemy.GetComponent<NavMeshAgent>();var rig=enemy.GetComponentInChildren<CreatureRig>();
                    Check(agent.isOnNavMesh && rig.bones.Length==(k==2?BossRigUpgrade.BoneCount:18),names[k]+" navigation and rig ready");
                    Check(rig.GetComponent<LODGroup>().lodCount==2,names[k]+" has two LODs");
                    foreach(var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        Check(skin.sharedMaterial.mainTexture != null,names[k]+" texture linked");
                        Check(skin.sharedMesh.triangles.Length/3<150000,names[k]+" reduced triangle budget");
                    }
                    float distance=k==0?1.45f:k==1?1.25f:enemy.MeleeRange;
                    player.transform.position=point.position+Vector3.forward*distance;player.health=100;
                    Set(player,"impactRecoveryUntil",-1f);Physics.SyncTransforms();
                    Call(enemy,"BeginAttack");enemy.Tick(enemy.AttackDuration*.3f);
                    Check(player.health==100,names[k]+" anticipation has no damage");
                    for(int i=0;i<45;i++)enemy.Tick(.025f);
                    Check(Mathf.Abs(player.health-(100-enemy.AttackDamage))<.01f,names[k]+" attack contacts player exactly once (HP="+player.health+")");
                    for(int hand=0;hand<2;hand++)
                    {
                        agent.Warp(point.position);root.transform.rotation=Quaternion.identity;
                        player.transform.position=point.position+Vector3.forward*(enemy.MeleeRange-.01f);player.health=100;
                        Set(player,"impactRecoveryUntil",-1f);Set(enemy,"attackVariant",hand);
                        Call(enemy,"ChangeState",ForestEnemy.State.Chase,0f);Physics.SyncTransforms();enemy.Tick(.01f);
                        Check(enemy.CurrentState==ForestEnemy.State.Attack,names[k]+" AI starts melee at intended range");
                        for(int i=0;i<80;i++)enemy.Tick(.02f);
                        Check(player.health==100-enemy.AttackDamage,names[k]+" AI-started attack reaches target, hand "+hand);
                    }
                    // Leaving the committed attack arc must avoid contact.
                    agent.Warp(point.position);player.transform.position=point.position+Vector3.forward*distance;player.health=100;
                    Set(player,"impactRecoveryUntil",-1f);Physics.SyncTransforms();Call(enemy,"BeginAttack");enemy.Tick(enemy.AttackDuration*.30f);
                    player.transform.position=point.position+Vector3.right*5;Physics.SyncTransforms();
                    for(int i=0;i<80;i++)enemy.Tick(.025f);
                    Check(player.health==100,names[k]+" committed swing can be dodged");
                    // New runtime obstacle exercises physical casts independently of baked navigation.
                    var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);spawned.Add(wall);
                    wall.transform.position=point.position+new Vector3(0,1.5f,.8f);wall.transform.localScale=new Vector3(6,3,.18f);
                    agent.Warp(point.position);player.transform.position=point.position+Vector3.forward*distance;player.health=100;
                    Set(player,"impactRecoveryUntil",-1f);Physics.SyncTransforms();Call(enemy,"BeginAttack");
                    for(int i=0;i<80;i++)enemy.Tick(.025f);
                    Check(player.health==100,names[k]+" cannot melee through wall");
                    agent.Warp(point.position);Physics.SyncTransforms();
                    Check((bool)Call(enemy,"MoveSwept",Vector3.forward,3f),names[k]+" swept movement detects wall");
                    Check(agent.nextPosition.z < point.position.z+.8f,names[k]+" stays outside wall");
                    UnityEngine.Object.DestroyImmediate(wall);
                    var ally=new GameObject("Vision ally");spawned.Add(ally);ally.transform.position=point.position+Vector3.forward*.7f;
                    ally.AddComponent<ForestEnemy>().enabled=false;Physics.SyncTransforms();
                    Check((bool)Call(enemy,"HasSight"),names[k]+" allies do not hide target");UnityEngine.Object.DestroyImmediate(ally);
                    // Pause freezes attack clock and pose, including a pending ranged cast.
                    agent.Warp(point.position);player.transform.position=point.position+Vector3.forward*5;
                    Call(enemy,"BeginAttack");enemy.Tick(.1f);float before=enemy.AttackProgress;
                    player.SetInventory(true);enemy.Tick(2);
                    Check(enemy.AttackProgress==before,names[k]+" inventory freezes attack");player.SetInventory(false);
                    if(k==2) { Ranged(round,enemy,point.position,spawned); BossSmashValidation.RunForBoss(round,enemy,point.position); }
                    FireballController[] deathBalls=null;
                    if(k==2)
                    {
                        Call(enemy,"BeginRanged");enemy.Tick(2);
                        Call(enemy,"BeginRanged");
                        deathBalls=UnityEngine.Object.FindObjectsByType<FireballController>(FindObjectsSortMode.None);
                        Check(deathBalls.Length==4,"death test includes two flying and two charging fireballs");
                        Call(enemy,"BeginGroundSmash");enemy.Tick(round.NightDirector.Config.dashWarning+.26f);enemy.Tick(.3f);
                        Check(enemy.IsAirborne,"death test interrupts an airborne boss");
                    }
                    enemy.TakeDamage(10000,enemy.transform.position);
                    if(k==2)Check(!enemy.IsAirborne && agent.updatePosition,"death restores navigation ownership without landing attack");
                    if(deathBalls!=null)
                    {
                        foreach(var ball in deathBalls){ball.Tick(.02f);Check(ball.Spent,"boss death cancels held or flying fireball");}
                        ClearFireballs();
                    }
                    Check(enemy.CurrentState==ForestEnemy.State.Dead && !enemy.GetComponent<Collider>().enabled,names[k]+" death disables combat collider");
                    enemy.Tick(.55f);Check(rig.bones[0].localRotation!=rig.restRotations[0],names[k]+" death visibly falls");
                    root.SetActive(false);
                }
                Debug.Log("CREATURE_COMBAT_PASS checks="+checks);
            }
            finally
            {
                foreach(var go in spawned)if(go!=null)UnityEngine.Object.DestroyImmediate(go);
                ClearFireballs();
                player.transform.position=originalPosition;player.health=100;controller.enabled=true;
                Set(player,"impactVelocity",Vector3.zero);Set(player,"impactRecoveryUntil",-1f);
                player.SetInventory(false);round.enabled=true;player.enabled=true;round.Menu.enabled=true;Time.timeScale=1;
                player.SetInventory(true);
            }
        }
        static void Ranged(ForestRound round,ForestEnemy boss,Vector3 position,List<GameObject> objects)
        {
            var player=round.player;var agent=boss.GetComponent<NavMeshAgent>();
            var motor=player.GetComponent<CharacterController>();motor.enabled=true;Time.timeScale=1;
            agent.Warp(position);player.transform.position=position+Vector3.forward*8;player.health=100;Set(player,"impactRecoveryUntil",-1f);
            Physics.SyncTransforms();Call(boss,"BeginRanged");boss.Tick(.5f);
            var balls=UnityEngine.Object.FindObjectsByType<FireballController>(FindObjectsSortMode.None);
            Check(balls.Length==2 && balls[0].IsCharging && balls[1].IsCharging,"two held fireballs, not launched early");
            float small=balls[0].transform.localScale.x;boss.Tick(.7f);
            Check(balls[0].transform.localScale.x>small && !balls[0].GetComponent<Collider>().enabled,"held fireball grows without damage hitbox");
            var rig=boss.GetComponentInChildren<CreatureRig>();
            Check(rig.bones[8].position.y>rig.bones[6].position.y && rig.bones[11].position.y>rig.bones[9].position.y,"both hands raised above shoulders");
            Check(boss.GetComponentsInChildren<LineRenderer>(true).Length==0 && boss.SkillLabel=="BOSS NAI","no ground telegraph or dodge warning text");
            player.SetInventory(true);float phase=boss.AttackProgress;Vector3 held=balls[0].transform.position;boss.Tick(.5f);balls[0].Tick(.5f);
            Check(boss.AttackProgress==phase && balls[0].transform.position==held && balls[0].Age==0,"pause freezes charging and projectile lifetime");player.SetInventory(false);
            boss.Tick(round.NightDirector.Config.fireballChargeTime-1.2f-.04f);
            Check(balls[0].IsCharging && balls[1].IsCharging,"charge lasts configured 2 seconds");
            boss.Tick(.06f);Physics.SyncTransforms();
            Check(!balls[0].IsCharging && !balls[1].IsCharging && balls[0].GetComponent<Collider>().enabled,"both hands release together");
            Check(Mathf.Abs(balls[0].transform.localScale.x-1.15f*round.NightDirector.Config.bossFireballScale)<.01f,"released ball preserves enlarged charge size");
            boss.Tick(.02f);Check(UnityEngine.Object.FindObjectsByType<FireballController>(FindObjectsSortMode.None).Length==2,"release happens once");
            foreach(var ball in balls){objects.Add(ball.gameObject);ball.enabled=false;}
            balls[0].Tick(2);
            Check(player.health==100-round.NightDirector.Config.rangedDamage,"swept projectile reaches player on a long frame");
            ClearFireballs();
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);objects.Add(wall);
            wall.transform.position=position+new Vector3(0,2,4);wall.transform.localScale=new Vector3(6,4,.2f);Physics.SyncTransforms();
            player.health=100;Set(player,"impactRecoveryUntil",-1f);
            Call(boss,"BeginRanged");boss.Tick(10);
            balls=UnityEngine.Object.FindObjectsByType<FireballController>(FindObjectsSortMode.None);
            Check(balls.Length==2 && !balls[0].IsCharging && !balls[1].IsCharging,"long frame releases exactly two and exits cast");
            foreach(var ball in balls)ball.Tick(2);
            Check(player.health==100,"projectile stops at wall before reaching player");
            ClearFireballs();UnityEngine.Object.DestroyImmediate(wall);

            Call(boss,"BeginRanged");boss.Tick(round.NightDirector.Config.fireballChargeTime*.84f);player.transform.position+=Vector3.right*5;Physics.SyncTransforms();boss.Tick(.5f);
            balls=UnityEngine.Object.FindObjectsByType<FireballController>(FindObjectsSortMode.None);
            foreach(var ball in balls)ball.Tick(2);
            Check(player.health==100,"sideways dodge after aim lock avoids both fireballs");ClearFireballs();
            Call(boss,"BeginRanged");Call(boss,"ChangeState",ForestEnemy.State.Stunned,.2f);
            Check(UnityEngine.Object.FindObjectsByType<FireballController>(FindObjectsSortMode.None).Length==0,"interrupted cast removes both held fireballs");
            motor.enabled=false;Time.timeScale=0;
        }
        static void ClearFireballs()
        {
            foreach(var ball in UnityEngine.Object.FindObjectsByType<FireballController>(FindObjectsInactive.Include,FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(ball.gameObject);
            foreach(var effect in UnityEngine.Object.FindObjectsByType<FireballImpact>(FindObjectsInactive.Include,FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(effect.gameObject);
        }
    }
}
