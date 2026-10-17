using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    public static class BossSmashValidation
    {
        static int checks;
        static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,Private).SetValue(obj,value);
        static void Call(object obj,string name)=>obj.GetType().GetMethod(name,Private).Invoke(obj,null);
        static void Check(bool value,string reason){if(!value)throw new Exception("SMASH FAIL: "+reason);checks++;}
        public static void RunForBoss(ForestRound round,ForestEnemy boss,Vector3 position)
        {
            checks=0;
            var agent=boss.GetComponent<NavMeshAgent>();var player=round.player;var cfg=round.NightDirector.Config;
            var motor=player.GetComponent<CharacterController>();motor.enabled=true;
            var rig=boss.GetComponentInChildren<CreatureRig>();GameObject wall=null;
            try
            {
                foreach(float phase in new[]{.35f,.75f,1f})
                {
                    rig.Sample(0,ForestEnemy.State.DashWarning,phase,0,0);
                    for(int hand=8;hand<=11;hand+=3)
                    {
                        Vector3 h=rig.transform.InverseTransformPoint(rig.bones[hand].position);
                        Vector3 hip=rig.transform.InverseTransformPoint(rig.bones[0].position);
                        Check(h.z<hip.z-.2f && rig.bones[hand].position.y<rig.bones[3].position.y,"windup hands stay behind body and below head");
                    }
                }
                Vector3 takeoffHand=rig.bones[11].position;
                rig.Sample(0,ForestEnemy.State.Dash,0,0,0);
                Check(Vector3.Distance(takeoffHand,rig.bones[11].position)<.03f,"arm pose continuous across takeoff");
                rig.Sample(0,ForestEnemy.State.Dash,.5f,0,0);
                Check(rig.bones[11].position.y>rig.bones[3].position.y+.7f && rig.bones[8].position.y>rig.bones[3].position.y+.7f,"both apex fists raised clearly above head");
                float apexHand=rig.transform.InverseTransformPoint(rig.bones[11].position).y;
                rig.Sample(0,ForestEnemy.State.Dash,.70f,0,0);
                float highHand=rig.transform.InverseTransformPoint(rig.bones[11].position).y;
                rig.Sample(0,ForestEnemy.State.Dash,.90f,0,0);
                Vector3 fallingHand=rig.transform.InverseTransformPoint(rig.bones[11].position);
                Check(highHand>fallingHand.y+.6f && apexHand>fallingHand.y+.4f,"overhead arm descends through a high to low arc");
                Check(fallingHand.z>.5f,"descending fist stays in front of torso and legs");
                for(int scenario=0;scenario<3;scenario++)
                {
                    agent.Warp(position);boss.transform.rotation=Quaternion.identity;
                    player.transform.position=position+Vector3.forward*7;player.health=100;
                    Set(player,"stunRemaining",0f);Set(player,"impactVelocity",Vector3.zero);
                    Physics.SyncTransforms();Call(boss,"BeginGroundSmash");int impacts=boss.SmashImpactCount;
                    boss.OnGroundSmashImpact();Check(boss.SmashImpactCount==impacts,"early animation event cannot hit");
                    boss.Tick(.8f);Check(player.health==100,"smash windup has no damage");
                    player.SetInventory(true);float phase=boss.AttackProgress;boss.Tick(2);
                    Check(boss.AttackProgress==phase,"smash windup pauses");player.SetInventory(false);
                    boss.Tick(cfg.dashWarning+.25f-.8f+.01f);
                    Check(boss.IsAirborne && !agent.updatePosition,"leap detaches agent position");
                    boss.Tick(.25f);
                    Check(boss.IsAirborne && boss.transform.position.y>position.y+1 && player.health==100,"physical lift with no airborne contact damage");
                    Vector3 airborne=boss.transform.position;player.SetInventory(true);boss.Tick(1);
                    Check(boss.transform.position==airborne,"pause freezes ballistic position");player.SetInventory(false);
                    Vector3 point=position+new Vector3(0,0,7);
                    float offset=scenario==0?0:scenario==1?cfg.smashCenterRadius+.7f:cfg.smashOuterRadius+1;
                    motor.enabled=false;player.transform.position=point+Vector3.right*offset;motor.enabled=true;
                    Physics.SyncTransforms();
                    for(int i=0;i<150 && boss.IsAirborne;i++)boss.Tick(.02f);
                    Check(boss.CurrentState==ForestEnemy.State.GroundSmash && !boss.IsAirborne && agent.updatePosition && agent.isOnNavMesh,"landing reconnects navigation");
                    Check(Mathf.Abs(boss.LeapPeakHeight-cfg.leapHeight)<.25f,"ballistic apex within configured bounds");
                    Check(boss.SmashImpactCount==impacts && player.health==100,"feet land before fist damage");
                    boss.Tick(cfg.smashStrikeTime*(CreatureRig.SmashContactPhase-CreatureRig.SmashLandingPhase)+.001f);
                    Check(boss.SmashImpactCount==impacts+1,"one contact event per slam");
                    for(int arm=6;arm<=9;arm+=3)
                    {
                        Vector3 fist=rig.bones[arm+2].position;
                        float ground=round.Landscape.Height(fist.x,fist.z);
                        Check(Mathf.Abs(fist.y-ground-.30f*boss.BossScale)<.15f,"wrists clear ground for knuckle contact");
                        Vector3 palm=rig.bones[arm+2].TransformDirection(new Vector3(0,-.065f,.023f));
                        Check(Vector3.Angle(palm,fist-rig.bones[arm+1].position)<2,"palm aligns with forearm at contact");
                        float angle=Vector3.Angle(rig.bones[arm].position-rig.bones[arm+1].position,fist-rig.bones[arm+1].position);
                        Check(angle>75 && angle<170,"impact elbow stays within a natural bend, actual="+angle);
                    }
                    Check(UnityEngine.Object.FindObjectsByType<BossGroundCrack>(FindObjectsSortMode.None).Length>0,"impact leaves crack decal");
                    Vector3 feet=rig.transform.InverseTransformDirection(rig.bones[14].position-rig.bones[17].position);
                    Check(Mathf.Abs(feet.x)>.8f && Mathf.Abs(feet.x)<1.3f,"landing feet retain normal stance width");
                    Check(player.health==(scenario==0?100-cfg.smashDamage:100),"center heavy damage only, scenario="+scenario+" hp="+player.health);
                    Check(player.IsStunned==(scenario<2),"center/edge stun and outside safe");
                    var velocity=(Vector3)player.GetType().GetField("impactVelocity",Private).GetValue(player);
                    Check(scenario>=2?velocity==Vector3.zero:velocity.magnitude>0,"knockback only in affected area");
                    boss.OnGroundSmashImpact();boss.Tick(.02f);
                    Check(boss.SmashImpactCount==impacts+1,"duplicate event cannot double damage");ClearEffects();
                }
                wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position=position+new Vector3(0,4,2);wall.transform.localScale=new Vector3(6,8,.2f);
                agent.Warp(position);boss.transform.rotation=Quaternion.identity;player.transform.position=position+Vector3.forward*4;player.health=100;
                Set(player,"stunRemaining",0f);Physics.SyncTransforms();Call(boss,"BeginGroundSmash");boss.Tick(cfg.dashWarning+.26f);for(int i=0;i<150 && boss.IsAirborne;i++)boss.Tick(.02f);
                Check(boss.CurrentState==ForestEnemy.State.GroundSmash && agent.nextPosition.z<position.z+2,"blocked dash transitions to smash without tunneling");
                Check(player.health==100 && !player.IsStunned,"wall shields player from smash");
                UnityEngine.Object.DestroyImmediate(wall);wall=null;Physics.SyncTransforms();
                agent.Warp(position);player.transform.position=position+Vector3.forward*7;
                Call(boss,"BeginGroundSmash");boss.Tick(cfg.dashWarning+.26f);int beforeSlow=boss.SmashImpactCount;
                boss.Tick(1.2f);
                Check(!boss.IsAirborne && agent.updatePosition && boss.SmashImpactCount==beforeSlow,"long airborne frame lands without premature fist damage");
                boss.Tick(cfg.smashStrikeTime*(CreatureRig.SmashContactPhase-CreatureRig.SmashLandingPhase)+.001f);
                Check(boss.SmashImpactCount==beforeSlow+1,"long frame landing still produces exactly one delayed contact");
                agent.Warp(position);Call(boss,"BeginGroundSmash");boss.Tick(cfg.dashWarning+.26f);boss.Tick(.3f);
                int beforeCancel=boss.SmashImpactCount;
                boss.GetType().GetMethod("ChangeState",Private).Invoke(boss,new object[]{ForestEnemy.State.Stunned,.2f});
                Check(!boss.IsAirborne && agent.updatePosition && boss.SmashImpactCount==beforeCancel,"interrupt airborne attack cancels impact and restores navigation");
                Debug.Log("WENDIGO_SMASH_PASS checks="+checks);
            }
            finally
            {
                if(wall!=null)UnityEngine.Object.DestroyImmediate(wall);ClearEffects();
                motor.enabled=false;Set(player,"stunRemaining",0f);Set(player,"impactVelocity",Vector3.zero);
            }
        }
        static void ClearEffects()
        {
            foreach(var crack in UnityEngine.Object.FindObjectsByType<BossGroundCrack>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(crack.gameObject);
            foreach(var effect in UnityEngine.Object.FindObjectsByType<BossSmashImpact>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(effect.gameObject);
        }
    }
}
