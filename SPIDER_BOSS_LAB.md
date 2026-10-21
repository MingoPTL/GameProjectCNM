# Boss nhện — sáu chân, cầu độc và arena

Ngày cập nhật: 19/10/2026. Có prefab chiến đấu và arena dùng nhân vật, vũ khí, NavMesh, hệ máu của game. Boss nhện chưa được xếp vào tiến trình Đêm 2; Đêm 1 vẫn dùng BossNai.

## Chơi arena

Mở `Assets/Scenes/SpiderBossArena.unity` → Play, hoặc **Forest Survival → Spider Boss → Open Combat Arena**. Arena dùng cùng rừng của BossNaiPractice, tự cấp AKM/Beretta/dao, đạn và đồ hồi máu.

- WASD/Shift di chuyển/chạy; chuột ngắm/bắn; R nạp; V đổi FPS/TPS.
- F6 đánh gần; F7 tụ/bắn cầu độc; F8 bật/tắt AI tự động; F5 chơi lại.
- G bật/tắt bất tử luyện tập, mặc định bật: vẫn thấy mất HP nhưng không xuống dưới 1. H bật/tắt thanh máu boss, mặc định ẩn.
- Boss 1800 HP, di chuyển 2.8 m/s, đánh gần 24 damage. Mỗi cú chỉ tính một lần trúng, hỗ trợ đỡ dao qua hệ combat của nhân vật.
- Cầu độc tụ tại miệng 2 giây. Boss theo hướng người chơi trong 75% đầu, sau đó chốt hướng; có thể né ngang. Đạn 16.2 m/s, 18 damage, vũng acid 6 giây / 4 damage mỗi 0.5 giây. Cooldown 6 giây sau khi phóng. Không vẽ đường cảnh báo.
- Trúng cầu: knockback 6 m/s theo hướng bay, giảm dần bằng CharacterController (có chặn tường), rung camera và viền đỏ nhẹ. Trúng DoT: model + viền màn hình nháy xanh 0.32 giây, tối đa một nhịp mỗi giây; không thêm knockback ở mỗi tick. Màu gốc được trả lại, không sửa shared material.
- Tạm dừng/menu/túi đồ dừng AI, charge, đạn và DoT. Hạ boss hủy quả đang tụ, tắt hitbox; đạn đã phóng/vũng đang tồn tại tiếp tục theo thời hạn của chúng.

Prefab sử dụng: `Assets/Resources/SpiderBoss/BossNhenCombat.prefab`, tham chiếu trực tiếp `ToxicBall.prefab` đã duyệt (dây leo 100°/s, lõi tăng 40% và sáng 20%, acid đục 50%, khúc xạ 0.0156).

## Mở lab

- Scene: `Assets/Scenes/SpiderBossLab.unity` → Play.
- Menu: **Forest Survival → Spider Boss → Open Animation Lab**.
- Chọn Nghỉ, Đi bộ, Chạy, Xoay, Đánh thường hoặc Trúng đòn.
- Play/Pause, Restart và thanh timeline dùng để xem từng tư thế. Có tốc độ 0,05–1,5×, camera trước/bên/sau, độ cao, zoom và hiện xương.
- Đánh thường: chọn chân trước trái hoặc phải. Boss nhấc chân lấy đà, quét xuống phía trước rồi thu chân về. Một vòng 1,9 giây, vùng tiếp xúc hoạt động từ 43% đến 58% chu kỳ.
- Bia thử có 100 HP, mỗi cú gây 20 damage; bấm Reset bia để thử tiếp. Bia đỏ nhanh khi trúng. Tua timeline không gây damage.

## Rig và model

Prefab: `Assets/Resources/SpiderBoss/BossNhen.prefab`. `SpiderBossRig` có 36 transform gồm thân, bụng, đầu/hàm, phần xác người và sáu nhánh chân với khớp gốc/femur/tibia/tip. Xương tip là đầu mút IK/contact, không cần trực tiếp mang trọng số skin.

Model người dùng cung cấp là mesh tĩnh, không có skin hoặc clip. Bản sáu chân giữ bốn chân chính, sao chép cặp chân bên để thay hai nhánh sau chưa hoàn chỉnh. Cặp mới xoay lùi 25° và dịch về sau 0.65 m, giữ UV/texture, remap skin sang khớp RearL/RearR. Cả sáu chân có chuỗi bốn khớp và IK tiếp đất. `SpiderSixLegMesh` dựng lại từ dữ liệu nguồn nên chạy Build nhiều lần không nhân thêm chân.

Hai nhóm bước lệch pha, thời gian trụ chiếm 65% mỗi bước. Arena dùng NavMesh di chuyển và tốc độ thực để chạy nhịp bước; IK theo mặt phẳng gốc thân, chưa có dò từng chân trên dốc. Chuyển động thân, bụng, đầu và phần xác người có độ trễ nhẹ. Có thêm pose tụ độc, phun và gục. Trọng số được làm mềm theo cạnh mesh, không trộn xuyên qua khoảng trống giữa các chân.

Model cao chuẩn 4 m. Bản nguồn: 1.493.598 tam giác. Bản sáu chân LOD0: 177.699 vertex / 257.533 tam giác; LOD1: 56.567 vertex / 65.784 tam giác. Texture albedo/normal gốc, emission mask tách từ màu xanh của albedo; shader organic hai mặt giữ các tấm dây leo mỏng trong GLB gốc. Texture import giới hạn 2048 px, bản ảnh nguồn 4096 px vẫn được giữ.

`SpiderBossLab` điều khiển preview và bia. `SpiderBossCombat` điều khiển AI/health/skill thật; melee quét đầu chân qua capsule người chơi, kiểm tra vật cản và chặn hit lặp. Súng/dao gọi `IDamageable` trên cùng health owner, bao gồm các hitbox đầu gối.

## Tái tạo asset

1. Python cần `numpy` và `Pillow`.
2. Từ thư mục project chạy `python Tools/SpiderBoss/prepare_spider.py "C:/Users/TUF/Downloads/bossnhen.glb"`.
3. Unity: **Forest Survival → Spider Boss → Build Rig and Lab** ở Edit Mode.
4. **Build Combat Prefab and Arena** dựng prefab combat, tham chiếu cầu độc và scene arena. Mở scene khác trước khi rebuild scene đang xem.

Script giải mã GLB, áp transform node của model nguồn, chuẩn hóa trục/kích thước, giảm mesh theo vị trí và UV, tính trọng số và ghi hai mesh trung gian cùng recipe. Mesh trung gian + texture/recipe đã nằm trong project nên người trong team không cần GLB gốc để rebuild trong Unity. File GLB nguyên bản không sao chép vào repo; hash SHA256 nằm trong `Assets/Art/SpiderBoss/Rig.json`.

## Kiểm tra

- Edit Mode: mở lab, **Validate Rig and Capture Poses**. Bản mới quét 909 tư thế, kiểm tra transform hữu hạn, trọng số tổng bằng 1 và cả sáu chân trụ Idle; sai số lớn nhất 0.00188 m. Đã xem hình trước/sau sau khi sửa lỗi cập nhật vertex buffer lúc thay topology. Ảnh ở `Logs/SpiderBoss` (Git bỏ qua).
- Play Mode: **Validate Melee Contact (Play Mode)** kiểm tra hai chu kỳ cho mỗi chân, 100 → 60 HP, không damage khi pause/tua hoặc khi bia ngoài tầm.
- Arena Play Mode: **Validate Arena Combat (Play Mode)** đạt `SPIDER_ARENA_PASS`: charge/pause/release, direct hit 18, DoT 4, rời vũng, né sau aim lock, hai phía melee chỉ trúng một lần, ngoài tầm không trúng, nhận damage vũ khí, chết hủy charge. Test dùng player thật ở khu kiểm tra cách ly rồi trả về vị trí cũ.
- Đã chạy AI trực tiếp trong rừng, ghi nhận 5 lần phóng và 6 lần melee trúng trong lượt quan sát. Chưa làm build standalone hoặc benchmark trên máy khác.

Rig này là bản cơ bản để chỉnh tiếp trong lab. Mesh nguồn có nhiều dây leo và chi tiết dính liền; các tư thế cực hạn mới cần kiểm tra lại skin trước khi đưa vào game.

## Chiêu thứ hai: Mưa Axit — 19/10/2026

F9 trong arena gọi đợt 10 viên phóng từ bụng, có vòng cảnh báo khóa điểm rơi, rơi thẳng và để vũng acid. AI luân phiên với Cầu Độc Gai. Inspector chỉnh qua `BossAcidRain` trên prefab combat; hướng dẫn đầy đủ ở [ACID_RAIN_GUIDE.md](ACID_RAIN_GUIDE.md).

Ngày 21/10/2026 đã biên dịch và chạy lại trong Unity 6000.0.63f1: arena đạt `SPIDER_ARENA_PASS`, mưa axit đạt `ACID_RAIN_PASS`, gồm kiểm tra tích phân knockback ở nhiều timestep. Menu kiểm tra: **Forest Survival → Spider Boss → Validate Acid Rain (Play Mode)**. Chưa thực hiện đánh giá mỹ thuật hoặc benchmark FPS trong lượt merge này.

## Hồi quy khi merge vào main — 21/10/2026

- Cầu độc và viên Mưa Axit hỗ trợ parry bằng dao theo nhịp, hướng đỡ và hiệu ứng của boss nai. Đạn trả về caster gây sát thương gấp ba (54/66 HP mặc định), không tạo pool sau khi phản. Đạn phản không trúng lại người đỡ, vẫn bị tường chặn; Mưa Axit cần hướng mặt về boss lúc viên đạn chạm người. `SpiderParryValidation.Run` đạt `SPIDER_PARRY_PASS` với 54 kiểm tra, đồng thời arena và mưa axit cũ đều đạt lại. Chạy riêng bằng `ForestSurvival.Editor.QuanMergeRegression.RunParryCommandLine` trong Editor có đồ họa.

- Boss chỉ bắt đầu cận chiến khi nhìn thấy người chơi; bị tường che vẫn tiếp tục tìm đường.
- NavMesh riêng cho boss nhện có radius 0.9 m, height 3.85 m, đủ chiều cao capsule tính từ root. Sinh boss, practice spawn và truy đuổi đều dùng đúng agent type. Người chơi vào chỗ trú thấp thì boss tìm điểm trên mặt đất ở bên ngoài; quái cũ dùng bộ lọc Humanoid riêng.
- Minimap dùng `FirstNightDirector.MapEnemies`, gồm boss nhện còn sống và các quái cũ; boss chết thì marker được loại bỏ.
- Suite `ForestSurvival.Editor.QuanMergeRegression.RunCommandLine` đạt `QUAN_MERGE_REGRESSION_PASS`: 14 kiểm tra hình học/cận chiến/map, hai luồng Đêm 1 đạt 227 kiểm tra mỗi luồng, cùng arena và mưa axit. Chạy trong Editor có đồ họa để giữ nguyên điều kiện khóa chuột/pause, không thêm `-batchmode` hoặc `-nographics`.
