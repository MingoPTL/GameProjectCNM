# Cầu Độc Gai — lab kỹ năng boss nhện

## 1. Chạy thử ngay

Mở `Assets/Scenes/ToxicBallLab.unity` rồi Play, hoặc menu **Forest Survival → Toxic Ball → Open Lab**. Đây là scene VFX độc lập; kỹ năng cũng đã gắn vào boss nhện trong SpiderBossArena.

| Chế độ | Mục đích |
|---|---|
| Xem tụ lực | Cầu hình tròn lớn dần, lõi nhỏ phát sáng trong lớp nước trong suốt; không va chạm/tự hủy |
| Bắn tường | Quan sát bay, nổ và vũng độc dưới chân tường |
| Bắn bia | Kiểm tra sát thương trực tiếp và DoT |
| Bắn sàn | Quan sát nổ acid và bề mặt vũng độc |
| Tụ lực → bay | Camera theo chuỗi tụ lực 2 s → phóng → biến dạng thành giọt → va chạm |

Nhấn **Space/Bắn** để bắt đầu một lần tụ lực rồi bắn. Tắt **Tự động bắn** để xem một phát. **Cho bia đứng trong vùng acid** đặt bia vào vũng đang tồn tại; HP và tổng damage hiện trên bảng. Reset HP để thử lại. Có thanh vận tốc lúc phóng, kích thước, camera/zoom và nút bật/tắt từng lớp ở chế độ Xem tụ lực. Thay đổi lúc Play chỉ dùng thử; muốn lưu, chỉnh prefab hoặc scene ngoài Play.

Project hiện dùng **Built-in Render Pipeline**. Bản chạy được sử dụng Particle System, mesh và shader HLSL riêng; chưa tạo asset `.vfx`/`.shadergraph`. Phần 7 có công thức Graph tương đương để dựng trong project URP/HDRP. Không cần EmberGen, texture flipbook hoặc asset tải ngoài.

## 2. Prefab và script đã có

| File | Vai trò |
|---|---|
| `Assets/Resources/ToxicBall/ToxicBall.prefab` | Cầu độc hoàn chỉnh |
| `Assets/Resources/ToxicBall/AcidExplosion.prefab` | Tia acid, hơi độc, distortion và lóe sáng khi trúng |
| `Assets/Resources/ToxicBall/AcidPool.prefab` | Mặt acid bám địa hình, bọt/hơi độc, DoT |
| `Assets/Scripts/ToxicBallController.cs` | Bay, xoay, va chạm, timeout, tạo nổ/vũng độc |
| `Assets/Scripts/AcidPool.cs` | Chiếu mặt vũng xuống đất, giới hạn tường/tầng cao, tick sát thương |
| `Assets/Scripts/AcidSusceptible.cs` | Cho phép bia thử hoặc mục tiêu khác nhận độc |
| `Assets/Scripts/ToxicEffectLifetime.cs` | Tắt ánh chớp và thu hồi hiệu ứng nổ |
| `Assets/Scripts/ToxicBallLab.cs` | Bảng điều khiển lab |
| `Assets/Scripts/ToxicLiquidVisual.cs` | Đàn hồi bề mặt theo vận tốc, bù thể tích và tách lõi/nước |
| `Assets/Scripts/ToxicSmokeWisps.cs` | Dải khói cuộn quanh cầu, kéo sợi khi bay và tan sau impact |

Script dùng namespace `ForestSurvival`, gọi `IDamageable.TakeDamage(float, Vector3)` của project. Người chơi có `Survivor` tự được nhận diện. Bia tùy chỉnh cần cả `IDamageable` và `AcidSusceptible` ở cùng root/cha collider. Không mặc định gây damage cho mọi quái.

## 3. Inspector của cầu độc

1. Kéo `ToxicBall.prefab` vào scene. Root dùng scale đồng đều `(1,1,1)`; lab đang thử kích thước `1.35`.
2. **Sphere Collider**: Radius `0.4`, Center `(0,0,0)`, Is Trigger bật. Các child Core/Vine không cần collider.
3. **Rigidbody**: Is Kinematic bật, Use Gravity tắt. Controller tự thiết lập lại hai giá trị này trong Awake. Chuyển động dùng bước vật lý và sphere sweep; không cần thêm script Translate hoặc velocity.
4. **Toxic Ball Controller**: Speed là vận tốc lúc phóng `16.2 m/s` (x1.8; lab cùng tốc độ), Air Drag `0.015`, Gravity Scale `0`, Charge Duration `2 s`, Max Lifetime tính từ khi phóng `5 s`, Impact Damage `18`, Ground Search Distance `15 m`.
5. Gán Impact Prefab = `AcidExplosion`, Pool Prefab = `AcidPool`. Gán Core, Vine Cage và Toxic Light từ các child tương ứng.
6. **Hit Mask**: các layer môi trường + player. Collider chỉ là trigger được bỏ qua khi xác định va chạm. **Ground Mask**: các layer sàn, terrain, tường/cột; giữ tường trong mask để kiểm tra che khuất DoT. Lab mặc định Everything.
7. **Respect Game Pause** bật: kiểm tra `ForestRound.SimulationRunning`; lab không cần ForestRound. `Time.timeScale=0` cũng dừng logic.
8. **Core Spin** `(0,0,34)` và **Vine Spin** `(0,0,-100)` độ/giây. Bản giọt dịch chỉ dùng thành phần Z để xoay quanh trục bay; không lộn đầu/đuôi. Mesh hướng đầu tròn về local +Z, đuôi nhọn về -Z.

### Lõi và vỏ gai

- Child **Core**: sphere nhỏ, scale khoảng `0.308` với mesh Sphere.fbx đường kính gốc 2 m; phần sáng nằm ở tâm. Material `Core.mat`, shader `Bloodwood/Toxic/Core`, `_Hot` HDR `(2.88,4.2,1.32)`, `_Cold` `(0.6,1.32,0.192)`, Flow `0.45`. Lõi vẫn tròn khi bay.
- Child **Transparent acid shell**: `AcidRestSphere.asset`, bán kính nghỉ `0.46 m`, material `Water.mat`/`Bloodwood/Toxic/Transparent Acid`. GrabPass khúc xạ, hấp thụ màu và phản xạ Fresnel; không có emission HDR trên lớp nước. Ánh xanh tán xạ lấy từ lõi; tắt Lõi trong lab cũng tắt phần tán xạ này. Cloudiness `0.5` (pha đục 50%), Refraction `0.0156` (+30% so với gốc), Opacity `0.8`, Absorption `(0.28,0.08,0.4)`.
- **Toxic Liquid Visual**: Deformation Speed `9`, Spring Frequency `4.5`, Damping `0.8`. Trong charge, mesh là cầu; khi phóng, áp lực tỷ lệ bình phương vận tốc đặt mục tiêu kéo dài. Hệ lò xo có giảm chấn làm hình dạng thay đổi từ từ, có gợn ở đuôi và bù thể tích. Khi vận tốc giảm, đuôi co lại. Mesh giọt cố định của bản cũ không còn được prefab sử dụng.
- Child **Rotting Vine Cage**: `VineCage.asset` + `Vines.mat`, shader `Bloodwood/Toxic/Rotten Vines`. Mesh gồm 11 dây và 99 gai mảnh, màu rêu `(0.25,0.32,0.1)`, có bóng thật và emission nhẹ. Cage bao quanh đầu tròn, dịch kéo ra phía sau; vỏ xoay riêng với lõi.
- Camera: Allow HDR bật. Lab dùng `FireballBloom`, Threshold `1.35`, Intensity `0.45`. Bloom thuộc camera, không thuộc prefab.

### Particle System — thông số đang dùng

Các emitter bật Loop/Play On Awake; Max Particles `384` mỗi hệ. Start Lifetime/Size random từ 65% đến 100% số trong bảng. Khói dùng texture tự sinh riêng `ToxicCloud.png`, alpha blend, phình từ size 0.35 lên 1.45 trong lifetime; alpha `0 → 0.8 tại 8% → 0.6 tại 40% → 0`. Màu chuyển xanh xám ở đầu sang xám tối phía sau. Giọt dịch thu nhỏ trước khi tan, dùng shader dịch bóng ướt giống lõi với cường độ thấp hơn thay sprite additive.

| Child | Rate/s | Life | Size | Simulation | Chuyển động |
|---|---:|---:|---:|---|---|
| Noxious Smoke | 32 | 1.80 s | 1.05 | World | Z=-2.2, Y=0.12; Noise 0.38 |
| Grey vapor wake | 32 | 2.10 s | 1.50 | World | Z=-2.1, Y=0.15; Noise 0.45 |
| Acid Droplets | 27 | 1.15 s | XYZ riêng | World | Start Speed 0.35–1.3, Z=-1.8; Gravity 0.65 |
| Toxic Haze | 7 | 0.80 s | 1.70 | World | Z=-1.8, Y=0.15; Noise 0.12 |

Droplets: Renderer Mesh/sphere, Alignment Velocity, Start Size 3D X/Y `0.018–0.045`, Z `0.03–0.085`; Collision World/3D, Bounce `0`, Lifetime Loss `1` để giọt biến mất khi chạm đất. Các hạt trang trí không gây damage. Hai lớp khói đều World Space nên để lại dấu bay phía sau. Nút Khói trong lab điều khiển cả hai lớp.

Bản charge/flight bổ sung **Enveloping black green mist** quanh bề mặt (Local Space, rate 12, life 1.1 s, size 0.75, radius 0.54) và **Coiling smoke strands** gồm 8 dải cong, shader `Smoke Filaments` pha xanh xám với đen. Các dải ôm quanh cầu lúc charge; khi bay kéo dài khoảng 3.6–4.3 m, chảy dọc thân. Dải khói tan trong 0.75 s sau impact. Flight emitters tắt trong charge; chỉ lớp bao quanh và dải cuộn hoạt động. Cả bốn lớp khói được bật/tắt bằng nút Khói.

### Chuyển động và chuyển trạng thái

`BeginCharge(caster)` tắt collider, vận tốc bằng 0; `Tick` chỉ tăng ChargeProgress. Đủ 2 s vẫn giữ hình cầu đến khi gọi `Release(direction)` — script boss quyết định đúng thời điểm animation nhả đạn. Lab tự gọi Release khi charge hoàn tất. `Initialize(caster, direction)` vẫn hỗ trợ bắn ngay cho các caller cũ.

Khi bay, vận tốc thực giảm theo lực cản bậc hai `dv/dt = -airDrag × |v| × v`. Từng đoạn tích phân có sphere sweep, tối đa 0.02 s; trường hợp không trọng lực dùng nghiệm giải tích cho vận tốc/quãng đường. Gravity Scale mặc định 0 để đường bắn thẳng; tăng giá trị này nếu muốn đường cong rơi. Deformation lấy từ vận tốc thực, không lấy từ thời gian animation. Đây là mô hình gameplay và bề mặt chất lỏng cách điệu, không mô phỏng CFD/giọt mưa thực.

### Hơi độc và ánh sáng

Child **Toxic Haze** dùng `Haze.mat`/`Bloodwood/Toxic/Vapour Distortion`. Gán `Assets/Art/Fireball/HeatNoise.png`; shader cuộn hai kênh noise để lệch UV nền, Strength `0.006`, Opacity `0.28`, tint xanh nhẹ. Bản Built-in dùng named GrabPass.

Child **Toxic light**: Point, màu `(0.52,1,0.09)`, Intensity `2.4`, Range `6`, Shadows Soft, Bias `0.035`, Normal Bias `0.1`. Controller làm cường độ dao động nhẹ. Khi nhiều cầu cùng màn hình, giảm số đèn bật shadow và số emitter distortion trước khi tăng mật độ khói.

## 4. Nổ và vũng acid

**AcidExplosion**: burst 110 giọt mesh, tốc độ 3.75–7.5 m/s, Gravity 1; 30 hạt hơi độc; 3 hạt distortion. Thêm vành dịch có mép nhọn văng ra theo normal va chạm, lan rộng rồi xẹp trong 0.48 s. Ánh chớp Intensity 4.5, Range 8, không shadow. `ToxicEffectLifetime` thu hồi sau 2.3 s. Âm `AcidSplat.wav` tự tổng hợp gồm tiếng đập trầm ngắn và tiếng dịch bắn. Lab nhận event impact để rung camera nhẹ 0.24 s; chưa nối rung vào camera game chính.

**AcidPool** root scale `(1,1,1)`:

| Inspector | Giá trị |
|---|---:|
| Radius | 1.8 m |
| Lifetime | 6 s |
| Tick Interval | 0.5 s |
| Damage Per Second | 8 |
| Contact Height | 0.45 m |

Gán Surface = child **Conforming acid surface** MeshFilter, Surface Renderer = MeshRenderer cùng child, Glow = Toxic light. Dùng `Pool.mat`, không thêm collider cho vũng; script truy vấn vùng rồi kiểm tra khoảng cách và đường che khuất.

Mỗi tick gây `8 × 0.5 = 4 HP`, tối đa 12 tick/48 HP trong 6 giây. Đòn trúng trực tiếp gây riêng 18 HP. Nhiều collider của một mục tiêu chỉ nhận một lần mỗi tick. Rời vũng hoặc nhảy đủ cao sẽ ngừng nhận damage. Nhiều vũng hiện **cộng dồn** sát thương; chưa đặt miễn nhiễm toàn cục hay giới hạn stack.

Điểm nổ được chiếu xuống sàn tối đa 15 m. Không tìm thấy đất thì chỉ nổ, không sinh vũng lơ lửng. Mesh vũng lấy mẫu sàn, loại phần vượt mép/tường hoặc chênh cao lớn; DoT kiểm tra riêng tường và tầng sàn. Đây là mặt mesh phù hợp sàn/địa hình tương đối bằng, không phải decal phủ mọi mặt dựng đứng. Nếu thay Radius, chỉnh thêm Shape Radius của bọt/hơi để phù hợp diện tích mới.

## 5. Gọi từ skill boss về sau

Boss nhện đã dùng API này trong `SpiderBossCombat` và `SpiderBossArena` (19/10/2026). Ví dụ gọi API từ animation khác:

```csharp
using UnityEngine;
using ForestSurvival;

public class ToxicShotExample : MonoBehaviour
{
    public ToxicBallController projectile;
    public Transform muzzle;
    public Transform target;

    private ToxicBallController charging;

    // Gọi khi animation bắt đầu tụ lực.
    public void ChargeToxicBall()
    {
        if (projectile == null || muzzle == null || charging != null) return;
        charging = Instantiate(projectile, muzzle.position, Quaternion.identity);
        charging.transform.SetParent(muzzle, true);
        charging.BeginCharge(transform);
    }

    // Gọi tại Animation Event khi nhả đạn; tách khỏi socket trước khi bay.
    public void ReleaseToxicBall()
    {
        if (charging == null || target == null) return;
        charging.transform.SetParent(null, true);
        charging.Release(target.position - charging.transform.position);
        charging = null;
    }
}
```

Truyền **root boss** làm caster để bỏ qua toàn bộ collider của nó. Spawn ở ngoài thân boss và không bên trong tường. Cầu khóa hướng lúc bắn; không tự đuổi người chơi. Hết lifetime chỉ tan đuôi hạt rồi hủy, không tạo damage/vũng. Trúng mục tiêu chỉ xử lý impact một lần dù callback và sweep cùng báo chạm.

## 6. Dựng lại và kiểm tra

Menu **Build Assets and Lab** dựng lại mesh, materials, prefabs và scene chuẩn; sẽ ghi lại thông số mặc định vào các asset này. Lưu bản sao nếu đã chỉnh riêng. Mở scene khác và dừng Play trước khi dựng lại.

Trong Play Mode của ToxicBallLab, chạy **Forest Survival → Toxic Ball → Validate Projectile and Pool (Play Mode)**. Kết quả bản charge/flight: `TOXIC_VALIDATION_PASS checks=31 direct=18 dot=4/0.5s duration=6s`. Gồm 19 kiểm tra combat/DoT cũ và kiểm tra charge không va chạm/di chuyển/tự hủy, pause charge, chuyển trạng thái, chất liệu nước riêng, lực cản đúng nghiệm giải tích, kết quả giống nhau ở 10/50 bước mỗi giây, biến dạng trễ và phục hồi hình cầu, sai lệch thể tích dưới 3% trong ca thử. Menu **Record Flight Frames (Play Mode)** xuất 180 ảnh camera (6 giây, 30 fps) vào `Logs/ToxicBall/FlightFrames`.

Kiểm tra Play thực tế: một vũng làm bia từ 100 xuống 52 HP (48 tổng damage), đúng 6 giây. Console không có error/warning ở lượt kiểm tra. Ảnh camera lưu trong `Logs/ToxicBall` (Git bỏ qua). Đây là kiểm tra lab; chưa phải benchmark FPS hoặc cân bằng trận boss.

## 7. Công thức VFX Graph / Shader Graph tương đương

Phần này là hướng dẫn dựng thêm trong **project thử URP/HDRP riêng**, không phải asset Graph đã cài trong repo. VFX Graph 17 hỗ trợ Unity 6 với URP/HDRP; hãy kiểm tra GPU/API và Linear Color Space cho URP theo [Unity — System Requirements](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.0/manual/System-Requirements.html).

### VFX Graph: bốn lớp

1. Tạo Visual Effect Graph, đặt làm child của projectile. Tạo bốn system với Spawn → Initialize → Update → Output. Core/Vines ở Local Space; Smoke/Drops ở World Space. Expose `CoreColor` HDR, `CoreSize`, `SmokeRate`, `DropRate`, `FlightDirection` và `Intensity`. Bounds phải bao cả đuôi dài khoảng 10–15 m để tránh mất hiệu ứng khi camera quay.
2. **Core**: Output Particle Mesh sphere nhỏ, Single Burst 1, Local Space, emission xanh vàng. Tách **lớp nước ngoài** bằng MeshRenderer với `ToxicLiquidVisual` và shader transparent/refraction tương đương; giữ script biến dạng theo vận tốc khi đổi pipeline. Chỉ lõi nhỏ dùng emission; nước tán xạ ánh lõi và khúc xạ nền. Không cần flipbook.
3. **Vines**: Output Particle Mesh, gán `VineCage.asset`, một particle Local, opaque/lit màu rêu. Update góc quanh Z khoảng −100 độ/s (đổi sang radians nếu block yêu cầu radians). Tách khỏi core để hai lớp không quay cứng cùng nhau. Có thể giữ MeshRenderer xoay bởi script để quản lý bóng dễ hơn.
4. **Smoke/Trail**: hai system dùng `ToxicCloud.png`, rate 32/32, life 1.8/2.1, size 1.05/1.5; initial velocity ngược FlightDirection khoảng 2.1–2.2 m/s cộng Y=0.12–0.15. Thêm system Local bao quanh cầu màu xanh đen. Update turbulence nhẹ, tăng Size over Life theo curve phần 3, giảm alpha theo tuổi; alpha blend. Phần dải dài có thể giữ `ToxicSmokeWisps` và chuyển shader alpha blend sang pipeline mới.
5. **Drops**: rate 27, life 1.15, dùng mesh sphere scale nhỏ và kéo dài theo velocity; Initialize velocity ra ngoài 0.35–1.3 m/s cộng vận tốc đuôi −1.8 m/s. Update Gravity `(0,−6.38,0)`. Chỉ dùng collision VFX cho hình ảnh; damage do script CPU xử lý.
6. Khi trúng, gửi event burst riêng cho splash hoặc Instantiate prefab nổ; tắt spawn các hệ World Space và chờ hạt hết life trước khi hủy. Không đặt pool DoT vào GPU event vì gameplay cần truy vấn vật lý xác định.

### Shader Graph: hơi độc méo nền (URP)

1. Tạo **URP Unlit Shader Graph**. Surface Transparent, Alpha blending, Depth Write off, Render Face Both. Bật **Opaque Texture** trong URP Asset/camera.
2. Tạo properties: `NoiseTex`, `DistortionStrength=0.006`, `Scroll=(0.12,0.08)`, `Tint=(0.65,1,0.4)`, `Opacity=0.28`. Texture noise Repeat, dùng RG khác nhau.
3. `UV0 + Time × Scroll → Sample Texture 2D`; lấy RG, nhân 2 trừ 1 để được offset có dấu. Nhân DistortionStrength và mask tròn mờ ở mép.
4. `Screen Position (Default).XY + offset → Scene Color.UV`. Lấy Scene Color trộn nhẹ với `SceneColor × Tint` bằng khoảng 0.1–0.2; nối vào Base Color.
5. Mask tròn = `1 − Smoothstep(0.2,0.5,Length(UV0−0.5))`. Alpha = mask × Opacity × Vertex Color.A, để particle Color over Life điều khiển fade. Có thể nhân mask với noise/gradient xanh để vùng hơi không tròn đều.
6. Gán material cho hệ quad lớn bao quanh cầu; rate 9, life 0.7, size 1.6. Giữ distortion nhỏ để không thành lớp kính xanh che lõi.

Scene Color cần fragment stage và queue transparent; URP lấy màu từ opaque texture nên không bao gồm mọi lớp transparent phía sau. Node này chỉ hỗ trợ URP/HDRP, không thay trực tiếp shader Built-in đang dùng. Nguồn: [Unity — Scene Color node](https://docs.unity3d.com/Packages/com.unity.shadergraph@17.0/manual/Scene-Color-Node.html).

## 8. Giới hạn và bước tiếp theo

Lab đã có hình ảnh, âm va chạm tự tổng hợp và gameplay projectile/acid. Boss nhện đã tích hợp charge tại miệng, pose nhả độc, chốt hướng ở 75% charge và cooldown 6 giây sau khi phóng. Mở `SpiderBossArena` để thử bằng nhân vật thật. Chưa có object pooling hoặc giới hạn tổng số vũng trong trận boss. Cần đo FPS trên scene rừng trước khi tăng số cầu; bóng Point Light, overdraw khói và GrabPass là các phần cần theo dõi. Hình giọt vuốt nhọn là tạo hình cách điệu theo ảnh tham khảo, không phải mô phỏng chất lỏng CFD.

Arena feedback: projectile speed 16.2 m/s. Direct survivor hits use ReceiveToxicImpact for one damage application, 6 m/s horizontal knockback, camera shake and a soft red screen edge. AcidPool uses ReceivePoisonTick: unchanged 4 HP/0.5 s, with SurvivorHitFeedback coalescing green model/screen pulses to 1 Hz (0.32 s each); no DoT knockback. Shared skin materials are preserved. Pause freezes pulse timers.
