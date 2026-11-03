# Code vật lý của 4 skill — Bloodwood Survival

Bản học đối chiếu trực tiếp source ngày 26/10/2026. Đây là code dự án có chú thích, không phải 4 script độc lập có thể dán vào project trống. Không thay đổi Assets hoặc gameplay.

Đọc lần lượt: Cầu lửa → Nhảy đập đất → Cầu độc → Mưa axit → Vũng độc → Người chơi. AI là nơi gọi skill; projectile là nơi tính chuyển động/va chạm; Survivor là nơi nhận HP/knockback/choáng.

File HTML chỉ trình bày các hàm liên quan vật lý/gameplay, trích nguyên văn, có dòng nguồn. ZIP chứa 13 file C# đầy đủ có thêm chú thích // HOC:, cùng cấu hình lưu thực tế để đối chiếu. Một số lệnh gọi VFX/âm thanh còn nằm xen trong hàm gốc, đã đánh dấu; không kèm shader, texture, builder hay thuật toán rig.

Các con số ở đây không thay thế giá trị Inspector: FireballController có speed mặc định 18 nhưng AI ghi đè rangedSpeed=13,5 từ FirstNight.asset; damage thật của cầu lửa là 18. Cú đập dùng leapHeight=3,3; leapGravity=22; damage tâm=42; bán kính tâm=1,5 và ngoài=3,8; knockback tâm=6, rìa=10; stun=0,65 giây. dashDamage là dữ liệu cũ, không dùng làm damage của smash hiện tại.

Nhớ phân biệt: Overlap tìm collider trong vùng hiện tại; Cast quét đường di chuyển; Raycast kiểm tra tường/mặt đất; HashSet chống trúng nhiều collider của cùng một người; Spent/smashImpacted chống xử lý lại cùng đòn. NonAlloc giảm cấp phát nhưng phải xử lý trường hợp đầy buffer.

Giới hạn thực tế: mô phỏng tự viết, không phải mô phỏng chất lỏng; mưa axit rơi tốc độ cố định; cú nhảy phụ thuộc Landscape/NavMesh của game. Có kiểm tra pause và bước nhỏ, nhưng không có nghĩa mọi thuật toán đều bất biến tuyệt đối theo FPS. Tài liệu này kiểm tra tính nguyên vẹn bản sao code, không chạy lại gameplay.


## 1. Boss nai — Cầu lửa

Giữ tại hai tay → khóa hướng → thả → quét va chạm → trừ HP/đẩy lùi. Bay thẳng, không trọng lực. Vụ nổ hiện tại chỉ là VFX, không tự thêm vùng AoE. Có cơ chế phản đòn bằng dao, đổi owner và nhân damage 3.

Nguồn: Assets/Scripts/FireballController.cs

### Awake — dòng 63

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Initialize — dòng 79

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Gắn chủ sở hữu và dữ liệu khởi tạo. Owner dùng để bỏ qua collider của chính người bắn.
        public void Initialize(Transform caster, Vector3 forward)
        {
            owner = caster;
            enemyOwner = caster != null ? caster.GetComponent<ForestEnemy>() : null;
            direction = forward.sqrMagnitude > .0001f ? forward.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(direction,
                Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > .99f ? Vector3.right : Vector3.up);
        }
```

### HoldForCharge — dòng 88

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### SetChargePose — dòng 98

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Cập nhật vị trí cầu trên tay. Scale cũng ảnh hưởng bán kính va chạm sau khi thả; phần phóng to hình ảnh chưa cần học.
        public void SetChargePose(Vector3 position, float progress)
        {
            if (!IsCharging || Spent) return;
            chargeAmount = Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress));
            MoveTo(position);
            transform.localScale = Vector3.one * (Mathf.Lerp(.10f, 1.15f, chargeAmount) * sizeMultiplier);
        }
```

### Release — dòng 106

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Cancel — dòng 115

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Hủy trạng thái hoạt động/đạn đang bay. Với mưa axit, xóa cả vòng cảnh báo để không báo sai.
        public void Cancel() { if (!Spent) Expire(); }
```

### FixedUpdate — dòng 146

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Unity gọi theo bước thời gian vật lý; chuyển dt sang Tick để dùng chung với công cụ kiểm tra.
        void FixedUpdate() { Tick(Time.fixedDeltaTime); }
```

### Tick — dòng 149

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### MoveTo — dòng 188

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Đồng bộ Transform và Rigidbody khi projectile tự di chuyển. Ở AI nai, hàm cùng tên giao điểm đích cho NavMeshAgent.
        void MoveTo(Vector3 position)
        {
            // Keep the visual transform and physics pose identical even when impact/expiry
            // deactivates the object before the next physics simulation step.
            transform.position = position;
            body.position = position;
        }
```

### CanHit — dòng 196

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Lọc collider hợp lệ: layer, trigger, bản thân và chủ sở hữu. Giúp đạn không nổ ngay trong người boss.
        bool CanHit(Collider other)
        {
            if (other == null || !other.enabled || !other.gameObject.activeInHierarchy) return false;
            if ((hitMask.value & (1 << other.gameObject.layer)) == 0 || (other.isTrigger && !hitTriggers)) return false;
            if (other.transform.IsChildOf(transform) || (owner != null && other.transform.IsChildOf(owner))) return false;
            return other.GetComponentInParent<FireballController>() == null;
        }
```

### OnTriggerEnter — dòng 204

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Đường nhận va chạm bổ sung. Cờ Spent ngăn gây damage lần nữa nếu SphereCast đã xử lý trước đó.
        void OnTriggerEnter(Collider other)
        {
            if (Spent || IsCharging || SimulationPaused || !CanHit(other)) return;
            Vector3 point = other.ClosestPoint(Center);
            Impact(other, point, Center - point);
        }
```

### Impact — dòng 211

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Expire — dòng 253

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Hết tuổi thọ: khóa đạn, tắt collider/object và hủy; không tự gây damage khi hết giờ.
        void Expire()
        {
            Spent = true; sphere.enabled = false;
            gameObject.SetActive(false); Destroy(gameObject);
        }
```

## 2. Boss nai — Nhảy đập đất

Chốt hướng → gồng → nhảy có trọng lực + CapsuleCast → chân đáp → tay chạm → AoE → hồi phục. Tên DashWarning là tên state cũ, không có vòng cảnh báo trong skill này. Hai tay lấy tọa độ trung bình xương 8 và 11 làm tâm impact thực tế.

Nguồn: Assets/Scripts/ForestEnemySmash.cs

### BeginGroundSmash — dòng 35

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Chốt hướng lao ngay lúc gồng. Người chơi còn thời gian né; không cập nhật mục tiêu liên tục trong cú nhảy.
        void BeginGroundSmash()
        {
            smashImpacted = false;
            // Commit here: the player can evade laterally throughout the wind-up.
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0;
            dashDirection = offset.sqrMagnitude > .01f ? offset.normalized : transform.forward;
            Face(dashDirection, 1);
            smashTravel = Mathf.Min(Mathf.Max(0, offset.magnitude - 1.2f * BossScale), config.dashSpeed * config.dashDuration);
            ChangeState(State.DashWarning, config.dashWarning + .25f);
            PlayVoice(bossDashClip, .95f, .8f);
        }
```

### BeginSmashLeap — dòng 48

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Tìm điểm đáp hợp lệ rồi tính vận tốc đầu cho quỹ đạo có trọng lực. Tạm tắt cập nhật vị trí của NavMeshAgent.
        void BeginSmashLeap()
        {
            Vector3 start=transform.position;
            Vector3 goal=start+dashDirection*smashTravel;
            // Keep the intended landing on connected walkable terrain. The airborne
            // capsule sweep below still checks real walls, branches and ceilings.
            if(agent.Raycast(goal,out NavMeshHit edge))goal=edge.position-dashDirection*(agent.radius+.08f);
            if(NavMesh.SamplePosition(goal,out NavMeshHit landing,2,NavMesh.AllAreas))goal=landing.position;
            else goal=start;
            leapGround=goal;leapStartY=start.y;LeapPeakHeight=0;
            float gravity=Mathf.Max(1,config.leapGravity);
            // HOC: T = 2√(2h/g): thời gian bay tham chiếu khi điểm đầu/cuối ngang nhau. Chênh độ cao được bù trong vy ở dòng sau.
            float seconds=2*Mathf.Sqrt(2*config.leapHeight/gravity);
            Vector3 offset=goal-start;offset.y=0;
            leapVelocity=offset/seconds;
            // HOC: vy = (Δy + 0,5gT²)/T. Khi hai đầu khác cao độ, đỉnh thực tế có thể khác leapHeight.
            leapVelocity.y=(goal.y-start.y+.5f*gravity*seconds*seconds)/seconds;
            ChangeState(State.Dash,seconds);
            // HOC: Tạm ngắt quyền cập nhật vị trí của agent để agent không kéo boss sát sàn khi đang bay.
            IsAirborne=true;agent.isStopped=true;agent.updatePosition=false;agent.updateRotation=false;
        }
```

### TickSmashLeap — dòng 67

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Chia bước tối đa 0,02 giây, tích phân trọng lực và quét capsule. Tường/trần/sàn có thể chặn chuyển động.
        void TickSmashLeap(float dt)
        {
            // Analytic gravity in small swept steps: deterministic under a slow frame,
            // with no NavMeshAgent.Move dragging the airborne model along the ground.
            float remaining=Mathf.Min(dt,3);
            while(remaining>0 && IsAirborne)
            {
                float step=Mathf.Min(.02f,remaining);remaining-=step;
                // HOC: Δp = v·dt − 0,5g·dt². Tính vị trí trước rồi cập nhật vận tốc v := v − g·dt.
                Vector3 delta=leapVelocity*step-Vector3.up*(.5f*config.leapGravity*step*step);
                leapVelocity.y-=config.leapGravity*step;
                Vector3 start=transform.position;float radius=agent.radius*.95f;
                int count=Physics.CapsuleCastNonAlloc(start+Vector3.up*(radius+.1f),start+Vector3.up*(agent.height-radius),radius,
                    delta.normalized,hits,delta.magnitude+.03f,~(1<<2),QueryTriggerInteraction.Ignore);
                float allowed=delta.magnitude;Vector3 normal=Vector3.zero;
                for(int i=0;i<count;i++)
                {
                    var c=hits[i].collider;
                    if(c.transform.IsChildOf(transform) || c.transform.IsChildOf(player.transform) || c.GetComponentInParent<FireballController>()!=null)continue;
                    if(hits[i].distance<allowed){allowed=Mathf.Max(0,hits[i].distance-.03f);normal=hits[i].normal;}
                }
                // HOC: Buffer đầy: projectile truy vấn All; cú nhảy chọn dừng bảo thủ để không xuyên vật cản chưa được trả về.
                if(count==hits.Length){allowed=0;normal=-delta.normalized;}
                transform.position=start+delta.normalized*allowed;
                if(normal.sqrMagnitude>.01f)
                {
                    if(normal.y>.45f && leapVelocity.y<0){LandSmash();break;}
                    leapVelocity.x=leapVelocity.z=0;
                    if(normal.y<-.2f)leapVelocity.y=Mathf.Min(0,leapVelocity.y);
                }
                // HOC: Ngoài collider, cú nhảy còn dùng Height của địa hình dự án để xác định đáp đất; không phải bộ nhảy độc lập cho mọi map.
                float ground=ForestRound.Active.Landscape.Height(transform.position.x,transform.position.z);
                LeapPeakHeight=Mathf.Max(LeapPeakHeight,transform.position.y-leapStartY);
                if(leapVelocity.y<=0 && transform.position.y<=ground+.08f){LandSmash();break;}
            }
        }
```

### LandSmash — dòng 100

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Chân chạm đất trước; chuyển tới phase tiếp đất. Damage chỉ phát khi nắm đấm đạt phase tiếp xúc sau đó.
        void LandSmash()
        {
            CancelSmashLeap();
            BeginSmashContact();
            // Feet land extended, then absorb the load over 0.13 seconds. The normal
            // contact event fires when the fists finish descending, not in mid-air.
            elapsed=duration*CreatureRig.SmashLandingPhase;
            rig?.Sample(0,State.GroundSmash,CreatureRig.SmashLandingPhase,0,0);
        }
```

### CancelSmashLeap — dòng 109

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Kết thúc điều khiển trên không và trả vị trí cho NavMeshAgent bằng Warp lên mặt đi được.
        void CancelSmashLeap()
        {
            if(!IsAirborne)return;
            IsAirborne=false;leapVelocity=Vector3.zero;
            Vector3 ground=transform.position;ground.y=ForestRound.Active.Landscape.Height(ground.x,ground.z);
            if(NavMesh.SamplePosition(ground,out NavMeshHit landing,2,NavMesh.AllAreas))ground=landing.position;
            else ground=leapGround;
            agent.updatePosition=true;
            if(agent.enabled)agent.Warp(ground);else transform.position=ground;
        }
```

### BeginSmashContact — dòng 120

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Dùng vị trí boss thực sự dừng để đặt điểm đấm; raycast ngăn điểm đấm nằm bên kia tường.
        void BeginSmashContact()
        {
            // Use the actual stopped position, never the locked target behind an obstacle.
            SmashPoint = transform.TransformPoint(new Vector3(0, 0, 1.2f)*BossScale);
            // Keep the fist on this side of any wall that stopped the dash.
            Vector3 start = transform.position + Vector3.up * .35f;
            Vector3 end = SmashPoint + Vector3.up * .35f;
            if (Physics.Linecast(start, end, out RaycastHit wall, ~(1 << 2), QueryTriggerInteraction.Ignore)
                && !wall.transform.IsChildOf(transform) && !wall.transform.IsChildOf(player.transform)
                && wall.collider != ForestRound.Active.Landscape.GroundCollider)
                SmashPoint = wall.point - (end - start).normalized * .2f;
            SmashPoint = GroundPoint(SmashPoint);
            if (rig != null) rig.SmashGroundTarget = SmashPoint;
            ChangeState(State.GroundSmash, config.smashStrikeTime);
        }
```

### GroundPoint — dòng 136

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Đưa điểm đánh về độ cao địa hình của game, cộng khoảng hở nhỏ để tránh nằm dưới mặt đất.
        static Vector3 GroundPoint(Vector3 point)
        {
            point.y = ForestRound.Active.Landscape.Height(point.x, point.z) + .025f;
            return point;
        }
```

### OnGroundSmashImpact — dòng 144

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Sự kiện damage duy nhất của cú đập: truy vấn vùng, lọc trùng người chơi, kiểm tra tường và phân vùng tâm/rìa.
        public void OnGroundSmashImpact()
        {
            if (!IsBoss || Health <= 0 || CurrentState != State.GroundSmash || smashImpacted
                || ForestRound.Active == null || !ForestRound.Active.SimulationRunning
                || AttackProgress < CreatureRig.SmashContactPhase) return;
            smashImpacted = true;
            SmashImpactCount++;
            if (rig != null) SmashPoint = GroundPoint((rig.bones[8].position+rig.bones[11].position)*.5f);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            BossSmashImpact.Spawn(SmashPoint, config.smashOuterRadius, ForestRound.Active.transform);
            float cameraDistance = Vector3.Distance(player.transform.position, SmashPoint);
            player.ShakeGroundSmash(Mathf.Clamp01(1 - cameraDistance / 16f));

            // One allocation per special attack avoids a fixed-buffer overflow silently
            // dropping the player in a dense debris/forest scene. Deduplicate compound colliders.
            var affected = new HashSet<Survivor>();
            // The survivor motor is intentionally on Ignore Raycast (layer 2).
            // Include it for area queries; filter recipients by component below.
            foreach (Collider collider in Physics.OverlapSphere(SmashPoint, config.smashOuterRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                var target = collider.GetComponentInParent<Survivor>();
                if (target == null || !affected.Add(target)) continue;
                Vector3 offset = target.transform.position - SmashPoint;
                float verticalDistance = Mathf.Abs(offset.y); offset.y = 0;
                if (verticalDistance > 2.5f || offset.magnitude > config.smashOuterRadius) continue;
                if (!CreatureCombat.ClearPath(SmashPoint + Vector3.up * .4f,
                    target.transform.position + Vector3.up, transform, target)) continue;
                // HOC: Tâm gây damage nặng + đẩy; rìa damage = 0 nhưng lực đẩy mạnh hơn. Cả hai nhận stun.
                bool center = offset.magnitude <= config.smashCenterRadius;
                target.ReceiveGroundSmash(center ? config.smashDamage : 0, SmashPoint,
                    center ? config.smashKnockback * .6f : config.smashKnockback, config.smashStun);
            }
        }
```

## 3. Boss nhện — Cầu độc

Tích tụ tại miệng → khóa hướng ở 75% charge → phóng → lực cản giảm tốc → quét va chạm → damage trực tiếp + knockback → tìm sàn và để vũng độc. Biến dạng giọt nước thuộc đồ họa, không phải collider chất lỏng.

Nguồn: Assets/Scripts/ToxicBallController.cs

### Awake — dòng 46

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Initialize — dòng 54

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Gắn chủ sở hữu và dữ liệu khởi tạo. Owner dùng để bỏ qua collider của chính người bắn.
        public void Initialize(Transform caster,Vector3 forward)
        {
            owner=caster;Release(forward);
        }
```

### BeginCharge — dòng 58

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Bắt đầu tích tụ cầu độc: vận tốc bằng 0, collider tắt, tiến độ về 0.
        public void BeginCharge(Transform caster)
        {
            if(Spent)return;
            owner=caster;IsCharging=true;chargeAge=0;ChargeProgress=0;Velocity=Vector3.zero;sphere.enabled=false;
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(liquidVisual!=null)liquidVisual.ResetCharge();
        }
```

### Release — dòng 64

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Kết thúc tích tụ, bật collider, chốt hướng bay và đặt lại tuổi thọ. Sau khi thả không tự đuổi theo player.
        public void Release(Vector3 forward)
        {
            if(Spent)return;
            IsCharging=false;PreviewOnly=false;ChargeProgress=1;Age=0;sphere.enabled=true;
            direction=forward.sqrMagnitude>.00001f?forward.normalized:transform.forward;Velocity=direction*Mathf.Max(0,speed);
            transform.rotation=Quaternion.LookRotation(direction,Mathf.Abs(direction.y)>.99f?Vector3.right:Vector3.up);
        }
```

### FixedUpdate — dòng 83

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Unity gọi theo bước thời gian vật lý; chuyển dt sang Tick để dùng chung với công cụ kiểm tra.
        void FixedUpdate()=>Tick(Time.fixedDeltaTime);
```

### Tick — dòng 84

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Sweep — dòng 112

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Move — dòng 129

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Đồng bộ vị trí hiển thị và vị trí vật lý; không gán thêm velocity cho Rigidbody kinematic.
        void Move(Vector3 p){transform.position=p;body.position=p;}
```

### CanHit — dòng 130

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Lọc collider hợp lệ: layer, trigger, bản thân và chủ sở hữu. Giúp đạn không nổ ngay trong người boss.
        bool CanHit(Collider c)=>c!=null && c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger &&
            (hitMask.value&(1<<c.gameObject.layer))!=0 && !c.transform.IsChildOf(transform) &&
            (owner==null||!c.transform.IsChildOf(owner)) && c.GetComponentInParent<ToxicBallController>()==null;
```

### OnTriggerEnter — dòng 133

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Đường nhận va chạm bổ sung. Cờ Spent ngăn gây damage lần nữa nếu SphereCast đã xử lý trước đó.
        void OnTriggerEnter(Collider c)
        {
            if(Spent||IsCharging||PreviewOnly||Paused||!CanHit(c))return;
            Vector3 p=c.ClosestPoint(Center);Impact(c,p,Center-p);
        }
```

### Impact — dòng 138

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Retire — dòng 159

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

## 4a. Boss nhện — Lập lịch Mưa axit

Bắn từ xương bụng. Mỗi viên khóa riêng một điểm lúc phóng. Thử bắn 10 viên cách nhau 0,28 giây; hướng nhắm player được xen với điểm ngẫu nhiên. Có thể ít hơn 10 nếu không tìm được sàn hợp lệ.

Nguồn: Assets/Scripts/BossAcidRain.cs

### Initialize — dòng 49

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Gắn chủ sở hữu và dữ liệu khởi tạo. Owner dùng để bỏ qua collider của chính người bắn.
        public void Initialize(SpiderBossCombat owner)
        {
            boss=owner;
            if(abdomenSocket==null&&owner!=null&&owner.rig!=null&&owner.rig.bones.Length>2)abdomenSocket=owner.rig.bones[2];
            LoadDefaultAssets();
            if(glandGlow==null)
            {
                glandGlow=new GameObject("Abdomen / acid pressure glow").AddComponent<Light>();
                // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                glandGlow.transform.SetParent(transform,false);glandGlow.color=new Color(.38f,1,.09f);
                // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
                glandGlow.range=4;glandGlow.intensity=0;glandGlow.shadows=LightShadows.None;
            }
        }
```

### TryCast — dòng 61

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Bắt đầu mưa axit nếu không có đợt đang bắn/đạn cũ còn hoạt động và player hợp lệ.
        public bool TryCast(Survivor player)
        {
            if(IsCasting||ActiveDrops>0||player==null||Paused||(boss!=null&&boss.Health<=0))return false;
            LoadDefaultAssets();
            target=player;CastAge=0;ShotsLaunched=attempted=0;LaunchPulse=0;marked.Clear();IsCasting=true;
            return true;
        }
```

### LoadDefaultAssets — dòng 68

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Nạp prefab impact và vũng độc. Vũng độc chứa logic DoT, nên đây cũng là liên kết gameplay.
        void LoadDefaultAssets()
        {
            if(impactPrefab==null)impactPrefab=Resources.Load<GameObject>("ToxicBall/AcidExplosion");
            if(poolPrefab==null)poolPrefab=Resources.Load<GameObject>("ToxicBall/AcidPool")?.GetComponent<AcidPool>();
        }
```

### Update — dòng 73

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        void Update()=>Tick(Time.deltaTime);
```

### Tick — dòng 74

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Bước mô phỏng theo dt (giây). Kiểm tra pause/trạng thái trước; cập nhật thời gian, chuyển động và va chạm.
        public void Tick(float dt)
        {
            if(Paused||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            if(boss!=null&&boss.Health<=0){Cancel();return;}
            LaunchPulse=Mathf.Max(0,LaunchPulse-dt*5);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(glandGlow!=null){glandGlow.transform.position=LaunchPosition;glandGlow.intensity=IsCasting?Mathf.Clamp01(CastAge/Mathf.Max(.1f,windup))*1.2f+LaunchPulse*2:0;}
            if(!IsCasting)return;
            if(target==null||target.health<=0){Cancel();return;}
            CastAge+=dt;
            int count=Mathf.Clamp(shotCount,1,30);
            // HOC: Dùng while để frame chậm vẫn phát đủ số lần thử đã tới lịch; điểm không hợp lệ có thể làm số đạn thực bắn ít hơn cấu hình.
            while(attempted<count&&CastAge>=windup+attempted*Mathf.Max(.08f,shotInterval))
            {
                int index=attempted++;
                if(!TryTarget(index,out RaycastHit ground))continue;
                var drop=projectilePrefab!=null?Instantiate(projectilePrefab):new GameObject("Acid rain / "+(index+1)).AddComponent<AcidRaindrop>();
                drop.transform.position=LaunchPosition;
                float height=Mathf.Max(4,fallHeight),speed=Mathf.Max(1,fallSpeed);
                // Include travel time in the warning; never let a faster fall shorten the dodge window.
                // HOC: Đảm bảo rise + height/speed >= minimumWarning để tăng tốc đạn không làm mất thời gian né tối thiểu.
                float rise=Mathf.Max(.4f,Mathf.Max(ascentDuration,minimumWarning-height/speed));
                drop.Launch(this,ground,rise,height,speed);
                drops.Add(drop);marked.Add(ground.point);ShotsLaunched++;LaunchPulse=1;
            }
            if(attempted>=count&&CastAge>=windup+(count-1)*Mathf.Max(.08f,shotInterval)+.6f)IsCasting=false;
        }
```

### TryTarget — dòng 98

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Chọn điểm dưới player hoặc rải ngẫu nhiên; kiểm tra NavMesh, mặt đất và khoảng cách giữa các vòng.
        bool TryTarget(int index,out RaycastHit ground)
        {
            Vector3 center=target.transform.position;
            for(int attempt=0;attempt<24;attempt++)
            {
                // HOC: Với aimedEvery=3: index 0,3,6,9 nhắm player; các viên khác rải quanh. Index bắt đầu từ 0.
                bool aimed=index%Mathf.Max(1,aimedEvery)==0&&attempt==0;
                Vector2 offset=aimed?Vector2.zero:Random.insideUnitCircle*Mathf.Max(1,scatterRadius);
                Vector3 point=center+new Vector3(offset.x,0,offset.y);
                // On the production map, choose a walkable floor rather than a tree or roof.
                if(boss!=null)
                {if(!NavMesh.SamplePosition(point,out var nav,1.8f,NavMesh.AllAreas))continue;point=nav.position;}
                if(!AcidPool.TryGround(point+Vector3.up*1.2f,3,groundMask,out ground))continue;
                if(Mathf.Abs(ground.point.y-center.y)>2.5f)continue;
                bool crowded=false;
                if(!aimed&&attempt<18)foreach(var p in marked)if((p-ground.point).sqrMagnitude<blastRadius*blastRadius*1.7f){crowded=true;break;}
                if(!crowded)return true;
            }
            return AcidPool.TryGround(center+Vector3.up*.8f,2,groundMask,out ground);
        }
```

### Cancel — dòng 117

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Hủy trạng thái hoạt động/đạn đang bay. Với mưa axit, xóa cả vòng cảnh báo để không báo sai.
        public void Cancel()
        {
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            IsCasting=false;LaunchPulse=0;if(glandGlow!=null)glandGlow.intensity=0;
            foreach(var drop in drops)if(drop!=null)drop.Cancel();
            drops.Clear();
        }
```

### OnDisable — dòng 123

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Hủy hoạt động khi component/object bị vô hiệu hóa để không còn đạn hoặc cảnh báo mồ côi.
        void OnDisable()=>Cancel();
```

## 4b. Mưa axit — Đường bay và vụ nổ

Pha lên dùng Bézier bậc ba; pha xuống rơi thẳng tốc độ cố định. SphereCast kiểm tra môi trường, không hit trực tiếp player trên trời. Chạm đất mới OverlapSphere xét AoE; raycast chống damage xuyên tường. Vòng cảnh báo là hook gameplay được giữ, không kèm code vẽ vòng.

Nguồn: Assets/Scripts/AcidRaindrop.cs

### Launch — dòng 31

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Update — dòng 47

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        void Update()
        {
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(visual!=null)visual.SetPaused(Paused);
            Tick(Time.deltaTime);
        }
```

### Tick — dòng 52

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### SetHeading — dòng 85

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Xoay trục trước theo vận tốc. Chọn trục up dự phòng khi bay thẳng đứng để tránh LookRotation suy biến.
        void SetHeading(Vector3 velocity)
        {
            if(velocity.sqrMagnitude<.00001f)return;
            Vector3 forward=velocity.normalized;
            transform.rotation=Quaternion.LookRotation(forward,Mathf.Abs(forward.y)>.98f?Vector3.forward:Vector3.up);
        }
```

### Solid — dòng 91

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Mưa axit chỉ xem môi trường là vật cản đường bay; nhân vật được xét khi nổ AoE, không phải hit trực tiếp trên trời.
        bool Solid(Collider collider)
        {
            return collider!=null&&!collider.isTrigger&&!collider.transform.IsChildOf(transform)&&
                (owner==null||!collider.transform.IsChildOf(owner))&&collider.GetComponentInParent<IDamageable>()==null&&
                collider.GetComponentInParent<ToxicBallController>()==null&&collider.GetComponentInParent<AcidRaindrop>()==null;
        }
```

### Sweep — dòng 97

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Quét toàn bộ đoạn đường của một bước mô phỏng để giảm xuyên vật thể khi đạn bay nhanh.
        bool Sweep(Vector3 from,Vector3 delta,out RaycastHit best)
        {
            best=new RaycastHit();float nearest=float.PositiveInfinity;bool found=false;
            if(delta.sqrMagnitude<.00000001f)return false;
            foreach(var hit in Physics.SphereCastAll(from,collisionRadius,delta.normalized,delta.magnitude,groundMask,QueryTriggerInteraction.Ignore))
                if(Solid(hit.collider)&&hit.distance<nearest){best=hit;nearest=hit.distance;found=true;}
            return found;
        }
```

### Impact — dòng 105

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Occluded — dòng 136

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Raycast kiểm tra vật cản từ tâm nổ đến mục tiêu; tránh gây damage xuyên tường/mái.
        bool Occluded(Vector3 from,Vector3 to)
        {
            Vector3 delta=to-from;if(delta.sqrMagnitude<.00001f)return false;
            foreach(var h in Physics.RaycastAll(from,delta.normalized,delta.magnitude,groundMask,QueryTriggerInteraction.Ignore))
                if(Solid(h.collider))return true;
            return false;
        }
```

### Cancel — dòng 143

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Hủy trạng thái hoạt động/đạn đang bay. Với mưa axit, xóa cả vòng cảnh báo để không báo sai.
        public void Cancel(){if(Spent)return;Spent=true;RemoveWarning();Retire();}
```

### RemoveWarning — dòng 144

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Dọn vòng cảnh báo khi viên đạn va chạm, bị hủy hoặc hết thời gian; đây là hook báo hiệu gameplay.
        void RemoveWarning(){if(Warning!=null){Warning.gameObject.SetActive(false);Destroy(Warning.gameObject);Warning=null;}}
```

### Retire — dòng 145

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Kết thúc đối tượng. VFX được dọn riêng; SetActive(false) ngăn tiếp tục tương tác trước khi Destroy thực thi.
        // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
        void Retire(){if(visual!=null)visual.StopTrail();gameObject.SetActive(false);Destroy(gameObject);}
```

### OnDisable — dòng 146

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Hủy hoạt động khi component/object bị vô hiệu hóa để không còn đạn hoặc cảnh báo mồ côi.
        void OnDisable(){if(initialized&&!Spent)Cancel();}
```

### OnDestroy — dòng 147

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Dọn tài nguyên/tham chiếu khi object bị hủy. Không phải điểm gây sát thương.
        void OnDestroy()=>RemoveWarning();
```

## 5. Dùng chung — Vũng axit và DoT

Cầu độc và mưa axit dùng cùng AcidPool. Mỗi vũng có timer và HashSet riêng. Chỉ đứng trong vùng mới bị tick; rời vùng không còn độc lưu trên người. Các vũng có thể cộng dồn. Conform() chỉ làm mesh bám mặt sàn, xem sau ở bài đồ họa.

Nguồn: Assets/Scripts/AcidPool.cs

### EligibleTarget — dòng 29

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Chỉ cho người chơi hoặc bia AcidSusceptible nhận độc; loại chủ bắn và các boss/quái khác.
        public static IDamageable EligibleTarget(Collider c,Transform owner)
        {
            if(c==null || (owner!=null&&c.transform.IsChildOf(owner)))return null;
            if(c.GetComponentInParent<Survivor>()==null && c.GetComponentInParent<AcidSusceptible>()==null)return null;
            return c.GetComponentInParent<IDamageable>();
        }
```

### TryGround — dòng 35

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Initialize — dòng 45

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Gắn chủ sở hữu và dữ liệu khởi tạo. Owner dùng để bỏ qua collider của chính người bắn.
        public void Initialize(Transform caster,LayerMask mask,Collider support)
        {
            owner=caster;groundMask=mask;groundCollider=support;Conform();
        }
```

### Update — dòng 50

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        void Update()=>Tick(Time.deltaTime);
```

### Tick — dòng 51

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### ApplyDamage — dòng 62

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
```

### Blocked — dòng 82

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Kiểm tra tường giữa tâm vũng và điểm tiếp xúc; bỏ qua collider sàn đỡ vũng và đối tượng nhận damage.
        bool Blocked(Vector3 from,Vector3 to)
        {
            Vector3 delta=to-from;if(delta.sqrMagnitude<.00001f)return false;
            foreach(var h in Physics.RaycastAll(from,delta.normalized,delta.magnitude,groundMask,QueryTriggerInteraction.Ignore))
                if(h.collider!=groundCollider&&h.collider.GetComponentInParent<IDamageable>()==null)return true;
            return false;
        }
```

## 6a. AI nai — Nối skill vào state machine

Tick đầy đủ được giữ để thấy thứ tự ưu tiên và thời điểm phát damage. Có cả nhánh đòn thường/đi tuần làm ngữ cảnh. CreatureRig.Sample chỉ được gọi để đồng bộ pose/tọa độ tay; không kèm thuật toán diễn hoạt.

Nguồn: Assets/Scripts/ForestEnemy.cs

### Tick — dòng 145

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Bước mô phỏng theo dt (giây). Kiểm tra pause/trạng thái trước; cập nhật thời gian, chuyển động và va chạm.
        public void Tick(float dt)
        {
            if (director == null || ForestRound.Active == null) return;
            bool paused = !ForestRound.Active.SimulationRunning;
            if (paused)
            {
                if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
                if (!wasPaused) { voice.Pause(); SetTrails(false); }
                wasPaused = true; return;
            }
            if (wasPaused) { voice.UnPause(); wasPaused = false; SetAgentMovement(); }
            if (CurrentState == State.Dead)
            {
                UpdateSmashGlow(0);
                corpseTime += dt;
                flashRemaining -= dt; UpdateTint();
                rig?.Sample(0, State.Dead, corpseTime / 1.1f, 0, dt);
                if (corpseTime > 4) transform.position -= Vector3.up * dt * .4f;
                if (corpseTime > 6) Destroy(gameObject);
                return;
            }
            if (!agent.enabled || !agent.isOnNavMesh) return;
            float previousPhase = AttackProgress;
            elapsed += dt; pathWait -= dt; dashWait -= dt; rangedWait -= dt; memory -= dt; flashRemaining -= dt;
            if (!IsAirborne && knockback.sqrMagnitude > .001f)
            { MoveSwept(knockback.normalized, knockback.magnitude * dt); knockback = Vector3.MoveTowards(knockback, Vector3.zero, dt * 14); }
            Vector3 delta = player.transform.position - transform.position; delta.y = 0;
            float distance = delta.magnitude;
            bool visible = distance < 32 && HasSight();
            if (visible || (Time.time - player.LastShotTime < .6f && distance < 42))
            { lastKnown = player.transform.position; memory = 7; if (CurrentState == State.Patrol) ChangeState(State.Detect, .5f); }
            UpdateTint();
            switch (CurrentState)
            {
                case State.Patrol:
                    if (pathWait <= 0 && (!agent.hasPath || agent.remainingDistance < 1))
                    {
                        Vector2 offset = Random.insideUnitCircle * 6;
                        if (NavMesh.SamplePosition(home + new Vector3(offset.x,0,offset.y), out NavMeshHit patrol, 3, NavMesh.AllAreas)) MoveTo(patrol.position);
                        pathWait = 2;
                    }
                    break;
                case State.Detect:
                    Face(delta, dt); if (elapsed >= duration) ChangeState(State.Chase); break;
                case State.Chase:
                    if (distance <= Range && visible) { BeginAttack(); break; }
                    if (IsBoss && visible && distance > 5 && distance < 25 && rangedWait <= 0)
                    { BeginRanged(); break; }
                    if (IsBoss && visible && distance > 5 && distance < 14 && dashWait <= 0)
                    {
                        BeginGroundSmash(); break;
                    }
                    if (memory <= 0 && !IsBoss) { home = transform.position; ChangeState(State.Patrol); break; }
                    if (pathWait <= 0) { MoveTo(IsBoss ? player.transform.position : lastKnown); pathWait = .2f; }
                    break;
                case State.Attack:
                    if (AttackProgress < .25f) Face(delta, dt);
                    // Sweep several pose samples even on a slow frame; one attack can damage only once.
                    float from = Mathf.Max(previousPhase, .40f), to = Mathf.Min(AttackProgress, .68f);
                    if (to >= from && previousPhase < .68f && AttackProgress >= .40f)
                    {
                        int steps = Mathf.Max(1, Mathf.CeilToInt((to - from) / .035f));
                        for (int i = 0; i <= steps; i++)
                        {
                            float phase = Mathf.Lerp(from, to, (float)i / steps);
                            rig?.Sample(0, State.Attack, phase, attackVariant, 0);
                            if (Kind == CreatureKind.Wolf && phase < .55f) MoveSwept(transform.forward, .35f / (steps + 1) * Mathf.Clamp01((to - from) / .15f));
                            CheckMelee();
                        }
                    }
                    SetTrails(AttackProgress >= .34f && AttackProgress <= .7f);
                    if (elapsed >= duration) ChangeState(State.Recover, IsBoss ? 1.05f : Kind == CreatureKind.Wolf ? .55f : .65f);
                    break;
                case State.Ranged:
                    // Lock aim for the final ~0.3 seconds so sideways movement can dodge.
                    if (AttackProgress < .66f) { Face(delta, dt); rangedTarget = player.transform.position + Vector3.up * .95f; }
                    if (!released && AttackProgress >= CreatureRig.RangedReleasePhase)
                    {
                        rig?.Sample(0, State.Ranged, CreatureRig.RangedReleasePhase, 0, 0);
                        UpdateHeldFireballs(1); ReleaseFireballs(); released = true;
                    }
                    if (elapsed >= duration) { rangedWait = config.rangedCooldown; ChangeState(State.Recover, .8f); }
                    break;
                case State.DashWarning:
                    if (elapsed >= duration) BeginSmashLeap(); break;
                case State.Dash:
                    TickSmashLeap(dt);
                    break;
                case State.GroundSmash:
                    if (!smashImpacted && AttackProgress >= CreatureRig.SmashContactPhase)
                    {
                        rig?.Sample(0, State.GroundSmash, CreatureRig.SmashContactPhase, 0, 0);
                        OnGroundSmashImpact();
                    }
                    if (elapsed >= duration) { ChangeState(State.SmashRecovery, config.smashRecovery); PlayVoice(bossMeleeClip, .6f, .9f); }
                    break;
                case State.SmashRecovery:
                    if (elapsed >= duration) { dashWait = config.dashCooldown; ChangeState(State.Chase); }
                    break;
                case State.Recover:
                case State.Stunned:
                    if (elapsed >= duration) ChangeState(State.Chase); break;
            }
            rig?.Sample(CurrentState == State.Chase || CurrentState == State.Patrol ? agent.velocity.magnitude : CurrentState == State.Dash ? config.dashSpeed : 0,
                CurrentState, AttackProgress, attackVariant, dt);
            if (CurrentState == State.Ranged && !released) UpdateHeldFireballs(elapsed / config.fireballChargeTime);
            if (IsBoss) UpdateSmashGlow(dt);
        }
```

### BeginRanged — dòng 271

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Boss nai tạo đúng hai cầu lửa, ghi đè tốc độ/damage từ FirstNightConfig rồi giữ tại hai tay.
        void BeginRanged()
        {
            released = false; rangedTarget = player.transform.position + Vector3.up * .95f;
            ChangeState(State.Ranged, config.fireballChargeTime / CreatureRig.RangedReleasePhase); PlayVoice(bossRangedClip, .9f, .85f);
            var prefab = config.fireballPrefab != null ? config.fireballPrefab : Resources.Load<GameObject>("Fireball/Fireball");
            if (prefab == null || prefab.GetComponent<FireballController>() == null)
            { Debug.LogError("BossNai requires the Fireball prefab.", this); rangedWait = config.rangedCooldown; ChangeState(State.Recover, .8f); return; }
            for (int i = 0; i < 2; i++)
            {
                var ball = Instantiate(prefab, HandFireballPosition(i), transform.rotation).GetComponent<FireballController>();
                ball.transform.SetParent(ForestRound.Active.transform, true);
                ball.speed = config.rangedSpeed; ball.damage = config.rangedDamage; ball.playerImpactForce = config.bossFireballKnockback;
                ball.sizeMultiplier = config.bossFireballScale;
                ball.cancelOnOwnerDeath = true; ball.HoldForCharge(transform); heldFireballs[i] = ball;
            }
        }
```

### HandFireballPosition — dòng 309

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Lấy vị trí xương bàn tay làm gốc phóng; đây là liên kết tọa độ giữa animation và projectile.
        Vector3 HandFireballPosition(int index)
        {
            Vector3 hand = rig != null ? rig.bones[index == 0 ? (int)CreatureBone.LeftHand : (int)CreatureBone.RightHand].position
                : transform.position + Vector3.up * 2.5f + transform.right * (index == 0 ? .6f : -.6f);
            return hand + Vector3.up * (.24f * config.bossFireballScale) + transform.forward * (.12f * BossScale);
        }
```

### UpdateHeldFireballs — dòng 315

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Mỗi frame đang tích tụ, cập nhật vị trí hai cầu theo tay và tiến độ charge.
        void UpdateHeldFireballs(float progress)
        {
            for (int i = 0; i < heldFireballs.Length; i++)
                if (heldFireballs[i] != null) heldFireballs[i].SetChargePose(HandFireballPosition(i), progress);
        }
```

### ReleaseFireballs — dòng 320

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Thả hai viên tới điểm ngắm đã chốt. Xóa tham chiếu held để đổi state không hủy đạn đã bắn.
        void ReleaseFireballs()
        {
            for (int i = 0; i < heldFireballs.Length; i++)
            {
                var ball = heldFireballs[i];
                if (ball != null) ball.Release(rangedTarget - ball.transform.position);
                heldFireballs[i] = null;
            }
        }
```

### CancelHeldFireballs — dòng 329

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Chỉ hủy những viên còn đang giữ trên tay khi boss đổi trạng thái/chết.
        void CancelHeldFireballs()
        {
            for (int i = 0; i < heldFireballs.Length; i++)
            {
                if (heldFireballs[i] != null) heldFireballs[i].Cancel();
                heldFireballs[i] = null;
            }
        }
```

### HasSight — dòng 337

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Kiểm tra đường nhìn để boss không bắt đầu đánh xuyên vật cản.
        bool HasSight() => CreatureCombat.ClearPath(transform.position + Vector3.up * (Kind == CreatureKind.Wolf ? .85f : 1.3f), player.transform.position + Vector3.up, transform, player);
```

### ChangeState — dòng 361

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Đổi state, đặt lại đồng hồ; thoát bay/tích tụ thì dọn đúng trạng thái trước để tránh kẹt agent/đạn.
        void ChangeState(State state, float seconds = 0)
        {
            if (IsAirborne && state != State.Dash) CancelSmashLeap();
            if (CurrentState == State.Ranged) CancelHeldFireballs();
            CurrentState = state; elapsed = 0; duration = seconds;
            SetAgentMovement(); SetTrails(false);
            if (state == State.Dash) previousContact = transform.position + Vector3.up;
        }
```

### SetAgentMovement — dòng 369

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Chỉ cho agent tự chạy trong Chase/Patrol; khi đánh thì dừng.
        void SetAgentMovement()
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            { agent.isStopped = CurrentState != State.Chase && CurrentState != State.Patrol; agent.updateRotation = !agent.isStopped; }
        }
```

### Face — dòng 374

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Xoay hướng boss trên mặt phẳng ngang. Không phải lực đẩy hoặc vận tốc bay của projectile.
        void Face(Vector3 direction, float dt)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Mathf.Min(1, dt * (IsBoss ? 4 : 8)));
        }
```

## 6b. AI nhện — Tích tụ và luân phiên skill

Trong Chase ưu tiên melee khi gần; xa hơn và có đường nhìn thì luân phiên Rain/Toxic. Charge theo dõi player đến 75%, đủ charge mới Release. Boss chết hủy cầu đang giữ và mưa đang bay; vũng đã tạo sống theo lifetime riêng.

Nguồn: Assets/Scripts/SpiderBossCombat.cs

### Initialize — dòng 32

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Gắn chủ sở hữu và dữ liệu khởi tạo. Owner dùng để bỏ qua collider của chính người bắn.
        public void Initialize(ForestRound owner)
        {
            round=owner;player=owner.player;Health=maxHealth;rig.autoAnimate=false;
            agent=GetComponent<NavMeshAgent>();agent.radius=.9f;agent.height=3.6f;agent.speed=moveSpeed;agent.acceleration=8;agent.angularSpeed=160;agent.stoppingDistance=2.8f;agent.updateRotation=false;
            var capsule=GetComponent<CapsuleCollider>();capsule.center=new Vector3(0,2,0);capsule.height=3.7f;capsule.radius=.85f;
            renderers=rig.GetComponentsInChildren<Renderer>();tint=new MaterialPropertyBlock();
            if(acidRain==null)acidRain=GetComponent<BossAcidRain>();
            if(acidRain==null)acidRain=gameObject.AddComponent<BossAcidRain>();
            acidRain.Initialize(this);
            Change(State.Chase);
        }
```

### StopAgent — dòng 43

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Dừng/cho phép NavMeshAgent chạy khi agent hợp lệ và đang trên NavMesh.
        void StopAgent(bool stop){if(agent!=null&&agent.enabled&&agent.isOnNavMesh)agent.isStopped=stop;}
```

### Update — dòng 44

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        void Update()=>Tick(Time.deltaTime);
```

### Tick — dòng 45

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Bước mô phỏng theo dt (giây). Kiểm tra pause/trạng thái trước; cập nhật thời gian, chuyển động và va chạm.
        public void Tick(float dt)
        {
            if(round==null||dt<=0)return;
            if(!Running){StopAgent(true);return;}
            elapsed+=dt;cooldown-=dt;flash=Mathf.Max(0,flash-dt);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            tint.SetColor("_Color",flash>0?new Color(1.4f,.7f,.5f):Color.white);foreach(var r in renderers)if(r!=null)r.SetPropertyBlock(tint);
            if(CurrentState==State.Dead){rig.Sample(SpiderBossRig.Motion.Dead,Mathf.Min(elapsed,1.59f));StopAgent(true);return;}
            if(CurrentState==State.Chase)
            {
                if(!automaticAI){StopAgent(true);rig.Sample(SpiderBossRig.Motion.Idle,elapsed);return;}
                float distance=Vector3.Distance(transform.position,player.transform.position);
                Face(player.transform.position,dt);
                if(distance<3.3f){StartMelee();return;}
                if(distance<19&&cooldown<=0&&HasLineOfSight())
                {
                    bool started=rainNext?StartAcidRain():StartToxic();
                    if(started){rainNext=!rainNext;return;}
                }
                StopAgent(false);pathWait-=dt;
                if(pathWait<=0&&agent.isOnNavMesh){agent.SetDestination(player.transform.position);pathWait=.25f;}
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
```

### HasLineOfSight — dòng 101

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Dùng truy vấn tường của CreatureCombat trước khi bắt đầu skill.
        bool HasLineOfSight()=>CreatureCombat.ClearPath(MouthPosition,player.transform.position+Vector3.up*.85f,transform,player);
```

### Face — dòng 102

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Xoay hướng boss trên mặt phẳng ngang. Không phải lực đẩy hoặc vận tốc bay của projectile.
        void Face(Vector3 target,float dt){Vector3 d=target-transform.position;d.y=0;if(d.sqrMagnitude>.001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(d),140*dt);}
```

### Change — dòng 103

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Đặt trạng thái mới, reset elapsed và cờ hit của nhện.
        void Change(State state){CurrentState=state;elapsed=0;hit=false;}
```

### StartToxic — dòng 104

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Boss nhện dừng lại, tạo cầu độc ở miệng, vào Charge. Hướng ngắm được khóa trong Tick.
        public bool StartToxic()
        {
            if(Health<=0||!Running||projectile==null||CurrentState==State.Charge||CurrentState==State.Rain||held!=null)return false;
            StopAgent(true);aim=player.transform.position+Vector3.up*.85f;aimLocked=false;Change(State.Charge);
            held=Instantiate(projectile,MouthPosition,transform.rotation,transform);held.transform.localScale=Vector3.one*1.25f;held.BeginCharge(transform);return true;
        }
```

### StartAcidRain — dòng 115

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Yêu cầu bộ lập lịch mưa axit bắt đầu; chuyển AI nhện vào Rain nếu thành công.
        public bool StartAcidRain()
        {
            if(Health<=0||!Running||held!=null||CurrentState==State.Melee||CurrentState==State.Rain||acidRain==null)return false;
            if(!acidRain.TryCast(player))return false;
            StopAgent(true);Change(State.Rain);return true;
        }
```

### TakeDamage — dòng 121

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Điểm vào chung của IDamageable; xử lý HP theo lớp nhận damage.
        public void TakeDamage(float amount,Vector3 hitPoint)
        {
            if(amount<=0||Health<=0||!Running)return;
            Health=Mathf.Max(0,Health-amount);flash=.12f;
            if(Health<=0)
            {CancelCharge();if(acidRain!=null)acidRain.Cancel();Change(State.Dead);StopAgent(true);foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;round.NightDirector.RegisterSpiderDeath(this);}
        }
```

### CancelCharge — dòng 128

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Hủy viên độc còn trong miệng khi boss chết hoặc bị hủy.
        void CancelCharge(){if(held!=null){Destroy(held.gameObject);held=null;}}
```

### OnDestroy — dòng 129

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Dọn tài nguyên/tham chiếu khi object bị hủy. Không phải điểm gây sát thương.
        void OnDestroy(){CancelCharge();if(acidRain!=null)acidRain.Cancel();}
```

## 7. Người chơi — Damage, knockback, choáng, deflect

Knockback là vận tốc ngang tùy biến, không AddForce. force trong các hàm là tốc độ đẩy ban đầu (m/s theo quy ước), không phải lực Newton. Hit mới ghi đè impactVelocity. Miễn hit 0,25 giây chỉ nằm trong ReceiveImpact, không dùng chung cho DoT/smash/toxic.

Nguồn: Assets/Scripts/Survivor.cs

### Damage — dòng 462

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Trừ HP, xét chế độ bất tử phòng tập, báo thua khi HP về 0. Không tự thêm knockback.
        public void Damage(float amount)
        {
            if (amount <= 0 || !CanAct) return;
            health = Mathf.Max(PracticeInvulnerable ? 1 : 0, health - amount);
            if (sounds != null) sounds.Hurt();
            if (health <= 0) ForestRound.Active.NightDirector.PlayerDefeated();
        }
```

### TakeDamage — dòng 469

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Điểm vào chung của IDamageable; xử lý HP theo lớp nhận damage.
        public void TakeDamage(float amount, Vector3 hitPoint) { Damage(amount); }
```

### ConsumeKnockbackStep — dòng 470

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Đổi vận tốc đẩy lùi thành QUÃNG ĐƯỜNG trong dt, tính cả trường hợp dừng giữa frame. Kết quả cộng trực tiếp vào motor.Move.
        public Vector3 ConsumeKnockbackStep(float dt)
        {
            if(dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return Vector3.zero;
            float speed=impactVelocity.magnitude;if(speed<.0001f){impactVelocity=Vector3.zero;return Vector3.zero;}
            // HOC: Ở knockback, drag là gia tốc hãm tuyến tính 13 m/s², khác hệ số lực cản bậc hai của cầu độc.
            const float drag=13;
            // Integrate deceleration, including the exact stop inside a long frame.
            // HOC: t_di_chuyển = min(dt, v/a). Không tích phân quá thời điểm vận tốc về 0.
            float movingTime=Mathf.Min(dt,speed/drag);
            Vector3 direction=impactVelocity/speed;
            Vector3 distance=direction*(speed*movingTime-.5f*drag*movingTime*movingTime);
            impactVelocity=direction*Mathf.Max(0,speed-drag*dt);return distance;
        }
```

### ReceiveToxicImpact — dòng 481

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Trừ máu và lấy hướng ngang từ vận tốc đạn/hướng nổ để đẩy. Không dùng miễn hit 0,25 giây của ReceiveImpact.
        public void ReceiveToxicImpact(float amount, Vector3 incomingVelocity, float force)
        {
            if(amount<=0||!CanAct||!ForestRound.Active.SimulationRunning)return;
            Damage(amount);
            Vector3 push=Vector3.ProjectOnPlane(incomingVelocity,Vector3.up);
            if(push.sqrMagnitude<.001f)push=-transform.forward;
            impactVelocity=push.normalized*Mathf.Clamp(force,0,12);
            impactShake=Mathf.Max(impactShake,.7f);
            ShakeGroundSmash(.3f);
        }
```

### ReceivePoisonTick — dòng 491

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Damage theo tick vũng độc; không áp dụng knockback cho mỗi tick. Nháy xanh chỉ là phản hồi hình ảnh.
        public void ReceivePoisonTick(float amount,Vector3 point)
        {
            if(amount<=0||!CanAct||!ForestRound.Active.SimulationRunning)return;
            Damage(amount);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(hitFeedback==null){hitFeedback=gameObject.AddComponent<SurvivorHitFeedback>();if(bodyRenderers!=null)hitFeedback.Bind(bodyRenderers);}
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            hitFeedback.PoisonTick();
        }
```

### BeginKnifeDeflect — dòng 498

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Mở cửa sổ phản đòn nếu người chơi đủ điều kiện hành động, không choáng và đang cầm dao.
        public bool BeginKnifeDeflect()
        {
            if (!CanAct || !ForestRound.Active.IsPlaying || InventoryOpen || !KnifeEquipped || Healing || IsStunned
                || KnifeFlourishing || KnifeStowing || KnifeAttacking) return false;
            return deflect.Begin();
        }
```

### TryDeflect — dòng 504

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Kiểm tra trạng thái dao, cửa sổ phản đòn và góc quay mặt. Trả true để cầu lửa đổi chủ và bật ngược.
        public bool TryDeflect(Vector3 source, bool projectile = false)
        {
            if (!CanAct || !ForestRound.Active.IsPlaying || InventoryOpen || !KnifeEquipped || Healing || IsStunned
                || KnifeFlourishing || KnifeStowing || KnifeAttacking || !deflect.ActiveFor(projectile)) return false;
            Vector3 incoming = source - transform.position; incoming.y = 0;
            Vector3 facing = BodyLookRotation * Vector3.forward; facing.y = 0;
            if (incoming.sqrMagnitude < .0001f || Vector3.Dot(facing.normalized, incoming.normalized) < .35f) return false;
            int previousCount = deflect.Count;
            if (!deflect.Consume(projectile)) return false;
            if (deflect.Count != previousCount)
            {
                if (sounds != null) sounds.Deflect();
                if (Equipment != null) Equipment.OnDeflect();
            }
            return true;
        }
```

### ReceiveImpact — dòng 527

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Hit thông thường/cầu lửa: miễn hit ngắn 0,25 giây, trừ HP rồi đặt vận tốc đẩy trên mặt phẳng ngang.
        public void ReceiveImpact(float amount, Vector3 source, float force)
        {
            if (!CanAct || amount <= 0 || Time.time < impactRecoveryUntil) return;
            // HOC: Hai cầu lửa gần như đồng thời có thể chỉ gây một hit do miễn hit 0,25 giây ở player.
            impactRecoveryUntil = Time.time + .25f;
            Damage(amount);
            Vector3 direction = transform.position - source; direction.y = 0;
            impactVelocity = direction.normalized * Mathf.Clamp(force, 0, 8);
            impactShake = Mathf.Clamp01(amount / 24f);
        }
```

### ShakeGroundSmash — dòng 536

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Chỉ phản hồi camera; có thể bỏ qua khi học vật lý, không thay đổi quỹ đạo/damage.
        public void ShakeGroundSmash(float strength)
        {
            if (strength <= 0 || !CanAct) return;
            groundShakePower = Mathf.Max(groundShakePower * groundShakeRemaining / .7f, Mathf.Clamp01(strength));
            groundShakeRemaining = .7f;
        }
```

### ReceiveGroundSmash — dòng 542

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Cú đập có xử lý riêng: cả rìa 0 damage vẫn bị đẩy và choáng. Hủy deflect/đòn dao và yêu cầu nhả nút bắn.
        public void ReceiveGroundSmash(float amount, Vector3 source, float force, float stun)
        {
            if (!CanAct) return;
            deflect.Cancel();
            // This one-shot event is independent of ordinary contact-hit immunity.
            Damage(amount);
            Vector3 direction = transform.position - source; direction.y = 0;
            if (direction.sqrMagnitude < .001f) direction = -transform.forward;
            impactVelocity = direction.normalized * Mathf.Clamp(force, 0, 12);
            // HOC: Giữ thời gian choáng dài hơn giữa hiệu ứng hiện tại và cú mới, thay vì cộng dồn không giới hạn.
            stunRemaining = Mathf.Max(stunRemaining, stun);
            knifeRemaining = 0; pendingKnifeHit = false;
            impactShake = 1;
            blockFireUntilRelease = true;
            ShakeGroundSmash(1);
        }
```

## 8. Hỗ trợ — Truy vấn tường và cửa sổ phản đòn

ClearPath chặn sát thương/tầm nhìn xuyên cảnh vật. Đọc thêm IDamageable và KnifeDeflect ngay dưới; các lớp khác của game vẫn là phụ thuộc khi chạy.

Nguồn: Assets/Scripts/CreatureCombat.cs

### ClearPath — dòng 38

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        // HOC: Raycast từ nguồn tới đích để lọc tường; collider boss/player không được tính là vật cản của chính truy vấn.
        public static bool ClearPath(Vector3 from, Vector3 to, Transform owner, Survivor player)
        {
            Vector3 delta = to - from;
            int count=Physics.RaycastNonAlloc(from,delta.normalized,sightHits,delta.magnitude,~0,QueryTriggerInteraction.Ignore);
            if(count==sightHits.Length)return false;
            for(int i=0;i<count;i++)
            {
                var collider=sightHits[i].collider;
                if (collider.transform.IsChildOf(owner) || collider.transform.IsChildOf(player.transform)) continue;
                // A crowd must not make pursuing enemies forget the player. Solid scenery
                // still blocks vision and contact; allies are handled by agent avoidance.
                if(collider.GetComponentInParent<ForestEnemy>()!=null)continue;
                return false;
            }
            return true;
        }
```

## Kết nối với motor và dữ liệu

### Survivor.cs — dòng 173–182

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        Vector3 impactVelocity;
        SurvivorHitFeedback hitFeedback;
        public Vector3 KnockbackVelocity => impactVelocity;
        // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
        public float PoisonFlash => hitFeedback!=null?hitFeedback.PoisonFlash:0;
        float stunRemaining, groundShakeRemaining, groundShakePower;
        public bool IsStunned => stunRemaining > 0;
        public float StunRemaining => stunRemaining;
        float impactRecoveryUntil, impactShake;
        public float DamageFlash => Mathf.Clamp01(impactShake);
        const int WorldMask = ~(1 << 2);
```

### Survivor.cs — dòng 195–202

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
            if (!ForestRound.Active.IsPlaying) { deflect.Cancel(); return; }
            if (Input.GetKeyDown(KeyCode.Tab)) { SetInventory(!InventoryOpen); return; }
            sounds.SetPaused(InventoryOpen || Cursor.lockState != CursorLockMode.Locked);
            if (InventoryOpen || Cursor.lockState != CursorLockMode.Locked) { deflect.Cancel(); return; }
            stamina.Tick(Time.deltaTime);
            TickActions(Time.deltaTime);
            // HOC: Giảm thời gian choáng mỗi frame đang chơi; các hành động kiểm tra IsStunned để chặn input.
            stunRemaining = Mathf.Max(0, stunRemaining - Time.deltaTime);
            groundShakeRemaining = Mathf.Max(0, groundShakeRemaining - Time.deltaTime);
```

### Survivor.cs — dòng 230–249

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
                if (GunEquipped) orbitYaw = orbitPitch = 0;
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 move = transform.forward * ((Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
            move += transform.right * ((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0));
            if (motor.isGrounded)
            {
                vertical = -2f;
                if (!IsStunned && !IsCrouching && Input.GetKeyDown(KeyCode.Space) && stamina.TrySpend(stamina.jumpCost))
                {
                    vertical = 6f;
                    if (sounds != null) sounds.Jump();
                }
            }
            vertical -= 18f * Time.deltaTime;
            bool sprinting = !IsStunned && !Healing && !IsCrouching && !IsAiming && move.sqrMagnitude > .01f
                && Input.GetKey(KeyCode.LeftShift) && stamina.TrySprint(Time.deltaTime);
            float speed = IsCrouching ? 1.8f : IsAiming ? 2.4f : sprinting ? 7f : 4f;
            // HOC: Choáng khóa di chuyển chủ động; knockback và trọng lực vẫn được cộng vào motor.Move.
            if (IsStunned) speed = 0;
            // HOC: Cộng QUÃNG ĐƯỜNG knockback vào displacement điều khiển. Không nhân ConsumeKnockbackStep thêm dt lần nữa.
            motor.Move((move.normalized * speed + Vector3.up * vertical) * Time.deltaTime + ConsumeKnockbackStep(Time.deltaTime));
```

### Mốc phase — CreatureRig.cs (không kèm diễn hoạt)

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
        public const float RangedReleasePhase = .8f;
        public const float SmashContactPhase = .46f;
        public const float SmashLandingPhase = .26f;
```

### IDamageable.cs — giao diện nhận damage

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using UnityEngine;

namespace ForestSurvival
{
    public interface IDamageable
    {
        // HOC: Điểm vào chung của IDamageable; xử lý HP theo lớp nhận damage.
        void TakeDamage(float amount, Vector3 hitPoint);
    }
}
```

### KnifeDeflect.cs — cửa sổ phản đòn

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using UnityEngine;

namespace ForestSurvival
{
    // One button press opens one short contact window. Holding the button never guards.
    public sealed class KnifeDeflect
    {
        public const float Window = .18f;
        const float Recovery = .26f, PoseDuration = .30f;
        float window, recovery, pose, projectileGrace;
        public bool Posing => pose > 0;
        public bool Active => window > 0;
        public bool ActiveFor(bool projectile) => Active || (projectile && projectileGrace > 0);
        public int Count { get; private set; }
        public float PoseAmount => Mathf.Min(Mathf.Clamp01((PoseDuration - pose) / .035f), Mathf.Clamp01(pose / .12f));

        // HOC: Mở cửa sổ deflect 0,18 giây nếu hết recovery. Giữ nút không tự kéo dài cửa sổ.
        public bool Begin()
        {
            if (recovery > 0) return false;
            float previousPose = PoseAmount;
            window = Window; recovery = Recovery; pose = PoseDuration - previousPose * .035f; projectileGrace = 0;
            return true;
        }
        // HOC: Dùng một lần phản đòn; thêm 0,04 giây dung sai để bắt cặp hai cầu lửa gần đồng thời.
        public bool Consume(bool projectile = false)
        {
            // The boss releases a twin volley. Catch near-simultaneous projectiles in
            // the same clash, without extending the window or awarding extra feedback.
            if (projectile && projectileGrace > 0) return true;
            if (!Active) return false;
            window = 0;
            projectileGrace = projectile ? .04f : 0;
            // A successful deflect can be followed immediately by a new timed press.
            recovery = 0; pose = .23f; Count++;
            return true;
        }
        // HOC: Bước mô phỏng theo dt (giây). Kiểm tra pause/trạng thái trước; cập nhật thời gian, chuyển động và va chạm.
        public void Tick(float dt)
        {
            if (dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            window = Mathf.Max(0, window - dt);
            recovery = Mathf.Max(0, recovery - dt);
            pose = Mathf.Max(0, pose - dt);
            projectileGrace = Mathf.Max(0, projectileGrace - dt);
        }
        // HOC: Hủy trạng thái hoạt động/đạn đang bay. Với mưa axit, xóa cả vòng cảnh báo để không báo sai.
        public void Cancel() { window = recovery = pose = projectileGrace = 0; }
    }
}
```

### FirstNightConfig.cs — cấu hình mặc định

```csharp
// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using UnityEngine;

namespace ForestSurvival
{
    [CreateAssetMenu(menuName = "Forest Survival/First Night")]
    public class FirstNightConfig : ScriptableObject
    {
        [Header("Waves")]
        public int[] waveSizes = { 4, 6, 8 };
        [Min(1)] public int maxAlive = 8;
        [Min(.1f)] public float spawnInterval = 3;
        [Min(1)] public float waveRest = 8;
        [Min(8)] public float minSpawnDistance = 18;
        [Min(12)] public float maxSpawnDistance = 30;
        [Header("Soi - fast bite")]
        public GameObject wolfPrefab;
        [Min(1)] public float wolfHealth = 75;
        [Min(.1f)] public float wolfSpeed = 4.8f;
        [Min(1)] public float wolfDamage = 10;
        [Header("ThayMa2 - twin scythes")]
        public GameObject zombiePrefab;
        [Min(1)] public float zombieHealth = 75;
        [Min(.1f)] public float zombieSpeed = 1.8f;
        [Min(1)] public float zombieDamage = 12;
        [Header("BossNai - melee, twin fireballs and ground smash")]
        public GameObject hunterPrefab;
        [Min(1)] public float hunterHealth = 3000;
        [Range(.5f,3)] public float bossScale = 1.6f;
        [Min(.1f)] public float hunterSpeed = 2.4f;
        [Min(1)] public float hunterDamage = 24;
        [Min(.1f)] public float bossMeleeSpeed = 1;
        [Min(.1f)] public float dashWarning = 1.8f;
        [Min(.1f)] public float dashSpeed = 13;
        [Min(.1f)] public float dashDuration = .85f;
        [Min(1)] public float dashCooldown = 7;
        // Retained only for compatibility with old serialized presets.
        [HideInInspector] public float wallStun = 2;
        [HideInInspector] public float dashDamage = 32;
        [Header("Ground smash (dashWarning/Speed/Duration/Cooldown above control the lunge)")]
        [Min(.2f)] public float smashStrikeTime = .65f;
        [Min(.2f)] public float smashRecovery = 1.4f;
        [Min(.1f)] public float smashCenterRadius = 1.5f;
        [Min(.2f)] public float smashOuterRadius = 3.8f;
        [Min(1)] public float smashDamage = 42;
        [Min(0)] public float smashKnockback = 10;
        [Min(0)] public float smashStun = .65f;
        [Header("Ballistic leap")]
        [Min(.5f)] public float leapHeight = 3.3f;
        [Min(1)] public float leapGravity = 22;
        [Min(1)] public float rangedDamage = 18;
        [Min(1)] public float rangedSpeed = 9;
        [Min(1)] public float rangedCooldown = 6;
        public GameObject fireballPrefab;
        [Min(0)] public float bossFireballKnockback = 3;
        [Range(1.5f, 2f)] public float fireballChargeTime = 2f;
        [Min(.1f)] public float bossFireballScale = 1.8f;
        [Header("Survival")]
        [Min(0)] public float lightDrainPerSecond = .35f;
        [Range(.001f, .04f)] public float nightFogDensity = .012f;

        // HOC: Giới hạn thông số Inspector; giá trị đã lưu trong asset/prefab có thể khác mặc định trong C#.
        void OnValidate()
        {
            if (waveSizes == null || waveSizes.Length == 0) waveSizes = new[] { 4, 6, 8 };
            for (int i = 0; i < waveSizes.Length; i++) waveSizes[i] = Mathf.Max(1, waveSizes[i]);
            maxAlive = Mathf.Max(1, maxAlive);
            fireballChargeTime = Mathf.Clamp(fireballChargeTime, 1.5f, 2f);
            smashOuterRadius = Mathf.Max(smashCenterRadius + .1f, smashOuterRadius);
            minSpawnDistance = Mathf.Max(8, minSpawnDistance);
            maxSpawnDistance = Mathf.Max(minSpawnDistance + 2, maxSpawnDistance);
        }
    }
}
```