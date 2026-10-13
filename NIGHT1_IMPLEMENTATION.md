# Triển khai Đêm 1 — 10/10/2026

> Bản ghi lịch sử. Roster và animation đã thay đổi ngày 11/10/2026; xem [bản triển khai quái hiện tại](CREATURES_IMPLEMENTATION.md).

Đã đọc đầy đủ `Bloodwood_Survival_GDD.docx` và `Bloodwood_Survival_ChatGPT_Prompts.docx`. GDD xác định vòng chơi và quái; tài liệu prompt bổ sung tham số cảnh báo lao 0,8 giây, choáng do va chạm 2 giây, yêu cầu NavMesh và UI boss. Các chỉ dẫn về account, cách trả lời, roadmap bốn tuần trong tài liệu không được coi là lệnh thực thi.

## Trạng thái trước khi sửa

Project đang mở trong Unity 6000.0.63f1, scene ForestPrototype. Đã có rừng thủ tục 320 × 320 m, 1.500 cây, 300 đá, cỏ, nhân vật FPS/TPS, súng/đèn có model, ngắm bắn, túi 12 ô, nhặt/dùng/bỏ vật phẩm, menu/cài đặt, minimap, căn nhà với câu đố giường–chìa–tủ. Rừng được sinh khi Play nên hierarchy ngoài Play chỉ có một đối tượng.

Quái cũ được chọn ngẫu nhiên từ ba model, di chuyển bằng CharacterController và né vật cản cục bộ. Đêm sinh quái liên tục mỗi 9 giây, không có đợt cố định hay boss. Hết đồng hồ hoặc lấy mảnh chìa là thắng. Đây là khác biệt chính so với GDD mới.

## Thay đổi

- `FirstNightDirector`: Day → Waves → Boss → Dawn → Complete, nhánh Defeat khi HP về 0. Ba đợt 4/6/8 quái; nghỉ 8 giây; tối đa 8 quái sống. Chỉ chuyển đợt khi số quái đã sinh đủ và tất cả đã bị hạ. Boss chỉ sinh một lần sau đợt cuối. Thời gian đêm cũ không thể kết thúc combat.
- `FirstNightConfig` và `Resources/FirstNight.asset`: thông số quái, boss, số đợt, spawn, đèn và fog; trường prefab riêng để thay art.
- `ForestNavigation`: dựng NavMesh từ collider thực của rừng/căn nhà khi khởi tạo. Không lấy mesh lá/cỏ. Spawn lấy mẫu trên NavMesh, cần đường hoàn chỉnh tới vị trí người chơi, cách ít nhất 18 m, không nằm ngay trong vùng nhìn thoáng. Gỡ NavMesh khi scene bị hủy để chơi lại không chồng dữ liệu.
- `ForestEnemy`: state machine dùng NavMeshAgent. Quái thường 75 HP, 1,8 m/s, 12 sát thương; nghe tiếng súng và nhớ vị trí vừa thấy. Đòn cận chiến có thời gian chuẩn bị và kiểm tra vật cản lúc gây damage. Model nháy màu khi trúng đạn. Collider cao theo model để bắn vào đầu boss không bị hụt vì collider prototype quá thấp.
- Gã Thợ Săn: 600 HP, 2,4 m/s, đòn nặng 24 sát thương; khóa hướng lao trước cảnh báo 0,8 giây; lao 13 m/s trong tối đa 0,85 giây; 32 sát thương một lần/cú; hồi 7 giây. Capsule sweep và NavMesh raycast chặn vật cản; đâm vật cản gây choáng 2 giây. Vạch đỏ, đổi màu và âm cảnh báo biểu thị cú lao.
- `IDamageable`: súng tìm component nhận sát thương ở đối tượng cha; quái và nhân vật hỗ trợ giao diện này. Tâm ngắm đổi màu khi bắn trúng.
- Phần thưởng nhà gồm đạn, máu và pin, đặt trước nhà một lần. Giữa đợt có tiếp tế; mỗi ba quái bị hạ rơi thêm đạn.
- HUD hiện mục tiêu, số đợt, số quái, thanh máu boss, trạng thái chiêu, banner đêm/bình minh. Minimap chỉ quái đỏ và boss cam. Menu giải thích mục tiêu mới.
- Sương đêm 1 nhẹ hơn prototype; ánh sáng chuyển dần. Đèn giảm sáng/range dưới 20% năng lượng. Thêm nền gió và tiếng quái/cảnh báo tổng hợp nội bộ, không tải asset âm thanh bên ngoài.

## Kiểm thử

Bộ kiểm tra tích hợp nằm ở `Assets/Editor/FirstNightValidation.cs`. Chạy Play một lượt mới, gọi menu **Forest Survival → Validate Night 1 → Flow to Boss**, rồi **Boss and Victory**. Đây là kiểm thử tăng tốc bằng cách điều khiển state/thời gian và gây sát thương qua API; không thay thế một lượt chơi bằng tay từ đầu đến cuối. Kiểm tra Defeat dùng một lượt Play mới. Các hàm test tạm dừng/khóa vài component của lượt hiện tại; dừng Play rồi Play lại trước khi chơi bình thường.

Bản script cuối vượt qua **234 kiểm tra tích hợp** (log `NIGHT1_ALL_PASS checks=234 kills=19`). Console ở lượt kiểm thử cuối không có lỗi hoặc cảnh báo.

Kết quả đã quan sát trong Unity:

- Vòng chơi qua đủ 18 quái và một boss; 36 vị trí spawn tại ba khu vực đều có đường NavMesh hoàn chỉnh và đủ khoảng cách. Không thắng vì hết giờ; phần thưởng nhà không lặp; boss không xuất hiện sớm hoặc nhân đôi.
- Cú lao va tường căn nhà gây choáng, không xuyên tường hoặc gây sát thương qua tường; trên khoảng trống gây đúng một lần 32 HP. Boss chết chuyển bình minh rồi màn kết quả.
- Chạy AI theo frame thực: quái thường đi khoảng 7,4 m, áp sát và gây 12 HP. Mở túi giữ nguyên HP và dừng NavMeshAgent.
- Theo dõi boss trong 9 giây thực: Detect → Chase → DashWarning → Dash → Stunned → Attack → Recover; người chơi nhận tổng 56 HP (32 cú lao + 24 đòn nặng).
- Kiểm tra thua do HP bằng 0; chơi lại từ màn kết quả đặt lại HP, câu đố, số kill và NavMesh.
- Đã xem ảnh menu, HUD ban đêm, boss và màn kết quả. Ảnh QA trong `Logs/Night1QA` (không đưa vào Git).
- Compiler Unity không báo lỗi game. Có một cảnh báo WebSocket của plugin Unity MCP trong quá trình domain reload, không phải lỗi script gameplay.

## Phần còn lại

Chủ dự án đã chọn dùng model hiện có tạm. MycoCrawler đại diện thây ma gỗ, GiantMutant đại diện Gã Thợ Săn; chưa có ngoại hình thây ma bằng gỗ, trang phục thợ săn và vũ khí nặng đúng GDD. Animator hiện dùng Idle/Run/Attack sẵn có; chưa có animation dash/choáng/chết riêng.

Giữ đèn pin và pin dự phòng hiện có; chưa chuyển model sang đèn dầu. Địa hình vẫn là mesh thủ tục hiện có, không đổi toàn bộ sang Unity Terrain. Menu/HUD vẫn dùng IMGUI và tiếng Việt không dấu; không chuyển sang TMP/URP trong phạm vi đêm này.

Âm gió/quái tổng hợp là âm tạm, chưa đánh giá chất lượng bằng nghe trên loa của người dùng. Chưa đo FPS mục tiêu, chưa build Windows và chưa có playtest cân bằng bằng tay trọn lượt. Đêm 2–3 chưa triển khai; màn hoàn thành Đêm 1 không phải màn thắng toàn bộ ba đêm.
