MỞ FILE HTML ĐỂ HỌC

# Code vật lý của 4 skill — Bloodwood Survival

Bản học đối chiếu trực tiếp source ngày 26/10/2026. Đây là code dự án có chú thích, không phải 4 script độc lập có thể dán vào project trống. Không thay đổi Assets hoặc gameplay.

Đọc lần lượt: Cầu lửa → Nhảy đập đất → Cầu độc → Mưa axit → Vũng độc → Người chơi. AI là nơi gọi skill; projectile là nơi tính chuyển động/va chạm; Survivor là nơi nhận HP/knockback/choáng.

File HTML chỉ trình bày các hàm liên quan vật lý/gameplay, trích nguyên văn, có dòng nguồn. ZIP chứa 13 file C# đầy đủ có thêm chú thích // HOC:, cùng cấu hình lưu thực tế để đối chiếu. Một số lệnh gọi VFX/âm thanh còn nằm xen trong hàm gốc, đã đánh dấu; không kèm shader, texture, builder hay thuật toán rig.

Các con số ở đây không thay thế giá trị Inspector: FireballController có speed mặc định 18 nhưng AI ghi đè rangedSpeed=13,5 từ FirstNight.asset; damage thật của cầu lửa là 18. Cú đập dùng leapHeight=3,3; leapGravity=22; damage tâm=42; bán kính tâm=1,5 và ngoài=3,8; knockback tâm=6, rìa=10; stun=0,65 giây. dashDamage là dữ liệu cũ, không dùng làm damage của smash hiện tại.

Nhớ phân biệt: Overlap tìm collider trong vùng hiện tại; Cast quét đường di chuyển; Raycast kiểm tra tường/mặt đất; HashSet chống trúng nhiều collider của cùng một người; Spent/smashImpacted chống xử lý lại cùng đòn. NonAlloc giảm cấp phát nhưng phải xử lý trường hợp đầy buffer.

Giới hạn thực tế: mô phỏng tự viết, không phải mô phỏng chất lỏng; mưa axit rơi tốc độ cố định; cú nhảy phụ thuộc Landscape/NavMesh của game. Có kiểm tra pause và bước nhỏ, nhưng không có nghĩa mọi thuật toán đều bất biến tuyệt đối theo FPS. Tài liệu này kiểm tra tính nguyên vẹn bản sao code, không chạy lại gameplay.


Code_co_chu_thich: bản đầy đủ 13 file, chỉ thêm dòng // HOC:. Không copy vào Assets vì sẽ trùng class. Cần project gốc cùng scene/prefab/rig/ForestRound/Survivor và các lớp phụ thuộc để chạy.

Các hàm trong HTML là trích đoạn nguyên văn, không phải script tự biên dịch riêng. Không thay gameplay, không sửa lỗi hoặc nâng cấp thuật toán trong bản học này.
