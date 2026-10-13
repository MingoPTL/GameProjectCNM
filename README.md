# Forest Survival — bản khởi đầu

Prototype mã nguồn Unity cho game sinh tồn 3D, góc nhìn thứ ba và chuyển sang thứ nhất. Tên Forest Survival là tên tạm. Chưa phải game hoàn chỉnh hoặc bản build chơi ngay.

**Repo:** [MingoPTL/GameProjectCNM](https://github.com/MingoPTL/GameProjectCNM) · **Nhánh chung:** `main` · **Unity:** `6000.0.63f1`

Model Poly Haven, texture, âm thanh, prefab và file `.meta` đã nằm trong repo. **Không cần tải asset riêng, cài Blender hay chạy công cụ tạo prefab.** Bản thử hiện có menu chính, cài đặt âm lượng/chuột, rừng Poly Haven và Round 1. Chưa lưu tiến độ lượt chơi.

## Cập nhật gameplay mới nhất

- **Sửa tay AK và tóc gáy (13/10/2026):** TPS AK đặt báng bên vai phải, chỉnh hướng lòng bàn tay và khép các bone ngón quanh tay cầm/ốp trước. Mesh tóc mới bám theo bề mặt đầu, phủ gáy và hai bên; vẫn giữ mái phía trước. Đã tạo lại prefab Survivor và kiểm tra ảnh cận tay, ảnh từ camera phía sau cùng 16 tổ hợp trang bị trên bản sao Unity riêng. Dừng Play rồi Play lại để nhận model và tư thế mới.

- **AK74U riêng, giữ súng lục (13/10/2026):** AK nằm cạnh đồ tiếp tế ở điểm xuất phát, nhấn E để nhặt. **1 chọn AK74U, 2 chọn súng lục; nhấn lại phím của khẩu đang cầm để cất về tay không.** Nhấn phím khẩu kia đổi trực tiếp sang khẩu đó. Băng đạn được giữ riêng: AK 30 viên, súng lục 12 viên; dùng chung đạn dự trữ. Chuột trái bắn, chuột phải ngắm, R nạp; khi tay không, chuột trái/R không tự rút súng. FPS AK dùng bộ tay và animation gốc; TPS dùng tay nhân vật với IK. Đèn pin gắn bên súng AK để giữ hai tay cầm súng. Nguồn và giấy phép: `Assets/Art/AK74U/ASSET_CREDITS.md`. Menu **Forest Survival → Rebuild AK74U** tạo lại hai prefab từ FBX; prefab đã được tạo sẵn.

- **Model nhân vật lính:** mẫu Low Poly Soldier đã ghép khuôn mặt riêng thay nhân vật khi Play, có animation đứng/đi/chạy/nhảy và nối tay cầm súng/đèn pin. Mở `Assets/Scenes/ForestPrototype.unity`, nhấn V chuyển góc nhìn. Prefab dùng trực tiếp trong game là `Assets/Resources/Characters/Survivor.prefab`; menu **Forest Survival → Rebuild Personalized Soldier** tạo lại từ FBX. Đã nhập và lưu prefab; phần chơi thử bản thay model này do người dùng kiểm tra.
- **Cất/rút súng:** phím 1 cho AK74U, phím 2 cho súng lục; nhấn lại phím khẩu đang cầm để cất. Khi cất súng ở góc nhìn thứ ba, giữ chuột phải để xoay camera quanh nhân vật.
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
```

Nếu có thay đổi đang làm, commit trên nhánh của mình trước khi chuyển nhánh. Khi working tree sạch, lấy bản mới của nhóm:

```sh
git switch main
git pull --ff-only origin main
```

Mở lại project từ Unity Hub, chờ import/compile rồi Play. Nếu chỉ sửa mật độ cây/cỏ trong Inspector, dừng Play rồi Play lại để sinh map mới; thay đổi Inspector trong Play thường không được giữ khi dừng.

## Làm việc chung và push thay đổi

### Quyền truy cập và thiết lập một lần

Chủ repo vào **Settings → Collaborators → Add people**, mời tài khoản GitHub của thành viên. Thành viên phải chấp nhận lời mời để push. Repo riêng tư cũng cần quyền để clone/pull. Khi Git yêu cầu xác thực, đăng nhập qua trình duyệt/Git Credential Manager.

Nếu máy chưa có danh tính Git, chạy hai lệnh sau trong repo, thay thông tin mẫu bằng thông tin của mình. Có thể dùng email `noreply` từ cài đặt GitHub:

```sh
git config user.name "Ten cua ban"
git config user.email "email-cua-ban@example.com"
```

### Bắt đầu một phần việc mới

Khi working tree sạch, cập nhật `main` rồi tạo nhánh riêng; thay tên nhánh ví dụ bên dưới bằng tên phù hợp:

```sh
git switch main
git pull --ff-only origin main
git switch -c ten-ban/ten-tinh-nang
```

Nếu tiếp tục nhánh đã có, dùng `git switch ten-ban/ten-tinh-nang` (không thêm `-c`). Thống nhất người phụ trách trước khi cùng sửa scene/prefab để giảm xung đột.

### Lưu và gửi thay đổi

Lưu scene/project, thoát Play Mode và kiểm tra Console. Sau đó chạy:

```sh
git status
git diff
git add Assets Packages ProjectSettings
git diff --cached --stat
git commit -m "Mo ta thay doi"
git push -u origin HEAD
```

Nếu sửa tài liệu, thêm file tương ứng trước khi commit, ví dụ `git add README.md`. Mở repo trên GitHub, chọn **Compare & pull request**, đặt nhánh đích là **main**, ghi rõ đã sửa gì và đã thử gì. Sau khi được kiểm tra và merge, thành viên khác pull `main` để nhận thay đổi. **Push lên nhánh cá nhân chưa làm thay đổi `main`.**

Luôn commit `.meta` cùng asset; di chuyển/đổi tên asset trong Unity để giữ liên kết. Project đã bật **Visible Meta Files** và **Force Text**. `Library`, `Logs`, `Temp`, `UserSettings` và thư mục build được `.gitignore` bỏ qua. Nếu pull báo conflict hoặc không thể fast-forward, giữ lại công việc hiện tại và xử lý cùng người sửa file đó; không dùng force push hay xóa file để bỏ qua lỗi.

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

AK74U (13/10/2026): Unity nhập model và biên dịch thành công. Đã kiểm tra 16 tổ hợp súng lục/AK × FPS/TPS × cầm/ngắm × đèn bật/tắt, khoảng cách hai cổ tay tới vị trí cầm AK, ảnh FPS/TPS và 5 thời điểm nạp đạn. Smoke test Play Mode trong scene `ForestPrototype` đạt: khởi tạo nhân vật/trang bị, nhặt đủ hai súng, băng riêng 12/30 viên, vị trí đầu nòng, hiệu ứng bắn, cất/rút/đổi bằng 1/2, bắt đầu nạp và hủy nạp khi đổi súng không mất đạn. Chưa chơi thử bằng chuột/bàn phím xuyên suốt một đêm. Animation nạp AK chi tiết hiện áp dụng cho FPS; TPS vẫn dùng động tác tay/súng bằng code. Unity báo một vài đa giác tự giao bị bỏ và hai clip tĩnh rỗng trong FBX nguồn; các clip sử dụng (IDLE/SHOOT/RELOAD1) đã nhập và xuất ảnh được.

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

