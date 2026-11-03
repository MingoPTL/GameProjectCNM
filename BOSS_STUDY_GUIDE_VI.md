# Ôn tập 2 boss — chuyển động, skill và sát thương

**Đối chiếu code hiện tại ngày 26/10/2026, sau commit `f03e656`.**
Các đoạn dưới là **trích đoạn rút gọn có chú thích để học**, không phải script độc lập để copy đè vào game. Đọc mục 1–5 trước; mục 6 dùng khi thầy hỏi. Bản đồ file cuối tài liệu dẫn tới toàn bộ phần triển khai liên quan.

## 1. Nắm kiến trúc trong một phút

**Director chọn boss → AI chọn hành động → Rig tạo tư thế → kiểm tra va chạm → Player nhận damage/feedback.**

| Lớp | Boss nai | Boss nhện |
|---|---|---|
| Điều khiển trận | `FirstNightDirector`: hết các đợt quái mới spawn; random nai/nhện 50/50, chọn một lần | Dùng chung |
| AI/trạng thái | `ForestEnemy` + phần `ForestEnemySmash` | `SpiderBossCombat` |
| Chuyển động xương | `CreatureRig` + `CreatureRigBoss` | `SpiderBossRig` |
| Skill 1 | Hai cầu lửa: `FireballController` | Cầu độc: `ToxicBallController` |
| Skill 2 | Nhảy đập đất: `ForestEnemySmash` | Mưa axit: `BossAcidRain` + `AcidRaindrop` |
| Nhận sát thương | `IDamageable.TakeDamage()` | Dùng chung; người chơi có thêm các hàm nhận lực đẩy/độc |

`partial class ForestEnemy` nghĩa là **một class được chia thành nhiều file**, không phải hai component khác nhau.

**Thông số đang dùng** — lấy từ config/prefab, không chỉ từ giá trị mặc định trong script:

| Nội dung | Boss nai mới | Boss nhện |
|---|---|---|
| Máu / tốc độ di chuyển | 3.000 HP / 2,4 m/s | 1.800 HP / 2,8 m/s |
| Đánh thường | 24 damage; 1,75 / 1,7 ≈ **1,029 s/đòn** | 24 damage; **1,9 s/đòn** |
| Skill 1 | Charge 2 s; 2 đạn; 13,5 m/s; 18 damage/đạn trước cơ chế miễn hit | Charge 2 s; 1 đạn; vận tốc đầu 16,2 m/s; 18 damage |
| Skill 2 | Tâm 1,5 m: 42 damage; vùng ngoài tới 3,8 m: đẩy + choáng | 10 viên, cách 0,28 s; rơi 28 m/s; nổ bán kính 1,8 m, 22 damage |
| Độc dưới đất | Không | 8 DPS, tick 0,5 s → 4 damage/tick; vũng cầu độc 6 s, vũng mưa 5 s |

Boss nai hiện scale **1,12**, cao khoảng **3,92 m**. Vụ nổ cầu lửa lớn **2,8 lần hiệu ứng gốc**; đây là kích thước VFX, **không phải tăng bán kính AoE**.

## 2. Chuyển động: phân biệt đi trên bản đồ và xoay xương

### Di chuyển cả boss

- `NavMeshAgent` tìm đường trên vùng đi được, tránh vật cản và dừng khi đánh.
- Nai cập nhật đích đuổi khoảng 0,2 s/lần; nhện khoảng 0,25 s/lần.
- Nhện tự xoay bằng `Quaternion.RotateTowards(..., 140 * dt)`, nên tắt `agent.updateRotation` để tránh hai hệ cùng xoay.
- `NavMeshAgent` **không tự tạo animation chân**. Vận tốc của nó được đưa sang Rig để chọn/điều chỉnh nhịp bước.

### Diễn hoạt bằng code — procedural animation

Hai boss đang dùng tư thế tính bằng C# trên `SkinnedMeshRenderer`, không dựa vào một bộ Animator Controller/clip nhập sẵn để chạy các chiêu này.

```csharp
// Ý chính trong CreatureRig.Sample / SpiderBossRig.Sample:
for (int i = 0; i < bones.Length; i++) {
    bones[i].localPosition = restPositions[i]; // Về tư thế gốc mỗi lần lấy mẫu
    bones[i].localRotation = restRotations[i]; // Tránh cộng dồn gây xoắn/biến dạng
}
float phase = Mathf.Clamp01(elapsed / duration); // Tiến độ động tác: 0 → 1
// Từ phase tính lấy đà, vung tay/chân, rồi hồi phục.
// Quaternion xoay khớp; SmoothStep giúp chuyển pha bớt giật.
```

**Nai — 58 transform:** `BipedGait()` dùng sin/cos để hai chân bước lệch nhịp, thân nhấp nhô nhẹ. `CompactBossMeleePose()` cào luân phiên trái/phải, xoay vai và thân nhẹ; không còn ép hai cổ tay xuống người chơi. Góc cúi thân khoảng 10°, hông chỉ hạ nhẹ. `ApplyBossRig()` chia góc thân qua nhiều khớp lưng; `PlantFoot()`/`SolveLimb()` hỗ trợ đặt chân.

**Nhện — 36 transform, 6 chân:** 12 transform thân/đầu/phụ và 6 × 4 transform chân. Hai nhóm chân `{0,3,4}` và `{1,2,5}` lệch nhau nửa chu kỳ. Trong mỗi chu kỳ: **65% thời gian chân chống đất**, 35% nhấc lên đưa về phía trước. `SolveLeg()` đặt đầu chân vào vị trí mục tiêu. Khi phun mưa, `SampleRain()` nâng/gồng bụng, giật nhẹ mỗi lần bắn và giữ chân làm trụ. AI đuổi hiện chọn `Walk`/`Idle`; `Run` và `Turn` cũng có tư thế để dùng trong lab.

**FK và IK để trả lời thầy:**

- **FK:** đặt góc vai/khuỷu → suy ra bàn tay ở đâu. Đòn cào nai mới chủ yếu dùng cách này.
- **IK:** đặt vị trí bàn chân mong muốn → tính góc khớp để chân chạm tới. Dùng cho chân nhện và phần đặt chân nai.
- IK trong code đo chiều dài hai đoạn, giới hạn khoảng cách mục tiêu trong tầm với, dùng **định lý cos** tìm khớp giữa rồi xoay bằng `Quaternion.FromToRotation`. Không kéo dài xương để với tới.
- **Skinning** là trọng số cho biết đỉnh mesh đi theo xương nào. Xương không dài ra vẫn có thể kéo méo da nếu gán nhầm trọng số tay sang hông; phần này được dựng/chỉnh trong Editor builder.

## 3. Boss nai: đánh thường và hai skill

### 3.1. AI và đòn cào

Luồng chính: `Chase → Attack/Ranged/DashWarning → Recover → Chase`; nhánh đập đất đi qua `Dash → GroundSmash → SmashRecovery`. `Dead` kết thúc hành vi.

Khi đang đuổi, ưu tiên: đủ gần và thấy người chơi → cào; khoảng cách **5–25 m**, cầu lửa hết cooldown → bắn; nếu chưa chọn bắn, khoảng **5–14 m**, đập đất hết cooldown → nhảy. Đây là điều kiện theo thứ tự, không phải random skill.

```csharp
// ForestEnemy: tăng tốc animation mà giữ nguyên đường đi của tay.
float duration = 1.75f / config.bossMeleeSpeed; // 1.7 → 1.029 giây
float phase = elapsed / duration;

// Chỉ kiểm tra hit trong phần vung cào, không gây damage lúc lấy đà.
// Bản đầy đủ lấy nhiều mẫu pose giữa hai frame, bước phase <= 0.035.
if (phase >= .40f && phase <= .68f && !attackHit) {
    // Quét từ vị trí móng trước tới móng hiện tại, và từ cổ tay tới móng.
    // CreatureCombat so khoảng cách đoạn quét với capsule người chơi.
    if (touchesPlayer && clearLineOfSight) {
        player.ReceiveMeleeImpact(24, transform.position, 6);
        attackHit = true; // Một lần cào chỉ trừ máu một lần
    }
}
```

Tăng tốc **70% = nhân tốc độ 1,7**, không phải trừ 70% thời lượng. Damage vẫn 24; nghỉ sau đòn vẫn 1,05 s. Nai mới có tầm khởi phát cào `1.6 × bossScale = 1.792 m`.

### 3.2. Hai cầu lửa — tạo, tụ lực, thả, va chạm

`BeginRanged()` tạo hai đạn; `HoldForCharge()` tắt collider, giữ tại hai tay. `UpdateHeldFireballs()` cập nhật vị trí theo xương tay và làm cầu lớn dần. Boss ngắm theo người chơi tới phase 0,66 rồi khóa hướng; phase 0,8 mới thả.

```csharp
// Tổng state Ranged = 2 / 0.8 = 2.5 s; đạn rời tay tại giây thứ 2.
ChangeState(State.Ranged, config.fireballChargeTime / .8f);
ball.HoldForCharge(transform);
ball.SetChargePose(handPosition, elapsed / config.fireballChargeTime);
// Khi phase >= .8 và chưa thả:
ball.Release(rangedTarget - ball.transform.position); // Chuẩn hóa hướng ở trong Release
```

`FireballController.Tick()` chạy từ `FixedUpdate`: đi thẳng `speed × dt`, kiểm tra chồng lấn ở đầu bước, rồi `SphereCast` quét toàn quãng đường. Rigidbody **kinematic**, không dùng vận tốc Rigidbody để đi thêm lần nữa. `OnTriggerEnter` là đường nhận va chạm bổ sung.

```csharp
// Rút gọn phần Impact; code thật còn kiểm tra chủ đạn, pause và phản đòn.
if (Spent) return;           // Chặn xử lý trùng từ sweep và trigger
Spent = true;
sphere.enabled = false;
Instantiate(impactPrefab, point, impactRotation); // VFX nổ
player.ReceiveImpact(damage, point - direction, playerImpactForce);
Destroy(gameObject);
```

Đạn tự hết hạn sau 5 s. Lõi xoay độc lập với hướng bay, tốc độ hiện `(91,252,133)` độ/s. Va chạm người chơi gây 18 damage và lực đẩy 3,9; miễn hit ngắn 0,25 s có thể chặn quả thứ hai chạm sát nhau. Nếu người chơi deflect đúng lúc bằng dao, đạn đổi chủ, bay trả và damage ×3. **Nổ đẹp không đồng nghĩa damage lan:** cầu lửa hiện gây damage cho đích va chạm.

### 3.3. Nhảy hai tay đập đất

**Gồng → bật nhảy → rơi → chân chạm đất → tay nện → hồi phục.** Không có vòng/đường đỏ cảnh báo; người chơi đọc tư thế và ánh sáng. Tên state `DashWarning` là tên nội bộ cũ, không có nghĩa phải vẽ cảnh báo.

`BeginGroundSmash()` khóa hướng ngay khi gồng. Thời gian gồng hiện `dashWarning + 0.25 = 2.05 s`. Điểm đáp được kiểm tra bằng NavMesh để không nhắm vào chỗ không đi được.

```csharp
// BeginSmashLeap: chọn vận tốc để bay tới điểm đáp.
float T = 2 * Mathf.Sqrt(2 * height / gravity);
Vector3 v = horizontalOffset / T;
v.y = (targetY - startY + .5f * gravity * T * T) / T;

// TickSmashLeap: mỗi bước nhỏ h <= 0.02 s.
Vector3 delta = v * h - Vector3.up * (.5f * gravity * h * h);
v.y -= gravity * h;
// CapsuleCast kiểm tra đường đi; chỉ di chuyển phần chưa bị vật cản chặn.
```

Lúc bay, tắt quyền cập nhật vị trí/xoay của NavMeshAgent. Va trần/tường sẽ xử lý vận tốc; chạm đất khi đang rơi thì `LandSmash()` trả quyền về agent và `Warp` lên NavMesh. Đây là quỹ đạo tự tính có trọng lực + quét va chạm, **không phải Rigidbody.AddForce**.

Chân đáp ở phase **0,26**, tay chạm ở **0,46** của `GroundSmash` dài 0,65 s → cách nhau khoảng **0,13 s**. `OnGroundSmashImpact()` là hàm nhận event; hiện code gọi nó khi vượt mốc phase, đồng thời có thể nối Animation Event nếu sau này dùng clip.

```csharp
if (smashImpacted) return;
smashImpacted = true; // Chỉ một cú nổ/sát thương
foreach (Collider c in Physics.OverlapSphere(point, outerRadius)) {
    // Code thật lọc Survivor, trùng collider, độ cao và tường chắn.
    bool center = horizontalDistance <= centerRadius;
    target.ReceiveGroundSmash(center ? 42 : 0, point,
                              center ? 6 : 10, .65f);
}
```

Vùng tâm gây damage + đẩy + choáng; vùng rìa **không trừ HP**, chỉ đẩy mạnh và choáng. `BossSmashImpact` dựng shockwave/bụi/đá; `BossGroundCrack` để vết nứt 12 s. `UpdateSmashGlow()` tăng `_LavaPower` qua MaterialPropertyBlock; shader dùng mask vùng ngực để đỏ đúng chỗ. Aura hai tay lớn hơn trên không.

## 4. Boss nhện: đánh chân, cầu độc, mưa axit

### 4.1. AI và đánh thường

`Chase → Melee → Recover`, hoặc `Charge → Spit → Recover`, hoặc `Rain → Recover`; hết máu → `Dead`.

Gần hơn 3,3 m thì đánh chân trước trái/phải luân phiên. Xa hơn vùng đánh gần nhưng dưới 19 m, có tầm nhìn và hết cooldown thì dùng skill: **luân phiên mưa axit và cầu độc**, bắt đầu bằng mưa. Trong lúc đánh/phun, agent dừng lại.

`SpiderBossRig.Sample(Attack)` kéo chân ra sau/lên, đâm đầu chân ra trước, rồi đặt lại. `StrikeTip` lấy đúng đầu chân đang đánh. Từ phase **0,43–0,58**, `TouchesPlayer(previousTip, currentTip, 0.6)` kiểm tra đường quét; cờ `hit` giới hạn một hit/đòn. Lực đẩy 4, damage 24.

### 4.2. Cầu Độc Gai — bắn từ miệng

`StartToxic()` tạo cầu ở `MouthPosition`, `BeginCharge()` giữ dạng cầu trong 2 s. Boss khóa điểm ngắm khi charge đạt **75%**. Đủ 100% → tách cầu khỏi boss, `Release()` và chuyển sang tư thế phun `Spit`.

```csharp
Velocity = direction.normalized * speed; // Vận tốc đầu 16.2 m/s
// Mỗi bước h <= 0.02 s, với gravityScale = 0 hiện tại:
float nextSpeed = speedNow / (1 + airDrag * speedNow * h);
float travel = Mathf.Log(1 + airDrag * speedNow * h) / airDrag;
// airDrag = 0 thì travel = speedNow * h; Sweep(travel) chống xuyên vật thể.
```

Công thức trên tương ứng lực cản làm giảm tốc theo bình phương vận tốc; code đầy đủ có tùy chọn trọng lực. `ToxicLiquidVisual` lấy tốc độ làm mục tiêu kéo dài mesh, dùng lò xo có giảm chấn để chuyển **cầu → giọt nước** mượt và hiệu chỉnh gần đúng thể tích. Đây là biến dạng hình học có chủ đích, **không phải mô phỏng chất lỏng đầy đủ**. Dây leo quay 100°/s quanh trục bay; `ToxicSmokeWisps` tạo dải khói bao thân và đuôi.

Trúng đích → `Spent = true` → nổ axit → damage 18 + lực đẩy 6 → raycast tìm đất → tạo `AcidPool` → hủy đạn. Vũng tồn tại 6 s.

### 4.3. Mưa Axit — bắn từ bụng, rơi vào vị trí có cảnh báo

`BossAcidRain` quản lý lịch bắn; `AcidRaindrop` quản lý từng viên. `abdomenSocket` mặc định gắn vào xương bụng `bones[2]`.

```csharp
// Sau windup 0.85 s, phóng lần lượt 10 viên, mỗi viên cách 0.28 s.
while (attempted < shotCount && CastAge >= windup + attempted * shotInterval) {
    int index = attempted++;
    // index 0,3,6,9 nhắm vị trí player lúc phóng; còn lại rải trong bán kính 7 m.
    // Tìm sàn đi được, hạn chế dồn nhiều điểm; có thể bỏ viên nếu không tìm được đất.
    drop.Launch(this, groundHit, riseTime, fallHeight, fallSpeed);
}
```

Mỗi viên tạo vòng cảnh báo và **khóa điểm rơi lúc phóng**, không đuổi theo người chơi sau đó. Pha lên dùng đường cong **Bézier bậc ba** từ bụng tới phía trên điểm rơi; chọn tiếp tuyến cuối để chuyển sang rơi mượt. Pha xuống đi **thẳng đứng**, 28 m/s từ độ cao 18 m.

```csharp
float warningTime = riseTime + height / fallSpeed;
// Mặc định: 1.15 + 18/28 ≈ 1.79 s; đảm bảo không dưới minimumWarning 1.6 s.
Warning.SetProgress(Age / warningTime); // Vòng đầy dần
Vector3 next = position + Vector3.down * fallSpeed * dt; // Chỉ pha rơi
// SphereCast từng bước nhỏ; chạm sàn → xóa vòng, nổ, tạo vũng.
```

Vòng cảnh báo là **mesh bám địa hình + shader**, không phải URP Decal Projector. `AcidRainVisual` tạo mesh giọt dài, rễ gai, giọt axit và khói; bản chạy dùng Particle System/shader viết tay, không cần EmberGen hoặc VFX Graph.

Đạn rơi kiểm tra vật cản rắn, không gây hit trực tiếp lên nhân vật khi bay qua. Khi chạm đất, `OverlapSphere` gây **22 damage trong 1,8 m**, có lọc tường và chống trùng mục tiêu. Chỉ để vũng trên mặt đủ hướng lên; vũng tồn tại **5 s**. Bay lên mà bị trần chặn thì hủy đạn/vòng để tránh gây damage bất ngờ. Boss chết thì hủy đạn mưa còn hoạt động; vũng đã sinh tồn tại theo lifetime riêng.

### 4.4. Vũng độc — cả hai skill dùng chung

```csharp
accumulator += dt;
while (accumulator >= tickInterval) {
    accumulator -= tickInterval;
    ApplyDamage(damagePerSecond * tickInterval); // 8 × 0.5 = 4 HP
}
```

`ApplyDamage()` tìm collider trong hộp thấp, lọc lại bán kính tròn/độ cao/sàn/tường. `HashSet<IDamageable>` tránh trừ nhiều lần cho một người có nhiều collider trong cùng tick. Mỗi tick chỉ người còn đứng trong vũng bị độc; **không tự duy trì một debuff độc nhiều giây sau khi rời vũng**. Các vũng riêng có thể cộng dồn damage.

## 5. Vật lý, ánh sáng và feedback dùng chung

- **Knockback người chơi:** ghi `impactVelocity`, `ConsumeKnockbackStep(dt)` tính quãng đường có giảm tốc; cộng vào `CharacterController.Move`. Không gọi `AddForce` lên người chơi.
- **Rung/viền đỏ:** các hàm `ReceiveImpact`/`ReceiveToxicImpact`/`ReceiveGroundSmash` cập nhật dữ liệu feedback; camera và `SurvivalHud` sử dụng chúng.
- **Nháy xanh độc:** `ReceivePoisonTick` gọi `SurvivorHitFeedback.PoisonTick()`. Damage tick mỗi 0,5 s nhưng nháy xanh giới hạn **mỗi 1 s**, mỗi nháy 0,32 s. Nhịp hình ảnh khác nhịp trừ máu.
- **Tách VFX khỏi gameplay:** particle chỉ hiển thị; collider/cast và mã damage mới quyết định trúng. `MaterialPropertyBlock` đổi màu/emission từng renderer, tránh sửa chung material của mọi đối tượng.
- **Pause và cleanup:** kiểm tra trạng thái chơi, `Spent`/`Expired`, lifetime; dừng hoặc để đuôi khói mờ dần rồi hủy. Tránh đạn gây damage hai lần hoặc để sót vòng cảnh báo.

## 6. Các câu thầy dễ hỏi — trả lời ngắn

| Câu hỏi | Câu trả lời nên nhớ |
|---|---|
| Vì sao chia AI và Rig? | AI quyết định **làm gì/khi nào**; Rig quyết định **trông như thế nào**. Dùng cùng phase để hình ảnh và hit đồng bộ. |
| State machine là gì? | Mỗi thời điểm boss ở một trạng thái chính, có điều kiện chuyển rõ ràng; không vừa đuổi vừa charge/vung đánh. |
| Vì sao nhân deltaTime? | Đổi vận tốc/góc mỗi giây thành quãng đường/góc của bước hiện tại; giảm phụ thuộc FPS. Projectile và cú nhảy còn chia bước nhỏ để quét va chạm. |
| Tăng tốc cào 70% tính sao? | `duration = 1.75 / 1.7`, còn 1,029 s. Không đổi key pose; contact vẫn phase 0,40–0,68. |
| Làm sao tránh damage nhiều lần? | `attackHit`, `hit`, `smashImpacted`, `Spent` và HashSet lọc mục tiêu trùng. |
| Vì sao không chỉ OnTriggerEnter? | Đạn nhanh có thể đi qua vật mỏng giữa hai bước; SphereCast quét cả đường đi, overlap kiểm tra chỗ đang đứng. |
| Animator/Animation Event ở đâu? | Hiện dùng procedural sampling bằng C#. Hàm event đập đất có sẵn, được gọi ở phase tiếp xúc; chưa cần clip event để chạy. |
| Tại sao boss không xuyên tường khi nhảy? | CapsuleCast kiểm tra hình thể trên quãng dịch chuyển; điểm đáp còn được ràng buộc trên NavMesh. |
| Vì sao mưa axit né được? | Có thời gian báo trước, điểm rơi khóa khi phóng, không bám người chơi trong pha rơi. |
| Nổ cầu lửa to hơn có tăng damage không? | Không. Tăng scale VFX; damage vẫn 18 cho đích va chạm. Mưa axit và đập đất mới có truy vấn AoE. |
| Nhện đi được nhờ đâu? | Agent di chuyển thân; sáu chân chia hai nhóm lệch pha, IK đặt đầu chân theo quỹ đạo chống/nhấc. |
| Hạn chế/cải tiến tiếp? | Skinning procedural cần chỉnh theo model; chất lỏng là giả lập hình học; có thể thêm object pooling để giảm Instantiate/Destroy, tối ưu particle/LOD. Không nói đã có pooling. |

**Câu trình bày mẫu:** “Em tách boss thành AI trạng thái, diễn hoạt xương và xử lý skill. NavMeshAgent lo tìm đường; rig C# tạo tư thế theo phase. Hit chỉ kiểm tra tại pha tiếp xúc và có cờ chặn trùng. Nai dùng cầu lửa quét SphereCast và cú nhảy có trọng lực; nhện dùng cầu độc cùng mưa axit khóa điểm rơi, báo trước, rồi để vũng gây damage theo tick.”

## 7. Bản đồ toàn bộ phần code liên quan — mở file nào khi được hỏi?

File runtime nằm trong [Assets/Scripts](/E:/GameProjectCNM/Assets/Scripts); tên/hàm dưới đây tra trực tiếp bằng Ctrl+P hoặc tìm kiếm trong IDE.

| Nhóm | File và điểm cần đọc |
|---|---|
| Trận đêm đầu | `FirstNightDirector.cs`: `ChooseBoss`, `Tick`, spawn boss, đăng ký chết; `FirstNightConfig.cs`: thông số nai; `IDamageable.cs`: giao diện damage |
| AI nai | `ForestEnemy.cs`: `Tick`, `BeginAttack`, `CheckMelee`, `BeginRanged`, `ReleaseFireballs`, `TakeDamage` |
| Nhảy/đập đất nai | `ForestEnemySmash.cs`: `BeginGroundSmash`, `BeginSmashLeap`, `TickSmashLeap`, `LandSmash`, `OnGroundSmashImpact`, `UpdateSmashGlow` |
| Xương nai | `CreatureRig.cs`: `CaptureRest`, `Sample`, `BipedGait`, `SolveLimb`; `CreatureRigBoss.cs`: `CompactBossMeleePose`, `SmashPose`, `ApplyBossRig`, `FinishBossContacts` |
| Cầu lửa | `FireballController.cs`: charge/release, `Tick`, `Impact`, deflect; `FireballImpact.cs`: ánh sáng nổ; `FireballBloom.cs`: glow hậu kỳ |
| VFX đập đất | `BossFistAura.cs`, `BossSmashImpact.cs`, `BossGroundCrack.cs` |
| AI/xương nhện | `SpiderBossCombat.cs`: `Tick`, `StartMelee`, `StartToxic`, `StartAcidRain`; `SpiderBossRig.cs`: `Sample`, `SampleRain`, `SolveLeg` |
| Cầu độc | `ToxicBallController.cs`: `BeginCharge`, `Tick`, `Sweep`, `Impact`; `ToxicLiquidVisual.cs`: `Simulate`, `ApplySurface`, `VolumeCorrection`; `ToxicSmokeWisps.cs`: khói bao quanh |
| Mưa độc | `BossAcidRain.cs`: `TryCast`, `Tick`, `TryTarget`, `Cancel`; `AcidRaindrop.cs`: `Launch`, `Tick`, `Impact`; `AcidRainWarning.cs`: mesh vòng; `AcidRainVisual.cs`: mesh/VFX đạn |
| Vũng/đích thử | `AcidPool.cs`: `Tick`, `ApplyDamage`, `Conform`; `AcidSusceptible.cs`, `ToxicLabTarget.cs`: mục tiêu được phép nhận độc; `ToxicEffectLifetime.cs`: tuổi thọ VFX |
| Va chạm/nhân vật | `CreatureCombat.cs`: `SegmentDistance`, `TouchesPlayer`, `ClearPath`; `Survivor.cs`: damage, knockback, deflect; `SurvivorHitFeedback.cs`: nháy xanh; `SurvivalHud.cs`: viền màn hình |
| Lab, không phải AI chính | `BossPracticeArena.cs`, `BossAnimationLab.cs`, `SpiderBossArena.cs`, `SpiderBossLab.cs`, `ToxicBallLab.cs`, `FireballDemo.cs` |

**Asset/config cần mở trong Inspector:** [FirstNight.asset](/E:/GameProjectCNM/Assets/Resources/FirstNight.asset), [BossNhenCombat.prefab](/E:/GameProjectCNM/Assets/Resources/SpiderBoss/BossNhenCombat.prefab), [ToxicBall.prefab](/E:/GameProjectCNM/Assets/Resources/ToxicBall/ToxicBall.prefab), [AcidPool.prefab](/E:/GameProjectCNM/Assets/Resources/ToxicBall/AcidPool.prefab). Asset nai mới còn nằm trong thư mục `Assets/Art/BossNaiTrial` nhưng đã được game chính tham chiếu.

**Shader:** `Art/BossNaiTrial/TrialWendigo.shader` xử lý ngực; `Art/Fireball/FireballCore`, `FireballParticle`, `FireballHeat`, `FireballBloom`; `Art/ToxicBall/ToxicCore`, `ToxicWater`, `ToxicVines`, `ToxicHaze`, `ToxicSmokeStrands`, `ToxicSplash`, `AcidPool`; `Resources/AcidRain/AcidWarning`. Các đường dẫn này đều nằm dưới `Assets`, đuôi `.shader`.

**Code dựng asset, chỉ chạy trong Editor:** `BossNaiTrialBuilder.cs` + `CreatureAssetBuilder.cs` dựng rig/skin/LOD nai; `SpiderBossLabBuilder.cs`, `SpiderSixLegMesh.cs`, `SpiderBossArenaBuilder.cs` dựng nhện sáu chân; `FireballAssetBuilder.cs`, `ToxicBallAssetBuilder.cs` dựng VFX. Builder chuẩn bị asset, không phải code AI chạy mỗi frame.

**Code kiểm tra để chứng minh:** `BossNaiTrialValidation.cs` (30 tư thế, cào 1,7x, game chính), `FirstNightValidation.cs` (waves → boss → thắng), `SpiderBossArenaValidation.cs`, `AcidRainValidation.cs`, `ToxicBallValidation.cs`, `FireballValidation.cs`, `CreatureCombatValidation.cs`. Khi trình bày kết quả, chỉ gọi những lượt thực sự chạy là “đã kiểm tra”; có file test không đồng nghĩa mọi test đều đã chạy.
