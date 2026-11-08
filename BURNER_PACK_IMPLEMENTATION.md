# Bộ BURNER — 16/10/2026

## Trong game

- AKM thay AK74U trong lượt chơi, vật phẩm ngoài map, HUD và trang bị FPS/TPS. Phím **1** chọn/cất AKM; băng 30 viên, nạp 5,67 hoặc 6,4 giây.
- Beretta thay model súng lục; phím **2** chọn/cất, băng 12 viên, nạp 3,8 hoặc 3,47 giây. Hai băng độc lập, dùng chung đạn dự trữ và gây 25 sát thương/phát như trước.
- Mỗi lần bắt đầu reload hợp lệ chọn ngẫu nhiên `reload1` hoặc `reload2`. Lựa chọn được giữ nguyên tới khi hoàn thành/hủy nạp; giữ R hay gọi nạp lại khi đang nạp không đổi động tác. FPS và TPS dùng cùng lựa chọn. Mỗi động tác chạy ở 30 FPS gốc; thời gian gameplay lấy trực tiếp từ frame range, đạn chỉ cộng khi động tác kết thúc.
- Dao bướm nằm cùng đồ khởi đầu, nhấn E để nhặt; phím **3** chọn/cất và phát animation xuất hiện/mở dao gốc 2–362, rồi chuyển sang tư thế cầm ngược; nhấn **3** khi đang cầm dao phát múa cất 392–662, giữ rig dao đến hết động tác rồi bật hai tay không. R không điều khiển dao. Không đánh trong khi múa rút/cất. Khi sẵn sàng, chuột trái đánh bằng hai đoạn FBX gốc, luân phiên 758–792 và 798–824. Tư thế sẵn sàng ở frame 700, cầm ngược và có tay trái như model nguồn. Đòn hao 15 stamina, gây 35 sát thương, tầm 1,65 m, thời gian 1,36/1,04 giây cộng 0,08 giây nghỉ; sát thương kích hoạt tại frame 772/805. Kiểm tra vật cản và gây sát thương một lần mỗi nhát. Chuyển vũ khí hủy đòn đang chờ.
- Ống tiêm là vật phẩm và animation hồi máu. Phím **Q** hoặc nút dùng trong túi bắt đầu động tác 4,75 giây (tốc độ 1,2×); tiêu hao một món ngay khi bắt đầu, cộng 35 HP tại 60% động tác. Đủ máu không tiêu hao; không chồng nhiều lần tiêm, bắn, đổi vũ khí hay nạp đạn trong lúc tiêm. Dùng từ túi sẽ đóng túi để phát động tác. Nếu bị hạ trước thời điểm tiêm, không hồi máu. Menu/túi đồ/mất focus dừng thời gian động tác.
- Giữ các thay đổi HUD, dấu nhà/minimap, hướng mặt và stamina trước đó. Các trường `SupplyKind.Food` và `LootItem.Kind.Rifle` giữ tên cũ để tương thích dữ liệu, nay hiển thị ống tiêm và AKM.

## Asset và animation

FBX nguồn gom các động tác vào một timeline dài và dùng hai rig riêng cho tay/vũ khí. Bộ chuyển đổi giữ cả hai rig đồng bộ, xuất vertices/UV/normal/skin weights/bindposes và transform xương theo từng frame sang `.bytes`. `BurnerModel` tạo Mesh/SkinnedMeshRenderer, dùng vật liệu Built-in Standard và nội suy các frame. Không cần plugin FBX/glTF lúc chạy.

`Definition.json` của từng bộ chỉ rõ đoạn timeline, vật liệu và điểm đầu nòng. Tách timeline hiện tại:

| Bộ | Idle | Bắn | Reload 1 | Reload 2 | Động tác khác |
| --- | --- | --- | --- | --- | --- |
| AKM | 190 (giữ) | Giật bằng lò xo; đoạn nguồn 384–412 được giữ trong asset | 212–382 | 450–642 | Nguồn có đoạn rút súng 2–30 |
| Beretta | 335 (giữ) | 341–355 (0,20 giây) | 216–330 | 382–486 | Nguồn có đoạn rút súng 2–30 |
| Dao bướm | 700 (giữ) | — | — | — | Xuất hiện 2–362; múa cất 392–662; đánh 758–792 và 798–824 |
| Ống tiêm | 40–41 | — | — | — | Hồi máu 2–173 |

### Giật AKM — 04/11/2026

`BurnerEquipment` dùng xung giật cho toàn bộ rig tay/súng, xoay quanh điểm cầm: hất đầu nòng, lùi súng và nghiêng ngang nhẹ theo từng phát. Tích phân lò xo tắt dần có nghiệm chính xác nên không phụ thuộc bước thời gian. Bắn liên thanh cộng xung vào phần hồi đang diễn ra, thay vì khởi động lại animation nguồn 0,93 giây sau mỗi 0,10 giây. Hai tay giữ tư thế cầm gốc; nhả cò hồi về vị trí cũ. ADS giảm biên độ xuống 45%. Nạp đạn, cất hoặc đổi vũ khí xóa xung còn dư. Beretta tiếp tục dùng animation bắn gốc; trạng thái bắn không truyền sang khẩu vừa đổi. Áp dụng rig cho cả FPS và TPS, giữ cách tính sát thương và tốc độ bắn hiện có.

Kiểm tra Unity 6000.0.63f1 trên bản sao riêng: bắn liên tục 5 giây tại 30/60/120 FPS, biên độ đỉnh khoảng 3,04/3,04/3,09 độ; không tích lũy lệch sau khi nhả cò, tay giữ điểm cầm, ADS và hủy giật khi nạp/đổi súng đều pass. Bản kiểm tra chỉ dùng module Unity cần thiết và assets BURNER của project; không chạy toàn bộ gameplay hoặc thao tác chuột vật lý. Bản sao, script, log và ảnh kiểm thử được xóa sau kiểm tra.

Điều chỉnh tiếp theo để người chơi phải ghìm tâm: tăng xung nảy của rig thêm 20% (90 → 108, giới hạn vận tốc 140 → 168). Mỗi phát AKM được chấp nhận tăng hướng ngắm lên 1,05° khi bắn thường hoặc 0,75° khi ADS. Thay đổi góc xảy ra sau khi xử lý viên đạn hiện tại, nên các viên tiếp theo đi theo hướng ngắm đã giật lên. Hướng ngắm giữ vị trí mới khi nhả cò; người chơi kéo chuột xuống để bù. Chỉ độ nảy của model tự hồi. Súng lục, tốc độ bắn, sát thương và kiểm tra stamina/đạn giữ nguyên. Phát bắn bị từ chối không làm giật hướng ngắm; góc vẫn giới hạn −65° đến 75°.

Kiểm tra Play Mode trên fixture riêng đã pass: 20 phát AKM bắn thường nâng hướng ngắm 21°, đường tính ADS nâng 15° sau 20 xung, phát bắn bị chặn bởi cooldown/đạn/stamina không đổi góc, súng lục bắn được mà không nhận độ giật AKM, góc ngắm không vượt giới hạn. Fixture gọi đường xử lý bắn thật và hàm tính recoil ADS, không mô phỏng thao tác chuột. Các file và bản sao kiểm thử được dọn sau khi chạy.

AKM, Beretta và ống tiêm dùng 30 FPS; FBX dao dùng 25 FPS. Bộ xuất đọc FPS của scene, không cố định 30 FPS. Reload, bắn và tiêm phát theo tốc độ nguồn. Idle không lặp các đoạn demo có đầu/cuối khác nhau; giữ pose và thêm nhịp thở 1,2 mm, giảm về 0 khi ngắm. Chuyển state blend xương 0,18 giây, bắn blend 0,035 giây. ADS dùng điểm hiệu chỉnh cố định theo thước ngắm, không kéo đầu nòng về tâm mỗi frame; FOV ADS là 58°. Các đoạn rút súng được giữ trong metadata để chỉnh tiếp; hiện chọn súng chuyển về pose idle, không khóa người chơi chờ động tác rút súng.

Asset AK74U cũ được giữ để phục hồi và tham khảo, không được trang bị trong gameplay mới. Các entry kiểm tra cũ được nối sang bộ kiểm tra BURNER.

## Xác minh

- Kiểm tra cấu trúc bốn bộ dữ liệu: hierarchy xương, quaternion, chỉ số tam giác, skin weights, frame range, file texture và điểm đầu nòng đều đạt.
- Tái tạo skinning từ dữ liệu đã xuất và đối chiếu với FBX trong Blender: các pose idle, hai reload, vung dao và tiêm đạt; chênh lệch bounding box tối đa dưới 0,001 mm ở các mẫu đã kiểm tra. Ảnh đã render từ dữ liệu chuyển đổi trong thư mục nguồn `Previews`.
- Biên dịch toàn bộ runtime và Editor bằng Roslyn đi kèm Unity đạt.
- Unity batch mode đã chạy **Forest Survival → Validate Burner Pack** thành công: mesh/vật liệu, sample skin, hai reload riêng, lựa chọn ngẫu nhiên không đổi giữa chừng, băng đạn riêng, đổi dao/súng và hồi máu đúng thời điểm. Log trong `Logs/burner-unity-validation.log`.
- Kiểm tra cuối và ảnh render Unity: `BurnerPackValidation.Capture`, ghi `Logs/burner-unity-capture.log` và `Logs/BurnerPack/*.png`.

Đây là kiểm tra Editor và render có điều khiển; chưa thay thế một lượt chơi tay với chuột/bàn phím. Cần chơi thử để tinh chỉnh tốc độ động tác, tay IK TPS, cảm giác chém và cân bằng. Không có benchmark FPS mới trong lượt tích hợp này.

Nguồn/giấy phép: [ASSET_CREDITS.md](Assets/Art/BurnerPack/ASSET_CREDITS.md).

## Rà lại chuyển động sau phản hồi

`BurnerMotionValidation.Capture` chạy controller trang bị thực ở FPS, xuất chuỗi 12 FPS trong `Logs/BurnerMotion`. Kiểm tra idle qua 360 bước 60 Hz, thời gian từng reload, không cộng đạn sớm, múa dao/chém ngắt múa và syringe đều đạt (`BURNER_MOTION_PASS`). Các ảnh ADS và chuỗi khung hình đã được kiểm tra. Bộ kiểm tra nền vẫn đạt 284 mục. Kiểm tra Play Mode scene thật chưa chạy được ở lượt sửa này vì project đang mở trong Unity của người dùng.

## Kiểm tra trực tiếp file dao gốc

Nhập mới `mariposa.fbx` xác nhận hai action `Armature|Scene` và `Armature.001|Scene` là hai rig đồng bộ, cùng timeline frame 2–839 ở 25 FPS, không có NLA hay clip attack riêng được đặt tên. Đoạn cuối có tư thế sẵn sàng cầm ngược (khoảng 686–758), đòn thứ nhất 758–792 và đòn thứ hai 798–824. Đã bỏ hoàn toàn phép xoay/đẩy cụm tay procedural khi chém. Nguồn được render dày hơn, mỗi 3 frame ở cuối timeline, để đối chiếu với ảnh người dùng.

Kiểm tra Unity trên bản sao `CharacterLab/KnifeSourceValidation` đạt 290 mục nền và `BURNER_MOTION_PASS`. Kiểm tra thêm hai đòn luân phiên, đúng thời gian 25 FPS, không gây sát thương trước frame đánh và tay thực sự di chuyển bằng xương nguồn. Chuỗi render hai đòn đã đối chiếu với ảnh tham chiếu; mã runtime và metadata trong bản sao được đối chiếu hash với project chính. Đây là kiểm tra Editor có điều khiển, không phải chơi tay trọn lượt.

## Điều khiển dao bằng phím 3

Phím 3 khi tay không/cầm súng bắt đầu múa rút dao (2–362), sau đó về tư thế chiến đấu 700. Phím 3 khi đang cầm dao bắt đầu múa cất (392–662), kết thúc mới ẩn dao và bật FirstPersonArms. Bấm 3 nhiều lần lúc cất không khởi động lại động tác. Đòn đánh bị khóa trong khi rút/cất, không hao stamina khi bị khóa. R chỉ nạp súng. Chuyển sang súng bằng 1/2 vẫn hủy trạng thái dao.

## Chỉnh bắn lục, tốc độ dao và lửa đầu nòng (17/10/2026)

- Beretta dùng đoạn recoil 341–355 thay cho 170–205 chứa động tác đưa tay rời báng súng. Phát trong 0,20 giây để kết thúc trước nhịp bắn 0,22 giây; hai tay và vũ khí vẫn dùng cùng dữ liệu xương nguồn. `shootDuration` chỉ ghi đè thời gian bắn của Beretta, không đổi reload hay tốc độ bắn gameplay. Bộ xuất dữ liệu giữ cùng metadata.
- Múa rút/cất dao chạy ở 2× tốc độ nguồn: 7,20/5,40 giây. Hai nhát chém chạy ở 2×: 0,68/0,52 giây, nghỉ 0,04 giây. Thời điểm sát thương vẫn ở frame 772/805 nên tăng tốc cùng animation, mỗi nhát chỉ có một lần trúng. Blend vào động tác cũng rút ngắn tương ứng. Các timing này thay thế timing trong ghi chú kiểm tra cũ ở trên.
- Thay quả cầu phát sáng bằng lửa ngắn, tia lửa mảnh và đèn chớp 45 ms; không có khói. Hướng nòng được hiệu chỉnh từ xương vũ khí ở tư thế nghỉ rồi theo recoil. Hiệu ứng cập nhật vị trí/hướng sau khi sample pose mỗi frame ở cả FPS và TPS. Hạt tia lửa ở world space, có texture mềm và mờ dần. Đèn/lửa tự tắt ngay cả khi player ngừng tick vì túi đồ hoặc bị hạ.
- `Forest Survival → Validate Combat Polish` chạy kiểm tra nền Burner Pack, bắn lục liên tục ở 30/60/120 FPS (tay di chuyển tối đa khoảng 4–4,3 cm), vị trí/hướng hiệu ứng ở cả hai góc nhìn, tự tắt chớp và timing hai nhát chém. Ảnh render trong `Logs/CombatPolish`. Xác minh Unity batch trên bản sao `CharacterLab/QuanBossMergeValidation`, mã và dữ liệu liên quan khớp với project chính; chưa thay thế chơi thử bằng chuột/bàn phím.

## Gạt đòn bằng dao bướm

Khi dao đã rút xong, bấm chuột phải để đưa dao lên và mở cửa sổ gạt 0,18 giây. Gạt được đòn cận chiến phía trước hoặc cầu lửa đang bay tới. Không có thanh mất thăng bằng, phản đòn tự động hay cơ chế giữ nút để đỡ thường. Bấm hụt cần 0,26 giây trước lần thử tiếp; gạt trúng cho phép bấm tiếp ngay để theo nhịp chuỗi đòn. Không vừa chém vừa gạt. Menu, túi đồ, đổi vũ khí, tiêm và đập đất làm choáng đều hủy cửa sổ đang mở.

Gạt cận chiến ngăn sát thương và lực đẩy của lần va chạm đó; đòn quái vẫn được đánh dấu đã chạm để không đánh trúng lại trong cùng cú vung. Tia lửa được phát ở đầu lưỡi dao sau khi pose cập nhật, kèm đúng một tiếng kim loại `KnifeDeflect.wav` mỗi lần gạt trúng. Cả rig tay và dao blend tới tư thế giơ lưỡi dao ở frame 768 của nguồn, giữ skinning và cách cầm gốc. `bladeTipLocal` lấy từ đỉnh lưỡi dao trong dữ liệu mesh, độc lập với điểm muzzle dành cho súng. Góc nhìn thứ ba dùng cùng trạng thái và IK tay theo rig vũ khí.

Gạt cầu lửa đổi chủ projectile sang người chơi, đổi hướng về collider boss, làm mới thời gian bay và xóa vệt cũ. Quả cầu phản lại gây sát thương gấp 3 lần sát thương gốc (chỉ nhân một lần khi gạt thành công) và vẫn kiểm tra vật cản bằng sweep; không nổ hay gây sát thương người gạt tại tiếp xúc. Hai quả trong loạt đôi chạm trong 40 ms được tính là cùng một lần gạt, cùng một tiếng keng; khoảng này không tự gia hạn và không tạo miễn nhiễm cận chiến. Đòn từ sau lưng, gạt lệch nhịp và đập đất vẫn gây tác động như trước.

`Forest Survival → Validate Knife Deflect (Fresh Play Mode)` chạy lại kiểm tra súng/dao, bộ kiểm tra fireball và các ca gạt cận chiến/cầu lửa, loạt đôi, đổi chủ, sát thương trả về boss, tường chắn và hủy gạt. Chạy trên project kiểm tra riêng; các ca physics được điều khiển trực tiếp để không phụ thuộc focus chuột native trong Unity batch. Ảnh tư thế sẵn sàng/gạt/va chạm nằm trong `Logs/CombatPolish/knife-*.png`.

## Bỏ qua múa rút dao và giảm stamina (18/10/2026)

Trong lúc múa rút dao, bấm chuột trái đưa ngay cả rig FPS/TPS về tư thế sẵn sàng, dừng âm thanh rút dao và không trừ stamina. Lần bấm này chỉ bỏ qua animation; thả rồi bấm lại để chém. Có thể gạt ngay sau khi bỏ qua. Không hủy đoạn múa cất dao; túi đồ, menu, choáng và tiêm vẫn khóa thao tác.

Mỗi nhát chém tiêu hao 8 stamina thay vì 15, cấu hình bằng PlayerStamina.knifeSlashCost. Giữ nguyên tốc độ chém/múa 2×. DeflectValidation kiểm tra bỏ qua đầu/giữa/cuối đoạn rút ở FPS/TPS, pose không bật trở lại, stamina cạn vẫn bỏ qua được và mỗi nhát chém chỉ trừ stamina một lần.
