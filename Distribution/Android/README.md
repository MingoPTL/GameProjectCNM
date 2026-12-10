# Bloodwood trên Android và chơi phối hợp hai người

## Bloodwood Survival cho Android

**[Tải Bloodwood Survival 1.0.8 (APK, 348 MB)](https://github.com/MingoPTL/GameProjectCNM/releases/download/android-1.0.8/Bloodwood-Survival.apk)**. Mở tệp vừa tải trên điện thoại ARM64 chạy Android 7.0 trở lên để cài. Bản này có mã phiên bản 10. SHA-256 của APK là `2b8ae980f63a0216023a2d90b006e62ad3b729f13b452be5628ea5a21197c4b1`.

- **Chơi mới** mở game trên điện thoại. Chạm **Bỏ qua intro** để vào thẳng màn chơi. Dùng joystick trái để di chuyển, vuốt vùng trống để xoay camera và chạm **Chạy** hoặc **Ngắm** để bật hay tắt. Mục **Thêm** chứa súng, dao, túi đồ, đèn, hồi máu, pin, cúi, đổi góc nhìn và radio.
- **Camera AR B-17** mở camera sau để quét [thẻ AprilTag B-17](../../Assets/AR/B17CameraMarker.png). Hiển thị thẻ trên màn hình khác hoặc in ra, cấp quyền Camera khi được hỏi. Chọn **Về menu** để quay lại game.
- **LAN CO-OP** trong Bloodwood Survival cho phép một máy tạo phòng và một máy vào phòng. Kết nối cả hai vào cùng Wi-Fi hoặc điểm phát sóng. Trên máy thứ nhất chọn **Tạo phòng**. Trên máy thứ hai mở game và chọn phòng trong danh sách. Nếu phòng chưa hiện, dùng IPv4 hiển thị trên máy chủ rồi chọn **Vào bằng IP**. Để có HUD và đủ nút điều khiển của đồng đội, cập nhật cả máy chủ lẫn máy khách lên bản mới. Có thể dùng hai máy Android hoặc phối hợp với bản PC.

Cách build lại trong Unity 6000.0.63f1 là chuyển Build Profile sang Android, đặt **Active Input Handling** thành **Input Manager (Old)** trong Player Settings của bản build, rồi chọn **Forest Survival → Build Bloodwood Android APK**. Unity lưu APK tại `Builds/Android/Bloodwood-Survival.apk`.

## Các APK chuyên dụng

| Bạn muốn làm gì? | Tệp cần tải | Cần PC chạy game? |
|---|---|---|
| Chơi cùng Bale bằng điện thoại qua Wi-Fi hoặc USB | [Bloodwood LAN Support](Bloodwood-LAN-Support.apk) | Có |
| Xem mô hình phòng thí nghiệm B-17 qua camera | [Bloodwood Camera AR](Bloodwood-B17-Camera-AR.apk) và [ảnh thẻ](../../Assets/AR/B17CameraMarker.png) | Chỉ cần một màn hình khác hoặc thẻ in |
| Chơi với hai PC | Cả hai dùng cùng phiên bản nhánh main | Có |

Trên GitHub, mở tệp APK rồi chọn **Download raw file**. Nếu đã pull, lấy trực tiếp trong `Distribution/Android`. Hai ứng dụng cài độc lập. LAN Support là màn hình và bộ điều khiển cho đồng đội. PC mô phỏng trận đấu và gửi hình JPEG 640 × 360 từ camera riêng. Mỗi phòng có một Bale và một đồng đội. Không cần Unity Relay, tài khoản, Docker hay Adafruit để kết nối phòng.

## 1. Chuẩn bị

**Điện thoại.** Dùng Android 7.0 trở lên. Riêng AR cần ARM64. Chép APK vào Downloads, mở bằng trình quản lý tệp, cho phép cài từ nguồn này nếu cần rồi thu hồi quyền sau khi cài. Nếu Android báo xung đột chữ ký, dùng bản có cùng chữ ký hoặc sao lưu trước khi gỡ bản cũ. Có thể đối chiếu [SHA-256](SHA256SUMS.txt) bằng `Get-FileHash .\Distribution\Android\*.apk` trong PowerShell.

**Máy chủ Windows.** Lưu thay đổi đang làm trước khi đổi nhánh. Trong thư mục dự án chạy

```powershell
git switch main
git pull --ff-only origin main
```

1. Trong Unity Hub mở thư mục chứa Assets bằng Unity **6000.0.63f1**. Chọn nền tảng Windows trong Build Profiles. Chờ Unity nhập tài nguyên và biên dịch.
2. Mở `Assets/Scenes/ForestPrototype.unity`, nhấn **Play**. Nếu đã có bản Windows cùng phiên bản, mở game trực tiếp.
3. Ở menu chính chọn **LAN CO-OP → Host game / Tạo phòng**. Chờ dòng **Đang chờ đồng đội** và giữ game mở. Khi khách vào, lượt chơi bắt đầu ở xác máy bay.
4. Chọn một trong hai cách dưới đây. Wi-Fi tiện khi chơi bình thường. USB phù hợp khi mạng trường chặn kết nối giữa các thiết bị.

## 2. Cách A — Wi-Fi hoặc mạng LAN

1. Kết nối các máy vào cùng mạng nội bộ tin cậy. Có thể dùng điểm phát sóng của điện thoại. PC có thể cắm Ethernet vào cùng router. Không cần cáp USB hay USB debugging. Phòng có hai chỗ. Điện thoại có thể chỉ phát Wi-Fi để hai PC chơi.
2. Chạy `ipconfig` trên PC. Đọc IPv4 của Wi-Fi hoặc Ethernet đang dùng. Bỏ qua địa chỉ của Docker, WSL và VPN.
3. Mở **Bloodwood LAN Co-op** bản 1.1, chọn **Find rooms on Wi-Fi** rồi chọn phòng của PC. Bản LAN Support 1.0 hoặc mạng chặn tự tìm phòng vẫn có thể vào bằng IPv4 của PC, ví dụ `192.168.100.193`. Nhập riêng địa chỉ rồi chọn **Join game**.
4. Nếu khách dùng bản Bloodwood Survival đầy đủ trên Windows hoặc Android, chọn **LAN CO-OP** rồi chọn phòng trong danh sách, hoặc chọn **Vào bằng IP**. Dùng WASD, chuột để nhìn, chuột trái để bắn và Esc để rời trên Windows. Trên Android dùng joystick, vùng vuốt camera, nút bắn và nút ở góc trên bên phải để rời.
5. Thử đi và xoay góc nhìn. Rời ứng dụng rồi mở lại và Join lần nữa trong khi chủ phòng vẫn đang chơi.

### Nếu hết thời gian chờ trên Wi-Fi

- Nếu danh sách phòng trống nhưng vào bằng IP được, mạng hoặc tường lửa đang chặn gói tìm phòng qua UDP 27817. Kết nối vào trận dùng TCP 27817.
- Khi phòng đang chờ khách, chạy `Get-NetTCPConnection -LocalPort 27817 -State Listen` trên PC. Nếu trống, kiểm tra đã bấm Host và chưa có khách khác. Khi đã kết nối, kiểm tra trạng thái Established thay cho Listen.
- Tránh Wi-Fi khách có chế độ cách ly thiết bị. Kiểm tra lại IP, VPN và mạng đang dùng. Chỉ đặt mạng gia đình tin cậy thành Private. Với mạng công cộng, ưu tiên USB.
- Giữ Windows Firewall bật. Trên mạng riêng, mở `wf.msc` → **Inbound Rules**. Kiểm tra quy tắc áp dụng cho đúng Unity.exe hoặc file game Windows đang chạy. Quy tắc **Block** trùng ứng dụng và hồ sơ mạng sẽ thắng **Allow**. Nếu máy do trường quản lý, hỏi quản trị viên hoặc dùng USB.
- Trên máy cá nhân, nếu cần, tạo quy tắc **Allow** cho đúng chương trình và cổng cục bộ TCP 27817, chỉ áp dụng **Private**. Thêm UDP 27817 nếu muốn khách tự tìm phòng. Trong **Scope**, chọn **Local subnet** để các máy cùng mạng vào được mà không cần khai báo từng IP. Phòng dành cho mạng tin cậy và đủ chỗ cho một đồng đội.

### Demo radio Emma

Để dùng radio Emma với Ollama, PC đang chạy dịch vụ Emma nên tạo phòng. Chạy `start-emma.bat` nếu dùng Ollama cài trực tiếp, hoặc dùng cấu hình Docker của dự án. Cả hai cách đều cung cấp radio qua `127.0.0.1:8017` trên máy chủ. Máy khách chỉ cần vào cùng mạng và tham gia phòng.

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

Thêm `-SideBySide` để tạo `Builds/Android/Bloodwood-LAN-Coop.apk` với mã ứng dụng riêng. Bản này cài cạnh LAN Support 1.0 khi hai APK dùng khóa ký khác nhau.
