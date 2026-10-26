# Boss nai — model mới trong game chính

Từ 26/10/2026, `Resources/FirstNight.asset` dùng model và cầu lửa này trong
game chính. Đêm đầu vẫn chọn ngẫu nhiên nai/nhện với tỷ lệ 50/50.
Arena riêng vẫn có tại `Assets/Scenes/BossNaiModelTrialArena.unity`.
Mở scene, nhấn Play; boss và nhân vật tự xuất hiện tại sân tập.
Menu nhanh: **Forest Survival > Wendigo > New Model Trial > Open Combat Arena**.

| Phím | Chức năng |
|---|---|
| F6 | Dàn lại vị trí và thử bật nhảy – đập đất |
| F7 | Dàn lại vị trí và thử hai cầu lửa |
| F8 | Bật/tắt AI tự đánh |
| G | Bật/tắt bất tử; mặc định bật để xem animation |
| H | Hiện/ẩn HUD máu boss; mặc định ẩn |
| L | Đèn bổ sung để quan sát model |
| F5 | Chơi lại arena |
| WASD / Shift / V | Di chuyển / chạy / đổi FPS–TPS |

## Những gì được giữ và thay đổi

- `TrialConfig.asset` giữ 3.000 HP, charge cầu lửa 2 giây, sát thương,
  cooldown và cú nhảy đập đất của boss cũ. Bản chỉnh 22/10 giảm kích thước
  còn 70%: scale **1,12**, chiều cao khoảng **3,918 m** (trước đó 5,598 m).
  Collider và tầm đánh giảm theo scale; giữ tỷ lệ cơ thể và bộ gạc.
- FBX nguồn là mesh tĩnh, không có rig hoặc animation clip.
  Prefab thử dùng hệ 58 transform tương thích bộ diễn hoạt đang có;
  vị trí khớp, trọng số tay/chân/lưng và hướng bàn tay được chỉnh riêng.
- Đòn thường dùng `compactBossMelee`: cào luân phiên trái/phải, thân chỉ
  nghiêng nhẹ tối đa khoảng 10 độ, xoay vai và hồi về tư thế đứng.
  Bỏ ép hai cổ tay xuống bằng IK và bỏ hạ hông sâu. Sát thương quét theo
  đúng cổ tay/móng của tay đang đánh, trong cửa sổ contact cũ.
  `bossMeleeSpeed = 1,7`: tốc độ cào tăng 70%, thời lượng đòn từ 1,75 s
  còn khoảng 1,029 s. Damage 24 và thời gian nghỉ sau đòn giữ nguyên.
- Ba LOD giữ UV, normal và bộ texture PBR của model mới. LOD0 ưu tiên
  chất lượng ở cự ly gần (~429 nghìn tam giác); LOD1 ~138 nghìn,
  LOD2 ~44 nghìn. Không dùng mesh nguồn 1,5 triệu tam giác khi chạy game.
- Shader `TrialWendigo` dùng mask vùng ngực đi theo skinning.
  `_LavaPower` tăng trong lúc gồng chiêu 2, đỏ mạnh trên không,
  rồi giảm qua va chạm và hồi phục. Không thay texture bằng boss cũ.
- Cầu lửa bay **13,5 m/s** (9 × 1,5); lõi xoay **(91, 252, 133) độ/s**
  trên ba trục (nhanh hơn 40%). Charge và kích thước cầu giữ nguyên.
- `TrialFireballImpact` tăng thêm **40%** so với bản thử x2, tức **2,8 lần**
  hiệu ứng gốc, bao gồm particle theo Hierarchy và tầm sáng. Sát thương giữ nguyên.
- Lực đẩy cầu lửa **3 → 3,9** (+30%). Va chạm dùng `ReceiveImpact`
  sẵn có để rung camera, nháy đỏ viền và di chuyển CharacterController
  có kiểm tra va chạm. Có thời gian miễn nhận hit ngắn để hai quả
  chạm gần nhau không cộng dồn lực đẩy liên tục.

Game chính và BossNaiPractice dùng model mới qua cấu hình FirstNight.
Arena thử không cần thêm vào Build Settings để thay boss trong game chính.
Prefab cũ giữ lại làm nguồn dựng rig; cấu hình gốc để đối chiếu nằm trong
`Assets/Editor/BossNaiLegacyConfig.asset`, không nằm trong bản build.

## Nguồn và dựng lại

Nguồn do người dùng cung cấp:
`C:/Users/TUF/Downloads/709b31860909489aca8c1aaa85a91336.fbx`.

SHA-256: `A3B813FC7694F052C63A7832A9CED864EA349E9284EC9B94D302BF221F14B430`.

FBX 129 MB chỉ cần cho bước dựng lại và được giữ tại
`Assets/Art/BossNaiTrial/Source/NewBoss.fbx` trên máy làm việc, được gitignore.
Mesh `.asset`, texture, material, config và prefab đã tách thành asset Unity;
chơi arena không cần file FBX nguồn. Không sửa file gốc trong Downloads.

Để dựng lại trên máy khác, copy FBX vào đường dẫn Source ở trên, import
với Read/Write Enabled, giữ các texture đã trích xuất trong `Textures/`,
rồi chạy **Build Assets and Arena** khi không ở Play Mode.
Builder dùng baseline cố định để không nhân lặp các hệ số sau khi đã đưa
boss vào game. **Apply Boss to Main Game** áp dụng các tham chiếu và thông
số boss/cầu lửa vào FirstNight, giữ nguyên các đợt quái và boss nhện.
Các asset trong thư mục này hiện được game chính sử dụng.

## Kiểm tra

- Menu **Validate Assets**: so sánh thông số với bản cũ, chiều cao,
  rig, trọng số, mask ngực, hiệu ứng x2,8, tốc độ mới và việc tách khỏi FBX nguồn.
  Kiểm tra 30 tư thế gồm cả hai tay để phát hiện cạnh mesh bị kéo nhọn,
  thay đổi chiều dài tay/chân hoặc phần thân gập quá sâu khi đánh thường.
- Vào Play Mode ở arena mới, chạy **Validate Live Combat (Play Mode)**:
  theo dõi hai đạn thực, thời điểm thả, damage, knockback, nháy đỏ,
  gồng ngực, bật nhảy và số lần chạm đất. Tạm giữ input trong lượt kiểm tra.
- **Validate Melee (Play Mode)**: cả hai tay gây 24 HP ở tầm 1,79 m,
  contact khoảng phase 0,49 với thời lượng đòn 1,029 s; đứng cách 3,6 m không bị trúng.
- **Validate Main Game (Fresh Forest Play Mode)**: các đợt quái, spawn
  model mới với đúng scale/tốc độ cào, hạ boss và sang bình minh/chiến thắng.
- Báo cáo và ảnh kiểm tra ghi vào `Logs/BossNaiTrial/` (không đưa vào Git).
  Sau khi kiểm tra xong, Stop/Play để trở về phiên tập mặc định.

Đã kiểm tra trong Unity Editor 6000.0.63f1; chưa xuất standalone build
cho riêng arena thử này.

Lượt kiểm tra ngày 22/10/2026: hai cầu lửa thả sau khoảng 2 giây,
hai vụ nổ, lực đẩy 3,9 và dịch chuyển nhân vật khoảng 0,59 m; damage cầu lửa
18, tổng damage sau cú đập đất 60. Ngực đạt `_LavaPower = 1`, boss
nhảy cao 3,32 m và chỉ phát một lần va chạm đất. Không có lỗi Console.

Ngày 26/10/2026: kiểm tra cào 1,7x cho cả hai tay đạt; luồng game chính
với boss nai mới và luồng boss nhện đều đi tới chiến thắng. Không có lỗi Console.
