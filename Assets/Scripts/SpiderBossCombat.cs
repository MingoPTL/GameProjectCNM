using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival
{
    [RequireComponent(typeof(NavMeshAgent),typeof(CapsuleCollider))]
    public sealed class SpiderBossCombat : MonoBehaviour,IDamageable
    {
        // The capsule reaches y=2 + 3.7/2 above the root, including its raised base.
        public const float NavigationRadius = .9f, NavigationHeight = 3.85f;
        public enum State { Chase, Melee, Charge, Spit, Recover, Dead, Rain }
        public SpiderBossRig rig;
        public ToxicBallController projectile;
        public BossAcidRain acidRain;
        public float maxHealth=1800,moveSpeed=4.48f,meleeDamage=24,skillCooldown=6;
        public float Health {get;private set;}
        public State CurrentState {get;private set;}
        public int ShotsFired {get;private set;}
        public int MeleeHits {get;private set;}
        public ToxicBallController HeldBall=>held;
        public bool automaticAI=true;
        public float HealthFraction=>Health/Mathf.Max(1,maxHealth);
        public bool Running=>round!=null&&round.SimulationRunning;
        ForestRound round;
        Survivor player;
        NavMeshAgent agent;
        ToxicBallController held;
        float elapsed,cooldown=2,pathWait,walkTime;
        bool right,hit,aimLocked,rainNext=true;
        Vector3 aim,previousTip;
        Renderer[] renderers;
        MaterialPropertyBlock tint;
        float flash;
        public void Initialize(ForestRound owner)
        {
            round=owner;player=owner.player;Health=maxHealth;rig.autoAnimate=false;
            agent=GetComponent<NavMeshAgent>();
            bool enableAgent=agent.enabled;agent.enabled=false;
            agent.agentTypeID=owner.NightDirector.Navigation.SpiderAgentTypeID;
            agent.radius=NavigationRadius;agent.height=NavigationHeight;agent.speed=moveSpeed;agent.acceleration=8;agent.angularSpeed=160;agent.stoppingDistance=2.8f;agent.updateRotation=false;
            agent.enabled=enableAgent;
            var capsule=GetComponent<CapsuleCollider>();capsule.center=new Vector3(0,2,0);capsule.height=3.7f;capsule.radius=.85f;
            renderers=rig.GetComponentsInChildren<Renderer>();tint=new MaterialPropertyBlock();
            if(acidRain==null)acidRain=GetComponent<BossAcidRain>();
            if(acidRain==null)acidRain=gameObject.AddComponent<BossAcidRain>();
            acidRain.Initialize(this);
            Change(State.Chase);
        }
        void StopAgent(bool stop){if(agent!=null&&agent.enabled&&agent.isOnNavMesh)agent.isStopped=stop;}
        void Update()=>Tick(Time.deltaTime);
        public void Tick(float dt)
        {
            if(round==null||dt<=0)return;
            if(!Running){StopAgent(true);return;}
            elapsed+=dt;cooldown-=dt;flash=Mathf.Max(0,flash-dt);
            tint.SetColor("_Color",flash>0?new Color(1.4f,.7f,.5f):Color.white);foreach(var r in renderers)if(r!=null)r.SetPropertyBlock(tint);
            if(CurrentState==State.Dead){rig.Sample(SpiderBossRig.Motion.Dead,Mathf.Min(elapsed,1.59f));StopAgent(true);return;}
            if(CurrentState==State.Chase)
            {
                if(!automaticAI){StopAgent(true);rig.Sample(SpiderBossRig.Motion.Idle,elapsed);return;}
                float distance=Vector3.Distance(transform.position,player.transform.position);
                Face(player.transform.position,dt);
                bool visible=HasLineOfSight();
                if(distance<3.3f&&visible){StartMelee();return;}
                if(distance<19&&cooldown<=0&&visible)
                {
                    bool started=rainNext?StartAcidRain():StartToxic();
                    if(started){rainNext=!rainNext;return;}
                }
                StopAgent(false);pathWait-=dt;
                if(pathWait<=0&&agent.enabled&&agent.isOnNavMesh)
                {
                    if(round.NightDirector.Navigation.TrySpiderDestination(player.transform.position,out var destination))agent.SetDestination(destination.position);
                    else agent.ResetPath();
                    pathWait=.25f;
                }
                walkTime+=dt*Mathf.Clamp(agent.velocity.magnitude/moveSpeed,0,1.5f);
                rig.Sample(agent.velocity.sqrMagnitude>.03f?SpiderBossRig.Motion.Walk:SpiderBossRig.Motion.Idle,walkTime);
                return;
            }
            StopAgent(true);
            if(CurrentState==State.Rain)
            {
                rig.SampleRain(acidRain.CastAge,acidRain.windup,(acidRain.shotCount-1)*acidRain.shotInterval+.6f,acidRain.LaunchPulse);
                if(!acidRain.IsCasting){cooldown=skillCooldown+2;Change(State.Recover);}
            }
            else if(CurrentState==State.Charge)
            {
                if(held==null){Change(State.Recover);return;}
                if(!aimLocked){Face(player.transform.position,dt);aim=player.transform.position+Vector3.up*.85f;if(held.ChargeProgress>=.75f)aimLocked=true;}
                rig.Sample(SpiderBossRig.Motion.Charge,Mathf.Min(elapsed,1.99f));
                held.transform.position=MouthPosition;held.transform.rotation=Quaternion.LookRotation(aim-held.transform.position);
                if(held.ChargeProgress>=1)
                {
                    held.transform.SetParent(round.transform,true);held.Release(aim-held.transform.position);held=null;ShotsFired++;cooldown=skillCooldown;Change(State.Spit);
                }
            }
            else if(CurrentState==State.Melee)
            {
                rig.Sample(SpiderBossRig.Motion.Attack,Mathf.Min(elapsed,SpiderBossRig.AttackDuration-.001f),right);
                float phase=elapsed/SpiderBossRig.AttackDuration;
                if(!hit&&phase>=SpiderBossRig.ContactStart&&phase<=SpiderBossRig.ContactEnd&&
                    CreatureCombat.TouchesPlayer(player,previousTip,rig.StrikeTip.position,.6f)&&HasLineOfSight())
                {hit=true;MeleeHits++;player.ReceiveMeleeImpact(meleeDamage,transform.position,4);}
                previousTip=rig.StrikeTip.position;
                if(elapsed>=SpiderBossRig.AttackDuration)Change(State.Recover);
            }
            else if(CurrentState==State.Spit)
            {rig.Sample(SpiderBossRig.Motion.Spit,Mathf.Min(elapsed,.649f));if(elapsed>=.65f)Change(State.Recover);}
            else{rig.Sample(SpiderBossRig.Motion.Idle,elapsed);if(elapsed>.65f)Change(State.Chase);}
        }
        public Vector3 MouthPosition=>rig.bones[3].TransformPoint(new Vector3(0,-.25f,.95f));
        bool HasLineOfSight()=>CreatureCombat.ClearPath(MouthPosition,player.transform.position+Vector3.up*.85f,transform,player);
        void Face(Vector3 target,float dt){Vector3 d=target-transform.position;d.y=0;if(d.sqrMagnitude>.001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(d),140*dt);}
        void Change(State state){CurrentState=state;elapsed=0;hit=false;}
        public bool StartToxic()
        {
            if(Health<=0||!Running||projectile==null||CurrentState==State.Charge||CurrentState==State.Rain||held!=null)return false;
            StopAgent(true);aim=player.transform.position+Vector3.up*.85f;aimLocked=false;Change(State.Charge);
            held=Instantiate(projectile,MouthPosition,transform.rotation,transform);held.transform.localScale=Vector3.one*1.25f;held.BeginCharge(transform);return true;
        }
        public bool StartMelee()
        {
            if(Health<=0||!Running||held!=null||CurrentState==State.Rain)return false;
            right=!right;Change(State.Melee);StopAgent(true);rig.Sample(SpiderBossRig.Motion.Attack,0,right);previousTip=rig.StrikeTip.position;return true;
        }
        public bool StartAcidRain()
        {
            if(Health<=0||!Running||held!=null||CurrentState==State.Melee||CurrentState==State.Rain||acidRain==null)return false;
            if(!acidRain.TryCast(player))return false;
            StopAgent(true);Change(State.Rain);return true;
        }
        public void TakeDamage(float amount,Vector3 hitPoint)
        {
            if(amount<=0||Health<=0||!Running)return;
            Health=Mathf.Max(0,Health-amount);flash=.12f;
            if(Health<=0)
            {CancelCharge();if(acidRain!=null)acidRain.Cancel();Change(State.Dead);StopAgent(true);foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;round.NightDirector.RegisterSpiderDeath(this);}
        }
        void CancelCharge(){if(held!=null){Destroy(held.gameObject);held=null;}}
        void OnDestroy(){CancelCharge();if(acidRain!=null)acidRain.Cancel();}
    }
}
