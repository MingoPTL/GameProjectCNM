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
                Check(NavMesh.SamplePosition(clearing,out NavMeshHit point,3,NavMesh.AllAreas),"test clearing navigable");
                string[] names = {"Soi","ThayMa2","BossNai"};
                for(int k=0;k<3;k++)
                {
                    var prefab=Resources.Load<GameObject>("Creatures/"+names[k]);
                    Check(prefab != null,names[k]+" prefab exists");
                    var root=new GameObject("Creature validation "+names[k]);spawned.Add(root);root.transform.position=point.position;
                    UnityEngine.Object.Instantiate(prefab,root.transform,false);
                    var enemy=root.AddComponent<ForestEnemy>();enemy.Initialize(round.NightDirector,(CreatureKind)k);enemy.enabled=false;
                    var agent=enemy.GetComponent<NavMeshAgent>();var rig=enemy.GetComponentInChildren<CreatureRig>();
                    Check(agent.isOnNavMesh && rig.bones.Length==18,names[k]+" navigation and rig ready");
                    Check(rig.GetComponent<LODGroup>().lodCount==2,names[k]+" has two LODs");
                    foreach(var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        Check(skin.sharedMaterial.mainTexture != null,names[k]+" texture linked");
                        Check(skin.sharedMesh.triangles.Length/3<150000,names[k]+" reduced triangle budget");
                    }
                    float distance=k==0?1.45f:k==1?1.25f:1.8f;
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
                    if(k==2) { Ranged(round,enemy,point.position,spawned); Charge(round,enemy,point.position,spawned); }
                    enemy.TakeDamage(10000,enemy.transform.position);
                    Check(enemy.CurrentState==ForestEnemy.State.Dead && !enemy.GetComponent<Collider>().enabled,names[k]+" death disables combat collider");
                    enemy.Tick(.55f);Check(rig.bones[0].localRotation!=rig.restRotations[0],names[k]+" death visibly falls");
                    root.SetActive(false);
                }
                Debug.Log("CREATURE_COMBAT_PASS checks="+checks);
            }
            finally
            {
                foreach(var go in spawned)if(go!=null)UnityEngine.Object.DestroyImmediate(go);
                foreach(var bolt in UnityEngine.Object.FindObjectsByType<AntlerBolt>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(bolt.gameObject);
                player.transform.position=originalPosition;player.health=100;controller.enabled=true;
                Set(player,"impactVelocity",Vector3.zero);Set(player,"impactRecoveryUntil",-1f);
                player.SetInventory(false);round.enabled=true;player.enabled=true;round.Menu.enabled=true;Time.timeScale=1;
                player.SetInventory(true);
            }
        }
        static void Ranged(ForestRound round,ForestEnemy boss,Vector3 position,List<GameObject> objects)
        {
            var player=round.player;var agent=boss.GetComponent<NavMeshAgent>();
            agent.Warp(position);player.transform.position=position+Vector3.forward*8;player.health=100;Set(player,"impactRecoveryUntil",-1f);
            Physics.SyncTransforms();Call(boss,"BeginRanged");boss.Tick(.5f);
            Check(UnityEngine.Object.FindObjectsByType<AntlerBolt>(FindObjectsSortMode.None).Length==0,"ranged windup spawns no early projectiles");
            boss.Tick(.65f);
            var bolts=UnityEngine.Object.FindObjectsByType<AntlerBolt>(FindObjectsSortMode.None);
            Check(bolts.Length==3,"boss releases three visible bolts");
            foreach(var bolt in bolts) {objects.Add(bolt.gameObject);bolt.enabled=false;}
            // Test the central trajectory explicitly; delayed Destroy is irrelevant to subsequent frames.
            AntlerBolt central=null;float closest=float.MaxValue;
            foreach(var bolt in bolts)
            {
                Vector3 v=(Vector3)typeof(AntlerBolt).GetField("velocity",Private).GetValue(bolt);
                float angle=Vector3.Angle(v,player.transform.position+Vector3.up*.95f-bolt.transform.position);
                if(angle<closest){closest=angle;central=bolt;}
            }
            central.Tick(1);
            Check(player.health==100-round.NightDirector.Config.rangedDamage,"swept projectile reaches player on a long frame");
            foreach(var bolt in bolts)UnityEngine.Object.DestroyImmediate(bolt.gameObject);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);objects.Add(wall);
            wall.transform.position=position+new Vector3(0,2,4);wall.transform.localScale=new Vector3(6,4,.2f);Physics.SyncTransforms();
            player.health=100;Set(player,"impactRecoveryUntil",-1f);
            var blocked=AntlerBolt.Launch(boss,player,position+Vector3.up*2.5f,(player.transform.position+Vector3.up-position-Vector3.up*2.5f).normalized,10,18);
            objects.Add(blocked.gameObject);blocked.Tick(1);
            Check(player.health==100,"projectile stops at wall before reaching player");
            UnityEngine.Object.DestroyImmediate(blocked.gameObject);UnityEngine.Object.DestroyImmediate(wall);
        }
        static void Charge(ForestRound round,ForestEnemy boss,Vector3 position,List<GameObject> objects)
        {
            var agent=boss.GetComponent<NavMeshAgent>();var player=round.player;
            agent.Warp(position);player.transform.position=position+Vector3.forward*1.6f;player.health=100;
            Set(player,"impactRecoveryUntil",-1f);Set(boss,"dashDirection",Vector3.forward);Set(boss,"attackHit",false);
            Call(boss,"ChangeState",ForestEnemy.State.Dash,.85f);Physics.SyncTransforms();boss.Tick(.2f);
            Check(player.health==100-round.NightDirector.Config.dashDamage,"charge sweeps through player on long frame");
            boss.Tick(.02f);Check(player.health==100-round.NightDirector.Config.dashDamage,"charge hits only once");
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);objects.Add(wall);
            wall.transform.position=position+new Vector3(0,1.5f,2);wall.transform.localScale=new Vector3(6,3,.2f);
            agent.Warp(position);player.transform.position=position+Vector3.forward*4;player.health=100;
            Set(player,"impactRecoveryUntil",-1f);Set(boss,"attackHit",false);Call(boss,"ChangeState",ForestEnemy.State.Dash,.85f);
            Physics.SyncTransforms();boss.Tick(.4f);
            Check(boss.CurrentState==ForestEnemy.State.Stunned,"wall collision stuns deer boss");
            Check(player.health==100 && agent.nextPosition.z<position.z+2,"charge cannot tunnel through wall");
            UnityEngine.Object.DestroyImmediate(wall);
        }
    }
}
