// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
        bool Paused=>Time.timeScale<=0||(source!=null&&source.Paused)||(ForestRound.Active!=null&&!ForestRound.Active.SimulationRunning);

        // HOC: Chốt điểm rơi, thông số damage và các điểm điều khiển quỹ đạo; vòng cảnh báo được tạo ngay khi phóng.
        public void Launch(BossAcidRain caster,RaycastHit ground,float riseTime,float height,float dropSpeed)
        {
            source=caster;owner=caster.transform;TargetPoint=ground.point;start=transform.position;
            ascent=Mathf.Max(.4f,riseTime);speed=Mathf.Max(1,dropSpeed);sky=TargetPoint+Vector3.up*Mathf.Max(4,height);
            control1=start+Vector3.up*(height*.9f);
            // Match the last Bezier tangent to the downward bullet speed: no snap at the handoff.
            // HOC: Đạo hàm cuối Bézier là 3(sky-control2)/ascent = Vector3.down*speed, nối êm sang rơi thẳng.
            control2=sky+Vector3.up*(speed*ascent/3);
            radius=Mathf.Max(.2f,caster.blastRadius);damage=caster.damage;knockback=caster.knockback;
            poolLife=caster.poolLifetime;poolDps=caster.poolDamagePerSecond;
            groundMask=caster.groundMask;targetMask=caster.targetMask;impactPrefab=caster.impactPrefab;poolPrefab=caster.poolPrefab;
            expectedImpact=ascent+height/speed;
            maxLifetime=Mathf.Max(maxLifetime,expectedImpact+2);
            Warning=AcidRainWarning.Create(ground,radius,groundMask);
            visual=gameObject.GetComponent<AcidRainVisual>();if(visual==null)visual=gameObject.AddComponent<AcidRainVisual>();
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            visual.Build();initialized=true;SetHeading(Vector3.up);
        }
        void Update()
        {
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(visual!=null)visual.SetPaused(Paused);
            Tick(Time.deltaTime);
        }
        // HOC: Bước mô phỏng theo dt (giây). Kiểm tra pause/trạng thái trước; cập nhật thời gian, chuyển động và va chạm.
        public void Tick(float dt)
        {
            if(!initialized||Spent||Paused||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            if(source==null||!source.isActiveAndEnabled){Cancel();return;}
            // Curved portions are substepped too, so a slow frame cannot skip a solid ceiling.
            float remaining=Mathf.Min(dt,Mathf.Max(0,maxLifetime-Age));
            while(remaining>.000001f&&!Spent)
            {
                float step=Mathf.Min(.02f,remaining);
                if(Age<ascent)step=Mathf.Min(step,ascent-Age);
                remaining-=step;Age+=step;
                Vector3 next;
                if(!Falling)
                {
                    float t=Mathf.Clamp01(Age/ascent),s=1-t;
                    // HOC: Bézier bậc 3: (1−t)³P0 + 3(1−t)²tP1 + 3(1−t)t²P2 + t³P3. Pha lên là đường cong điều khiển, không phải rơi tự do.
                    next=s*s*s*start+3*s*s*t*control1+3*s*t*t*control2+t*t*t*sky;
                    if(Age>=ascent-.00001f){Falling=true;next=sky;}
                }
                // HOC: Pha rơi có tốc độ không đổi, không gia tốc trọng trường. Mục tiêu đã chốt, không homing.
                else next=transform.position+Vector3.down*(speed*step);
                Vector3 delta=next-transform.position;
                Velocity=delta/Mathf.Max(.000001f,step);SetHeading(Velocity);
                if(Sweep(transform.position,delta,out RaycastHit hit))
                {
                    // An obstructed upward launch fizzles. It never causes unannounced damage below.
                    if(Age<ascent-.00001f)Cancel();else Impact(hit);
                    break;
                }
                transform.position=next;
                if(Warning!=null)Warning.SetProgress(Age/expectedImpact);
                // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                if(visual!=null)visual.Tick(step);
            }
            if(!Spent&&Age>=maxLifetime-.00001f)Cancel();
        }
        // HOC: Xoay trục trước theo vận tốc. Chọn trục up dự phòng khi bay thẳng đứng để tránh LookRotation suy biến.
        void SetHeading(Vector3 velocity)
        {
            if(velocity.sqrMagnitude<.00001f)return;
            Vector3 forward=velocity.normalized;
            transform.rotation=Quaternion.LookRotation(forward,Mathf.Abs(forward.y)>.98f?Vector3.forward:Vector3.up);
        }
        // HOC: Mưa axit chỉ xem môi trường là vật cản đường bay; nhân vật được xét khi nổ AoE, không phải hit trực tiếp trên trời.
        bool Solid(Collider collider)
        {
            return collider!=null&&!collider.isTrigger&&!collider.transform.IsChildOf(transform)&&
                (owner==null||!collider.transform.IsChildOf(owner))&&collider.GetComponentInParent<IDamageable>()==null&&
                collider.GetComponentInParent<ToxicBallController>()==null&&collider.GetComponentInParent<AcidRaindrop>()==null;
        }
        // HOC: Quét toàn bộ đoạn đường của một bước mô phỏng để giảm xuyên vật thể khi đạn bay nhanh.
        bool Sweep(Vector3 from,Vector3 delta,out RaycastHit best)
        {
            best=new RaycastHit();float nearest=float.PositiveInfinity;bool found=false;
            if(delta.sqrMagnitude<.00000001f)return false;
            foreach(var hit in Physics.SphereCastAll(from,collisionRadius,delta.normalized,delta.magnitude,groundMask,QueryTriggerInteraction.Ignore))
                if(Solid(hit.collider)&&hit.distance<nearest){best=hit;nearest=hit.distance;found=true;}
            return found;
        }
        // HOC: Xử lý một lần khi trúng: khóa trạng thái, chọn mục tiêu và gây sát thương. Các lời gọi hiệu ứng chỉ là hook hình ảnh.
        void Impact(RaycastHit hit)
        {
            if(Spent)return;
            Spent=true;ImpactCount++;RemoveWarning();
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(impactPrefab!=null)Instantiate(impactPrefab,hit.point+hit.normal*.035f,Quaternion.FromToRotation(Vector3.up,hit.normal));
            damaged.Clear();
            foreach(var collider in Physics.OverlapSphere(hit.point,radius,targetMask,QueryTriggerInteraction.Collide))
            {
                var target=AcidPool.EligibleTarget(collider,owner);
                if(target==null||damaged.Contains(target))continue;
                Vector3 closest=collider.ClosestPoint(hit.point+Vector3.up*.15f);
                if(Occluded(hit.point+hit.normal*.16f,closest))continue;
                // HOC: Mỗi đối tượng chỉ được nhận một lần trong cùng đợt xét, dù có nhiều collider. Các vũng khác nhau vẫn có thể cộng damage.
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
            // HOC: Chỉ đặt vũng lên mặt đủ hướng lên; không bắn ray xuyên mái để đặt vũng ở sàn bên dưới.
            if(poolPrefab!=null&&hit.normal.y>.55f)
            {
                SpawnedPool=Instantiate(poolPrefab,hit.point+hit.normal*.025f,Quaternion.FromToRotation(Vector3.up,hit.normal));
                SpawnedPool.radius=radius;SpawnedPool.lifetime=poolLife;SpawnedPool.damagePerSecond=poolDps;
                SpawnedPool.groundMask=groundMask;SpawnedPool.targetMask=targetMask;
                SpawnedPool.Initialize(owner,groundMask,hit.collider);
            }
            Retire();
        }
        // HOC: Raycast kiểm tra vật cản từ tâm nổ đến mục tiêu; tránh gây damage xuyên tường/mái.
        bool Occluded(Vector3 from,Vector3 to)
        {
            Vector3 delta=to-from;if(delta.sqrMagnitude<.00001f)return false;
            foreach(var h in Physics.RaycastAll(from,delta.normalized,delta.magnitude,groundMask,QueryTriggerInteraction.Ignore))
                if(Solid(h.collider))return true;
            return false;
        }
        // HOC: Hủy trạng thái hoạt động/đạn đang bay. Với mưa axit, xóa cả vòng cảnh báo để không báo sai.
        public void Cancel(){if(Spent)return;Spent=true;RemoveWarning();Retire();}
        // HOC: Dọn vòng cảnh báo khi viên đạn va chạm, bị hủy hoặc hết thời gian; đây là hook báo hiệu gameplay.
        void RemoveWarning(){if(Warning!=null){Warning.gameObject.SetActive(false);Destroy(Warning.gameObject);Warning=null;}}
        // HOC: Kết thúc đối tượng. VFX được dọn riêng; SetActive(false) ngăn tiếp tục tương tác trước khi Destroy thực thi.
        // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
        void Retire(){if(visual!=null)visual.StopTrail();gameObject.SetActive(false);Destroy(gameObject);}
        // HOC: Hủy hoạt động khi component/object bị vô hiệu hóa để không còn đạn hoặc cảnh báo mồ côi.
        void OnDisable(){if(initialized&&!Spent)Cancel();}
        // HOC: Dọn tài nguyên/tham chiếu khi object bị hủy. Không phải điểm gây sát thương.
        void OnDestroy()=>RemoveWarning();
    }
}
