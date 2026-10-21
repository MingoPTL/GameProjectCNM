# Mưa Axit — Boss Nhện

Bản triển khai ngày 19/10/2026 cho Unity **6000.0.63f1**. Chiêu được gắn vào `BossNhenCombat` và `SpiderBossArena`; Cầu Độc Gai cũ vẫn còn. Boss luân phiên hai chiêu khi AI bật. Từ bản 21/10, Boss Nhện có thể xuất hiện trong đêm đầu với tỷ lệ 50%, cùng lựa chọn Boss Nai; arena vẫn dùng boss cố định.

Project hiện dùng **Built-in Render Pipeline**, không cài Visual Effect Graph/URP/HDRP. Vì vậy, bản có thể tích hợp ngay dùng mesh 3D, Particle System và shader Built-in. Phần cuối cung cấp công thức VFX Graph/Shader Graph tương đương cho URP; chưa có file `.vfx`/`.shadergraph` trong bản này. Unity liệt kê VFX Graph cho URP/HDRP; xem [yêu cầu tương thích](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.0/manual/System-Requirements.html). Không dùng EmberGen.

## 1. Mở arena và thử chiêu

1. Mở `Assets/Scenes/SpiderBossArena.unity`, bấm Play rồi click vào Game để điều khiển nhân vật.
2. **F8** bật/tắt AI. Khi muốn xem riêng Mưa Axit, tắt AI và đợi chiêu đang chạy kết thúc.
3. **F9** yêu cầu Mưa Axit: boss ghì sáu chân, nâng bụng, phóng 10 viên lên trời. **F7** vẫn là Cầu Độc Gai; **F6** đánh thường.
4. **WASD / Shift** di chuyển/chạy, **V** đổi góc FPS/TPS, **G** bật/tắt bất tử tập luyện, **H** ẩn/hiện máu boss, **F5** tải lại arena.
5. Vòng viền đỏ đánh dấu nguy hiểm; phần xanh lấp dần tới viền. Ra khỏi vòng trước khi đầy. Sau nổ, tránh vùng axit xanh còn lại.

Điểm rơi được **khóa tại thời điểm phóng từng viên**. Boss nhắm thẳng vị trí người chơi ở viên 1, 4, 7, 10; các viên khác rải quanh người chơi. Vòng không đuổi theo nhân vật sau khi đã xuất hiện.

## 2. Setup boss trong Inspector

Mở prefab `Assets/Resources/SpiderBoss/BossNhenCombat.prefab`, chọn root:

1. `Spider Boss Combat` có trường **Acid Rain** trỏ tới component `Boss Acid Rain` trên cùng object.
2. Trong `Boss Acid Rain`, có thể để **Abdomen Socket** trống: khi khởi tạo trận đấu, mã lấy `SpiderBossRig.bones[2]` — xương bụng. Nếu muốn chỉnh thủ công, gán xương Abdomen hoặc một socket con của nó.
3. **Abdomen Offset** mặc định `(0, 0.62, -0.18)`, tính theo không gian của xương. Khi chọn component, gizmo xanh cho biết điểm phóng và hướng lên. Điểm này đi theo hoạt ảnh bụng, độc lập miệng boss.
4. **Projectile Prefab** trống là hợp lệ: hệ thống tự dựng một `AcidRaindrop` và hình ảnh từ `AcidRainVisual`. Nếu dùng prefab tùy chỉnh, root cần `AcidRaindrop`; không gắn thêm `ToxicBallController` vì nó có logic va chạm riêng.
5. **Impact Prefab / Pool Prefab** trống sẽ tự lấy `Resources/ToxicBall/AcidExplosion` và `Resources/ToxicBall/AcidPool`. Có thể kéo các prefab này vào Inspector nếu cần override.
6. Giữ **Ground Mask / Target Mask = Everything** trong arena hiện tại. Mã lọc boss, projectile, trigger và collider nhân vật khỏi phép quét mặt đất; sát thương chỉ nhận `Survivor` hoặc đối tượng đánh dấu `AcidSusceptible` có `IDamageable`.

Các giá trị mặc định đã lưu trên prefab:

| Nhóm | Trường | Giá trị | Tác dụng |
|---|---|---:|---|
| Bắn | Shot Count | 10 | Số viên mỗi đợt |
| Bắn | Windup | 0.85 s | Thời gian dồn dịch ở bụng trước viên đầu |
| Bắn | Shot Interval | 0.28 s | Khoảng cách giữa hai lần phóng |
| Mục tiêu | Scatter Radius | 7 m | Bán kính rải quanh vị trí hiện tại của người chơi |
| Mục tiêu | Aimed Every | 3 | Cứ ba viên có một viên nhắm thẳng người chơi |
| Bay | Ascent Duration | 1.15 s | Đường cong bay lên và chuyển sang phía trên điểm rơi |
| Bay | Fall Height | 18 m | Độ cao bắt đầu đoạn rơi thẳng |
| Bay | Fall Speed | 28 m/s | Tốc độ rơi theo trục Y âm |
| Cảnh báo | Minimum Warning | 1.6 s | Thời gian né tối thiểu theo quỹ đạo chuẩn |
| Nổ | Blast Radius | 1.8 m | Dùng chung cho vòng cảnh báo, nổ và pool |
| Nổ | Damage | 22 | Sát thương tức thời, một lần mỗi mục tiêu |
| Nổ | Knockback | 4.5 m/s | Hất ra xa tâm nổ, kèm phản hồi camera/viền đỏ |
| Vũng | Pool Lifetime | 5 s | Thời gian tồn tại |
| Vũng | Pool Damage Per Second | 8 | Mặc định tick 4 HP mỗi 0.5 s |

Với cấu hình này, cảnh báo chuẩn kéo dài khoảng **1.79 s** từ khi viên đó được phóng tới khi chạm mặt đất: `1.15 + 18 / 28`. Phép quét bán kính 0.1 m có thể bắt mặt đất sớm hơn vài mili giây. Nếu tăng tốc rơi, hệ thống kéo dài đoạn bay lên để giữ cửa sổ né tối thiểu. Trúng mái nhà/vật cản có thể kết thúc viên đạn sớm tại vật cản đó.

## 3. Hình ảnh viên đạn — bản đang tích hợp

`AcidRainVisual` dựng hình khi `AcidRaindrop.Launch()` chạy; không cần tải mesh bên ngoài. Các material được dùng lại từ ToxicBall, không sửa material dùng chung của skill cũ.

| Thành phần | Cấu hình |
|---|---|
| Lõi | Mesh giọt dài khoảng 3.1 m, đầu đầy hơn và đuôi rất nhọn; trục bay local **+Z**, đuôi **−Z**. Lõi chiếm 76% bề ngang lớp nước, phát quang xanh bằng shader `Bloodwood/Toxic/Core`. |
| Nước ngoài | Cùng dáng giọt, material axit ướt đã có: Cloudiness 0.5, Refraction 0.0156, Opacity 0.8. Chuyển động dịch và phản sáng giữ cảm giác chất lỏng. |
| Rễ gai | Năm dây mảnh xoắn quanh thân giọt, có gai ngắn; quay 100°/s quanh trục bay. Mật độ thưa để không che lõi. |
| Hơi xanh xám | Particle System World Space, 80 hạt/s, lifetime tối đa 0.5 s, size ban đầu 0.41–0.58 m, phát từ phía sau giọt. Material alpha blend, không additive. |
| Khói xanh đen | Thêm 48 hạt/s, lifetime tối đa 0.65 s, size ban đầu 0.50–0.72 m, lệch xa hơn về đuôi; noise nhẹ, tạo lớp tối xen giữa lớp xám xanh. |
| Giọt axit nhỏ | 36 hạt/s, mesh cầu kéo dài theo velocity, lifetime tối đa 0.55 s, Gravity Modifier 0.35; vận tốc phát ngược hướng bay. |
| Ánh sáng | Point Light xanh, intensity 1.5, range 3.5 m. Tắt shadow trên mười đèn nhỏ để giảm tải; đèn ở bụng nháy khi phóng. |

Khi rơi, hướng **−Z local của đạn trở thành hướng lên trời**: khói và giọt bắn ngược lên tự nhiên, không cần đổi riêng vector từng hệ hạt. Particle World Space giữ phần đuôi đã phát ở vị trí cũ khi viên đạn chuyển hướng. Sau va chạm, mesh biến mất nhưng khói đã phát còn tan dần tối đa một giây.

## 4. Cảnh báo, nổ, vũng axit

**Cảnh báo:** `AcidRainWarning` dựng một đĩa chia 8 vòng × 64 đoạn, chiếu từng đỉnh xuống địa hình. Những tam giác vượt mép/sườn quá dốc được bỏ. Đĩa nằm cách mặt đất 3.5 cm, không có collider và không xuyên qua vật che trước camera.

Shader `Assets/Resources/AcidRain/AcidWarning.shader` có:

- `_Progress`: 0 → 1 theo đồng hồ của viên đạn.
- `_Edge`: HDR đỏ cam `(1.8, 0.16, 0.045)` cho viền nguy hiểm cố định.
- `_Fill`: xanh `(0.25, 0.8, 0.055)` cho phần lấp đầy trong vòng.
- Viền nhấp nháy nhẹ ở 32% thời gian cuối. Nhịp dùng Progress, nên đứng yên khi pause.

**Nổ:** reuse `AcidExplosion.prefab`: giọt axit bắn thành vòm, màng nước splash và khói xanh xám. Điểm nổ là điểm va chạm thực tế, không phải một vị trí suy đoán theo timer.

**Vũng:** reuse `AcidPool.prefab`; bán kính và thời gian được gán trước `Initialize()`. Mặt vũng bám sàn, DoT kiểm tra độ cao và vật cản; nhân vật bước ra sẽ ngừng nhận tick. Phản hồi độc xanh theo nhịp 1 Hz dùng `SurvivorHitFeedback` đã có. Nhiều vũng chồng nhau vẫn cộng sát thương, nhưng nhịp nháy xanh của nhân vật không tăng theo số vũng.

## 5. Vai trò các script và quy tắc va chạm

- **`BossAcidRain.cs`**: `TryCast(player)` bắt đầu đợt; `Tick(dt)` khóa điểm, tạo vòng và phóng từng viên; `Cancel()` dừng các viên đang bay và dọn cảnh báo. Skill mới có pose bụng riêng trong `SpiderBossRig.SampleRain()`.
- **`AcidRaindrop.cs`**: đoạn lên là Bezier ba chiều, nối tiếp tuyến với vận tốc rơi; đoạn xuống giữ nguyên X/Z, đi theo Y âm. Dùng sphere sweep và bước nhỏ tối đa 0.02 s để hạn chế xuyên vật cản khi FPS thấp. Đây là quỹ đạo có điều khiển cho gameplay, không phải mô phỏng chất lỏng CFD.
- **`AcidRainWarning.cs`**: quản lý decal mesh và Progress. Điểm rơi không cập nhật theo player.
- **`AcidRainVisual.cs`**: dựng lõi/rễ/khói/giọt, dọn mesh tạm và tách khói khi projectile kết thúc.

Projectile kiểm tra tiếp xúc với nhân vật trên đường rơi để hỗ trợ **parry bằng dao**: hướng mặt về boss, canh chuột phải như đỡ cầu lửa boss nai. Parry thành công xóa vòng cảnh báo, chuyển viên đạn bay thẳng về boss với sát thương gấp ba (66 HP mặc định), không nổ tại người chơi và không tạo pool. Tường vẫn chặn đường bay phản lại. Nếu không parry, đạn tiếp tục xuyên hitbox nhân vật để sát thương xảy ra đúng **vụ nổ trên bề mặt**. `Physics.OverlapSphere` tìm mục tiêu; một `HashSet<IDamageable>` đảm bảo nhiều hitbox không nhân sát thương. Raycast kiểm tra vật che, gồm cả mái nhà bị viên đạn đập trúng. Pool chỉ được tạo trên bề mặt va chạm có normal hướng lên đủ lớn; không chiếu pool xuyên mái xuống sàn bên dưới.

Nếu đường phóng lên bị chặn, viên đó tắt và bỏ cảnh báo, không gây nổ bất ngờ dưới đất. Boss chết hoặc component bị disable sẽ hủy các viên địch chưa chạm đất; viên đã parry thuộc về người chơi và tiếp tục đường bay phản lại. Những vũng đã hình thành tồn tại tới hết thời gian của chúng. Pause dừng lịch phóng, quỹ đạo, cảnh báo, hạt và DoT.

## 6. Công thức tương đương bằng VFX Graph / Shader Graph trên URP

Phần này dành cho bản URP riêng hoặc khi chủ động chuyển pipeline. Không cần làm các bước này để chạy arena Built-in đang có. Các thông số là điểm xuất phát để tinh chỉnh mỹ thuật.

1. Cài URP và VFX Graph phiên bản tương thích Unity 6, dùng URP Asset/Renderer riêng. Bật HDR cho camera, thêm Global Volume với Bloom threshold 1, intensity khoảng 0.4–0.8. Bật **Opaque Texture** nếu dùng Scene Color để khúc xạ.
2. Tạo `AcidRainVisual.vfx`, đặt component trên child của projectile; root vẫn để C# điều khiển va chạm. Đặt bounds đủ dài cho đuôi, ví dụ size `(5, 5, 22)`, center `(0, 0, -7)` trong không gian local.
3. Khi dừng Play, dùng **Forest Survival → Spider Boss → Export Rain Meshes for Graph** để lưu mesh giọt và rễ vào `Assets/Art/AcidRain`. **Core, Local Space:** Spawn Single Burst 1 → Initialize Particle (capacity 1, position 0, lifetime lớn hơn maxLifetime) → Update Particle → **Output Particle Mesh**. Gán `RainNeedle.asset`, dùng scale `(0.76, 0.76, 0.95)` cho lớp lõi. Shader Graph hỗ trợ VFX: noise chạy chậm theo UV, màu tối xanh trong phần sâu, emission xanh HDR khoảng 3–5 ở phần lõi. Mesh hướng +Z. [Output Particle Mesh](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.0/manual/Context-OutputParticleMesh.html) cho phép dùng mesh tùy chỉnh.
4. **Roots, Local Space:** một system burst 1 khác, Output Particle Mesh với mesh rễ thưa. Material Lit, màu nâu xanh, smoothness khoảng 0.3, emission 0. Set Angular Velocity Z = **1.745 rad/s** nếu block dùng radian, tương ứng 100°/s. Tránh tăng scale đến mức gai che hết phần nước.
5. **Acid Droplets, World Space:** constant spawn 36/s, position lấy vị trí phía sau projectile, velocity lấy hướng **−forward** nhân 2.4–4 m/s cộng jitter nhỏ. Lifetime 0.35–0.55 s, size 0.02–0.04 m. Update thêm Gravity `(0, -3.43, 0)`, size/alpha giảm về 0. Output mesh hoặc stretched quad, orient theo velocity. Khi dùng World Space, chuyển vị trí/hướng nguồn phát từ Transform projectile sang World; đừng dùng trực tiếp vector −Z world.
6. **Vapor, World Space:** hai system Output Particle Quad alpha blend, dùng texture cloud/noise đã có trong `Assets/Art/ToxicBall/ToxicCloud.png`. Một lớp xám xanh, một lớp xanh đen. Spawn 80 và 48/s, lifetime/size theo bảng phần 3; size nở nhẹ, alpha fade 0 → 0.8 → 0. Khói dùng turbulence nhỏ; không cho emission xanh mạnh như lõi. Dùng các lớp hạt chồng lên nhau để tạo độ dày.
7. **Lớp nước Shader Graph:** Transparent, smoothness khoảng 0.9, normal từ noise cuộn chậm. Dùng Screen Position UV + normal/noise × 0.005–0.015 để lấy **Scene Color**; pha sắc xanh và Fresnel, alpha khoảng 0.8, lớp nước không phát sáng toàn bộ. Scene Color ở URP phụ thuộc Opaque Texture và chỉ cung cấp nền opaque; xem [Scene Color Node](https://docs.unity3d.com/Packages/com.unity.shadergraph@17.0/manual/Scene-Color-Node.html). Vì lõi có thể bị loại khỏi nguồn này tùy cách render, cần cân chỉnh truyền sáng riêng, không sao chép nguyên GrabPass Built-in.
8. **URP Warning Decal:** thêm Decal Renderer Feature vào Renderer; tạo Decal Shader Graph và material, đặt Decal Projector hướng xuống sàn. Width/Height = `2 × blastRadius`, depth khoảng 1–2 m tùy độ dốc. UV trừ `(0.5,0.5)` → Length × 2 tạo bán kính chuẩn hóa; Smoothstep tạo viền, so với Progress tạo vùng lấp đầy. Mỗi projector dùng material instance riêng để cập nhật Progress; dọn instance khi warning hết, tránh chỉnh chung một material khiến mọi vòng cùng tiến độ. Xem [thiết lập Decal Renderer Feature](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/renderer-feature-decal.html).

Muốn thay bản Built-in bằng Graph, cần đổi phần tạo visual/warning để gắn các asset mới; không gắn hai bộ hiệu ứng cùng lúc. Giữ C# làm nguồn duy nhất cho vị trí đạn, thời điểm va chạm và sát thương.

## 7. Kiểm tra và trạng thái xác nhận

- Runtime C# và Editor C# đã biên dịch trong Unity 6000.0.63f1. Ngày 21/10/2026, bộ kiểm tra Play Mode đạt `ACID_RAIN_PASS` trên bản sao riêng của project.
- Có menu **Forest Survival → Spider Boss → Validate Acid Rain (Play Mode)**. Bộ kiểm tra bao gồm: lịch 10 viên, điểm rơi khóa, rơi thẳng, pause, AoE một lần với nhiều collider, DoT/ra khỏi pool, tường/mái che, hủy cảnh báo, và quãng đường knockback ở nhiều mức timestep.
- `QuanMergeRegression.RunCommandLine` chạy lại arena, mưa axit và cả hai luồng thắng Đêm 1; kết quả `QUAN_MERGE_REGRESSION_PASS`. Cần Editor có đồ họa, không dùng `-batchmode` hoặc `-nographics`, vì suite giữ nguyên điều kiện pause theo khóa chuột của game. Mật độ khói, mỹ thuật và cân bằng sát thương chưa được playtest bằng mắt trong lượt này; chưa có benchmark FPS hoặc standalone build cho chiêu mới.

Khi kiểm tra trực tiếp, ưu tiên góc TPS nhìn ngang để thấy bụng phóng lên; nhìn từ xa để đánh giá đuôi khói; sau đó chuyển FPS đứng trong/ngoài mép vòng. Kiểm tra thêm lúc vừa mở menu, lúc boss chết khi còn đạn trên trời và khi đứng dưới mái nhà.
