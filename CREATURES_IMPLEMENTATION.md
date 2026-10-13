# Quái Đêm 1 — hoàn thiện 13/10/2026

Yêu cầu hiện tại của chủ dự án thay thế roster tạm trong GDD: Soi và ThayMa2 là quái thường, BossNai là boss đêm đầu.

## Asset và animation

| Quái | Mesh nguồn | Texture nguồn | Chiều cao | Tam giác LOD0 / LOD1 |
| --- | --- | --- | --- | --- |
| Soi | `Assets/Art/Monsters/Models/soi.fbx` | `C:/Users/TUF/Downloads/soi.glb` | 1,45 m | 137.138 / 36.245 |
| ThayMa2 | `Assets/Art/Monsters/Models/thayma2.fbx` | `E:/ProjectCNM_Model/thosan.glb` | 2,15 m | 72.656 / 19.950 |
| BossNai | `Assets/Art/Monsters/Models/ImageToStl.com_bossnai.fbx` | `E:/ProjectCNM_Model/bossnai.glb` | 3,5 m, gồm gạc | 64.976 / 18.536 |

Ba bản gốc đều không có rig, skin hoặc clip animation. Mesh nguồn khoảng 1,5 triệu tam giác/con. `CreatureAssetBuilder` chuẩn hóa tỉ lệ, giảm mesh có giữ seam UV, tạo rig 18 xương và skin weight theo vùng cơ thể. Mesh/vật liệu/prefab đã lưu trong `Assets/Resources/Creatures`; màu và normal map đã được trích từ GLB, không cần các đường dẫn cá nhân để chạy game hoặc dựng lại prefab. Texture nhập ở 2K.

`CreatureRig` tạo chuyển động trực tiếp trên xương: thở, gait theo vận tốc thực, lấy đà/ra đòn/thu đòn, giật khi trúng đạn, tích năng lượng và ngã chết. Đây là animation dựng bằng code cho model tĩnh; không phải clip mocap hay Humanoid retarget. Hàm `Sample` dùng chung pha với combat. Lưỡi hái gắn với từng bàn tay; hàm dưới sói có xương riêng. Chân có chỉnh theo cao độ đất khi chạm thấp hơn mặt đất. Chuyển động chết là động tác ngã, không phải ragdoll Rigidbody toàn thân.

Xem pose và chuyển động trong Unity bằng **Forest Survival → Preview Creature Animations**. Có chọn quái, chuyển động, tốc độ phát và góc camera. Ranged chỉ dùng cho BossNai. Dựng lại prefab bằng **Rebuild Night 1 Creatures** hoặc **Rebuild Monsters**.

## Combat

| Loại | HP | Tốc độ chạy/đi | Đòn |
| --- | --- | --- | --- |
| Soi | 75 | 4,8 m/s | Lấy đà, chồm và cạp 10 HP; chu kỳ đánh 0,95 giây, hồi 0,55 giây |
| ThayMa2 | 75 | 1,8 m/s | Luân phiên hai lưỡi hái, chém 12 HP; chu kỳ 1,4 giây, hồi 0,65 giây |
| BossNai | 600 | 2,4 m/s | Quật hai tay 24 HP, tia gạc 18 HP, húc 32 HP |

- Tầm bắt đầu đánh được kiểm tra theo pose thật: sói 1,8 m, ThayMa2 1,5 m, BossNai 1,8 m. Quái không mất dấu người chơi khi một đồng đội đứng phía trước.
- Sói và ThayMa2 luân phiên trong ba đợt 4/6/8, tối đa 8 con sống. Boss chỉ xuất hiện sau đợt cuối. Các prefab/controller cũ trong `Resources/Monsters` đã gỡ; source art cũ chưa dùng vẫn còn trong `Art`.
- Cửa sổ gây damage là 40–68% động tác. Kiểm tra đoạn quét ở mõm, bàn tay/lưỡi hái với capsule người chơi; chia nhỏ pose khi frame dài. Một đòn chỉ có một lần damage và luôn kiểm tra vật cản. Hướng đánh khóa sau 25% đầu động tác.
- Tia gạc: tích năng lượng 1,1 giây, khóa mục tiêu sau 0,6 giây, bắn ba projectile góc -13/0/+13 độ, tốc độ 9 m/s, hồi 6 giây. Đạn bay thẳng; sphere sweep chặn nhà/cây; biến mất khi boss chết. Dải sáng và ánh cam báo trước.
- Húc: báo trước 1,05 giây (giá trị config 0,8 + 0,25 giây), hướng cố định, tối đa 0,85 giây ở 13 m/s. Capsule sweep cùng NavMesh raycast chặn đường. Đụng vật cản choáng 2 giây; hồi 7 giây.
- Quái trúng đạn: nháy màu, giật thân/đầu, lùi có kiểm tra va chạm. Quái thường có thể bị ngắt lúc lấy đà; boss giữ động tác đã báo trước. Chết tắt collider, ghi kill đúng một lần, ngã rồi thu hồi xác sau 6 giây mô phỏng.
- Người chơi trúng đòn: CharacterController xử lý lực đẩy, camera rung nhẹ và viền đỏ. Khoảng bảo vệ 0,25 giây tránh nhiều projectile đồng thời rút máu chồng.
- Túi đồ, menu và mất focus dừng AI/đòn đánh/projectile. Các timer animation dùng thời gian mô phỏng.

Chỉnh cân bằng trong `Assets/Resources/FirstNight.asset`. Tên trường `zombie*` và `hunter*` giữ lại để không mất dữ liệu serialized; chúng lần lượt chỉ ThayMa2 và BossNai.

## Kiểm tra

- Unity 6000.0.63f1 biên dịch thành công.
- **75 kiểm tra combat**: prefab, texture, LOD, rig, lấy đà không gây damage, đúng một lần contact, né ngang, không đánh qua tường, chuyển động không xuyên tường, dừng khi mở túi, tầm đánh AI đúng ở cả hai tay, đồng đội không che tầm nhìn, đạn bắn có windup, ba tia, sweep frame dài, boss đâm tường choáng, ngã chết và tắt collider.
- **224 kiểm tra luồng đêm**: spawn có đường đi, đủ ba đợt/18 quái, giới hạn số sống, tiếp tế căn nhà, một boss, không thắng bằng đồng hồ, boss chết chuyển bình minh và hoàn thành với 19 kills.
- Chạy kiểm tra combat: Play lượt mới → **Forest Survival → Validate Creatures → Combat (Play Mode)**. Luồng đêm: **Validate Night 1 → Flow to Boss**, sau đó **Boss and Victory**. Dừng/Play lại sau kiểm thử luồng để chơi bình thường.
- Lượt quan sát theo frame thực ngày 13/10: hơn 1.000 frame, 14 giây mô phỏng. Sói và ThayMa2 đều qua Detect → Chase → Attack → Recover; BossNai qua Ranged, DashWarning, Dash, Stunned và Attack. Tổng damage vào mục tiêu thử đứng yên là 116 HP. Console không có lỗi/cảnh báo. Đây là smoke test AI, không phải benchmark FPS.
- Ảnh kiểm tra pose, log và ảnh trong rừng nằm ở `Logs/Creatures` (Git bỏ qua thư mục này).

Cần playtest bằng tay để tinh chỉnh độ khó, cảm giác lực đẩy và chất lượng chạy trên máy team. Chưa có benchmark FPS hoặc bản Windows build mới. Âm quái hiện vẫn là âm tổng hợp tạm; rig/skin có thể chỉnh tiếp nếu có bản rig chuyên dụng sau này.
