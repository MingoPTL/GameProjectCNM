# Trang phục nhân vật — 17/10/2026

## LỰC SĨ — 21/10/2026

Thêm trang phục **LỰC SĨ** vào menu **TRANG PHỤC**, ID `strongman`. Nguồn là model chủ dự án cung cấp tại `CharacterLab/92ca6b8ee3009848ee3be1a939e064c3.glb`.

- Theo yêu cầu giữ chi tiết: giảm khoảng **10%**, từ 1.499.952 còn **1.349.956 tam giác**, giữ texture màu/normal/metallic-smoothness **4096 × 4096**. Bản thử 60.000 tam giác đã được thay bằng bản chi tiết cao.
- Rig riêng theo tỷ lệ tay lớn, chân ngắn; chiều cao 1,82 m, 39 xương, tối đa bốn trọng số trên mỗi vertex. Giữ UV gốc, chuyển kênh metallic/roughness của glTF sang metallic/smoothness cho Standard shader.
- Bake Idle, Walk, Run, Air và Knife_Action từ bộ animation người lính. Hệ thống locomotion sử dụng bốn state đầu; động tác trang bị/dao trong gameplay tiếp tục đi qua bộ BURNER và IK hai tay hiện có.
- Tư thế ngồi giới hạn độ hạ hông theo chiều dài chân để tránh đảo đầu gối ở nhân vật chân ngắn. FPS dùng tay áo phồng với texture/normal lông của model LỰC SĨ; bàn tay BURNER được chỉnh đầy hơn và đồng màu da nhân vật, giữ rig/ngón tay và chuyển động vũ khí đã có. Các ngón của mesh toàn thân không thể dùng trực tiếp trên rig FPS vì tỷ lệ và vị trí khớp khác nhau.
- Nguồn dựng rig: chạy lần lượt `CharacterLab/Strongman/prepare_game.py`, `trial_skinning.py`, `export_refined.py` bằng Blender background. Bước giữa dùng bone heat trên proxy để chỉnh vùng tay áo, giữ trọng số thân và khóa hình dáng đầu; proxy chỉ phục vụ tính trọng số, mesh game vẫn giữ 1.349.956 tam giác. Bản Blender cuối: `CharacterLab/Strongman/Strongman_Final.blend`. Menu **Forest Survival → Skins → Build Strongman** dựng material, controller, prefab và catalog từ FBX đã bake.
- Bản sửa sau phản hồi hình ảnh: khóa vùng mặt/hàm/kính/tóc theo đầu, chuyển tiếp mềm xuống cổ áo, fit vị trí súng và khuỷu tay riêng bằng `SurvivorEquipmentFit`; giảm độ bóng và tách ánh sáng map khỏi đèn portrait khi render preview. Mặt được bổ sung kiểm tra bất biến hình dạng qua animation.
- `StrongmanSkinValidation.Run` kiểm tra asset, trọng số, clip, chuyển động chân, giới hạn biến dạng và render các pose tại `Logs/Strongman`. `CharacterSkinValidation.Run` kiểm tra trang bị trong Play Mode, IK súng, ngồi, preview, lưu lựa chọn và giữ trạng thái gameplay.

Model chi tiết cao này cần được đánh giá FPS trên máy đích khi chơi thực tế; các kiểm tra import/animation không phải benchmark hiệu năng.

Tay FPS được xuất bằng `CharacterLab/Strongman/build_fps_sleeves.py` thành bốn file `Resources/StrongmanArms/*.bytes` (định dạng SFA2), tương ứng AKM, Beretta, dao bướm, ống tiêm. Dùng topology tay FPS đã subdivide và tạo độ phồng cho tay áo, UV trụ liên tục nằm trong một vùng lông trắng của atlas PBR 4K. Giữ trọng số gốc, gồm các xương điều khiển cổ tay độc lập, để tay áo đi cùng bàn tay khi tiêm/nạp đạn. Mesh toàn thân vẫn giữ 1.349.956 tam giác. Tay không dùng cùng tay áo và chuyển về tư thế ngón thả lỏng. Khi đổi sang người lính/Venom, ẩn mesh LỰC SĨ và khôi phục bộ tay tương ứng; rig vũ khí không bị tạo lại.

`SurvivorEquipmentFit` đặt vị trí súng, tư thế vai và camera TPS riêng cho model có vai rộng. Điểm cầm đặt phía trước thân theo hướng ngang, còn nòng súng vẫn theo hướng ngắm; cúi xuống không kéo cả khẩu súng vào bụng. Súng TPS của LỰC SĨ có scale 1,25, camera dịch sang bên khi ngắm lên để tránh bị vai che. Các skin khác giữ cấu hình mặc định.

Kiểm tra cuối chạy trên bản sao project riêng: **196** kiểm tra model/animation/mặt, **71** kiểm tra tay FPS và súng TPS, **293** kiểm tra bộ BURNER và **70** kiểm tra trang phục đạt. Ảnh tại `Logs/StrongmanEquipment`; các ảnh `*-weapon-mask.png` đo số pixel khẩu súng còn nhìn thấy trong camera gameplay (nhìn thẳng/cúi/ngẩng), có dung sai raster 2 pixel. Kết quả ở `Logs/Strongman/validation.txt` và `Logs/strongman-equipment.log`. Asset đã được chép về project chính và đối chiếu hash. Project test và bản thử trung gian được xóa sau khi lưu kết quả; giữ model gốc, bản Blender cuối và script dựng lại.

Menu chính và menu tạm dừng có mục **TRANG PHỤC**. Dùng TRƯỚC/TIẾP để xem người lính hoặc Venom, xoay mô hình bằng hai nút dưới hình, rồi chọn TRANG BỊ. QUAY LẠI/Esc trở về menu trước; xem thử không tự lưu. Lựa chọn đã trang bị lưu bằng PlayerPrefs và áp dụng khi tạo nhân vật ở lượt chơi tiếp theo.

Đổi model nhân vật TPS và màu tay FPS theo trang phục. Chọn Venom: tay AKM/Beretta/dao/ống tiêm và tay không chuyển sang đen hơi bóng; chọn người lính trả lại material gốc. Mesh/animation FPS vẫn dùng bộ BURNER gốc. Không đổi HP, stamina, túi đồ, băng đạn, vũ khí đang chọn hoặc tiến độ lượt chơi. Người lính, prefab và animation cũ không bị thay thế.

## Triển khai

- `CharacterSkin`: định nghĩa ID, tên, mô tả và prefab đã chuẩn bị cho game. Catalog đọc các asset tại `Resources/Skins`; người lính là lựa chọn mặc định. ID đã xóa hoặc không hợp lệ sẽ quay về người lính.
- `PlayerAppearance`: chỉ thay model, nối lại crouch/IK/body visibility; giữ nguyên controller và toàn bộ trang bị. Model cũ tắt ngay rồi được thu hồi cuối frame.
- `FirstPersonArmStyle`: clone và cache material chỉ trên renderer tay của bốn view rig và `FirstPersonArms`. Giữ texture/normal để còn chi tiết da; màu đen lạnh, gloss 0,55. Không áp vào renderer vũ khí, world rig hoặc asset material dùng chung; đổi lại người lính khôi phục đúng material ban đầu. Clone được thu hồi khi hủy rig.
- `SkinPreview`: model/camera/ánh sáng riêng, không collider và không script gameplay; render ra texture, thu hồi khi rời menu. Game vẫn dừng khi xem/chọn skin.
- Venom giữ mesh, UV, texture thân/mắt/miệng và rig từ file chủ dự án tải. Dùng texture thân đen có nhện trắng ở lớp ngoài archive, không dùng biến thể vân sáng trong archive lồng nhau.
- Đưa chiều cao rest pose về khoảng 1,82 m; đổi tên các xương cần cho crouch và tay cầm trang bị. Chuyển động Idle/Walk/Run/Air được retarget từ animation người lính sang rig Venom rồi bake vào FBX, không cần Blender khi mở project/chơi.
- Menu **Forest Survival → Skins → Build Venom** dựng lại material/controller/prefab/skin từ FBX đã bake. Khi thêm model khác cần chuẩn bị rig, animation và tư thế cầm trang bị tương ứng; không phải trình tự động nhập mọi FBX ở runtime.

Nguồn: **Marvel's Spider-Man 2 - Venom - (Rigged)**, **Herohunter Pictures**, [Sketchfab](https://sketchfab.com/3d-models/marvels-spider-man-2-venom-rigged-1a794762e12f40c4a09ad121103b7929), metadata ghi [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). File chủ dự án cung cấp: `CharacterLab/marvels-spider-man-2-venom-rigged.zip`; bên trong là model `Venom 2018.fbx`. Đã điều chỉnh scale, tên xương, animation và material Built-in như trên.

## Kiểm tra

`CharacterSkinValidation.Run` / **Forest Survival → Validate Player → Wardrobe (Fresh Play Mode)**: 49 kiểm tra đạt. Gồm catalog/fallback, thay model, giữ HP/đạn/túi/stamina/trang bị, FPS ẩn thân/TPS hiện thân, bốn clip, skinning, chân chạy có chuyển động, hai tay chạm vị trí cầm AKM/Beretta, menu chính/pause/back, preview và lưu/đổi lại người lính. Kiểm tra tự khôi phục lựa chọn PlayerPrefs trước đó.

Đã chạy lại 293 kiểm tra BURNER, 371 stamina/chỉ hướng nhà, 22 cầu lửa, 81 smash, 88 combat và 222 luồng đêm/boss, cùng các kiểm tra bắn raycast FPS/TPS và choáng. Bộ gameplay chạy trên bản sao có bỏ điều kiện khóa chuột trong `ForestRound`/`SpawnCabin` để chạy batch; bản chính giữ điều kiện này.

Ảnh preview, cầm súng và từng clip tại `Logs/Wardrobe`; log trong `Logs/wardrobe-*.log`. Đã xem ảnh render; chưa thay cho chơi tay trọn lượt hoặc benchmark FPS. Animation retarget và tay/claws của Venom vẫn cần người chơi đánh giá cảm giác trong gameplay.

Cập nhật tay FPS: đã render AKM/Beretta/dao/ống tiêm với material Venom, đối chiếu dao khi đổi lại người lính và chạy lại 49 kiểm tra trang phục thành công. Ảnh tại `Logs/VenomHands`; log `Logs/venom-hands-wardrobe.log`. Giữ nguyên chuyển động, hình học và texture gốc, chỉ đổi material theo skin; chưa thêm móng vuốt hoặc mesh bàn tay Venom vào rig FPS.
