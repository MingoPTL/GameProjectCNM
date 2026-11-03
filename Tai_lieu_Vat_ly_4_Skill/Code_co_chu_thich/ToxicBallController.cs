// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
        // HOC: Khởi tạo component. Với projectile, Rigidbody kinematic chỉ hỗ trợ nhận trigger; code tự quyết định vị trí, không để Rigidbody đẩy thêm một lần.
        void Awake()
        {
            sphere=GetComponent<SphereCollider>();sphere.isTrigger=true;
            body=GetComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            direction=transform.forward;particles=GetComponentsInChildren<ParticleSystem>();
            Velocity=direction*speed;
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            lightIntensity=toxicLight!=null?toxicLight.intensity:0;
        }
        // HOC: Gắn chủ sở hữu và dữ liệu khởi tạo. Owner dùng để bỏ qua collider của chính người bắn.
        public void Initialize(Transform caster,Vector3 forward)
        {
            owner=caster;Release(forward);
        }
        // HOC: Bắt đầu tích tụ cầu độc: vận tốc bằng 0, collider tắt, tiến độ về 0.
        public void BeginCharge(Transform caster)
        {
            if(Spent)return;
            owner=caster;IsCharging=true;chargeAge=0;ChargeProgress=0;Velocity=Vector3.zero;sphere.enabled=false;
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(liquidVisual!=null)liquidVisual.ResetCharge();
        }
        // HOC: Kết thúc tích tụ, bật collider, chốt hướng bay và đặt lại tuổi thọ. Sau khi thả không tự đuổi theo player.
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
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(next!=paused){paused=next;foreach(var p in particles){if(p==null)continue;if(next)p.Pause(false);else p.Play(false);}}
            if(paused)return;
            visualAge+=Time.deltaTime;
            // Roll around the flight axis: a teardrop must never tumble nose over tail.
            if(core!=null)core.Rotate(Vector3.forward*coreSpin.z*Time.deltaTime,Space.Self);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(vineCage!=null)vineCage.Rotate(Vector3.forward*vineSpin.z*Time.deltaTime,Space.Self);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(toxicLight!=null)toxicLight.intensity=lightIntensity*(IsCharging?Mathf.Lerp(.15f,1,ChargeProgress):1)*(.88f+.24f*Mathf.PerlinNoise(4,visualAge*7));
        }
        // HOC: Unity gọi theo bước thời gian vật lý; chuyển dt sang Tick để dùng chung với công cụ kiểm tra.
        void FixedUpdate()=>Tick(Time.fixedDeltaTime);
        // HOC: Bước mô phỏng theo dt (giây). Kiểm tra pause/trạng thái trước; cập nhật thời gian, chuyển động và va chạm.
        public void Tick(float dt)
        {
            if(Spent||Paused||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            if(IsCharging)
            {
                chargeAge+=dt;ChargeProgress=Mathf.Clamp01(chargeAge/Mathf.Max(.1f,chargeDuration));
                // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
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
                // HOC: Tách trọng lực thành hai nửa bước quanh phép tính drag. gravityScale=0 hiện tại nên cầu độc gần như bay thẳng và chậm dần.
                Vector3 midpoint=Velocity+Physics.gravity*(gravityScale*h*.5f);
                float magnitude=midpoint.magnitude,drag=Mathf.Max(0,airDrag);
                Vector3 heading=magnitude>.00001f?midpoint/magnitude:direction;
                // HOC: Lực cản bậc hai theo tốc độ: v1=v0/(1+k·v0·dt), s=ln(1+k·v0·dt)/k. k≈0 dùng s=v0·dt.
                float distance=drag>.000001f?Mathf.Log(1+drag*magnitude*h)/drag:magnitude*h;
                Vector3 nextVelocity=heading*(magnitude/(1+drag*magnitude*h))+Physics.gravity*(gravityScale*h*.5f);
                if(distance>.000001f){direction=heading;transform.rotation=Quaternion.LookRotation(direction,Mathf.Abs(direction.y)>.99f?Vector3.right:Vector3.up);}
                Sweep(distance);if(Spent)return;
                Velocity=nextVelocity;Age+=h;
                // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                if(liquidVisual!=null)liquidVisual.Simulate(h,Velocity,false,1);
            }
            if(Age+.000001f>=maxLifetime)Retire();
        }
        // HOC: Quét toàn bộ đoạn đường của một bước mô phỏng để giảm xuyên vật thể khi đạn bay nhanh.
        void Sweep(float travel)
        {
            // HOC: Kiểm tra đang chồng lấn ở đầu bước; SphereCast đơn thuần không thay thế tốt trường hợp xuất phát bên trong collider.
            int count=Physics.OverlapSphereNonAlloc(Center,Radius,overlaps,hitMask,QueryTriggerInteraction.Ignore);
            // HOC: Buffer đầy thì lấy danh sách đầy đủ để không mất mục tiêu trong cảnh đông collider.
            Collider[] contacts=count==overlaps.Length?Physics.OverlapSphere(Center,Radius,hitMask,QueryTriggerInteraction.Ignore):overlaps;
            if(contacts!=overlaps)count=contacts.Length;
            Collider nearest=null;float distance=float.PositiveInfinity;Vector3 point=Center;
            for(int i=0;i<count;i++)if(CanHit(contacts[i]))
            {Vector3 p=contacts[i].ClosestPoint(Center);float d=(p-Center).sqrMagnitude;if(d<distance){nearest=contacts[i];distance=d;point=p;}}
            if(nearest!=null){Impact(nearest,point,Center-point);return;}
            count=Physics.SphereCastNonAlloc(Center,Radius,direction,hits,travel,hitMask,QueryTriggerInteraction.Ignore);
            // HOC: Buffer đầy: projectile truy vấn All; cú nhảy chọn dừng bảo thủ để không xuyên vật cản chưa được trả về.
            RaycastHit[] results=count==hits.Length?Physics.SphereCastAll(Center,Radius,direction,travel,hitMask,QueryTriggerInteraction.Ignore):hits;
            if(results!=hits)count=results.Length;
            int best=-1;distance=float.PositiveInfinity;
            for(int i=0;i<count;i++)if(CanHit(results[i].collider)&&results[i].distance<distance){best=i;distance=results[i].distance;}
            if(best>=0){Move(transform.position+direction*distance);Impact(results[best].collider,results[best].point,results[best].normal);return;}
            Move(transform.position+direction*travel);
        }
        // HOC: Đồng bộ vị trí hiển thị và vị trí vật lý; không gán thêm velocity cho Rigidbody kinematic.
        void Move(Vector3 p){transform.position=p;body.position=p;}
        // HOC: Lọc collider hợp lệ: layer, trigger, bản thân và chủ sở hữu. Giúp đạn không nổ ngay trong người boss.
        bool CanHit(Collider c)=>c!=null && c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger &&
            (hitMask.value&(1<<c.gameObject.layer))!=0 && !c.transform.IsChildOf(transform) &&
            (owner==null||!c.transform.IsChildOf(owner)) && c.GetComponentInParent<ToxicBallController>()==null;
        // HOC: Đường nhận va chạm bổ sung. Cờ Spent ngăn gây damage lần nữa nếu SphereCast đã xử lý trước đó.
        void OnTriggerEnter(Collider c)
        {
            if(Spent||IsCharging||PreviewOnly||Paused||!CanHit(c))return;
            Vector3 p=c.ClosestPoint(Center);Impact(c,p,Center-p);
        }
        // HOC: Xử lý một lần khi trúng: khóa trạng thái, chọn mục tiêu và gây sát thương. Các lời gọi hiệu ứng chỉ là hook hình ảnh.
        void Impact(Collider collider,Vector3 point,Vector3 normal)
        {
            if(Spent)return;Spent=true;sphere.enabled=false;
            if(normal.sqrMagnitude<.0001f)normal=-direction;normal.Normalize();
            try
            {
                // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                if(impactPrefab!=null)Instantiate(impactPrefab,point+normal*.035f,Quaternion.FromToRotation(Vector3.up,normal));
                IDamageable target=AcidPool.EligibleTarget(collider,owner);
                if(target is Survivor survivor)survivor.ReceiveToxicImpact(impactDamage,Velocity,playerKnockback);
                else target?.TakeDamage(impactDamage,point);
                // Keep the origin outside a vertical wall; physics rays starting inside
                // a collider would otherwise miss that same wall during pool occlusion.
                Vector3 groundOrigin=point+Vector3.ProjectOnPlane(normal,Vector3.up)*.08f+Vector3.up*.3f;
                if(poolPrefab!=null && AcidPool.TryGround(groundOrigin,groundSearchDistance,groundMask,out RaycastHit ground))
                {
                    SpawnedPool=Instantiate(poolPrefab,ground.point+ground.normal*.025f,Quaternion.FromToRotation(Vector3.up,ground.normal));
                    SpawnedPool.Initialize(owner,groundMask,ground.collider);
                }
            }
            finally{Retire();}
        }
        // HOC: Kết thúc đối tượng. VFX được dọn riêng; SetActive(false) ngăn tiếp tục tương tác trước khi Destroy thực thi.
        void Retire()
        {
            Spent=true;sphere.enabled=false;
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(liquidVisual!=null)liquidVisual.Retire();
            // Leave already emitted world-space mist to fade without an abrupt cutoff.
            foreach(var p in particles)if(p!=null && p.main.simulationSpace==ParticleSystemSimulationSpace.World)
            {p.transform.SetParent(null,true);p.Stop(false,ParticleSystemStopBehavior.StopEmitting);Destroy(p.gameObject,2.5f);}
            gameObject.SetActive(false);Destroy(gameObject);
        }
    }
}
