using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    /// <summary>Curved upward launch, then a swept, strictly vertical descent.</summary>
    public sealed class AcidRaindrop : MonoBehaviour
    {
        [Min(.02f)] public float collisionRadius=.1f;
        [Min(1)] public float maxLifetime=8;
        public bool Spent { get; private set; }
        public bool Deflected { get; private set; }
        public bool Falling { get; private set; }
        public float Age { get; private set; }
        public Vector3 TargetPoint { get; private set; }
        public Vector3 Velocity { get; private set; }
        public AcidRainWarning Warning { get; private set; }
        public AcidPool SpawnedPool { get; private set; }
        public int ImpactCount { get; private set; }
        BossAcidRain source;
        Transform owner;
        Vector3 start,control1,control2,sky;
        float ascent,speed,expectedImpact,radius,damage,knockback,poolLife,poolDps;
        LayerMask groundMask,targetMask;
        GameObject impactPrefab;
        AcidPool poolPrefab;
        AcidRainVisual visual;
        bool initialized;
        readonly HashSet<IDamageable> damaged=new HashSet<IDamageable>();
        bool Paused=>Time.timeScale<=0||(!Deflected&&source!=null&&source.Paused)||(ForestRound.Active!=null&&!ForestRound.Active.SimulationRunning);

        public void Launch(BossAcidRain caster,RaycastHit ground,float riseTime,float height,float dropSpeed)
        {
            source=caster;owner=caster.transform;TargetPoint=ground.point;start=transform.position;
            ascent=Mathf.Max(.4f,riseTime);speed=Mathf.Max(1,dropSpeed);sky=TargetPoint+Vector3.up*Mathf.Max(4,height);
            control1=start+Vector3.up*(height*.9f);
            // Match the last Bezier tangent to the downward bullet speed: no snap at the handoff.
            control2=sky+Vector3.up*(speed*ascent/3);
            radius=Mathf.Max(.2f,caster.blastRadius);damage=caster.damage;knockback=caster.knockback;
            poolLife=caster.poolLifetime;poolDps=caster.poolDamagePerSecond;
            groundMask=caster.groundMask;targetMask=caster.targetMask;impactPrefab=caster.impactPrefab;poolPrefab=caster.poolPrefab;
            expectedImpact=ascent+height/speed;
            maxLifetime=Mathf.Max(maxLifetime,expectedImpact+2);
            Warning=AcidRainWarning.Create(ground,radius,groundMask);
            visual=gameObject.GetComponent<AcidRainVisual>();if(visual==null)visual=gameObject.AddComponent<AcidRainVisual>();
            visual.Build();initialized=true;SetHeading(Vector3.up);
        }
        void Update()
        {
            if(visual!=null)visual.SetPaused(Paused);
            Tick(Time.deltaTime);
        }
        public void Tick(float dt)
        {
            if(!initialized||Spent||Paused||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            if(!Deflected&&(source==null||!source.isActiveAndEnabled)){Cancel();return;}
            // Curved portions are substepped too, so a slow frame cannot skip a solid ceiling.
            float remaining=Mathf.Min(dt,Mathf.Max(0,maxLifetime-Age));
            while(remaining>.000001f&&!Spent)
            {
                float step=Mathf.Min(.02f,remaining);
                if(!Deflected&&Age<ascent)step=Mathf.Min(step,ascent-Age);
                remaining-=step;Age+=step;
                Vector3 next;
                if(Deflected)next=transform.position+Velocity*step;
                else if(!Falling)
                {
                    float t=Mathf.Clamp01(Age/ascent),s=1-t;
                    next=s*s*s*start+3*s*s*t*control1+3*s*t*t*control2+t*t*t*sky;
                    if(Age>=ascent-.00001f){Falling=true;next=sky;}
                }
                else next=transform.position+Vector3.down*(speed*step);
                Vector3 delta=next-transform.position;
                Velocity=delta/Mathf.Max(.000001f,step);SetHeading(Velocity);
                bool collision=Sweep(transform.position,delta,out RaycastHit hit);
                if(!Deflected&&Falling&&TryParry(transform.position,delta,collision?hit.distance:delta.magnitude))break;
                if(collision)
                {
                    // An obstructed upward launch fizzles. It never causes unannounced damage below.
                    if(!Deflected&&Age<ascent-.00001f)Cancel();else Impact(hit);
                    break;
                }
                transform.position=next;
                if(Warning!=null)Warning.SetProgress(Age/expectedImpact);
                if(visual!=null)visual.Tick(step);
            }
            if(!Spent&&Age>=maxLifetime-.00001f)Cancel();
        }
        void SetHeading(Vector3 velocity)
        {
            if(velocity.sqrMagnitude<.00001f)return;
            Vector3 forward=velocity.normalized;
            transform.rotation=Quaternion.LookRotation(forward,Mathf.Abs(forward.y)>.98f?Vector3.forward:Vector3.up);
        }
        bool Solid(Collider collider)
        {
            return collider!=null&&!collider.isTrigger&&!collider.transform.IsChildOf(transform)&&
                (owner==null||!collider.transform.IsChildOf(owner))&&collider.GetComponentInParent<IDamageable>()==null&&
                collider.GetComponentInParent<ToxicBallController>()==null&&collider.GetComponentInParent<AcidRaindrop>()==null;
        }
        bool Sweep(Vector3 from,Vector3 delta,out RaycastHit best)
        {
            best=new RaycastHit();float nearest=float.PositiveInfinity;bool found=false;
            if(delta.sqrMagnitude<.00000001f)return false;
            int mask=groundMask.value|(Deflected?targetMask.value:0);
            foreach(var hit in Physics.SphereCastAll(from,collisionRadius,delta.normalized,delta.magnitude,mask,QueryTriggerInteraction.Ignore))
                if((Solid(hit.collider)||ReflectedTarget(hit.collider))&&hit.distance<nearest){best=hit;nearest=hit.distance;found=true;}
            return found;
        }
        bool ReflectedTarget(Collider c)=>Deflected&&c!=null&&!c.isTrigger&&!c.transform.IsChildOf(transform)&&
            (owner==null||!c.transform.IsChildOf(owner))&&c.GetComponentInParent<IDamageable>()!=null;

        bool TryParry(Vector3 from,Vector3 delta,float solidDistance)
        {
            if(delta.sqrMagnitude<.00000001f)return false;
            Survivor defender=null;float nearest=solidDistance+.00001f;
            foreach(var c in Physics.OverlapSphere(from,collisionRadius,targetMask,QueryTriggerInteraction.Ignore))
            {
                var player=c.GetComponentInParent<Survivor>();
                if(player!=null){defender=player;nearest=0;break;}
            }
            foreach(var hit in Physics.SphereCastAll(from,collisionRadius,delta.normalized,delta.magnitude,targetMask,QueryTriggerInteraction.Ignore))
            {
                var player=hit.collider.GetComponentInParent<Survivor>();
                if(player!=null&&hit.distance<nearest){defender=player;nearest=hit.distance;}
            }
            if(defender==null)return false;
            // Rain falls vertically; use the caster's bearing for the same front-facing guard as fireballs.
            Vector3 incoming=owner!=null?owner.position:defender.transform.position-Velocity.normalized;
            if(!defender.TryDeflect(incoming,true))return false;
            transform.position=from+delta.normalized*nearest;
            Vector3 target=transform.position-Velocity.normalized*20;
            if(owner!=null)
            {
                var casterCollider=owner.GetComponent<Collider>();
                target=casterCollider!=null?casterCollider.bounds.center:owner.position+Vector3.up;
            }
            Vector3 reflected=target-transform.position;
            Velocity=(reflected.sqrMagnitude>.0001f?reflected.normalized:-Velocity.normalized)*speed;
            owner=defender.transform;Deflected=true;Age=0;
            damage*=FireballController.DeflectDamageMultiplier;
            RemoveWarning();SetHeading(Velocity);
            return true;
        }
        void Impact(RaycastHit hit)
        {
            if(Spent)return;
            Spent=true;ImpactCount++;RemoveWarning();
            if(impactPrefab!=null)Instantiate(impactPrefab,hit.point+hit.normal*.035f,Quaternion.FromToRotation(Vector3.up,hit.normal));
            if(Deflected)
            {
                hit.collider.GetComponentInParent<IDamageable>()?.TakeDamage(damage,hit.point);
                Retire();return;
            }
            damaged.Clear();
            foreach(var collider in Physics.OverlapSphere(hit.point,radius,targetMask,QueryTriggerInteraction.Collide))
            {
                var target=AcidPool.EligibleTarget(collider,owner);
                if(target==null||damaged.Contains(target))continue;
                Vector3 closest=collider.ClosestPoint(hit.point+Vector3.up*.15f);
                if(Occluded(hit.point+hit.normal*.16f,closest))continue;
                damaged.Add(target);
                if(target is Survivor player)
                {
                    Vector3 away=player.transform.position-hit.point;away.y=0;
                    if(away.sqrMagnitude<.001f)away=-player.transform.forward;
                    player.ReceiveToxicImpact(damage,away,knockback);
                }
                else target.TakeDamage(damage,hit.point);
            }
            // Only lay a pool on the struck floor; do not project acid through roofs to the player below.
            if(poolPrefab!=null&&hit.normal.y>.55f)
            {
                SpawnedPool=Instantiate(poolPrefab,hit.point+hit.normal*.025f,Quaternion.FromToRotation(Vector3.up,hit.normal));
                SpawnedPool.radius=radius;SpawnedPool.lifetime=poolLife;SpawnedPool.damagePerSecond=poolDps;
                SpawnedPool.groundMask=groundMask;SpawnedPool.targetMask=targetMask;
                SpawnedPool.Initialize(owner,groundMask,hit.collider);
            }
            Retire();
        }
        bool Occluded(Vector3 from,Vector3 to)
        {
            Vector3 delta=to-from;if(delta.sqrMagnitude<.00001f)return false;
            foreach(var h in Physics.RaycastAll(from,delta.normalized,delta.magnitude,groundMask,QueryTriggerInteraction.Ignore))
                if(Solid(h.collider))return true;
            return false;
        }
        public void Cancel(){if(Spent)return;Spent=true;RemoveWarning();Retire();}
        void RemoveWarning(){if(Warning!=null){Warning.gameObject.SetActive(false);Destroy(Warning.gameObject);Warning=null;}}
        void Retire(){if(visual!=null)visual.StopTrail();gameObject.SetActive(false);Destroy(gameObject);}
        void OnDisable(){if(initialized&&!Spent)Cancel();}
        void OnDestroy()=>RemoveWarning();
    }
}
