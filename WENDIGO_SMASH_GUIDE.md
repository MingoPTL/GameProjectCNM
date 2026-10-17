# Wendigo / BossNai — nhảy đập đất bằng hai nắm đấm

Đã tích hợp vào AI trong ForestPrototype, thay chiêu húc cũ. Dùng Built-in Render Pipeline của project, không cần VFX Graph, EmberGen hoặc asset tải thêm. Giữ đòn quật gần và hai cầu lửa.

## Timeline

| Giai đoạn | Thời gian mặc định | Diễn hoạt / gameplay |
| --- | --- | --- |
| Lấy đà | 2,05 s | Hạ trọng tâm, gập người, hai tay đưa ra sau tự nhiên; chưa giơ tay lên; mắt đỏ, ngực dung nham tăng sáng, aura nhẹ ở hai nắm tay. Khóa vị trí mục tiêu ngay đầu đòn. |
| Bật nhảy | Khoảng 1,10 s trên đất ngang | Đạp duỗi cả hai chân ở cuối lấy đà, giữ chân duỗi suốt lúc bay, ưỡn ngực và giơ cả hai nắm đấm trên đầu. Quỹ đạo cao khoảng 3,3 m, trọng lực 22 m/s²; CapsuleCast chia bước tối đa 0,02 s. Không damage bằng thân hoặc bám theo mục tiêu đã né. |
| Vung hai tay | 60–100% cú nhảy | Hai tay đi từ trên cao xuống trước thân. Aura hai tay lớn gấp 2,5 lần lúc tụ lực, tăng độ sáng và mật độ hạt. |
| Tiếp đất / ghì tay | Khoảng 0,48 s | Hai chân chạm đất còn duỗi, sau đó gập chịu lực trong 0,13 s; damage/VFX xuất hiện khi hai tay hoàn tất cú đập. Chân giữ độ rộng bình thường khoảng 1,06 m ở scale 1,6, cúi người đập xuống. Tay xoay theo ba khớp chính, không IK ép khuỷu ra ngoài hoặc khóa góc 92,5°. Một event/AoE tại trung điểm hai tay. Shockwave, bụi/đá, đèn chớp, âm trầm, rung camera và vết nứt xuất hiện cùng lúc. |
| Phục hồi | 1,4 s | Giữ hai tay một nhịp, rút lên, gầm và từ từ đứng dậy. |

Ở khoảng cách thử 7 m, va chạm xảy ra khoảng 3,28 s sau lúc bắt đầu lấy đà. Không có vạch đỏ, vòng báo trước hoặc chữ nhắc né. Vòng sáng chỉ là sóng lan sau khi đấm.

## Inspector

Chọn `Assets/Resources/FirstNight.asset`:

- `Dash Warning = 1.8`: code thêm 0,25 s để thành 2,05 s lấy đà; tên field giữ cho dữ liệu cũ, không tạo cảnh báo hình học.
- `Hunter Health = 3000`, `Boss Scale = 1.6` (cao khoảng 5,6 m gồm gạc).
- `Dash Speed = 13`, `Dash Duration = 0.85`: tích hai giá trị là giới hạn quãng ngang 11,05 m, không còn là tốc độ trượt trên đất. `Dash Cooldown = 7`.
- `Leap Height = 3.3`, `Leap Gravity = 22`: độ cao và trọng lực của cú nhảy.
- `Fireball Charge Time = 2`, `Boss Fireball Scale = 1.8`: tích 2 s, scale đầy mỗi cầu 2,07.
- `Smash Strike Time = 0.65`, `Smash Recovery = 1.4`.
- `Smash Center Radius = 1.5`, `Smash Outer Radius = 3.8`.
- `Smash Damage = 42`, `Smash Knockback = 10`, `Smash Stun = 0.65`.

Tâm nhận 42 HP và lực đẩy 6 m/s ban đầu; vành ngoài không mất máu nhưng nhận lực đẩy 10 m/s. Cả hai bị khóa đi/nhảy/bắn/tương tác trong 0,65 s. Nhìn camera vẫn hoạt động. Lực đẩy giảm dần và đi qua `CharacterController.Move`, không dùng Rigidbody.AddForce trên nhân vật hiện tại. Tường chặn đường sóng kiểm tra trước khi áp dụng hiệu ứng; không trúng qua vách. Khoảng cách phân vùng đo theo chân nhân vật, cho phép nhảy thấp nhưng bỏ qua mục tiêu lệch độ cao hơn 2,5 m.

`wallStun` và `dashDamage` cũ vẫn giữ serialized để tương thích, được ẩn trong Inspector và không còn được chiêu này sử dụng.

## Event và mã nguồn

- `CreatureRig.cs` / `CreatureRigBoss.cs`: pose lấy đà, vung tay, IK tay/chân, secondary motion và recovery.
- `ForestEnemy.cs` / `ForestEnemySmash.cs`: chọn chiêu, khóa mục tiêu, di chuyển có va chạm, xử lý contact.
- `OnGroundSmashImpact()`: receiver công khai. Kiểm tra state, HP, pause, phase và cờ đã impact; chỉ xử lý một lần mỗi chiêu.
- `Physics.OverlapSphere`: tìm collider người chơi, gộp collider trùng, phân tâm/vành và kiểm tra vật cản. Bao gồm layer Ignore Raycast vì CharacterController của project nằm trên layer này.
- `Survivor.cs`: knockback, khóa input ngắn và camera shake giảm dần trong 0,7 s, suy giảm theo khoảng cách đến chấn tâm (tối đa 16 m).

**Rig hiện tại là procedural:** model nguồn không có clip Animation. Đồng hồ combat lấy mẫu pose đúng pha tiếp đất rồi gọi receiver trên, không phải một Animation Event đã gắn vào clip nhập sẵn. Khi có clip riêng, gắn event `OnGroundSmashImpact` ở frame cổ tay chạm đất; `CreatureRig` có relay về `ForestEnemy`. Cần đồng bộ state/phase của AI với clip; cờ một lần ngăn event trùng gây damage kép.

## VFX và ánh sáng

Prefab `Assets/Resources/BossSmash/GroundImpact.prefab` tự được load khi đấm:

- Mesh vòng 96 đoạn, bám cao độ địa hình, mở rộng và mờ trong 0,68 s.
- 110 hạt bụi nâu tỏa ngang; 56 mảnh đá xoay, chịu trọng lực và nảy nhẹ; 64 tia lửa nhỏ.
- Point Light chớp cam có bóng, tắt trong 0,3 s; âm va chạm tổng hợp có lớp trầm và tiếng vỡ ngắn.
- Tự thu hồi sau 2,8 s; menu/túi đồ dừng đồng thời hạt, âm và thời gian hiệu ứng.
- Shader `WendigoLava` giữ albedo/normal map, tăng emission ở họa tiết cam và lóe đỏ vùng đầu; light nhỏ trên ngực/đầu hắt sáng lên cơ thể. Không làm toàn bộ lông/xương phát sáng.

Aura `FistCharge.prefab` trên cả hai tay: lửa cuộn, tia lửa hội tụ, đèn cam, âm trầm tăng dần. Khi bay scale 2,5 lần, tăng emission và độ sáng; dừng khi chạm đất/ngắt chiêu. Particle dùng Hierarchy Scaling.

`BossGroundCrack` tạo decal mesh phân nhánh bám địa hình cho Built-in. Chỉ sinh sau impact, tồn tại 12 s, nguội dần và mờ trong 3 s cuối. Pause dừng tuổi decal; tối đa 6 decal, không collider. Vòng đời độc lập với VFX nổ 2,8 s.

Dựng lại prefab/material/mesh bằng **Forest Survival → Wendigo → Build Ground Smash VFX**. Cần có các texture procedural của Fireball trong repo. Không phải dựng lại mỗi lần Play.

## Xem và kiểm thử

**Scene chơi thử riêng:** mở `Assets/Scenes/BossNaiPractice.unity` rồi Play. Vào thẳng trận một boss, có AK74U/240 viên đạn dự trữ, không cần chờ ba wave. Mặc định bất tử nhưng vẫn có knockback/stun và camera shake. `H`: ẩn/hiện tên và thanh máu boss (mặc định ẩn trong phòng tập, game chính vẫn hiện); `F6`: đặt boss cách người chơi 8 m và gọi đấm đất; `F7`: gọi hai cầu lửa; `F8`: bật/tắt AI tự động; `G`: bật/tắt bất tử; `L`: bật/tắt đèn bổ sung để xem animation; `F5`: tải lại lượt thử. WASD/Shift, chuột, R, V và Esc dùng như game chính. Khi AI tắt, F6/F7 vẫn chạy trọn một chiêu rồi dừng. File `Assets/Settings/BossNaiPractice.asset` là bản sao độc lập để chỉnh các thông số thử nghiệm. Scene lab chưa thêm vào Build Settings.

1. **Forest Survival → Preview Creature Animations → BossNai → Smash**: xem toàn chuỗi pose tại chỗ, xoay camera, giảm tốc để kiểm tra. Phần lao di chuyển thật do AI xử lý trong game.
2. ForestPrototype → Play mới → **Validate Creatures → Combat (Play Mode)**: kiểm thử cả roster, fireball và 81 kiểm tra smash (tâm/rìa/ngoài, tường, pause, event một lần, bàn tay tiếp đất).
3. Play mới → **Wendigo → Validate Smash Live (Fresh Play Mode)**: chạy một cú đấm trong ánh sáng đêm, kiểm tra hạt, damage, di chuyển CharacterController, stun tự hết và VFX thu hồi. Log/ảnh tại `Logs/Wendigo` (Git bỏ qua). Stop/Play lại sau QA.
4. **Validate Night 1 → Flow to Boss**, rồi **Boss and Victory**: kiểm tra tuyến 18 quái + 1 boss và bình minh.

Rig boss đã tăng từ 18 lên 58 xương: bụng, thắt lưng, ngực/ngực trên, vai/bả vai, cơ vai, khuỷu tay, cổ tay, hông, đầu gối, bắp chân/cổ chân, twist tay/đùi, hai khớp móng mỗi bàn, ngón chân, gạc và sọ treo. Thân chia góc xoay qua năm khớp, chân dùng IK. Smash dùng xoay tay trực tiếp giống cầu lửa; bỏ skin weight các xương phụ tay (twist, deltoid, elbow volume, wrist roll, nhóm móng). Các slot Transform cũ giữ để tương thích thứ tự xương. Dựng lại riêng boss bằng **Wendigo → Rebuild Boss Rig and Skin**. Giới hạn: móng co theo nhóm và blendshape ClenchFists, chưa có xương riêng từng ngón; sọ/gạc là các vùng của mesh nguồn, chưa có dây treo mô phỏng vật lý riêng. Âm vẫn là âm tổng hợp. Cần chơi tay để chốt cân bằng/độ rung và benchmark trên máy team; chưa có Windows build mới từ thay đổi này.

Kết quả live trước lần căn lại khớp tay/hông (16/10/2026): `WENDIGO_SMASH_LIVE_PASS impactAt=3.152 apex=3.283 events=1 hp=58 stun=0.65 handGap=0.000 dust=110 debris=56 recovered=True displacement=0.588 stunEnded=True`. Qua 88 kiểm tra combat và 77 kiểm tra smash, gồm hai tay trên đầu, góc khuỷu trong phạm vi tự nhiên, contact, tâm/rìa/ngoài, pause trên không, tường, frame dài, ngắt chiêu và event một lần. Live probe xác nhận decal còn lại sau khi bụi/đá đã thu hồi.

Smash một tay cũ đã được thay bằng chuỗi hai tay. Dùng **Wendigo → Capture Slam Poses (Practice Play Mode)** để xuất pose tại `Logs/Wendigo/TwinSmash` (Stop/Play lại sau chụp). Ảnh pose được bake trước khi render; live probe kiểm tra chuyển động và va chạm thực. Mesh tĩnh nguồn vẫn có hạn chế biến dạng ở các tư thế gập sâu; đây chưa phải rig/skin được artist chỉnh thủ công từng vùng.

Cập nhật đơn giản hóa tay: lấy đà với hai tay phía sau, chỉ nâng tay giống chiêu cầu lửa sau khi bật khỏi đất rồi đập xuống, bỏ IK ép khuỷu và biến dạng xoắn/corrective cẳng tay. Không dang rộng chân khi đáp. Phòng tập dùng H để bật/tắt tên và thanh máu boss, mặc định ẩn; không ảnh hưởng HUD trận chính.


## Animation Lab — căn cổ tay và hông (16/10/2026)

Mở `Assets/Scenes/BossAnimationLab.unity`, bấm Play; hoặc menu **Forest Survival → Wendigo → Open Animation Lab**. Đây là phòng nền trơn, không có AI, người chơi, thanh máu hay tên boss che hình.

- **Play/Pause**, **Restart**, thanh thời gian: chạy hoặc tua tới từng thời điểm.
- **Lay da / Tren khong / Dap dat**: giữ đúng pha để xem pose.
- **Toc do**: 0,05–1,5x; **Truoc / Ben / Sau**, thanh xoay, độ cao camera và zoom.
- **Khung xuong**: xem các khớp chính; **Aura**: bật/tắt hiệu ứng để kiểm tra form tay rõ ràng.
- Lab dùng cùng `CreatureRig` và `FirstNight.asset` với game; không mô phỏng AI, sát thương, di chuyển ngang hay camera shake. Dùng BossNaiPractice để thử chiến đấu đầy đủ.

Lần sửa này căn lại vai, khuỷu, cổ tay, hông và gối theo model nguồn; giữ 58 slot tương thích, không thêm xương tay. Góc gập lưng phân qua các khớp bụng/thắt lưng/ngực; skin ở thân chỉ pha giữa các khớp liền kề. Vạt da giữa hông theo pelvis, tránh đường giữa bị kéo bởi hai đùi khác nhau. Cổ tay ở contact hướng theo cẳng tay, giữ cổ tay cao hơn sàn để dành chỗ cho nắm tay. Hai chân giữ nguyên độ rộng và chuyển về dưới hông trước lúc chạm đất.

Kiểm tra sau sửa: `WENDIGO_SMASH_PASS checks=77`, `CREATURE_COMBAT_PASS checks=88`. `Validate Animation Lab (Play Mode)` lấy 241 mẫu toàn chu kỳ: đầu gối thấp nhất 0,821 m trên sàn lab, sai lệch trục bàn tay/cẳng tay tối đa 0,028 độ ở contact, bước nhảy vị trí chân tại chuyển pha tiếp đất 0,001 m. Đã xem ảnh trước/bên/sau và Game view. Đây là kiểm tra rig và gameplay; chất lượng diễn hoạt vẫn cần người chơi duyệt trực tiếp, model procedural chưa tương đương rig/clip được animate thủ công.

Lượt live sau căn rig: `WENDIGO_SMASH_LIVE_PASS impactAt=3.153 apex=3.283 events=1 hp=58 stun=0.65 handGap=0.000 dust=110 debris=56 recovered=True displacement=0.584 stunEnded=True frames=631`.


## Chỉnh nhịp đạp / duỗi chân (17/10/2026)

Giữ nguyên tư thế lấy đà trước 88% pha chuẩn bị. 12% cuối chuyển thành động tác đạp: nâng hông và duỗi đồng thời hai chân. Trong toàn bộ pha bay, chân giữ gần duỗi thẳng; bỏ mục tiêu co bàn chân về hông và bỏ ghim tay vào mặt phẳng tiếp đất khi còn trên không.

Chỉ sau khi chân đáp đất, thân và gối mới gập chịu lực trong 0,13 s. `SmashLandingPhase = 0.26`, `SmashContactPhase = 0.46`; với `Smash Strike Time = 0.65`, khoảng chịu lực là `(0.46 - 0.26) × 0.65`. Event sát thương, shockwave và bụi/đá vẫn phát cùng khoảnh khắc hai nắm tay đập xuống. Lab và cửa sổ preview dùng cùng timeline này. Nút **Dap dat** tua tới đúng lúc nắm tay chạm đất.

Đã qua `WENDIGO_SMASH_PASS checks=81` và `CREATURE_COMBAT_PASS checks=88`, gồm kiểm tra không có sát thương lúc chân vừa chạm đất, rồi phát đúng một event khi hoàn tất cú đập.

Xác nhận 17/10/2026: `BOSS_ANIMATION_LAB_PASS samples=241 minKnee=0.821 wristAngle=0.028 landingFootJump=0.001 minAirKneeAngle=172.7`. Lượt live: `WENDIGO_SMASH_LIVE_PASS impactAt=3.292 apex=3.283 events=1 hp=58 stun=0.65 handGap=0.000 dust=110 debris=56 recovered=True displacement=0.569 stunEnded=True frames=672`. Ảnh kiểm tra sáu pha ở `Logs/Wendigo/AnimationLab/push-*.png` (Git bỏ qua).
