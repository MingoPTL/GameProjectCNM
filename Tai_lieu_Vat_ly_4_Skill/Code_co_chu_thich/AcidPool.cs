// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    public sealed class AcidPool : MonoBehaviour
    {
        [Min(.1f)] public float radius=1.8f,lifetime=6;
        [Min(.05f)] public float tickInterval=.5f;
        [Min(0)] public float damagePerSecond=8;
        [Min(.05f)] public float contactHeight=.45f;
        public LayerMask targetMask=~0,groundMask=~0;
        public bool respectGamePause=true;
        public MeshFilter surface;
        public Renderer surfaceRenderer;
        public Light glow;
        public float Age { get; private set; }
        public int TickCount { get; private set; }
        public bool Expired { get; private set; }
        Transform owner;
        Collider groundCollider;
        Mesh conformedMesh;
        float accumulator;
        readonly HashSet<IDamageable> damaged=new HashSet<IDamageable>();
        readonly Collider[] buffer=new Collider[64];
        MaterialPropertyBlock block;
        // HOC: Khởi tạo component. Với projectile, Rigidbody kinematic chỉ hỗ trợ nhận trigger; code tự quyết định vị trí, không để Rigidbody đẩy thêm một lần.
        void Awake(){block=new MaterialPropertyBlock();}
        bool Paused=>Time.timeScale<=0||(respectGamePause&&ForestRound.Active!=null&&!ForestRound.Active.SimulationRunning);
        // HOC: Chỉ cho người chơi hoặc bia AcidSusceptible nhận độc; loại chủ bắn và các boss/quái khác.
        public static IDamageable EligibleTarget(Collider c,Transform owner)
        {
            if(c==null || (owner!=null&&c.transform.IsChildOf(owner)))return null;
            if(c.GetComponentInParent<Survivor>()==null && c.GetComponentInParent<AcidSusceptible>()==null)return null;
            return c.GetComponentInParent<IDamageable>();
        }
        // HOC: Bắn ray xuống, chọn mặt đủ hướng lên và gần nhất; bỏ qua nhân vật/projectile để không đặt vũng trên người.
        public static bool TryGround(Vector3 origin,float distance,LayerMask mask,out RaycastHit ground)
        {
            ground=new RaycastHit();float nearest=float.PositiveInfinity;bool found=false;
            foreach(var h in Physics.RaycastAll(origin,Vector3.down,distance,mask,QueryTriggerInteraction.Ignore))
            {
                if(h.normal.y<.55f||h.collider.GetComponentInParent<IDamageable>()!=null||h.collider.GetComponentInParent<ToxicBallController>()!=null)continue;
                if(h.distance<nearest){nearest=h.distance;ground=h;found=true;}
            }
            return found;
        }
        // HOC: Gắn chủ sở hữu và dữ liệu khởi tạo. Owner dùng để bỏ qua collider của chính người bắn.
        public void Initialize(Transform caster,LayerMask mask,Collider support)
        {
            owner=caster;groundMask=mask;groundCollider=support;Conform();
        }
        void Start(){if(conformedMesh==null)Conform();}
        void Update()=>Tick(Time.deltaTime);
        // HOC: Bước mô phỏng theo dt (giây). Kiểm tra pause/trạng thái trước; cập nhật thời gian, chuyển động và va chạm.
        public void Tick(float dt)
        {
            if(Expired||Paused||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            float step=Mathf.Min(dt,Mathf.Max(0,lifetime-Age));Age+=step;accumulator+=step;
            float interval=Mathf.Max(.05f,tickInterval);
            // HOC: Tích lũy thời gian và phát bù tick khi frame dài. damagePerSecond=8, interval=0,5 → mỗi tick 4 HP.
            while(accumulator+.00001f>=interval){accumulator-=interval;ApplyDamage(Mathf.Max(0,damagePerSecond)*interval);TickCount++;}
            float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01(Age/.25f))*Mathf.Clamp01((lifetime-Age)/1.1f);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(surfaceRenderer!=null){block.SetFloat("_Fade",fade);surfaceRenderer.SetPropertyBlock(block);}
            if(glow!=null)glow.intensity=fade*.65f;
            if(Age>=lifetime){Expired=true;gameObject.SetActive(false);Destroy(gameObject);}
        }
        // HOC: Mỗi tick xét vùng vũng độc, kiểm tra mặt sàn/tường và loại trùng collider trước khi trừ máu.
        void ApplyDamage(float amount)
        {
            damaged.Clear();Vector3 up=transform.up;
            int count=Physics.OverlapBoxNonAlloc(transform.position+up*contactHeight*.5f,new Vector3(radius,contactHeight*.5f,radius),buffer,transform.rotation,targetMask,QueryTriggerInteraction.Collide);
            Collider[] contacts=count==buffer.Length?Physics.OverlapBox(transform.position+up*contactHeight*.5f,new Vector3(radius,contactHeight*.5f,radius),transform.rotation,targetMask,QueryTriggerInteraction.Collide):buffer;
            if(contacts!=buffer)count=contacts.Length;
            for(int i=0;i<count;i++)
            {
                var c=contacts[i];var target=EligibleTarget(c,owner);if(target==null||damaged.Contains(target))continue;
                Vector3 closest=c.ClosestPoint(transform.position),local=transform.InverseTransformPoint(closest);
                if(new Vector2(local.x,local.z).sqrMagnitude>radius*radius||Mathf.Abs(local.y)>contactHeight)continue;
                // A pool cannot hurt through walls or spill its damage onto a lower floor.
                if(!TryGround(closest+Vector3.up*.25f,.75f,groundMask,out RaycastHit support))continue;
                if(Mathf.Abs(Vector3.Dot(support.point-transform.position,up))>.45f)continue;
                if(Blocked(transform.position+up*.15f,closest+up*.15f))continue;
                // HOC: Mỗi đối tượng chỉ được nhận một lần trong cùng đợt xét, dù có nhiều collider. Các vũng khác nhau vẫn có thể cộng damage.
                damaged.Add(target);
                if(target is Survivor survivor)survivor.ReceivePoisonTick(amount,closest);
                else target.TakeDamage(amount,closest);
            }
        }
        // HOC: Kiểm tra tường giữa tâm vũng và điểm tiếp xúc; bỏ qua collider sàn đỡ vũng và đối tượng nhận damage.
        bool Blocked(Vector3 from,Vector3 to)
        {
            Vector3 delta=to-from;if(delta.sqrMagnitude<.00001f)return false;
            foreach(var h in Physics.RaycastAll(from,delta.normalized,delta.magnitude,groundMask,QueryTriggerInteraction.Ignore))
                if(h.collider!=groundCollider&&h.collider.GetComponentInParent<IDamageable>()==null)return true;
            return false;
        }
        void Conform()
        {
            if(surface==null||surface.sharedMesh==null)return;
            if(conformedMesh!=null)Destroy(conformedMesh);
            conformedMesh=Instantiate(surface.sharedMesh);var points=conformedMesh.vertices;var valid=new bool[points.Length];
            for(int i=0;i<points.Length;i++)
            {
                Vector3 w=transform.TransformPoint(new Vector3(points[i].x*radius,0,points[i].z*radius));
                if(!Blocked(transform.position+transform.up*.15f,w+transform.up*.15f) && TryGround(w+Vector3.up*.5f,1,groundMask,out RaycastHit h) && Mathf.Abs(Vector3.Dot(h.point-transform.position,transform.up))<.45f)
                {points[i]=transform.InverseTransformPoint(h.point+h.normal*.025f);valid[i]=true;}
            }
            var tri=conformedMesh.triangles;var kept=new List<int>();
            for(int i=0;i<tri.Length;i+=3)if(valid[tri[i]]&&valid[tri[i+1]]&&valid[tri[i+2]]){kept.Add(tri[i]);kept.Add(tri[i+1]);kept.Add(tri[i+2]);}
            conformedMesh.vertices=points;conformedMesh.triangles=kept.ToArray();conformedMesh.RecalculateNormals();conformedMesh.RecalculateBounds();surface.sharedMesh=conformedMesh;
        }
        // HOC: Dọn tài nguyên/tham chiếu khi object bị hủy. Không phải điểm gây sát thương.
        void OnDestroy(){if(conformedMesh!=null)Destroy(conformedMesh);}
    }
}
