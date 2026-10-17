# Quái Đêm 1 — cập nhật 16/10/2026

Yêu cầu hiện tại của chủ dự án thay thế roster tạm trong GDD: Soi và ThayMa2 là quái thường, BossNai là boss đêm đầu.

## Asset và animation

| Quái | Mesh nguồn | Texture nguồn | Chiều cao | Tam giác LOD0 / LOD1 |
| --- | --- | --- | --- | --- |
| Soi | `Assets/Art/Monsters/Models/soi.fbx` | `C:/Users/TUF/Downloads/soi.glb` | 1,45 m | 137.138 / 36.245 |
| ThayMa2 | `Assets/Art/Monsters/Models/thayma2.fbx` | `E:/ProjectCNM_Model/thosan.glb` | 2,15 m | 72.656 / 19.950 |
| BossNai | `Assets/Art/Monsters/Models/ImageToStl.com_bossnai.fbx` | `E:/ProjectCNM_Model/bossnai.glb` | 5,6 m trong game (mesh gốc 3,5 m), gồm gạc | 64.976 / 18.536 |

Ba bản gốc đều không có rig, skin hoặc clip animation. Mesh nguồn khoảng 1,5 triệu tam giác/con. `CreatureAssetBuilder` chuẩn hóa tỉ lệ, giảm mesh có giữ seam UV, tạo rig 18 xương cho quái thường, 58 xương cho boss và skin weight theo vùng cơ thể. Mesh/vật liệu/prefab đã lưu trong `Assets/Resources/Creatures`; màu và normal map đã được trích từ GLB, không cần các đường dẫn cá nhân để chạy game hoặc dựng lại prefab. Texture nhập ở 2K.

`CreatureRig` tạo chuyển động trực tiếp trên xương: thở, gait theo vận tốc thực, lấy đà/ra đòn/thu đòn, giật khi trúng đạn, tích năng lượng và ngã chết. Đây là animation dựng bằng code cho model tĩnh; không phải clip mocap hay Humanoid retarget. Hàm `Sample` dùng chung pha với combat. Lưỡi hái gắn với từng bàn tay; hàm dưới sói có xương riêng. Chân có chỉnh theo cao độ đất khi chạm thấp hơn mặt đất. Chuyển động chết là động tác ngã, không phải ragdoll Rigidbody toàn thân.

Xem pose và chuyển động trong Unity bằng **Forest Survival → Preview Creature Animations**. Có chọn quái, chuyển động, tốc độ phát và góc camera. Ranged chỉ dùng cho BossNai. Dựng lại prefab bằng **Rebuild Night 1 Creatures** hoặc **Rebuild Monsters**.

## Combat

| Loại | HP | Tốc độ chạy/đi | Đòn |
| --- | --- | --- | --- |
| Soi | 75 | 4,8 m/s | Lấy đà, chồm và cạp 10 HP; chu kỳ đánh 0,95 giây, hồi 0,55 giây |
| ThayMa2 | 75 | 1,8 m/s | Luân phiên hai lưỡi hái, chém 12 HP; chu kỳ 1,4 giây, hồi 0,65 giây |
| BossNai | 3000 | 2,4 m/s | Quật hai tay 24 HP, mỗi cầu lửa 18 HP, tâm đấm đất 42 HP |

- Tầm bắt đầu đánh được kiểm tra theo pose thật: sói 1,8 m, ThayMa2 1,5 m, BossNai 2,56 m. Quái không mất dấu người chơi khi một đồng đội đứng phía trước.
- Sói và ThayMa2 luân phiên trong ba đợt 4/6/8, tối đa 8 con sống. Boss chỉ xuất hiện sau đợt cuối. Các prefab/controller cũ trong `Resources/Monsters` đã gỡ; source art cũ chưa dùng vẫn còn trong `Art`.
- Cửa sổ gây damage là 40–68% động tác. Kiểm tra đoạn quét ở mõm, bàn tay/lưỡi hái với capsule người chơi; chia nhỏ pose khi frame dài. Một đòn chỉ có một lần damage và luôn kiểm tra vật cản. Hướng đánh khóa sau 25% đầu động tác.
- Cập nhật 15/10/2026: chiêu tia gạc được thay bằng hai cầu lửa. Boss giơ hai tay, cầu bám bàn tay và lớn dần trong 2 giây; sau đó ném cùng lúc. Kích thước cầu nhân 1,8 so với phiên bản trước (scale đầy 2,07). Lõi xoay độc lập trên ba trục, không đổi quỹ đạo. Khóa mục tiêu khoảng 0,3 giây trước lúc ném; tốc độ 9 m/s, hồi 6 giây. Sphere sweep chặn nhà/cây; cầu đang tích hoặc đang bay đều hủy khi boss chết. Không vạch/vòng trên đất, không chữ nhắc né; người chơi đọc động tác và ánh sáng từ hai cầu.
- Đấm đất thay húc: lấy đà 2,05 giây, ghì hông, chân trước/sau và xoắn thân, tay phải kéo ra sau. Đạp chân sau, bay theo cung trọng lực (22 m/s², đỉnh khoảng 3,3 m), giơ tay trên đầu ở đỉnh nhảy rồi bổ xuống phía trước, dang hai chân trụ rộng lúc đáp; không damage bằng thân. Tâm 1,5 m gây 42 HP, vành tới 3,8 m đẩy văng/choáng 0,65 s. Va tường thì dừng và đấm phía trước vật cản; không còn cơ chế húc tường tự choáng. Recovery 1,4 s, hồi chiêu 7 s. Sóng, bụi/đá và rung mạnh chỉ xuất hiện lúc tiếp đất. Chi tiết: [WENDIGO_SMASH_GUIDE.md](WENDIGO_SMASH_GUIDE.md).
- Quái trúng đạn: nháy màu, giật thân/đầu, lùi có kiểm tra va chạm. Quái thường có thể bị ngắt lúc lấy đà; boss giữ động tác đã báo trước. Chết tắt collider, ghi kill đúng một lần, ngã rồi thu hồi xác sau 6 giây mô phỏng.
- Người chơi trúng đòn: CharacterController xử lý lực đẩy, camera rung nhẹ và viền đỏ. Khoảng bảo vệ 0,25 giây tránh nhiều projectile đồng thời rút máu chồng.
- Túi đồ, menu và mất focus dừng AI/đòn đánh/projectile. Các timer animation dùng thời gian mô phỏng.

Chỉnh cân bằng trong `Assets/Resources/FirstNight.asset`. Tên trường `zombie*` và `hunter*` giữ lại để không mất dữ liệu serialized; chúng lần lượt chỉ ThayMa2 và BossNai.

## Kiểm tra

- Unity 6000.0.63f1 biên dịch thành công.
- **88 kiểm tra combat + 52 kiểm tra đấm đất (16/10)**: prefab, texture, LOD, rig, lấy đà không gây damage, đúng một lần contact, né ngang, không đánh qua tường, chuyển động không xuyên tường, dừng khi mở túi, tầm đánh AI đúng ở cả hai tay, đồng đội không che tầm nhìn, hai cầu tích 2 giây, pose giơ tay, nhả một lần, sweep frame dài, không telegraph dưới đất, hủy cầu khi chết/ngắt, tâm/rìa/ngoài vùng đấm, tường chắn sóng, event một lần, tay chạm đất, ngã chết và tắt collider.
- **222 kiểm tra luồng đêm (15/10)** trên tuyến đánh boss: spawn có đường đi, đủ ba đợt/18 quái, giới hạn số sống, tiếp tế căn nhà, một boss, không thắng bằng đồng hồ, boss chết chuyển bình minh và hoàn thành với 19 kills. Số mục cập nhật theo bản main đã khôi phục đường thắng bằng chìa riêng.
- Chạy kiểm tra combat: Play lượt mới → **Forest Survival → Validate Creatures → Combat (Play Mode)**. Luồng đêm: **Validate Night 1 → Flow to Boss**, sau đó **Boss and Victory**. Dừng/Play lại sau kiểm thử luồng để chơi bình thường.
- Kết quả lịch sử trước khi thay chiêu, ngày 13/10: hơn 1.000 frame, 14 giây mô phỏng. Sói và ThayMa2 đều qua Detect → Chase → Attack → Recover; BossNai qua Ranged, DashWarning, Dash, Stunned và Attack. Tổng damage vào mục tiêu thử đứng yên là 116 HP. Console không có lỗi/cảnh báo. Đây là smoke test AI, không phải benchmark FPS.
- Ảnh kiểm tra pose, log và ảnh trong rừng nằm ở `Logs/Creatures` (Git bỏ qua thư mục này).

Cần playtest bằng tay để tinh chỉnh độ khó, cảm giác lực đẩy và chất lượng chạy trên máy team. Chưa có benchmark FPS hoặc bản Windows build mới. Âm quái hiện vẫn là âm tổng hợp tạm; rig/skin có thể chỉnh tiếp nếu có bản rig chuyên dụng sau này.

- Live probe chiêu đấm đất ngày 16/10: impact khoảng 3,16 s, đỉnh nhảy 3,28 m, đúng một event, HP 100 → 58, 110 hạt bụi và 56 mảnh đá, nắm tay cách điểm tiếp xúc mục tiêu dưới 0,01 m. Kiểm tra CharacterController thực ghi nhận đẩy khoảng 0,57 m và stun tự hết. Screenshot/log tại `Logs/Wendigo`; không phải benchmark hoặc lượt chơi tay hoàn chỉnh.

Boss: các xương bổ sung đã được kiểm tra có vertex weight ở cả hai LOD. Chuyển động thân chia qua bụng/thắt lưng/spine/ngực/ngực trên; IK chân giữ thế rộng, IK tay chuyển dần sang tiếp đất lúc đang hạ xuống. Móng co theo hai khớp mỗi bàn tay; chưa có xương riêng từng ngón. Leap có sweep capsule theo bước tối đa 0,02 s, ngắt/chết trả quyền vị trí về NavMesh; không gây sát thương bằng thân lúc bay.

Bản rig 58 xương bổ sung bả vai, cơ vai, khuỷu tay, cổ tay, hông, đầu gối, bắp chân, cổ chân và eo. Các xương phụ tay đã bỏ skin weight; tay chỉ dùng bắp tay, cẳng tay và bàn tay ở cả hai LOD. Các xương chỉnh thể tích khuỷu/gối được cập nhật sau IK để theo đúng góc khớp đã giải.

Smash mới dùng hai nắm đấm cùng lúc, khuỷu gập tự nhiên khi tiếp đất, chân giữ độ rộng bình thường, aura hai tay 2,5 lần trên không và decal nứt đất 12 s. Rig có blendshape ClenchFists; sửa vị trí khớp hông và chuyển tiếp skin weight. Bản này qua 88 kiểm tra combat, 71 kiểm tra smash và live probe. Mesh nguồn chưa có topology chuyên cho animation nên vẫn có giới hạn khi gập sâu.

Cập nhật đơn giản hóa tay: lấy đà với hai tay phía sau, chỉ nâng tay giống chiêu cầu lửa sau khi bật khỏi đất rồi đập xuống, bỏ IK ép khuỷu và biến dạng xoắn/corrective cẳng tay. Không dang rộng chân khi đáp. Phòng tập dùng H để bật/tắt tên và thanh máu boss, mặc định ẩn; không ảnh hưởng HUD trận chính.
