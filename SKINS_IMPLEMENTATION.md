# Trang phục nhân vật — 17/10/2026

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
