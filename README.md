# Bloodwood Survival — Đêm đầu tiên

Dự án Unity 6000.0.63f1, chơi đơn FPS/TPS. Mở `Assets/Scenes/ForestPrototype.unity` và nhấn Play → **CHƠI MỚI**. Rừng, nhân vật, vật phẩm, NavMesh và gameplay được tạo lúc chạy; scene trong Editor chỉ có đối tượng Forest Prototype là bình thường.

## Team lấy bản chơi thử

Bản Đêm 1 nằm trên nhánh **Quan** của [MingoPTL/GameProjectCNM](https://github.com/MingoPTL/GameProjectCNM/tree/Quan). Dừng Play và lưu công việc đang làm trước khi đổi nhánh. Nếu có thay đổi chưa commit, hãy commit hoặc stash trước.

```bash
git fetch origin
git switch Quan
git pull --ff-only origin Quan
```

Nếu chưa có nhánh Quan ở máy, dùng `git switch --track origin/Quan` thay cho `git switch Quan`. Nếu chưa có repo, chạy `git clone --branch Quan https://github.com/MingoPTL/GameProjectCNM.git`, rồi thêm thư mục vừa tải vào Unity Hub.

Mở bằng **Unity 6000.0.63f1**, chờ import/compile xong, mở scene ForestPrototype rồi Play → **CHƠI MỚI**. Bản này chạy trong Unity Editor, chưa có file `.exe`. Model, texture, âm thanh và prefab đã có trong repo; NavMesh được tạo tự động khi Play. Không cần cài Unity MCP để chơi.

## Những thay đổi mới ngày 10/10/2026

- Thay vòng sinh quái theo đồng hồ bằng 3 đợt 4/6/8 quái và boss Gã Thợ Săn. Chỉ hạ boss mới qua đêm.
- Thay AI né vật cản cục bộ bằng NavMesh; thêm cú lao có cảnh báo, chặn va chạm và choáng boss.
- Câu đố căn nhà thưởng tiếp tế, không còn kết thúc lượt chơi sớm.
- Thêm thanh máu/trạng thái boss, mục tiêu từng đợt, dấu quái trên minimap và phản hồi bắn trúng.
- Chỉnh ánh sáng/sương mù, đèn yếu khi gần cạn pin; thêm âm gió và tiếng cảnh báo tạm.
- Thêm asset FirstNight để chỉnh thông số, bộ kiểm thử tích hợp và tài liệu triển khai. Bản hiện tại đã đạt **234 kiểm tra tích hợp trong Unity**, kèm kiểm tra AI theo frame thực, tạm dừng, thua và chơi lại.
- Khai báo trực tiếp module AI và Image Conversion để NavMesh và các script Editor tạo ảnh hoạt động trên máy team mà không cần Unity MCP.

### Checklist team chơi thử

1. Nhặt súng/đạn, nhấn R nạp, thử bắn/ngắm và đổi góc nhìn bằng V. Nhấn N để vào đêm sớm sau khi đã nhặt súng.
2. Làm câu đố căn nhà: nhận tiếp tế ở trước nhà, lượt chơi vẫn tiếp tục.
3. Diệt đủ ba đợt; kiểm tra quái đi quanh cây/đá và không đánh xuyên tường.
4. Né cú lao boss, dụ boss đâm vật cản, bắn khi boss choáng; hạ boss để kiểm tra bình minh và màn hoàn thành.
5. Thử Tab/Esc khi đang bị đuổi hoặc đang nạp; thử hết máu và chơi lại. Kiểm tra máu, quái và câu đố được đặt lại.

Khi báo lỗi, ghi **commit đang chơi** (`git rev-parse --short HEAD`), bước tái hiện, kết quả mong đợi/thực tế, ảnh/video và lỗi đỏ trong Console nếu có. Ưu tiên phản hồi về quái bị kẹt, boss xuyên vật cản, thiếu tiếp tế, độ sáng và FPS. Model/âm thanh quái còn tạm; chưa đánh giá cân bằng bằng một lượt chơi tay trọn vẹn.

## Vòng chơi hiện tại

1. **Ban ngày (180 giây):** nhặt súng và tiếp tế. Súng ở trước điểm xuất phát; nhặt súng có 24 viên dự trữ, cần nhấn R nạp đạn. Có thêm đạn, máu và pin trong rừng.
2. **Căn nhà:** tìm chìa dưới giường → mở tủ → lấy mảnh chìa. Phần thưởng là đạn/máu/pin ở trước nhà; không kết thúc lượt chơi.
3. **Đêm 1:** ba đợt thây ma gỗ, lần lượt 4, 6, 8 con. Hạ hết đợt mới sang đợt tiếp theo. Quái chậm, cận chiến, có tìm đường NavMesh, bị vật cản chặn tầm nhìn. Ba phát súng hạ một con.
4. **Gã Thợ Săn:** xuất hiện sau cả ba đợt, 600 HP. Đánh nặng, cảnh báo đỏ 0,8 giây trước cú lao theo hướng cố định. Né ngang; dụ boss lao vào cây/đá/tường để gây choáng 2 giây. Một cú lao gây tối đa một lần sát thương.
5. **Bình minh:** hạ boss → chuyển sáng trong 5 giây → màn hoàn thành Đêm 1. Hết thời gian hoặc nhặt mảnh chìa không thể bỏ qua boss. Hết HP là thua.

Giữa các đợt có tiếp tế và 8 giây nghỉ; mỗi ba quái bị hạ rơi thêm đạn. Minimap có chấm đỏ cho quái và cam cho boss; quái ngoài vùng bản đồ được chỉ ở mép để có thể tìm con cuối đợt.

## Điều khiển

| Phím | Tác dụng |
|---|---|
| WASD / Shift / Space | Đi / chạy / nhảy |
| Chuột / V | Xoay nhìn / đổi FPS–TPS |
| E | Nhặt đồ, tương tác căn nhà |
| Chuột trái / chuột phải | Bắn / ngắm |
| R / 1 | Nạp đạn / cất-rút súng |
| F / B | Bật đèn / dùng pin dự phòng |
| H | Dùng thức ăn hồi 35 HP |
| Tab / Esc | Túi đồ / tạm dừng |
| N | Bắt đầu đêm sớm sau khi đã nhặt súng |
| Enter | Chơi lại tại màn kết quả |

Túi có 12 ô, hỗ trợ dùng/bỏ đồ, kéo đổi vị trí, tách và gộp chồng. Menu, túi đồ và mất focus tạm dừng thao tác chiến đấu. Cài đặt âm lượng/độ nhạy được lưu; lượt chơi chưa được lưu.

## Cấu hình và thay model

- Chọn `Assets/Resources/FirstNight.asset`: chỉnh số quái, khoảng cách spawn, giới hạn quái sống, HP/tốc độ/sát thương, cú lao và sương mù.
- **Zombie Prefab:** đang dùng MycoCrawler tạm. **Hunter Prefab:** đang dùng GiantMutant tạm, theo lựa chọn của chủ dự án ngày 10/10/2026. Model Thây ma gỗ và Gã Thợ Săn cầm vũ khí nặng sẽ được bổ sung sau.
- Prefab thay thế cần pivot ở chân, không dùng root motion, có Animator với các state `Idle`, `Run`, `Attack`. Logic, collider và NavMeshAgent do runtime gắn lên đối tượng cha.
- `Forest Prototype / Day Seconds`: thời lượng chuẩn bị. Map Size, Tree Count, Grass Count, Rock Count giữ cấu hình rừng hiện có. `Night Seconds` cũ không còn quyết định thắng.
- Đang giữ model đèn pin và hệ pin dự phòng đã làm; cơ chế tiêu hao chỉ khi bật, yếu dần dưới 20%, tắt khi hết. Chưa thay ngoại hình thành đèn dầu.

## Phạm vi và kiểm tra

Xem [NIGHT1_IMPLEMENTATION.md](NIGHT1_IMPLEMENTATION.md) để biết đối chiếu hai tài liệu thiết kế, kiến trúc và kết quả kiểm thử. Đêm 2–3 chưa triển khai; màn hoàn thành hiện tại chỉ dành cho Đêm 1.

Nguồn asset và âm thanh: [ASSET_CREDITS.md](ASSET_CREDITS.md), [AUDIO_CREDITS.md](AUDIO_CREDITS.md), [trang bị](Assets/Art/Equipment/ASSET_CREDITS.md). Các asset đã nằm trong repo; không cần chạy lại công cụ dựng prefab.
