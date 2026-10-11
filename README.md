# Bloodwood Survival — Đêm đầu tiên

Dự án Unity 6000.0.63f1, chơi đơn FPS/TPS. Mở `Assets/Scenes/ForestPrototype.unity` và nhấn Play → **CHƠI MỚI**. Rừng, nhân vật, vật phẩm, NavMesh và gameplay được tạo lúc chạy; scene trong Editor chỉ có đối tượng Forest Prototype là bình thường.

## Team lấy bản chơi thử

Bản Đêm 1 nằm trên nhánh **Quan** của [MingoPTL/GameProjectCNM](https://github.com/MingoPTL/GameProjectCNM/tree/Quan). Dừng Play và lưu công việc đang làm trước khi đổi nhánh. Nếu có thay đổi chưa commit, hãy commit hoặc stash trước.

<<<<<<< HEAD
## Cập nhật gameplay mới nhất

- **Model nhân vật lính:** mẫu Low Poly Soldier đã ghép khuôn mặt riêng thay nhân vật khi Play, có animation đứng/đi/chạy/nhảy và nối tay cầm súng/đèn pin. Mở `Assets/Scenes/ForestPrototype.unity`, nhấn V chuyển góc nhìn. Prefab dùng trực tiếp trong game là `Assets/Resources/Characters/Survivor.prefab`; menu **Forest Survival → Rebuild Personalized Soldier** tạo lại từ FBX. Đã nhập và lưu prefab; phần chơi thử bản thay model này do người dùng kiểm tra.
- **Cất/rút súng:** nhấn phím 1. Khi cất súng ở góc nhìn thứ ba, giữ chuột phải để xoay camera quanh nhân vật.
- **Quái ban đêm:** mỗi lần spawn chọn ngẫu nhiên một trong bốn loại: BloodsacCrawler, MycoCrawler, Giant Mutant hoặc **InfectedSurvivor** (người sống sót nhiễm bệnh). Loại mới có animation đứng, chạy và vung tay đánh; MycoCrawler dùng Run thay clip tấn công riêng. Spawn chỉ diễn ra ban đêm, tối đa 12 con. Prefab mới nằm tại `Assets/Resources/Monsters/InfectedSurvivor.prefab`; có thể tạo lại bằng menu **Forest Survival → Rebuild Infected Survivor**. Nguồn model và tình trạng giấy phép nằm trong `ASSET_CREDITS.md`.
- **Không khí và phản hồi:** tầm nhìn ban đêm giảm khoảng 20% bằng sương mù; nhặt đồ thành công có âm thanh xác nhận nhẹ.

- **Nhà tại spawn:** nhà nhỏ có giường, tủ kính khóa và mảnh chìa của Round 1. Nhà được tạo tự động khi Play, không cần chỉnh scene hoặc tải thêm model.
- **Hai cách thắng Round 1:** tìm chìa dưới giường → mở tủ kính → lấy mảnh chìa để thắng ngay; hoặc sinh tồn hết đêm tới sáng. Xem [hướng dẫn căn nhà](#căn-nhà-và-mảnh-chìa-khóa) để thử từng bước.
- **Minimap:** góc trên bên phải hiển thị hướng và đồ tiếp tế trong 50 m. Đã bỏ bản đồ lớn và phím M. Chìa nhiệm vụ không hiện trên minimap, cần tìm trong nhà.
- **Đèn pin có sẵn:** bắt đầu với 100% năng lượng, nhấn F để bật; chỉ cần tìm pin dự phòng và nhấn B để nạp.
- **Chơi lại:** đặt lại chìa dưới giường, khóa tủ và mảnh chìa. Hiện chưa tự chuyển sang Round 2, chưa lưu tiến độ lượt chơi.

**Cho thành viên đã clone:** dừng Play, lưu công việc và cập nhật `main` theo mục bên dưới, rồi mở lại scene `Assets/Scenes/ForestPrototype.unity` và Play. Không cần Add project lại trong Unity Hub. Bản này đã kiểm tra biên dịch và logic câu đố; hình ảnh và tương tác căn nhà vẫn cần chơi thử trong Unity.

## Mục lục

- [Mở project lần đầu](#mở-project-lần-đầu)
- [Cập nhật bản mới nếu đã clone](#cập-nhật-bản-mới-nếu-đã-clone)
- [Làm việc chung và push thay đổi](#làm-việc-chung-và-push-thay-đổi)
- [Thư mục quan trọng](#thư-mục-quan-trọng)
- [Lỗi thường gặp](#lỗi-thường-gặp)
- [Chơi thử Round 1](#chơi-thử-round-1)
- [Căn nhà và mảnh chìa khóa](#căn-nhà-và-mảnh-chìa-khóa)
- [Đã viết / chưa thực hiện](#đã-viết--chưa-thực-hiện)
- [Tình trạng kiểm tra](#tình-trạng-kiểm-tra)

## Mở project lần đầu

1. Cài **Git**, **Unity Hub** và Unity Editor **6000.0.63f1**. Cả nhóm dùng đúng phiên bản này để tránh thay đổi asset/cấu hình do nâng phiên bản. Chỉ cần thêm module Windows Build Support nếu muốn xuất bản game Windows.
2. Mở Terminal, PowerShell hoặc Git Bash ở thư mục muốn chứa project, rồi chạy:

   ```sh
   git clone https://github.com/MingoPTL/GameProjectCNM.git
   cd GameProjectCNM
   ```

3. Trong Unity Hub chọn **Add → Add project from disk**, chọn thư mục `GameProjectCNM` vừa clone — thư mục chứa `Assets`, `Packages`, `ProjectSettings` và README này. **Không chọn riêng thư mục `Assets`, không tạo project mới.**
4. Mở project bằng **6000.0.63f1**, chờ Unity import asset và biên dịch xong. Lần đầu cần mạng để Unity tải package; thư mục `Library` sẽ tự được tạo trên máy.
5. Trong cửa sổ Project của Unity, mở **Assets → Scenes → ForestPrototype** (`ForestPrototype.unity`).
6. Nhấn **Play** trên thanh công cụ, chờ sinh map, rồi chọn **CHOI MOI** trong cửa sổ Game. Bấm vào cửa sổ Game để điều khiển nếu cần.

Map được sinh khi Play; scene ở chế độ chỉnh sửa chỉ có đối tượng điều khiển **Forest Prototype** là bình thường. Nếu chưa có scene, dùng menu **Forest Survival → Create Round 1 Scene**. Nếu Unity yêu cầu kích hoạt giấy phép, hoàn tất đăng nhập/kích hoạt trong Hub trước khi mở Editor.

## Cập nhật bản mới nếu đã clone

Không cần clone lại hoặc Add project lại trong Hub. Lưu công việc, dừng Play và đóng Editor. Mở terminal **trong thư mục repo**:

```sh
git status
=======
```bash
git fetch origin
git switch Quan
git pull --ff-only origin Quan
>>>>>>> Quan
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

<<<<<<< HEAD
## Thư mục quan trọng

| Đường dẫn | Nội dung |
| --- | --- |
| `Assets/Scenes/ForestPrototype.unity` | Scene để mở và chạy game |
| `Assets/Scripts` | Gameplay, menu, túi đồ và sinh map |
| `Assets/Art/PolyHaven` | Model, texture, vật liệu và hình cây ở xa |
| `Assets/Resources/Nature` | Prefab thiên nhiên dùng khi sinh map |
| `Assets/Resources/Audio` | Âm thanh gameplay |
| `Assets/Editor` | Công cụ hỗ trợ trong Editor; không cần chạy khi clone |
| `Packages`, `ProjectSettings` | Package và cấu hình chung, cần commit |
| `Library` | Cache Unity tạo riêng trên từng máy, không commit |

Nguồn asset: [ASSET_CREDITS.md](ASSET_CREDITS.md), [AUDIO_CREDITS.md](AUDIO_CREDITS.md). Thiết kế game: [GAME_DESIGN.md](GAME_DESIGN.md).

## Lỗi thường gặp

| Hiện tượng | Cách xử lý |
| --- | --- |
| Hub không nhận project | Chọn thư mục chứa đủ `Assets`, `Packages`, `ProjectSettings`; kiểm tra đã cài đúng Editor |
| Scene trống khi chưa Play | Bình thường: map được sinh lúc Play; mở đúng `ForestPrototype.unity` |
| Chưa thấy bản mới | Kiểm tra đang ở `main`, pull trong đúng thư mục repo, chờ compile rồi dừng/Play lại |
| Bấm Play không được hoặc có lỗi đỏ | Chờ import hoàn tất, mở Console xem lỗi đầu tiên; gửi nội dung lỗi cho nhóm |
| Asset màu hồng | Project dùng **Built-in renderer**; kiểm tra shader trong Console, không chuyển sang URP/HDRP khi chưa chuyển vật liệu |
| Lỗi Active Input Handling | Vào **Edit → Project Settings → Player → Other Settings → Active Input Handling**, chọn **Input Manager (Old)** hoặc **Both**, khởi động lại khi được yêu cầu |
| Không nghe âm thanh | Kiểm tra âm lượng trong Cài đặt, nút **Mute Audio** của Game view và âm lượng máy |
| Máy chạy chậm | Trước Play, chọn **Forest Prototype**, thử `Tree Count = 900`, `Grass Count = 12000`, `Rock Count = 150`; mật độ thấp hơn giúp giảm tải, chưa có số FPS chuẩn |
| Push báo không có quyền | Kiểm tra tài khoản đăng nhập và lời mời Collaborators đã được chấp nhận |
| Commit báo thiếu tên/email | Thiết lập `git config user.name` và `git config user.email` như hướng dẫn trên |

## Chơi thử Round 1

### Menu và cài đặt

- Menu chính có **CHOI MOI / CAI DAT / THOAT**, nền là khu rừng của lượt chơi. Nút Thoát đóng bản game đã build; trong Editor, nút này dừng Play Mode.
- **CAI DAT** chỉnh âm lượng tổng (0–100%) và độ nhạy chuột (0,25–3 lần); áp dụng ngay. **MAC DINH** trả về âm lượng 100% và độ nhạy 1 lần. **LUU & QUAY LAI** hoặc Esc lưu cài đặt trên máy bằng PlayerPrefs, giữ lại sau khi mở game lại và không đưa vào Git.
- Esc trong game mở **TIEP TUC / CAI DAT / VE MENU CHINH**. Mở cài đặt từ màn hình tạm dừng rồi quay lại sẽ vẫn tạm dừng. Chuyển sang cửa sổ khác cũng tạm dừng game.
- Về menu giữa lượt cần xác nhận; lượt hiện tại bị bỏ và chưa có lưu tiến độ. Hủy xác nhận sẽ giữ nguyên lượt chơi.
- Khi thắng/thua có **CHOI LAI / CAI DAT / VE MENU CHINH**. Enter chơi lại trực tiếp với nhân vật và lượt mới.
- Trong menu, đồng hồ round, quái, nhân vật và thao tác nạp đạn dừng lại. Tab chỉ mở túi đồ khi đang chơi; Esc trong túi đóng túi trước.

### Căn nhà và mảnh chìa khóa

Căn nhà nhỏ nằm ngay phía trước điểm xuất phát. Vào qua cửa mở, giường ở bên trái và tủ kính ở phía sau bên phải.

1. Đứng gần giường, đặt tâm ngắm vào giường rồi nhấn **E** để tìm chìa khóa dưới giường.
2. Đến tủ kính, nhìn vào tủ và nhấn **E** để dùng chìa mở cửa. Chưa có chìa thì tủ vẫn khóa.
3. Nhìn vào mảnh chìa màu xanh bên trong tủ đã mở, nhấn **E** để lấy: **thắng Round 1 ngay**.

Nếu chưa lấy được mảnh chìa, vẫn có thể thắng bằng cách sống tới sáng. Chìa mở tủ là vật phẩm nhiệm vụ riêng, không chiếm ô túi; chơi lại sẽ đặt lại toàn bộ câu đố. Tương tác trong phạm vi 3 m, không xuyên tường. Chỉ giữ minimap, phím M không còn mở bản đồ lớn.

### Điều khiển

- **Minimap** ở góc trên bên phải: Bắc ở phía trên, mũi tên trắng chỉ vị trí/hướng nhìn. Hiện súng (S), đạn (D), thức ăn hồi máu (H), pin (P) trong bán kính 50 m theo mặt đất, kể cả đồ bị cây/đá che. Nhặt hoặc bỏ đồ sẽ cập nhật marker tương ứng. Bản đồ nền thể hiện độ cao và đường mòn, không vẽ từng cây/đá.
- Nhân vật **có sẵn đèn pin với 100% năng lượng**, ban đầu tắt. Không sinh vật phẩm đèn pin trên map nữa; tìm pin dự phòng để nạp lại.

- WASD: di chuyển; Shift: chạy; Space: nhảy; chuột: xoay nhìn.
- V: chuyển thứ ba/thứ nhất.
- E: nhìn vào đồ và nhặt khi đứng gần.
- Chuột trái: bắn; R: nạp đạn, mất 1,4 giây. Nhặt súng xong cần nạp đạn.
- Giữ chuột phải: ngắm khi có súng (cả góc thứ nhất và thứ ba). FOV thu từ 70 xuống 48/50, camera góc thứ ba tiến gần vai, độ nhạy chuột giảm và tốc độ đi còn 2,4 m/s. Thả chuột phải trở lại bình thường; đang nạp đạn không ngắm được. Đây là ngắm bằng camera/tâm ngắm, chưa có animation tay hay thước ngắm trên model súng.
- F: bật/tắt đèn có sẵn; Q: dùng một thức ăn để hồi 35 HP.
- C: bật/tắt cúi người; đi chậm, không chạy/nhảy khi cúi và chỉ đứng lên khi đủ khoảng trống phía trên.
- B: dùng một pin dự phòng để nạp 50% năng lượng đèn; pin nhặt vào túi, không tự dùng ngay.
- Tab: mở/đóng túi đồ; Esc đóng túi nếu đang mở. Khi mở túi, quái, thời gian round và quá trình nạp đạn tạm dừng.
- Esc: tạm dừng/tiếp tục; Enter: chơi lại sau khi thắng/thua.

Bốn vật phẩm trước mặt vị trí xuất phát có hình riêng: súng lục, hộp đạn với các viên đạn phía trên, túi thức ăn xanh có dấu cộng và pin hình trụ. Đèn pin đã được trang bị sẵn. Trong phạm vi 10 m, vật phẩm không bị che sẽ hiện tên và khoảng cách. Đến gần dưới 2,8 m và hướng camera về vật phẩm: món gần nhất hiện `[E] NHAT`. Không cần đặt chính xác tâm ngắm vào vật thể nhỏ. Nhấn E sẽ hiện thông báo `DA NHAT`, vật phẩm biến mất và tài nguyên tương ứng tăng. Các đồ tiếp tế khác nằm trong rừng.

Ban ngày dài 180 giây, ban đêm 120 giây. Quái xuất hiện mỗi 9 giây vào ban đêm, tối đa 12 con đang sống. Ba phát trúng hạ một con. Lấy mảnh chìa trong tủ kính hoặc sống hết đêm để thắng Round 1. Có thể chỉnh `Day Seconds` và `Night Seconds` trên đối tượng **Forest Prototype** trước khi Play; đặt 15 và 30 để kiểm tra nhanh.

## Đã viết / chưa thực hiện

### Âm thanh thao tác

Đã tích hợp clip tải từ mạng: bật/tắt đèn (Kenney), nạp đạn (SpringySpringo), bắn súng (kurt). Nguồn và giấy phép CC0 được ghi trong [AUDIO_CREDITS.md](AUDIO_CREDITS.md). File game nằm ở `Assets/Resources/Audio`, tự nạp khi Play; không cần kéo thả clip vào scene.

Tiếng súng được tách thành một phát riêng dài 0,39 giây. Tiếng nạp đạn chỉnh tốc độ phát cho khớp 1,4 giây. Âm thanh thao tác tạm dừng cùng túi đồ/Esc, tiếp tục khi trở lại và dừng khi kết thúc lượt chơi. Chỉnh `Effects Volume` ở component **Player Audio** trên Survivor lúc Play để thử âm lượng (thay đổi trong Play chưa được lưu).

Đã biên dịch code âm thanh/ngắm với compiler Unity và kiểm tra định dạng, thời lượng, mức đỉnh của file WAV cùng header OGG. Chưa nghe/kiểm tra đồng bộ trực tiếp trong Play Mode. Nếu không nghe tiếng, kiểm tra nút **Mute Audio** của Game view và âm lượng hệ thống. Âm thanh môi trường/quái chưa được triển khai.

### HUD và túi đồ

HUD mới: thanh máu và HP, số vật phẩm hồi máu, năng lượng đèn/số pin dự phòng, đạn đang nạp trong súng / đạn dự trữ, thanh tiến trình nạp đạn. Thời gian round ở góc trên. HUD tự co theo kích thước cửa sổ Game.

Túi có 12 ô. Đạn gộp tối đa 48 viên/ô, thức ăn và pin tối đa 5 món/ô. Súng và đèn là trang bị cố định riêng, chưa có đổi hoặc bỏ trang bị trong bản này.

- Chọn ô để xem mô tả; dùng thức ăn hoặc pin bằng nút **DUNG 1**.
- Kéo từ ô này sang ô khác để đổi vị trí; cùng loại thì gộp đến giới hạn chồng.
- **TACH DOI CHONG**: chuyển nửa số lượng sang một ô trống.
- **GOP CHONG VA SAP XEP**: gom đồ theo loại, thu gọn ô trống.
- **BO 1 / BO CA CHONG**: đặt đồ xuống khoảng đất hợp lệ trước mặt, có thể nhặt lại đúng số lượng. Nếu không tìm thấy chỗ đặt, món đồ vẫn ở trong túi.
- **NAP DAN** trong túi sẽ đóng túi để quá trình nạp tiếp tục. Khi đang nạp, không bỏ đạn dự trữ; có thể chờ nạp xong.
- Túi đầy sẽ từ chối cả lượt nhặt và giữ nguyên món đồ ngoài map. Máu/pin đầy thì không tiêu hao vật phẩm hồi phục.

Mọi thay đổi chỉ tồn tại trong lượt chơi; chưa lưu túi đồ khi thoát game hoặc chơi lại.

### Map rừng mở rộng

#### Bản thử Poly Haven

Đã thay cây, đá, cỏ và bụi bằng bộ mẫu Poly Haven: 4 mẫu cây, 3 mẫu đá rêu, 2 cụm cỏ, dương xỉ, vách núi và texture nền rừng 1K. Nguồn và giấy phép: [ASSET_CREDITS.md](ASSET_CREDITS.md). Asset đã có sẵn trong repo; chỉ cần pull và mở Unity, không phải tải thêm.

Mật độ mới dùng `Tree Count = 1500` (đã bỏ giới hạn thử nghiệm 650), `Grass Count = 24000` vị trí gieo, mỗi vị trí tối đa 3 cụm nhỏ; 2.200 vị trí gieo dương xỉ và mục tiêu `Rock Count = 300`. Vị trí dốc, đường mòn hoặc quá chật bị bỏ qua nên số lượng thực tế có thể thấp hơn. Tăng mật độ cỏ, dương xỉ và đá quanh khu xuất phát, vẫn chừa khoảng trống nhặt đồ và đường mòn.

Cây có 3 mức LOD, gồm hình cắt nền ở xa. Cỏ gộp thành các vùng 20 m với hai mức chi tiết và tắt khi đủ xa; không tạo một GameObject riêng cho từng cụm. Cỏ/dương xỉ không cản di chuyển. Đá và thân cây có collider. Có thể chỉnh Tree Count, Grass Count, Rock Count trên Forest Prototype trước khi Play. Dừng Play rồi Play lại để sinh lại map.

Rừng ưu tiên tán lá đan xen: khoảng 75% cây là linh sam, 42% là tầng cây thấp cao 3,5–8 m, cây lớn cao 14–22 m. Model được tăng bề ngang khoảng 1,4–1,95 lần và trồng thành các cụm; thân cây vẫn cách nhau ít nhất 3 m, chừa đường mòn và vùng xuất phát. Lá che khuất hình ảnh; chưa có cơ chế AI nhận biết việc ẩn trong tán lá. Thay đổi này dùng lại asset hiện có, không tải thêm model.

Đã tạo prefab/vật liệu trong Unity 6000.0.63f1, biên dịch mã và kiểm tra metadata. Người dùng đã xem bản mật độ ban đầu và yêu cầu tăng; bản tăng mật độ chưa đo FPS hay chạy lại kiểm tra đồ họa tự động.

Map mặc định hiện là **320 × 320 m** (trước đây 110 × 110 m), gồm vùng núi ở rìa, hai vùng đồi, thung lũng và hai đường mòn uốn lượn đi qua khu xuất phát. Khu vực xuất phát vẫn bằng phẳng để tập nhặt đồ.

- 1.500 cây phối từ bốn mẫu, dương xỉ và 24.000 vị trí gieo cụm cỏ (loại bỏ vị trí trên đường mòn, dốc cao và khu nhặt đồ).
- Cây lớn, đá và đồi chặn tầm nhìn/đường đạn; cỏ và bụi nhỏ chỉ che hình ảnh, không chặn di chuyển hoặc đạn. AI sniper chưa được triển khai, nên chưa có cơ chế AI mất dấu trong bụi.
- Đồ nhặt và quái lấy độ cao từ đúng tam giác của mặt đất; đồ tiếp tế rải khắp vùng chơi, tối đa 110 món ngoài bốn món khởi đầu.
- Cây dùng LOD và hình cắt nền ở xa; cỏ gộp theo vùng 20 m, không đổ bóng. Chưa đo FPS trên máy người chơi.
- Trên đối tượng **Forest Prototype**, chỉnh `Map Size`, `Tree Count`, `Grass Count` trước khi Play. Nếu máy chậm, thử `Tree Count = 900`, `Grass Count = 12000`.

Chỉ cần dừng Play, chờ Unity biên dịch rồi Play lại để sinh map mới. Không cần tạo lại scene.

Đã viết: map rừng sinh theo seed cố định, ranh giới núi, cây/đá, điều khiển nhân vật, camera tránh vật cản, nhặt và sử dụng đồ, súng raycast, đèn pin, chuyển ngày/đêm, quái đuổi/đánh, HUD, thắng/thua/chơi lại.

Chưa thực hiện: round 2 sniper, round 3, câu đố nâng cao, model/animation hoàn chỉnh, âm thanh môi trường/quái, lưu tiến độ lượt chơi và build Windows. HUD tạm dùng tiếng Việt không dấu để tránh phụ thuộc font. Quái dùng né vật cản cục bộ, chưa có tìm đường NavMesh và có thể mắc ở bố cục phức tạp. Camera và vũ khí hiện phục vụ thử gameplay, chưa có model súng hay animation ngắm bắn.

## Tình trạng kiểm tra

Quái ban đêm (10/10/2026): kiểm tra Unity Play Mode đạt 45/45 lượt spawn tại ba khu vực trên bản đồ, xuất hiện đủ ba model. Đã kiểm tra không spawn ban ngày, thời gian chờ giữa các lần spawn và giới hạn 12 quái. Chỉnh sương mù và âm thanh nhặt đồ đã kiểm tra mã nguồn; cần nghe/nhìn thử trong Game view.

Trang bị nhân vật (10/10/2026): đã thêm súng lục Quaternius và đèn pin Poly Haven (CC0), dùng cùng model cho đồ nhặt và đồ cầm. Có bộ tay riêng ở góc nhìn thứ nhất, IK tay ở góc nhìn thứ ba, tư thế ngắm, khép ngón tay, nhịp bước, giật súng và động tác nạp đạn cơ bản. Sửa UV0 của model Survivor để texture mặt/quần áo hiển thị đúng trong Unity. Animation nạp đạn hiện là động tác tay/súng, chưa có tháo lắp băng đạn chi tiết.

Đã biên dịch toàn bộ scripts bằng Unity 6000.0.63f1 trong project kiểm tra riêng; xác nhận tỉ lệ model, bone, tầm với IK, trạng thái chưa nhặt súng và 8 tổ hợp FPS/TPS × ngắm/cầm × bật/tắt đèn, cùng ảnh pose nạp đạn. Đã kiểm tra liên kết GUID của prefab/material sau khi đưa về project chính. Chưa chơi thử trực tiếp toàn bộ màn rừng với bản trang bị này. Test: Play `ForestPrototype` → Chơi mới → E nhặt súng → R nạp → chuột trái bắn / chuột phải ngắm → F bật đèn → V đổi góc nhìn. Thử thêm Tab/Esc khi đang nạp. Nguồn và giấy phép ở `Assets/Art/Equipment/ASSET_CREDITS.md`.

Căn nhà: đã biên dịch C# với thư viện Unity 6000.0.63f1, kiểm tra trạng thái câu đố qua toàn bộ 6.561 chuỗi gồm 8 thao tác (đạt 269.001 kiểm tra), và xác minh metadata không lỗi/cảnh báo. Chưa kiểm tra hình ảnh, camera và tương tác trong Play Mode. Kiểm tra bằng tay: thử mở tủ khi chưa có chìa; tìm dưới giường; mở tủ; lấy mảnh để thắng ngay; chơi lại và sống tới sáng để kiểm tra nhánh thắng còn lại.


Menu: biên dịch thành công cho cả nhánh Editor và Player bằng compiler/thư viện Unity 6000.0.63f1. Bài smoke test Play Mode trên bản sao project đạt 16 kiểm tra: menu đầu giữ thời gian/máu, lưu và nạp cài đặt, áp dụng âm lượng, bắt đầu/tạm dừng, quay lại từ cài đặt, hủy về menu, màn hình thua, về menu mới và chơi lại đặt lại nhân vật. Kiểm tra project: 0 lỗi, 0 cảnh báo. Bài smoke test chạy không đồ họa; vẫn cần kiểm tra bố cục, thao tác chuột và nghe âm thanh trong Game view.

Kiểm tra menu bằng tay: nhấn Play → Chơi mới → nhặt súng/đạn và bắt đầu nạp → Esc → đổi cài đặt → quay lại → Tiếp tục; xác nhận đồng hồ/nạp đạn chỉ chạy tiếp khi chơi. Thử Tab rồi Esc, Alt-Tab, hủy/xác nhận Về menu, chơi lại khi thắng/thua và nút Thoát. Mở Play Mode lần sau để kiểm tra cài đặt được giữ lại.

Đã tìm thấy Unity Editor 6000.0.63f1 trong thư mục cài riêng. Bản map mở rộng đã biên dịch C# thành công bằng compiler và thư viện của Editor đó. Bài smoke test chạy trên bản sao project bị chặn ở bước Unity Licensing (không kết nối được Licensing Client), vì vậy chưa xác nhận chạy thử map mới hoặc kiểm tra hình ảnh/FPS trong Play Mode. Người dùng đã xác nhận nhặt đồ hoạt động ở phiên bản trước khi mở rộng map.

Đã chạy `unity projects verify`: 0 lỗi, 0 cảnh báo về metadata, GUID, dấu xung đột và manifest. Kiểm tra này không thay thế biên dịch hoặc chơi thử.

HUD/inventory: biên dịch C# thành công với thư viện Unity 6000.0.63f1. Kiểm tra model túi đồ độc lập đạt 302.813 assertions qua 20.000 thao tác ngẫu nhiên, gồm giới hạn chồng, từ chối khi đầy, bảo toàn số lượng khi gộp/tách/đổi chỗ/sắp xếp/tiêu hao và trả lại lượng đã bỏ. Chưa kiểm tra bố cục GUI, kéo thả chuột hoặc thả/nhặt vật thể trong Play Mode cho bản HUD này.

Khi có Editor, kiểm tra lần lượt:

1. Tạo scene, Console không có lỗi compile; Play có map và nhân vật.
2. WASD/chuột, V ở gần cây/đá và sát ranh giới; camera không xuyên vật cản.
3. Nhặt đủ bốn loại đồ và thử đèn pin có sẵn, nạp đạn, bắn; đạn giảm, thức ăn chỉ dùng khi mất máu.
4. Đổi thời gian ngày/đêm để test nhanh; ban đêm tối hơn, quái xuất hiện ngoài khoảng cách gần.
5. Bắn hạ quái; quái gây sát thương khi tiếp cận; vật cản chặn đạn.
6. Kiểm tra hết máu, sống hết đêm và Enter chơi lại; kiểm tra Esc dừng đếm thời gian.

## Tài liệu kỹ thuật tham chiếu

- [Unity Input](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/input)
- [Unity CharacterController](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/CharacterController.html)
- [Unity EditorSceneManager](https://docs.unity.cn/6000.0/Documentation/ScriptReference/SceneManagement.EditorSceneManager.html)

=======
Nguồn asset và âm thanh: [ASSET_CREDITS.md](ASSET_CREDITS.md), [AUDIO_CREDITS.md](AUDIO_CREDITS.md), [trang bị](Assets/Art/Equipment/ASSET_CREDITS.md). Các asset đã nằm trong repo; không cần chạy lại công cụ dựng prefab.
>>>>>>> Quan
