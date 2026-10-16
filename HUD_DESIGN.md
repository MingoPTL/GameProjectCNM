# Bloodwood HUD — 16/10/2026

HUD lấy cảm hứng từ vị trí chỉ số, khung trang bị và thanh máu boss trong ảnh Elden Ring do chủ dự án cung cấp. Không sử dụng ảnh hoặc asset từ Elden Ring. Màu sắc và font thống nhất với menu Bloodwood hiện có: nền than tối trong suốt, chữ ngà, viền đồng xỉn, đỏ máu và vàng hổ phách. Biểu tượng gạc, súng, túi hồi máu, đạn và pin được vẽ bằng code, không có asset tải thêm.

- Góc trái trên: biểu tượng gạc, thanh sinh lực và giá trị HP, thanh thể lực xanh rêu và trạng thái kiệt sức, thanh năng lượng đèn và trạng thái bật/tắt.
- Góc trái dưới: ô súng đang chọn, số đạn trong băng / đạn dự trữ, trạng thái nạp đạn, túi hồi máu [Q], pin dự phòng [B], phím chọn/cất súng [1]/[2].
- Góc phải trên: minimap 50 m với bảng màu trầm, hướng bắc, đồ tiếp tế và dấu quái/boss. Nhân vật dùng chấm tròn màu ngà có viền tối, kèm một đầu nhọn nhỏ chỉ hướng mặt; đầu nhọn xoay theo hướng thân nhân vật, không xoay theo camera orbit TPS. Dấu nhân vật nằm trên các dấu khác để luôn đọc được vị trí và hướng. Biểu tượng căn nhà luôn hiển thị; khi nhà ra ngoài bản đồ, dấu bám mép kèm mũi tên chỉ về nhà. Chú thích trên bản đồ hiện khoảng cách ngang tới nhà. Mục tiêu và gợi ý căn nhà đặt bên dưới.
- Giữa phía trên: đêm, giai đoạn, đồng hồ ban ngày hoặc đợt hiện tại và số quái đang sống. Banner chuyển giai đoạn chỉ xuất hiện tạm thời.
- Giữa phía dưới: thông báo nhặt đồ; thấp hơn là thanh máu boss và cảnh báo chiêu. Các vùng này nằm ngoài cụm trang bị.
- Góc phải dưới: phím túi đồ, tạm dừng, góc nhìn và cúi.
- Túi đồ: giữ 12 ô, kéo thả, gộp/tách chồng, dùng và bỏ đồ; dùng cùng font, viền và màu của HUD. Hướng dẫn hồi máu được sửa thành Q, khớp điều khiển thực tế.

HUD giữ hệ tọa độ thiết kế tối thiểu 1280 × 720 và tỉ lệ đồng nhất. Góc trái/phải bám mép màn hình, boss và thông báo bám giữa, phù hợp 16:9, 16:10, 4:3 và ultrawide.

## Thể lực (stamina)

Thông số mặc định trong `PlayerStamina`: 100 tối đa; chạy hao 18/giây; nhảy hao 20; AK hao 4/phát, súng lục hao 7/phát. Dừng tiêu hao 1,1 giây thì hồi 26/giây. Cạn hẳn chuyển sang kiệt sức, khóa chạy/nhảy/bắn tới khi hồi được 25 (khoảng 2,1 giây kể từ khi cạn). Đứng giữ Shift hoặc giữ nút bắn trong lúc kiệt sức không làm trì hoãn hồi phục. Không đủ chi phí nhảy/bắn thì từ chối hành động mà không trừ thể lực, đạn hoặc tạo tiếng súng.

Đi bộ, ngắm, nhặt/dùng đồ và nạp đạn vẫn dùng được khi kiệt sức. Đứng yên giữ Shift không hao thể lực. Menu, túi đồ, mất focus và màn kết quả dừng đồng hồ hồi; chơi lại tạo thể lực đầy. Cân bằng có thể chỉnh qua trường `stamina` trên component `Survivor`.

## File

- `Assets/Scripts/SurvivalHud.cs`: bố cục, thông tin gameplay, túi đồ và nhãn tương tác.
- `Assets/Scripts/BloodwoodUI.cs`: bảng màu, khung, thanh chỉ số, icon vẽ bằng code.
- `Assets/Scripts/SurvivalMap.cs`: minimap cùng tông màu.
- `Assets/Scripts/PlayerStamina.cs` và `Survivor.cs`: thể lực và kiểm tra chi phí chạy, nhảy, bắn trước khi thực hiện hành động.
- `Assets/Editor/PlayerSystemsValidation.cs`: kiểm tra thể lực và hướng dấu nhà, có thể chạy qua **Forest Survival → Validate Player → Stamina and Home Marker** ngoài Play Mode.
- `Assets/Scripts/GameMenu.cs`: viền nút và màu nền phụ đồng bộ; giữ ảnh nền và bố cục menu chính.

## Xác minh

Biên dịch toàn bộ script runtime và Editor thành công bằng Roslyn đi kèm Unity 6000.0.63f1, dùng response file và reference assemblies của project. Kết quả kiểm tra lưu trong `Logs/HudQA` (Git bỏ qua). Đây là kiểm tra biên dịch C#, chưa xác nhận import/Play Mode hay hình hiển thị trong Unity.

Kiểm tra logic thể lực và tọa độ dấu nhà cũng chạy thành công bằng runner C# độc lập: chi phí từng hành động, khóa khi cạn, hồi theo phần thời gian còn lại của frame sau cooldown, giữ phím không chặn hồi, reset lượt mới, chạy ở bước thời gian 30/120 FPS; dấu nhà trong tầm và ngoài tầm theo tám hướng, giữ đúng hướng khi minimap dịch tâm ở biên rừng. Đây không thay thế kiểm thử input, vật lý hoặc hình hiển thị trong Play Mode.

Unity batch mode không khởi động hoàn chỉnh do không kết nối được licensing client trong môi trường tự động. Công cụ computer-use không được phê duyệt để mở Unity. Chưa chụp được Game view, chưa kiểm tra chuột/bàn phím hoặc bố cục bằng mắt trong Unity ở lượt chỉnh này. Khi mở được Unity, kiểm tra ban ngày, combat/boss, nạp/hết đạn, túi đầy/rỗng và kéo thả ở các tỉ lệ màn hình.
