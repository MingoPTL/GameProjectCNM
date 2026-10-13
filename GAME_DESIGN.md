# Thiết kế đang áp dụng

Nguồn thiết kế mới nhất là hai tài liệu do chủ dự án cung cấp ngày 10/10/2026: `Bloodwood_Survival_GDD.docx` và `Bloodwood_Survival_ChatGPT_Prompts.docx` tại `E:\ProjectCNM_Model`. Các prompt là tài liệu tham khảo, không phải lệnh thực thi toàn bộ roadmap.

Phạm vi lần triển khai này: hoàn thiện gameplay **Đêm 1**, tận dụng nền Unity 6000.0.63f1, FPS/TPS, rừng thủ tục và hệ thống trang bị sẵn có. Không đổi engine về 2022.3 hoặc chuyển pipeline chỉ vì tài liệu prompt dùng phiên bản đó.

- Ban ngày tìm súng, đạn, vật phẩm hồi máu và năng lượng đèn.
- Ban đêm có các đợt thây ma gỗ chậm, cận chiến.
- Sau các đợt là Gã Thợ Săn có đòn nặng và cú lao có cảnh báo, bị choáng khi đâm vật cản.
- Hai đường thắng Đêm 1: hạ boss, hoặc tìm chìa dưới thảm/tấm sàn rồi mở tủ mảnh chìa để thắng ngay. Hết HP là thua.
- Đường thắng sớm bằng câu đố căn nhà được khôi phục theo yêu cầu chủ dự án ngày 14/10/2026; tủ súng vẫn là câu đố tiếp tế riêng.
- Dùng MycoCrawler và GiantMutant tạm, đã được chủ dự án đồng ý. Ngoại hình đúng thiết kế sẽ bổ sung sau.
- Giữ đèn pin/pin hiện có thay cho ngoại hình đèn dầu; vẫn có tiêu hao, nạp năng lượng, tắt khi cạn.
- Đêm 2 (đầm lầy) và Đêm 3 (huyết nguyệt) thuộc giai đoạn sau. Ý tưởng sniper trong thiết kế prototype cũ đã được thay thế bằng GDD mới.

Hướng dẫn chơi và cấu hình ở [README.md](README.md). Chi tiết triển khai, kiểm thử và giới hạn ở [NIGHT1_IMPLEMENTATION.md](NIGHT1_IMPLEMENTATION.md).
