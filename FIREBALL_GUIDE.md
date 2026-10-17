# Cầu lửa Bloodwood — setup, script và chuyển sang VFX Graph

Ngày 14/10/2026. Dành cho Unity 6000.0.63f1. Các giá trị dưới đây là điểm bắt đầu để chỉnh hình ảnh, không phải thông số cố định của Unity.

**Bản đã cung cấp trong project**

- `Assets/Resources/Fireball/Fireball.prefab`: lõi dung nham, flame flipbook, đuôi lửa, khói, sparks, heat distortion, Point Light và controller.
- `Assets/Resources/Fireball/FireballImpact.prefab`: fire burst, khói, tia lửa, méo nhiệt và ánh sáng lóe.
- `Assets/Scenes/FireballLab.unity`: scene riêng để xem bay và nổ trên tường. Có nút Fire và chế độ tự bắn.
- `Assets/Scripts/FireballController.cs`: script gameplay hoàn chỉnh; dùng `IDamageable` sẵn có của Bloodwood.
- `Assets/Editor/FireballAssetBuilder.cs`: tái tạo toàn bộ texture/material/prefab/lab qua **Forest Survival → Fireball → Build Procedural Assets and Lab**. Rebuild sẽ ghi lại các asset do builder quản lý; hãy duplicate prefab/material trước khi chỉnh tay.
- Toàn bộ artwork mới được sinh bằng noise và shader; không dùng EmberGen, không tải asset bên ngoài, không lấy ảnh tham khảo làm sprite sheet. Ảnh là mục tiêu thẩm mỹ, không phải bản render bảo đảm giống 1:1.

Project hiện là **Built-in Render Pipeline**. Prefab được dựng bằng Particle System và shader Built-in để chạy ngay. Phần VFX Graph/Shader Graph phía dưới là hướng dẫn dựng tương đương trên **URP 17.x tương thích Unity 6000.0**, chưa phải các file `.vfx`/`.shadergraph` được cài vào game. Không tự đổi toàn bộ renderer của game chỉ để thêm skill.

**1. Xem nhanh và gắn vào game hiện tại**

1. Mở `Assets/Scenes/FireballLab.unity`, bấm Play. Cầu lửa tự bay theo trục +Z và nổ khi gặp tường. Lab dùng Preview Speed = 10 để dễ quan sát; prefab gameplay vẫn Speed = 18. Khi rebuild, dừng Play và mở ForestPrototype trước để tránh ghi đè scene lab đang mở.
2. Trong Project mở prefab `Assets/Resources/Fireball/Fireball.prefab`.
3. Root phải có scale `(1,1,1)`, `FireballController`, `SphereCollider`, `Rigidbody`. Chỉ scale các object hình ảnh nếu muốn phóng to hiệu ứng. Nếu tăng kích thước gameplay, tăng bán kính collider tương ứng.
4. Đặt các giá trị Inspector:

| Component / trường | Giá trị ban đầu | Mục đích |
|---|---:|---|
| FireballController / Speed | 18 | Mét/giây; 10–14 để dễ quan sát hiệu ứng |
| Max Lifetime | 5 | Thời gian bay theo thời gian game |
| Damage | 35 | Gây một lần cho đích va chạm |
| Hit Mask | Environment + Enemy | Chọn layer thực có trong game; mặc định Everything để chạy ngay |
| Hit Triggers | Off | Không nổ trên vùng nhặt đồ/trigger phụ |
| Respect Game Pause | On | Dừng khi Bloodwood mở menu, inventory hoặc kết thúc |
| Impact Prefab | FireballImpact | Prefab nổ riêng, root +Z hướng ra khỏi mặt va chạm |
| Impact Lifetime | 3 | Lớn hơn lifetime hạt dài nhất; prefab tự dọn ở 2.6 giây |
| Surface Offset | 0.025 | Đẩy tâm impact ra khỏi mặt tường |
| SphereCollider | Radius 0.28, Center 0, Is Trigger On | Hitbox gameplay |
| Rigidbody | Is Kinematic On, Use Gravity Off, Interpolate None | Controller tự điều khiển chuyển động |
| Fire Light | Kéo child Fire light vào | Ánh sáng bập bùng |
| Flicker Amount / Speed | 0.18 / 13 | Dao động nhẹ quanh cường độ gốc |

5. Trên người bắn tạo một Empty `FireMuzzle` ngoài thân, trục **mũi tên xanh +Z** hướng bắn. Gọi ngay sau Instantiate:

```csharp
// Đặt bên trong component kỹ năng/AI, dùng namespace ForestSurvival.
[SerializeField] FireballController fireballPrefab;
[SerializeField] Transform fireMuzzle;

public void CastFireball(Vector3 aimPoint)
{
    Vector3 direction = aimPoint - fireMuzzle.position;
    if (direction.sqrMagnitude < 0.0001f) direction = fireMuzzle.forward;
    var ball = Instantiate(fireballPrefab, fireMuzzle.position, Quaternion.identity);
    ball.Initialize(transform, direction); // transform phải là root của riêng actor.
}
```

Đã tích hợp vào BossNai trong ForestPrototype (15/10/2026): boss giơ cả hai tay, tích hai cầu lớn dần trong 2 giây và ném đồng thời; không còn chiêu tia gạc, vạch/vòng cảnh báo hoặc chữ hướng dẫn né. Không gán phím kỹ năng mới cho người chơi. Với actor khác, gọi `CastFireball` tại thời điểm animation phóng skill. Truyền root actor để bỏ qua cả collider con của người bắn; không truyền root toàn bộ map. Nếu emitter nằm trong tường, đạn nổ ngay thay vì xuyên tường. Không bật thêm Rigidbody velocity/force vì controller đã thực hiện chuyển động.

Lõi xoay bằng `Spinning Core` + `Spin Degrees Per Second` mặc định `(65,180,95)`. Chỉ mesh lõi xoay; root giữ hướng bay để đuôi và collider không quay lệch. Trong `FirstNight.asset`, `Fireball Prefab` liên kết prefab, `Fireball Charge Time` chỉnh 1,5–2 giây, mặc định 2; `Boss Fireball Scale = 1.8` tăng cả hình ảnh và collider, scale đầy 2,07; `Ranged Speed/Damage/Cooldown` vẫn là 9 / 18 / 6. Khi tích, `HoldForCharge` tắt collider và hạt đuôi World; `SetChargePose` bám từng bàn tay và tăng scale; `Release` bật collider/đuôi và giữ hướng ném đã khóa. `Cancel On Owner Death` dọn cả cầu đang tích lẫn đang bay. Boss dùng `Player Impact Force = 3` và thời gian bảo vệ trúng đòn sẵn có của người chơi.

Controller quét cả quãng đường bằng SphereCast mỗi FixedUpdate, chọn vật cản gần nhất; OverlapSphere xử lý sinh ra bên trong collider. Buffer đầy sẽ truy vấn lại đủ hit thay vì chọn bừa. `OnTriggerEnter` là đường xử lý bổ sung, dùng chung cờ `Spent` để không gây damage/nổ hai lần. Đạn hết lifetime tự biến mất, không tự nổ trên không. Đây là sát thương trực tiếp một mục tiêu; explosion hiện là VFX, chưa có AoE.

`IDamageable` của game đã khai báo `void TakeDamage(float amount, Vector3 hitPoint)`. Enemy/Survivor hiện có triển khai interface này, nên không cần SendMessage hoặc tìm theo tag. Khi mang script sang project khác, mang theo interface và đổi/chuyển phần `ForestRound.Active.SimulationRunning` theo pause manager của project đó. `Hit Mask` là bộ lọc gameplay chính của phép quét; đừng chỉ dựa vào Physics Layer Collision Matrix.

**2. Các lớp hình ảnh trong prefab Built-in**

| Child | Simulation Space | Rate / lifetime | Thiết lập chính |
|---|---|---|---|
| Lava Core | Mesh đi cùng root | Luôn hiện | Sphere 0.67 m; shader noise 3D, vỏ tối, khe dung nham HDR |
| Flame Body | Local | 25/s / 0.42 s | Size 0.95; atlas 8×8; additive; noise nhẹ |
| Flame Trail | World | 100/s / 0.38 s | Size 0.65; Z = −1.3; stretched billboard length 2.8 |
| Smoke Trail | World | 22/s / 0.85 s | Alpha blend; xám; nở nhẹ rồi thu nhỏ và tan |
| Sparks | World | 45/s / 0.7 s | Size 0.065; speed 1.5–4; gravity multiplier 0.45; stretched billboard |
| Heat Haze | World | 9/s / 0.38 s | Size 1.6; noise RG cuộn; distortion UV 0.008 |
| Fire light | Local | Cùng root | Point, intensity 3.5, range 7, Soft Shadows |

World space làm hạt lưu lại phía sau khi emitter bay đi. Nếu đặt smoke/trail thành Local, toàn bộ đuôi bị kéo theo quả cầu. Gradient alpha bắt đầu 0 → lên nhanh → về 0; Size over Lifetime lấy kích thước gốc nhân với curve, tránh nhân lũy tích qua từng frame.

Texture `FlameFlipbook.png`: 1024², 8×8 = 64 frame, 128²/frame, RGBA. Texture Sheet Animation: Whole Sheet, Tiles X/Y = 8, Frame over Time = 0→1, Cycles = 1. Đây là atlas procedural kiểu lửa xoáy, không phải fluid simulation ngoại tuyến. Để sắc nét hơn, có thể nâng cell size trong builder rồi tăng độ phân giải tổng; không chỉ upscale ảnh 1024².

`Smoke.png`, `Spark.png`: sprite mềm có alpha. `HeatNoise.png`: noise hai kênh **linear**, Wrap Repeat. Texture màu: sRGB On, Alpha Is Transparency On, Clamp, Bilinear; bật mipmap, kiểm tra đường viền giữa frame khi nén. Atlas dùng nền alpha 0 và nội dung nằm trong cell để hạn chế bleeding. GPU particle phải tắt Cast Shadows; bóng động do Point Light chiếu lên hình học môi trường.

Camera lab có `FireballBloom` và material `Bloom.mat`; HDR On. Intensity 0.65, Threshold 1.1. Đây là bloom Built-in gọn cho scene thử. Trong game chỉ dùng một giải pháp bloom; nếu camera đã có post processing thì dùng bloom đó. HDR color làm tăng năng lượng màu; **bloom mới tạo quầng sáng ngoài silhouette**.

Heat shader hiện dùng named GrabPass, chỉ phù hợp Built-in. Nó chụp nền cho các particle cùng tên GrabPass; tốn băng thông GPU và có giới hạn thứ tự transparent. Giảm mật độ heat trước khi giảm chất lượng lõi. Đuôi hiện bị xóa cùng projectile lúc impact; burst khói/embers từ Impact tiếp nối hình ảnh. Nếu cần đuôi cũ tan hoàn toàn tự nhiên, tách emitter World ra object độc lập, StopEmitting rồi thu hồi khi hết hạt; đừng tách nguyên controller.

**3. Chuẩn bị URP để dùng VFX Graph và Shader Graph**

Các bước sau thực hiện trong scene/project hoặc nhánh chuyển URP riêng. Built-in shaders `CelestialSky`, cảnh rừng, nhân vật và bộ fireball cần được kiểm tra/chuyển tương ứng; cài package không tự chuyển shader viết tay.

1. Package Manager → Unity Registry: cài Universal RP và Visual Effect Graph đúng dòng tương thích Unity 6000.0; Shader Graph theo dependency URP. Không trộn các major package.
2. Create → Rendering → URP Asset (with Universal Renderer). Gán vào Project Settings → Graphics và Quality của quality đang chạy. Player → Other Settings → Color Space = Linear. VFX Graph cần nền tảng hỗ trợ compute shader. [Unity: compatibility](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.0/manual/System-Requirements.html)
3. URP Asset: HDR On, Opaque Texture On, Depth Texture On; Additional Lights Per Pixel; Additional Light Shadows On. Camera dùng asset này, HDR/Post Processing On.
4. Tạo Global Volume: Bloom threshold khoảng 1.1, intensity 0.5–1; Tonemapping ACES. Chỉnh exposure để vẫn đọc được mảng vỏ tối. Thông số ánh sáng Built-in không chuyển 1:1 sang mọi cấu hình URP/HDRP.
5. Reuse các PNG procedural đã có. Tạo prefab `Fireball_URP` riêng, giữ controller/collider và thay renderers Built-in bằng Visual Effect components.

**4. VFX Graph — bốn lớp chính**

Create → Visual Effects → Visual Effect Graph, đặt tên `VFX_Fireball`. Gắn vào child `FlightVFX`. Mỗi hệ thống có chuỗi **Spawn → Initialize Particle → Update Particle → Output**. Trail và Smoke tách thành hai system để dùng blend khác nhau; về thiết kế vẫn là một lớp đuôi. Bắt đầu bằng các giá trị sau rồi xem trực tiếp trên background sáng lẫn tối.

| System | Capacity | Spawn | Lifetime | Size / output |
|---|---:|---:|---:|---|
| Core | 2 | Single Burst 1 | 6 s | 0.67, Output Particle Mesh: Sphere |
| FlameBody | 64 | Constant 25/s | 0.42 s | 0.95, Quad, Additive |
| FlameTrail | 128 | Constant 100/s | 0.38 s | 0.65, quad kéo dài, Additive |
| Smoke | 128 | Constant 22/s | 0.85 s | 0.85, Quad, Alpha |
| Sparks | 128 | Constant 45/s | 0.7 s | 0.065, Quad, Additive |

**Core:** System Space = Local. Initialize: Position = zero; Velocity = zero; Lifetime ≥ projectile Max Lifetime; Size = 0.67; Color HDR màu vàng cam, multiplier khoảng 4–8. Output Mesh chọn sphere, unlit. Không gắn flipbook lên toàn bộ sphere UV vì sprite sheet lửa được render dạng billboard. Muốn vỏ dung nham như ảnh, tạo Shader Graph riêng cho mesh: Position(Object) → noise cuộn chậm → vùng tối / khe sáng → Lerp(crust, HDR orange). Dùng `1 - abs(noise - 0.5) * 13`, Saturate và Power để tạo khe; thêm Fresnel rất nhẹ. Không phủ trắng toàn bộ lõi bằng emission.

**FlameBody:** System Space = Local. Initialize: Set Lifetime 0.42, Position (Sphere) radius 0.28, Velocity `(0,0.05,-0.35)`, Set Size 0.95, angle Z random 0–360°. Update: turbulence nhẹ; **Flipbook Player** Mode Constant, Frame Rate ≈ 64/0.42 = 152 nếu muốn chạy hết atlas trong đời hạt. Có thể chậm xuống 80–120 để giữ hình lửa lâu hơn. Output Quad: Main Texture = FlameFlipbook, UV Mode = Flipbook Blend, Flipbook Size `(8,8)`, Blend Additive, camera-facing. Initialize Tex Index = 0 cho animation liền mạch; chỉ random index khi clip có loop tốt. Flipbook Player thay đổi Tex Index và cần output ở chế độ flipbook. [Unity: Flipbook Player](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.0/manual/Block-FlipbookPlayer.html)

Update/Output dùng `Set Size over Life` và `Set Color over Life` (hoặc Set Attribute from Curve/Gradient tùy tên hiển thị). Chọn sample **Age over Lifetime / normalized age**. Size multiplier: `(0,0.7), (0.2,1), (1,0.1)`; alpha `(0,0), (0.12,0.9), (0.55,0.55), (1,0)`. Đặt composition đúng: curve xác định size/alpha theo giá trị gốc, không lấy current size nhân tiếp mỗi Update. [Unity: attributes from curves](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.0/manual/Block-SetAttributeFromCurve.html)

**FlameTrail / Smoke:** System Space = World. Spawn position phải cập nhật theo emitter, không dùng hằng `(0,0,0)` trong world. Có thể expose `SourcePosition` (Vector3), thêm VFX Property Binder/Position Binder gắn Transform của muzzle/root, rồi nối vào tâm Position(Sphere). Chuyển vector lùi local `(0,0,-1.3)` sang world bằng transform của effect trước khi Set Velocity; cộng vận tốc đi lên cho smoke. Particles đã sinh vẫn ở world khi root di chuyển. FlameTrail dùng atlas và additive. Smoke dùng Smoke.png, alpha blend, tint xám tối; size tăng từ 0.7 lên 1.3 rồi thu về 0.35; alpha về 0 ở cuối. Không dùng additive cho khói đen.

**Sparks:** World Space, vị trí emitter như trên; Initialize velocity hướng ngẫu nhiên 1.5–4 m/s, nghiêng về phía đuôi. Update: Gravity/Force `(0,-4.4,0)` m/s², Drag nhẹ. Output quad orient theo velocity để kéo dài tia; width khoảng 0.02–0.065, length 0.1–0.25, HDR vàng cam và alpha giảm nhanh cuối đời. Không cần GPU collision để gây sát thương; collider CPU trên root mới quyết định hit. Chỉ thêm GPU collision cho đốm rơi trên sàn nếu ngân sách cho phép.

Bounds: bắt đầu với chế độ tính bounds tự động nếu phiên bản hỗ trợ; hoặc dùng công cụ ghi bounds khi bắn qua quãng bay dài nhất. Bounds phải bao phủ cả đuôi World: ở 18 m/s, smoke 0.85 s có thể dài trên 15 m. Bounds nhỏ làm VFX biến mất khi camera đổi góc. Không đo bounds chỉ từ quả cầu đang đứng yên. Dùng Always Simulate trong giai đoạn kiểm tra rồi chọn culling phù hợp.

**5. Heat Distortion bằng URP Shader Graph**

1. Create → Shader Graph → URP → Unlit Shader Graph, tên `SG_FireballHeat`. Graph Inspector: Surface Transparent, Blend Alpha, Depth Write Off, Render Face Both. Khi dùng với VFX Graph, bật **Support VFX Graph**, rồi gán Shader Graph vào output particle; các property được expose ở output. [Unity: Shader Graph integration](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.0/manual/sg-working-with.html)
2. Blackboard: `NoiseTex` Texture2D = HeatNoise.png; `Scroll` Vector2 `(0.13,-0.4)`; `StrengthPixels` Float `3`; `Opacity` Float `0.35`.
3. `UV0.xy * 2 + Time.Time * Scroll` → Sample Texture2D(NoiseTex). Lấy RG, Multiply 2, Subtract 1 để có vector lệch −1..1.
4. Mask mềm: `UV0.xy * 2 - 1` → Length → One Minus → Saturate → Power 2. Nhân với alpha particle/Vertex Color (đảm bảo output chuyển color vào Shader Graph).
5. `Screen Position` Mode Default → Split XY. Tạo `(Screen.Width, Screen.Height)` bằng Screen node; `offset = noiseRG * StrengthPixels / screenSize * mask`.
6. `screenUV + offset` → UV của **Scene Color** → Base Color. `mask * Opacity` → Alpha. Noise điều khiển UV, không nối noise thẳng vào Base Color.
7. Tạo system Heat: quad size 1.6, khoảng 9 hạt/s, lifetime 0.38, radius 0.3, tint alpha fade 0→1→0. Dùng shader/material này, không additive. Render heat trước flame/smoke để hạn chế phủ bản chụp nền lên lửa. Tránh nhiều quad chồng nhau quá đặc.

URP Scene Color chỉ đọc **Opaque Texture**, tức nền trước khi render transparent; không tự làm méo đúng mọi particle transparent hoặc UI. Bật Opaque Texture ở asset/camera; texture đen thường do chưa bật hoặc shader sai pipeline. Đây là giới hạn của kỹ thuật, không sửa bằng tăng noise. Muốn méo cả transparent cần renderer pass/copy màu riêng hoặc distortion pipeline phù hợp. [Unity: Scene Color](https://docs.unity3d.com/Packages/com.unity.shadergraph@17.0/manual/Scene-Color-Node.html)

Nếu Shader Graph tùy chỉnh không hiện các tùy chọn Flipbook trên output, dùng output flipbook chuẩn cho FlameBody và chỉ dùng Shader Graph cho Core/Heat. Đừng giả định một material sprite thường tự nhận Tex Index từ VFX Graph.

**6. Dynamic Light và pause**

Child Point Light: màu cam `#FF5C0E`, Range 7, intensity bắt đầu 3.5 trong bản Built-in, Mode Realtime, Shadows Soft. Kéo vào Fire Light trên controller. Flicker sử dụng Perlin Noise theo Age, không Random mỗi frame nên ít giật. Particle mesh không cần đổ bóng vào chính lõi; môi trường phải bật Receive Shadows và chất lượng renderer phải cho phép bóng từ Point Light.

Trong URP, kiểm tra Additional Lights, Additional Light Shadows và shadow distance. Point light shadow phải render nhiều mặt; nhiều cầu cùng lúc nên chỉ bật shadow cho một vài cầu gần camera. Các cầu xa giữ light không bóng hoặc giảm range. HDRP dùng đơn vị vật lý: tinh chỉnh bằng exposure/lumen của scene, không copy intensity Built-in nguyên xi.

Controller pause các ParticleSystem khi game pause. Với VFX Graph: Inspector → **On Pause Changed** → `+` → kéo child có VisualEffect → chọn dynamic bool `VisualEffect.pause`. Nếu editor không hiện property setter, thêm bridge MonoBehaviour có hàm `public void SetPaused(bool value) { effect.pause = value; }` và gán hàm đó; bridge phải dùng `using UnityEngine.VFX` sau khi đã cài package. Không thêm reference VFX vào project Built-in chưa cài package. Impact prefab dùng scaled time; trường hợp game chỉ pause bằng cờ riêng mà không đổi timeScale thì impact vẫn tan, flight và damage vẫn dừng.

**7. Impact VFX và kiểm tra**

Impact root có +Z hướng theo normal bề mặt; effect được Instantiate độc lập, nên projectile biến mất không xóa vụ nổ. Fire Burst burst 18 hạt / 0.6 s; Ash Smoke 12 / 1.5 s; Sparks 65 / 0.9 s, velocity 3.5–7 m/s; Heat Pulse 3 / 0.4 s. Burst dùng Hemisphere hướng normal để giảm hạt lọt mặt sau tường. Point light intensity 6 giảm trong 0.22 s. Không bật Loop. `FireballImpact` tự dọn sau 2.6 s, controller có thời gian dọn dự phòng 3 s. Billboard vẫn có thể cắt mặt tường; soft particles/depth fade là bước nâng cấp nếu cần quay cận sát bề mặt.

Trong Play Mode chạy **Forest Survival → Fireball → Validate Controller (Play Mode)**. Kiểm tra đạn nhanh/tường mỏng, damage một lần, owner, collider con, overlap lúc spawn, trigger opt-in, layer mask, lifetime, pause, buffer bão hòa, impact và prefab. Kiểm thử này không thay thế đánh giá hình ảnh/FPS trên máy đích.

Điều chỉnh hình ảnh theo thứ tự: silhouette và kích thước → tương phản vỏ/lõi → lửa cuộn → đuôi → sparks → bloom → heat. Nếu toàn bộ quả cầu trắng: giảm HDR tint/Bloom trước. Nếu khói thành chuỗi bóng: giảm rate, giảm alpha, tăng noise và đa dạng size. Nếu hình vuông: kiểm tra texture alpha và blend. Nếu bóng hồng: shader không thuộc pipeline đang dùng. Nếu đạn xuyên: kiểm tra collider/layer mask và root scale; không trông chờ va chạm GPU particles.

Khi có nhiều projectile: dùng pooling cho đạn và impact, giảm overdraw các quad lớn, ưu tiên core + flame hơn heat/shadows. Bản controller hiện dùng Instantiate/Destroy và không tuyên bố hỗ trợ pooling; cần reset Spent/Age/owner/light/particles khi bổ sung pool.

**Kết quả kiểm tra bản cung cấp — 14/10/2026**

- Unity biên dịch thành công; shader/material đã được render trong FireballLab.
- `FIREBALL_CONTROLLER_PASS checks=22`.
- Lượt chạy thực: `FIREBALL_LIVE_PASS seconds=10.00037 balls=3 impacts=3 remaining=0`; Console không có lỗi/cảnh báo trong lượt kiểm tra cuối. Đây là smoke test trong Editor, chưa phải benchmark hoặc kiểm tra Windows build.
- Ảnh bay: `Logs/Fireball/fireball-refined.png`; log: `Logs/Fireball/live-validation.txt`. `Logs` được Git ignore; texture, shader, prefab, lab và hướng dẫn nằm trong project để chia sẻ qua Git.

**Kiểm tra tích hợp BossNai — 15/10/2026**

- `FIREBALL_CONTROLLER_PASS checks=22`, `CREATURE_COMBAT_PASS checks=89`, `NIGHT1_ALL_PASS checks=222 kills=19`.
- `BOSS_FIREBALL_LIVE_PASS releaseAt=2.001 launched=2 impacts=2 scale=0.320..2.070 coreRotation=179.0 damage=18 remaining=0`.
- Chạy lại smoke test trong fresh ForestPrototype Play Mode: **Forest Survival → Fireball → Validate Boss Fireballs Live (Fresh Play Mode)**. Probe giữ người chơi đứng yên để đo thời điểm nhả, xoay và va chạm; dừng Play sau khi xong để khôi phục điều khiển thường. Log: `Logs/Fireball/boss-live.txt`.
