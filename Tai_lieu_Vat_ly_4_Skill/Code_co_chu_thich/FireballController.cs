// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using UnityEngine;
using UnityEngine.Events;

namespace ForestSurvival
{
    /// <summary>Pipeline-independent projectile. GPU particles are visuals, never damage hitboxes.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class FireballController : MonoBehaviour
    {
        public const float DeflectDamageMultiplier = 3f;
        [Header("Flight")]
        [Min(0)] public float speed = 18;
        [Min(.01f)] public float maxLifetime = 5;
        [Min(0)] public float damage = 35;
        public LayerMask hitMask = ~0;
        public bool hitTriggers;
        public bool respectGamePause = true;
        [Min(0)] public float playerImpactForce;
        public bool cancelOnOwnerDeath;
        [Min(.1f)] public float sizeMultiplier = 1;

        [Header("Visual rotation (does not steer the projectile)")]
        public Transform spinningCore;
        public Vector3 spinDegreesPerSecond = new Vector3(65, 180, 95);

        [Header("Impact")]
        public GameObject impactPrefab;
        [Min(.01f)] public float impactLifetime = 3;
        [Min(0)] public float surfaceOffset = .025f;

        [Header("Light flicker")]
        public Light fireLight;
        [Range(0, 1)] public float flickerAmount = .18f;
        [Min(0)] public float flickerSpeed = 13;

        [Header("Optional Visual Effect Graph bridge")]
        [Tooltip("Connect dynamic bool to VisualEffect.pause after installing VFX Graph.")]
        public UnityEvent<bool> onPauseChanged = new UnityEvent<bool>();

        public bool Spent { get; private set; }
        public bool Deflected { get; private set; }
        public bool IsCharging { get; private set; }
        public float Age { get; private set; }
        Transform owner;
        ForestEnemy enemyOwner;
        Vector3 direction;
        SphereCollider sphere;
        Rigidbody body;
        ParticleSystem[] particles;
        readonly RaycastHit[] castBuffer = new RaycastHit[32];
        readonly Collider[] overlapBuffer = new Collider[32];
        float baseIntensity, baseLightRange, flickerSeed, visualTime, chargeAmount = 1;
        bool paused;

        bool SimulationPaused => Time.timeScale <= 0 ||
            (respectGamePause && ForestRound.Active != null && !ForestRound.Active.SimulationRunning);
        float Radius => sphere.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x),
            Mathf.Abs(transform.lossyScale.y), Mathf.Abs(transform.lossyScale.z));
        Vector3 Center => transform.TransformPoint(sphere.center);
        QueryTriggerInteraction Triggers => hitTriggers ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore;

        // HOC: Khởi tạo component. Với projectile, Rigidbody kinematic chỉ hỗ trợ nhận trigger; code tự quyết định vị trí, không để Rigidbody đẩy thêm một lần.
        void Awake()
        {
            body = GetComponent<Rigidbody>(); sphere = GetComponent<SphereCollider>();
            body.isKinematic = true; body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;
            sphere.isTrigger = true;
            direction = transform.forward;
            particles = GetComponentsInChildren<ParticleSystem>(true);
            if (fireLight == null) fireLight = GetComponentInChildren<Light>();
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            baseIntensity = fireLight != null ? fireLight.intensity : 0;
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            baseLightRange = fireLight != null ? fireLight.range : 0;
            if (spinningCore == null) spinningCore = transform.Find("Lava Core");
            flickerSeed = Random.value * 100;
        }

        /// <summary>Call immediately after Instantiate. Pass the actor root, not the scene root.</summary>
        // HOC: Gắn chủ sở hữu và dữ liệu khởi tạo. Owner dùng để bỏ qua collider của chính người bắn.
        public void Initialize(Transform caster, Vector3 forward)
        {
            owner = caster;
            enemyOwner = caster != null ? caster.GetComponent<ForestEnemy>() : null;
            direction = forward.sqrMagnitude > .0001f ? forward.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(direction,
                Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > .99f ? Vector3.right : Vector3.up);
        }

        // HOC: Giữ cầu lửa ở trạng thái tích tụ: tắt collider và chưa tính thời gian bay.
        public void HoldForCharge(Transform caster)
        {
            Initialize(caster, caster.forward);
            IsCharging = true; sphere.enabled = false; Age = 0;
            foreach (var ps in particles)
                if (ps.main.simulationSpace == ParticleSystemSimulationSpace.World)
                    ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            SetChargePose(transform.position, 0);
        }

        // HOC: Cập nhật vị trí cầu trên tay. Scale cũng ảnh hưởng bán kính va chạm sau khi thả; phần phóng to hình ảnh chưa cần học.
        public void SetChargePose(Vector3 position, float progress)
        {
            if (!IsCharging || Spent) return;
            chargeAmount = Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress));
            MoveTo(position);
            transform.localScale = Vector3.one * (Mathf.Lerp(.10f, 1.15f, chargeAmount) * sizeMultiplier);
        }

        // HOC: Kết thúc tích tụ, bật collider, chốt hướng bay và đặt lại tuổi thọ. Sau khi thả không tự đuổi theo player.
        public void Release(Vector3 forward)
        {
            if (Spent || !IsCharging) return;
            IsCharging = false; chargeAmount = 1; Age = 0;
            Initialize(owner, forward); sphere.enabled = true;
            foreach (var ps in particles)
                // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                if (ps.main.simulationSpace == ParticleSystemSimulationSpace.World) ps.Play(false);
        }

        // HOC: Hủy trạng thái hoạt động/đạn đang bay. Với mưa axit, xóa cả vòng cảnh báo để không báo sai.
        public void Cancel() { if (!Spent) Expire(); }

        bool OwnerGone => cancelOnOwnerDeath && (enemyOwner == null || enemyOwner.Health <= 0);

        void Update()
        {
            if (OwnerGone) { Cancel(); return; }
            bool next = SimulationPaused;
            if (next != paused)
            {
                paused = next;
                foreach (var ps in particles)
                {
                    // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                    if (paused) ps.Pause(false);
                    // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                    else if (!IsCharging || ps.main.simulationSpace == ParticleSystemSimulationSpace.Local) ps.Play(false);
                }
                onPauseChanged.Invoke(paused);
            }
            if (!paused)
            {
                visualTime += Time.deltaTime;
                // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                if (spinningCore != null) spinningCore.Rotate(spinDegreesPerSecond * Time.deltaTime, Space.Self);
                if (fireLight != null)
                {
                    // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                    fireLight.intensity = baseIntensity * Mathf.Lerp(.08f, 1, chargeAmount) *
                        (1 + (Mathf.PerlinNoise(flickerSeed, visualTime * flickerSpeed) * 2 - 1) * flickerAmount);
                    // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                    fireLight.range = baseLightRange * Mathf.Lerp(.25f, 1, chargeAmount) * Mathf.Sqrt(sizeMultiplier);
                }
            }
        }

        // HOC: Unity gọi theo bước thời gian vật lý; chuyển dt sang Tick để dùng chung với công cụ kiểm tra.
        void FixedUpdate() { Tick(Time.fixedDeltaTime); }

        // Also callable by the project's deterministic validation tools.
        // HOC: Bước mô phỏng theo dt (giây). Kiểm tra pause/trạng thái trước; cập nhật thời gian, chuyển động và va chạm.
        public void Tick(float dt)
        {
            if (OwnerGone) { Cancel(); return; }
            if (Spent || SimulationPaused || dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            if (IsCharging) return;
            // HOC: Cắt dt theo tuổi thọ còn lại để đạn không bay quá thời gian sống.
            float stepTime = Mathf.Min(dt, Mathf.Max(0, maxLifetime - Age));
            Vector3 start = Center;
            // HOC: Kiểm tra đang chồng lấn ở đầu bước; SphereCast đơn thuần không thay thế tốt trường hợp xuất phát bên trong collider.
            int count = Physics.OverlapSphereNonAlloc(start, Radius, overlapBuffer, hitMask, Triggers);
            Collider[] overlaps = count == overlapBuffer.Length ? Physics.OverlapSphere(start, Radius, hitMask, Triggers) : overlapBuffer;
            if (overlaps != overlapBuffer) count = overlaps.Length;
            Collider closest = null; Vector3 closestPoint = start; float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (!CanHit(overlaps[i])) continue;
                Vector3 point = overlaps[i].ClosestPoint(start);
                float distance = (point - start).sqrMagnitude;
                if (distance < nearest) { closest = overlaps[i]; closestPoint = point; nearest = distance; }
            }
            if (closest != null) { Impact(closest, closestPoint, start - closestPoint); return; }

            float travel = Mathf.Max(0, speed) * stepTime;
            count = Physics.SphereCastNonAlloc(start, Radius, direction, castBuffer, travel, hitMask, Triggers);
            // HOC: Nếu buffer đầy, truy vấn All để không bỏ sót hit gần nhất. NonAlloc không cam kết kết quả đã sắp xếp.
            RaycastHit[] hits = count == castBuffer.Length ? Physics.SphereCastAll(start, Radius, direction, travel, hitMask, Triggers) : castBuffer;
            if (hits != castBuffer) count = hits.Length;
            int best = -1; nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
                if (CanHit(hits[i].collider) && hits[i].distance < nearest) { best = i; nearest = hits[i].distance; }
            if (best >= 0)
            {
                MoveTo(transform.position + direction * Mathf.Max(0, hits[best].distance));
                Impact(hits[best].collider, hits[best].point, hits[best].normal);
                return;
            }
            // Movement is explicit; the Rigidbody supplies trigger callbacks, not a second velocity.
            MoveTo(transform.position + direction * travel);
            Age += stepTime;
            if (Age >= maxLifetime) Expire();
        }

        // HOC: Đồng bộ Transform và Rigidbody khi projectile tự di chuyển. Ở AI nai, hàm cùng tên giao điểm đích cho NavMeshAgent.
        void MoveTo(Vector3 position)
        {
            // Keep the visual transform and physics pose identical even when impact/expiry
            // deactivates the object before the next physics simulation step.
            transform.position = position;
            body.position = position;
        }

        // HOC: Lọc collider hợp lệ: layer, trigger, bản thân và chủ sở hữu. Giúp đạn không nổ ngay trong người boss.
        bool CanHit(Collider other)
        {
            if (other == null || !other.enabled || !other.gameObject.activeInHierarchy) return false;
            if ((hitMask.value & (1 << other.gameObject.layer)) == 0 || (other.isTrigger && !hitTriggers)) return false;
            if (other.transform.IsChildOf(transform) || (owner != null && other.transform.IsChildOf(owner))) return false;
            return other.GetComponentInParent<FireballController>() == null;
        }

        // HOC: Đường nhận va chạm bổ sung. Cờ Spent ngăn gây damage lần nữa nếu SphereCast đã xử lý trước đó.
        void OnTriggerEnter(Collider other)
        {
            if (Spent || IsCharging || SimulationPaused || !CanHit(other)) return;
            Vector3 point = other.ClosestPoint(Center);
            Impact(other, point, Center - point);
        }

        // HOC: Xử lý một lần khi trúng: khóa trạng thái, chọn mục tiêu và gây sát thương. Các lời gọi hiệu ứng chỉ là hook hình ảnh.
        void Impact(Collider other, Vector3 point, Vector3 normal)
        {
            if (Spent) return;
            var defender = other.GetComponentInParent<Survivor>();
            if (!Deflected && defender != null && defender.TryDeflect(defender.transform.position - direction, true))
            {
                // Transfer ownership so the reflected ball ignores the defender's whole rig
                // and can hit its original caster. Keep all swept wall/target checks intact.
                Vector3 target = Center - direction * 20;
                if (owner != null)
                {
                    var casterCollider = owner.GetComponent<Collider>();
                    target = casterCollider != null ? casterCollider.bounds.center : owner.position + Vector3.up;
                }
                Vector3 reflected = target - Center;
                Initialize(defender.transform, reflected.sqrMagnitude > .0001f ? reflected : -direction);
                Deflected = true; cancelOnOwnerDeath = false; Age = 0;
                // HOC: Cầu lửa phản đòn tăng damage 3 lần; owner đã đổi nên có thể đánh trúng boss cũ.
                damage *= DeflectDamageMultiplier;
                foreach (var ps in particles)
                    if (ps.main.simulationSpace == ParticleSystemSimulationSpace.World)
                    // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                    { ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear); ps.Play(false); }
                return;
            }
            Spent = true; sphere.enabled = false;
            if (normal.sqrMagnitude < .0001f) normal = -direction;
            normal.Normalize();
            try
            {
                // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                if (impactPrefab != null)
                {
                    var effect = Instantiate(impactPrefab, point + normal * surfaceOffset, Quaternion.FromToRotation(Vector3.forward, normal));
                    Destroy(effect, impactLifetime);
                }
                // IDamageable already exists in Bloodwood (ForestEnemy and Survivor implement it).
                var target = other.GetComponentInParent<IDamageable>();
                if (playerImpactForce > 0 && target is Survivor survivor)
                    survivor.ReceiveImpact(damage, point - direction, playerImpactForce);
                else target?.TakeDamage(damage, point);
            }
            finally { gameObject.SetActive(false); Destroy(gameObject); }
        }

        // HOC: Hết tuổi thọ: khóa đạn, tắt collider/object và hủy; không tự gây damage khi hết giờ.
        void Expire()
        {
            Spent = true; sphere.enabled = false;
            gameObject.SetActive(false); Destroy(gameObject);
        }
    }
}
