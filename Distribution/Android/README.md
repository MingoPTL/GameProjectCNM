# Bloodwood trên Android và chơi phối hợp hai người

## Bloodwood Survival cho Android

**Bloodwood Survival** dùng cho Android 7.0 trở lên trên máy ARM64.

- **Chơi mới** mở game trên điện thoại. Chạm **Bỏ qua intro** để vào thẳng màn chơi. Dùng joystick trái để di chuyển, vuốt vùng trống để xoay camera và chạm **Chạy** hoặc **Ngắm** để bật hay tắt. Mục **Thêm** chứa súng, dao, túi đồ, đèn, hồi máu, pin, cúi, đổi góc nhìn và radio.
- **Camera AR B-17** mở camera sau để quét [thẻ AprilTag B-17](../../Assets/AR/B17CameraMarker.png). Hiển thị thẻ trên màn hình khác hoặc in ra, cấp quyền Camera khi được hỏi. Chọn **Về menu** để quay lại game.
- **LAN CO-OP** cho phép một máy tạo phòng và một máy vào phòng. Kết nối cả hai vào cùng mạng Wi-Fi. Trên máy thứ nhất chọn **Tạo phòng**. Trên máy thứ hai nhập IPv4 của máy tạo phòng rồi chọn **Vào phòng**. Máy tạo phòng chạy trận đấu, máy vào phòng điều khiển nhân vật hỗ trợ qua hình ảnh truyền trực tiếp. Có thể dùng hai máy Android hoặc phối hợp với bản PC.

Cách build lại trong Unity 6000.0.63f1 là chuyển Build Profile sang Android, đặt **Active Input Handling** thành **Input Manager (Old)** trong Player Settings của bản build, rồi chọn **Forest Survival → Build Bloodwood Android APK**. Unity lưu APK tại `Builds/Android/Bloodwood-Survival.apk`.

## Các APK chuyên dụng

| Bạn muốn làm gì? | Tệp cần tải | Cần PC chạy game? |
|---|---|---|
| Chơi cùng Bale bằng điện thoại qua Wi-Fi hoặc USB | [Bloodwood LAN Support](Bloodwood-LAN-Support.apk) | Có |
| Xem mô hình phòng thí nghiệm B-17 qua camera | [Bloodwood Camera AR](Bloodwood-B17-Camera-AR.apk) và [ảnh thẻ](../../Assets/AR/B17CameraMarker.png) | Chỉ cần một màn hình khác hoặc thẻ in |
| Chơi với hai PC | Cả hai dùng cùng phiên bản nhánh Quan | Có |

Trên GitHub, mở tệp APK rồi chọn **Download raw file**. Nếu đã pull, lấy trực tiếp trong `Distribution/Android`. Hai ứng dụng cài độc lập. LAN Support là màn hình và bộ điều khiển cho đồng đội. PC mô phỏng trận đấu và gửi hình JPEG 640 × 360 từ camera riêng. Mỗi phòng có một Bale và một đồng đội. Không cần Unity Relay, tài khoản, Docker hay Adafruit để kết nối phòng.

## 1. Chuẩn bị

**Điện thoại.** Dùng Android 7.0 trở lên. Riêng AR cần ARM64. Chép APK vào Downloads, mở bằng trình quản lý tệp, cho phép cài từ nguồn này nếu cần rồi thu hồi quyền sau khi cài. Nếu Android báo xung đột chữ ký, dùng bản có cùng chữ ký hoặc sao lưu trước khi gỡ bản cũ. Có thể đối chiếu [SHA-256](SHA256SUMS.txt) bằng `Get-FileHash .\Distribution\Android\*.apk` trong PowerShell.

**Máy chủ Windows.** Lưu thay đổi đang làm trước khi đổi nhánh. Trong thư mục dự án chạy

```powershell
git switch Quan
git pull --ff-only origin Quan
```

1. Trong Unity Hub mở thư mục chứa Assets bằng Unity **6000.0.63f1**. Chọn nền tảng Windows trong Build Profiles. Chờ Unity nhập tài nguyên và biên dịch.
2. Mở `Assets/Scenes/ForestPrototype.unity`, nhấn **Play**. Nếu đã có bản Windows cùng phiên bản, mở game trực tiếp.
3. Ở menu chính chọn **LAN CO-OP → Host game / Tạo phòng**. Chờ thông báo cổng TCP 27817. Giữ game mở. Khi khách vào, lượt chơi bắt đầu ở xác máy bay.
4. Chọn một trong hai cách dưới đây. Wi-Fi tiện khi chơi bình thường. USB phù hợp khi mạng trường chặn kết nối giữa các thiết bị.

## 2. Cách A — Wi-Fi hoặc mạng LAN

1. Kết nối điện thoại và PC vào cùng mạng nội bộ tin cậy. PC có thể cắm Ethernet vào cùng router. Không cần cáp USB hay USB debugging.
2. Chạy `ipconfig` trên PC. Đọc IPv4 của Wi-Fi hoặc Ethernet đang dùng. Bỏ qua địa chỉ của Docker, WSL và VPN.
3. Mở **Bloodwood LAN Support**, nhập riêng IPv4 của PC, ví dụ `192.168.100.193`. Không thêm http, cổng hoặc khoảng trắng. Nhấn **JOIN GAME**. IP có thể đổi mỗi lần kết nối mạng.
4. Nếu khách cũng dùng Windows, mở cùng bản game, chọn **LAN CO-OP**, nhập IP như trên rồi **Join game**. Dùng WASD, chuột để nhìn, chuột trái để bắn và Esc để rời.
5. Thử đi và xoay góc nhìn. Rời ứng dụng rồi mở lại và Join lần nữa trong khi chủ phòng vẫn đang chơi.

### Nếu hết thời gian chờ trên Wi-Fi

- Khi phòng đang chờ khách, chạy `Get-NetTCPConnection -LocalPort 27817 -State Listen` trên PC. Nếu trống, kiểm tra đã bấm Host và chưa có khách khác. Khi đã kết nối, kiểm tra trạng thái Established thay cho Listen.
- Tránh Wi-Fi khách có chế độ cách ly thiết bị. Kiểm tra lại IP, VPN và mạng đang dùng. Chỉ đặt mạng gia đình tin cậy thành Private. Với mạng công cộng, ưu tiên USB.
- Giữ Windows Firewall bật. Trên mạng riêng, mở `wf.msc` → **Inbound Rules**. Kiểm tra quy tắc áp dụng cho đúng Unity.exe hoặc file game Windows đang chạy. Quy tắc **Block** trùng ứng dụng và hồ sơ mạng sẽ thắng **Allow**. Nếu máy do trường quản lý, hỏi quản trị viên hoặc dùng USB.
- Trên máy cá nhân, nếu cần, tạo **New Rule → Custom**, chọn đúng chương trình, TCP, local port 27817. Trong **Scope**, giới hạn Remote IP ở IPv4 của điện thoại, chọn **Allow** và chỉ áp dụng **Private**. Đặt tên dễ nhận biết để gỡ sau buổi demo. Nếu vẫn có Block trên Private, kiểm tra phạm vi quy tắc trước khi chỉnh. Không mở cổng router ra Internet. Phòng dành cho mạng tin cậy, không có mật khẩu.

## 3. Cách B — USB qua ADB

Cần cáp truyền dữ liệu và Android SDK Platform-Tools trên PC. Có thể dùng adb.exe trong thư mục SDK/platform-tools của Unity Android Build Support. Nếu adb chưa có trong PATH, mở PowerShell tại thư mục đó và thay `adb` bằng `.\adb.exe`.

1. Trên điện thoại bật Developer options và USB debugging. Cắm cáp, mở khóa màn hình rồi chấp nhận hộp thoại cấp quyền cho đúng PC.
2. Tạo phòng trên PC như mục 1. Chạy các lệnh sau trong PowerShell.

```powershell
adb devices
adb reverse tcp:27817 tcp:27817
adb reverse --list
```

3. Thiết bị phải hiện **device**. Nếu thấy **unauthorized**, mở khóa và xác nhận quyền. Nếu không thấy thiết bị, kiểm tra cáp, chế độ truyền dữ liệu và driver USB.
4. Trong LAN Support nhập **127.0.0.1** rồi **JOIN GAME**. ADB chuyển tiếp cổng này về PC qua cáp. Giữ cáp trong suốt phiên. Sau khi rút và cắm lại, chạy lại lệnh reverse nếu cần.
5. Khi xong, thoát ứng dụng, dừng Play trên PC và chạy `adb reverse --remove tcp:27817`. Có thể tắt USB debugging. Khi quay lại Wi-Fi, nhớ đổi địa chỉ đã lưu thành IPv4 của PC.

Có thể cài cả hai APK bằng ADB từ thư mục gốc dự án nếu adb đã nằm trong PATH.

```powershell
adb install -r .\Distribution\Android\Bloodwood-LAN-Support.apk
adb install -r .\Distribution\Android\Bloodwood-B17-Camera-AR.apk
```

## 4. Điều khiển và kết quả thử

Xoay ngang điện thoại. Kéo vòng trái để đi, vuốt nửa phải để nhìn, chạm hoặc giữ **FIRE** để bắn. Kéo trên FIRE để vừa nhìn vừa bắn. Back hoặc đưa ứng dụng xuống nền sẽ ngắt phiên. Mở lại rồi Join để trở về phòng nếu trận vẫn còn. Khi thấy **HOST PAUSED**, tiếp tục trên PC. Nếu báo **Protocol mismatch**, cập nhật cả game PC và APK cùng phiên bản.

Bale phụ trách vật phẩm, máu và nhiệm vụ cứu Emma. Đồng đội hỗ trợ chiến đấu. Trên Redmi Android 15 đã thử truyền hình, di chuyển, xoay và FIRE qua cả USB lẫn Wi-Fi. Đã thử vào lại phòng qua Wi-Fi. Chưa đo độ trễ hoặc xác nhận cả trận trên điện thoại.

![Ảnh thực tế trên Redmi khi chơi qua Wi-Fi](Wifi-demo.png)

## 5. Camera AR độc lập

Mở [thẻ AprilTag B-17](../../Assets/AR/B17CameraMarker.png) trên màn hình khác hoặc in rộng khoảng 14 cm. Giữ viền trắng nguyên vẹn. Mở **Bloodwood B-17 Camera**, cấp quyền camera sau và đưa toàn bộ thẻ vào khung hình. Khi phòng xuất hiện, di chuyển máy chậm quanh thẻ. Nếu mất mô hình, tăng sáng, tránh phản chiếu và đưa đủ bốn góc thẻ vào khung. Không cần mở phòng LAN. Redmi đã nhận diện thẻ số 0 và tạo mô hình.

## 6. Build lại từ mã nguồn

- **LAN Support** dùng Java trong [Tools/AndroidSupport](../../Tools/AndroidSupport), ghép với [LanCoop.cs](../../Assets/Scripts/LanCoop.cs). Cài JDK 17, Android SDK Platform 35 và Build Tools. Từ thư mục gốc chạy lệnh bên dưới, thay đường dẫn theo máy. Script tạo khóa ký thử cục bộ trong Library/AndroidLanSupport. Không chia sẻ khóa riêng.
- **Camera AR** cần Unity Android Build Support cùng SDK, NDK và OpenJDK. Lưu scene, vào **File → Build Profiles → Android → Switch Platform**, chờ nhập xong rồi chọn **Forest Survival → B-17 → Build Camera Marker APK**. Chuyển lại Windows trước khi làm host.
- Hai quy trình xuất vào `Builds/Android`. Khi phát hành bản mới, kiểm tra trên máy thật, sao chép APK cần cập nhật sang `Distribution/Android` và cập nhật SHA256SUMS.txt. Không cần commit Library hay khóa ký.

```powershell
.\Tools\AndroidSupport\build.ps1 -Sdk 'D:\Android\SDK' -Jdk 'D:\Android\OpenJDK'
```
