# Thiết kế ban đầu

## Ý tưởng đã có từ chủ dự án

- Unity, game sinh tồn kết hợp giải đố 3D.
- Góc nhìn thứ ba, có thể chuyển sang góc thứ nhất.
- Ba round, khu rừng được núi bao quanh để giới hạn đường đi.
- Round 1: ban ngày loot súng, đạn, thức ăn hồi máu, đèn pin; ban đêm tầm nhìn giảm và có quái; mục tiêu sống qua đêm.
- Round 2: cùng bối cảnh, trời không tối; sau khoảng 5 phút xuất hiện quái sniper ở xa, ngắm đầu người chơi; phải di chuyển, tìm và giết nó.
- Round 3: chưa chốt.

## Giả định để làm prototype

PC Windows, bàn phím/chuột, chơi đơn, hình khối thay cho asset hoàn chỉnh. Round 1 thử nghiệm dùng 3 phút sáng và 2 phút đêm, có thể sửa trong Inspector. Đây là thông số test, không phải thời lượng chính thức.

## Đề xuất cần thử nghiệm sau

Round 2: sniper có cảnh báo trước phát bắn, cần thời gian ngắm và có nhịp nạp đạn. Cây/đá cắt tầm nhìn. Ánh lóe/đường đạn giúp tìm vị trí. Cần thử độ công bằng trước khi quyết định sát thương headshot.

Round 3 (chưa được chủ dự án chốt): khôi phục trạm phát tín hiệu, tìm manh mối và bật ba trạm điện theo thứ tự trong lúc né quái. Một khả năng kết nối cốt truyện là thu manh mối từ round 1 và vật phẩm mở trạm sau khi hạ sniper.

## Các mốc tiếp theo

1. Cài/mở Editor, sửa lỗi nếu có và kiểm tra Round 1 thực tế.
2. Điều chỉnh camera, tốc độ, đường đi của quái và cân bằng vật phẩm.
3. Thêm hoạt ảnh, âm thanh, cây/địa hình và dấu hiệu nhận biết đồ nhặt.
4. Xây Round 2 với sniper và chuyển round, giữ lại đồ của người chơi.
5. Chốt câu đố và Round 3 cùng chủ dự án.
