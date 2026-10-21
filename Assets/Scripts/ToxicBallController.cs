using UnityEngine;

namespace ForestSurvival
{
    [RequireComponent(typeof(Rigidbody),typeof(SphereCollider))]
    public sealed class ToxicBallController : MonoBehaviour
    {
        [Header("Flight")]
        [Min(0)] public float speed=16.2f;
        [Min(0)] public float airDrag=.015f;
        [Min(0)] public float gravityScale=0;
        [Min(.1f)] public float chargeDuration=2;
        [Min(.05f)] public float maxLifetime=5;
        [Min(0)] public float impactDamage=18;
        [Min(0)] public float playerKnockback=6;
        public LayerMask hitMask=~0, groundMask=~0;
        public bool respectGamePause=true;
        [Header("Impact")]
        public GameObject impactPrefab;
        public AcidPool poolPrefab;
        [Min(.1f)] public float groundSearchDistance=15;
        [Header("Visuals")]
        public Transform core, vineCage;
        public Vector3 coreSpin=new Vector3(0,0,34),vineSpin=new Vector3(0,0,-100f);
        public Light toxicLight;
        public ToxicLiquidVisual liquidVisual;
        public Vector3 Velocity { get; private set; }
        public bool IsCharging { get; private set; }
        public float ChargeProgress { get; private set; }
        public bool PreviewOnly { get; private set; }
        public bool Spent { get; private set; }
        public bool Deflected { get; private set; }
        public float Age { get; private set; }
        public AcidPool SpawnedPool { get; private set; }
        Transform owner;
        Rigidbody body;
        SphereCollider sphere;
        Vector3 direction;
        ParticleSystem[] particles;
        float lightIntensity,visualAge,chargeAge;
        bool paused;
        readonly Collider[] overlaps=new Collider[32];
        readonly RaycastHit[] hits=new RaycastHit[32];
        bool Paused=>Time.timeScale<=0 || (respectGamePause && ForestRound.Active!=null && !ForestRound.Active.SimulationRunning);
        float Radius=>sphere.radius*Mathf.Max(Mathf.Abs(transform.lossyScale.x),Mathf.Abs(transform.lossyScale.y),Mathf.Abs(transform.lossyScale.z));
        Vector3 Center=>transform.TransformPoint(sphere.center);
        void Awake()
        {
            sphere=GetComponent<SphereCollider>();sphere.isTrigger=true;
            body=GetComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            direction=transform.forward;particles=GetComponentsInChildren<ParticleSystem>();
            Velocity=direction*speed;
            lightIntensity=toxicLight!=null?toxicLight.intensity:0;
        }
        public void Initialize(Transform caster,Vector3 forward)
        {
            owner=caster;Release(forward);
        }
        public void BeginCharge(Transform caster)
        {
            if(Spent)return;
            owner=caster;IsCharging=true;chargeAge=0;ChargeProgress=0;Velocity=Vector3.zero;sphere.enabled=false;
            if(liquidVisual!=null)liquidVisual.ResetCharge();
        }
        public void Release(Vector3 forward)
        {
            if(Spent)return;
            IsCharging=false;PreviewOnly=false;ChargeProgress=1;Age=0;sphere.enabled=true;
            direction=forward.sqrMagnitude>.00001f?forward.normalized:transform.forward;Velocity=direction*Mathf.Max(0,speed);
            transform.rotation=Quaternion.LookRotation(direction,Mathf.Abs(direction.y)>.99f?Vector3.right:Vector3.up);
        }
        public void SetPreview(bool value){PreviewOnly=value;if(value)BeginCharge(owner);sphere.enabled=!value&&!IsCharging;}
        void Update()
        {
            bool next=Paused;
            if(next!=paused){paused=next;foreach(var p in particles){if(p==null)continue;if(next)p.Pause(false);else p.Play(false);}}
            if(paused)return;
            visualAge+=Time.deltaTime;
            // Roll around the flight axis: a teardrop must never tumble nose over tail.
            if(core!=null)core.Rotate(Vector3.forward*coreSpin.z*Time.deltaTime,Space.Self);
            if(vineCage!=null)vineCage.Rotate(Vector3.forward*vineSpin.z*Time.deltaTime,Space.Self);
            if(toxicLight!=null)toxicLight.intensity=lightIntensity*(IsCharging?Mathf.Lerp(.15f,1,ChargeProgress):1)*(.88f+.24f*Mathf.PerlinNoise(4,visualAge*7));
        }
        void FixedUpdate()=>Tick(Time.fixedDeltaTime);
        public void Tick(float dt)
        {
            if(Spent||Paused||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            if(IsCharging)
            {
                chargeAge+=dt;ChargeProgress=Mathf.Clamp01(chargeAge/Mathf.Max(.1f,chargeDuration));
                if(liquidVisual!=null)liquidVisual.Simulate(dt,Vector3.zero,true,ChargeProgress);
                return;
            }
            if(PreviewOnly)return;
            float step=Mathf.Min(dt,Mathf.Max(0,maxLifetime-Age));
            float remaining=step;
            // Small swept substeps cover curved trajectories and keep drag stable at low FPS.
            while(remaining>.000001f&&!Spent)
            {
                float h=Mathf.Min(remaining,.02f);remaining-=h;
                Vector3 midpoint=Velocity+Physics.gravity*(gravityScale*h*.5f);
                float magnitude=midpoint.magnitude,drag=Mathf.Max(0,airDrag);
                Vector3 heading=magnitude>.00001f?midpoint/magnitude:direction;
                float distance=drag>.000001f?Mathf.Log(1+drag*magnitude*h)/drag:magnitude*h;
                Vector3 nextVelocity=heading*(magnitude/(1+drag*magnitude*h))+Physics.gravity*(gravityScale*h*.5f);
                if(distance>.000001f){direction=heading;transform.rotation=Quaternion.LookRotation(direction,Mathf.Abs(direction.y)>.99f?Vector3.right:Vector3.up);}
                bool wasDeflected=Deflected;
                Sweep(distance);if(Spent||Deflected!=wasDeflected)return;
                Velocity=nextVelocity;Age+=h;
                if(liquidVisual!=null)liquidVisual.Simulate(h,Velocity,false,1);
            }
            if(Age+.000001f>=maxLifetime)Retire();
        }
        void Sweep(float travel)
        {
            int count=Physics.OverlapSphereNonAlloc(Center,Radius,overlaps,hitMask,QueryTriggerInteraction.Ignore);
            Collider[] contacts=count==overlaps.Length?Physics.OverlapSphere(Center,Radius,hitMask,QueryTriggerInteraction.Ignore):overlaps;
            if(contacts!=overlaps)count=contacts.Length;
            Collider nearest=null;float distance=float.PositiveInfinity;Vector3 point=Center;
            for(int i=0;i<count;i++)if(CanHit(contacts[i]))
            {Vector3 p=contacts[i].ClosestPoint(Center);float d=(p-Center).sqrMagnitude;if(d<distance){nearest=contacts[i];distance=d;point=p;}}
            if(nearest!=null){Impact(nearest,point,Center-point);return;}
            count=Physics.SphereCastNonAlloc(Center,Radius,direction,hits,travel,hitMask,QueryTriggerInteraction.Ignore);
            RaycastHit[] results=count==hits.Length?Physics.SphereCastAll(Center,Radius,direction,travel,hitMask,QueryTriggerInteraction.Ignore):hits;
            if(results!=hits)count=results.Length;
            int best=-1;distance=float.PositiveInfinity;
            for(int i=0;i<count;i++)if(CanHit(results[i].collider)&&results[i].distance<distance){best=i;distance=results[i].distance;}
            if(best>=0){Move(transform.position+direction*distance);Impact(results[best].collider,results[best].point,results[best].normal);return;}
            Move(transform.position+direction*travel);
        }
        void Move(Vector3 p){transform.position=p;body.position=p;}
        bool CanHit(Collider c)=>c!=null && c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger &&
            (hitMask.value&(1<<c.gameObject.layer))!=0 && !c.transform.IsChildOf(transform) &&
            (owner==null||!c.transform.IsChildOf(owner)) && c.GetComponentInParent<ToxicBallController>()==null;
        void OnTriggerEnter(Collider c)
        {
            if(Spent||IsCharging||PreviewOnly||Paused||!CanHit(c))return;
            Vector3 p=c.ClosestPoint(Center);Impact(c,p,Center-p);
        }
        void Impact(Collider collider,Vector3 point,Vector3 normal)
        {
            if(Spent)return;
            var defender=collider.GetComponentInParent<Survivor>();
            if(!Deflected&&defender!=null&&defender.TryDeflect(defender.transform.position-direction,true))
            {
                Vector3 target=Center-direction*20;
                if(owner!=null)
                {
                    var casterCollider=owner.GetComponent<Collider>();
                    target=casterCollider!=null?casterCollider.bounds.center:owner.position+Vector3.up;
                }
                Vector3 reflected=target-Center;
                float returnSpeed=Mathf.Max(1,Velocity.magnitude);
                owner=defender.transform;Deflected=true;Age=0;gravityScale=0;
                impactDamage*=FireballController.DeflectDamageMultiplier;
                direction=reflected.sqrMagnitude>.0001f?reflected.normalized:-direction;
                Velocity=direction*returnSpeed;
                transform.rotation=Quaternion.LookRotation(direction,Mathf.Abs(direction.y)>.99f?Vector3.right:Vector3.up);
                foreach(var p in particles)if(p!=null&&p.main.simulationSpace==ParticleSystemSimulationSpace.World)
                {p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);p.Play(false);}
                return;
            }
            Spent=true;sphere.enabled=false;
            if(normal.sqrMagnitude<.0001f)normal=-direction;normal.Normalize();
            try
            {
                if(impactPrefab!=null)Instantiate(impactPrefab,point+normal*.035f,Quaternion.FromToRotation(Vector3.up,normal));
                IDamageable target=Deflected?collider.GetComponentInParent<IDamageable>():AcidPool.EligibleTarget(collider,owner);
                if(target is Survivor survivor)survivor.ReceiveToxicImpact(impactDamage,Velocity,playerKnockback);
                else target?.TakeDamage(impactDamage,point);
                // Keep the origin outside a vertical wall; physics rays starting inside
                // a collider would otherwise miss that same wall during pool occlusion.
                Vector3 groundOrigin=point+Vector3.ProjectOnPlane(normal,Vector3.up)*.08f+Vector3.up*.3f;
                if(!Deflected && poolPrefab!=null && AcidPool.TryGround(groundOrigin,groundSearchDistance,groundMask,out RaycastHit ground))
                {
                    SpawnedPool=Instantiate(poolPrefab,ground.point+ground.normal*.025f,Quaternion.FromToRotation(Vector3.up,ground.normal));
                    SpawnedPool.Initialize(owner,groundMask,ground.collider);
                }
            }
            finally{Retire();}
        }
        void Retire()
        {
            Spent=true;sphere.enabled=false;
            if(liquidVisual!=null)liquidVisual.Retire();
            // Leave already emitted world-space mist to fade without an abrupt cutoff.
            foreach(var p in particles)if(p!=null && p.main.simulationSpace==ParticleSystemSimulationSpace.World)
            {p.transform.SetParent(null,true);p.Stop(false,ParticleSystemStopBehavior.StopEmitting);Destroy(p.gameObject,2.5f);}
            gameObject.SetActive(false);Destroy(gameObject);
        }
    }
}
