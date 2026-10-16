# Bloodwood Survival — Đêm đầu tiên

Unity **6000.0.63f1**, chơi đơn FPS/TPS. Mở `Assets/Scenes/ForestPrototype.unity`, nhấn Play → **CHƠI MỚI**. Rừng, nhân vật, vật phẩm và NavMesh được tạo lúc chạy; scene trong Editor chỉ có đối tượng điều khiển là bình thường.

## Bộ vũ khí BURNER — 16/10/2026

Đã thay AK74U bằng **AKM**, thay súng lục bằng **Beretta**, thêm **dao bướm** và **animation ống tiêm hồi máu**. Nhấn **1/2/3** để chọn hoặc cất AKM/Beretta/dao; **Q** tiêm hồi máu. Dao ở cạnh đồ khởi đầu, nhấn E để nhặt. Mỗi lần reload súng chọn ngẫu nhiên một trong hai động tác gốc và giữ lựa chọn đó tới khi nạp xong; FPS/TPS dùng cùng động tác.

Ống tiêm phát động tác 5,7 giây, cộng 35 HP tại thời điểm tiêm; không bắn/đổi súng/nạp trong lúc tiêm. Dao phát animation xuất hiện/mở dao gốc khi chọn, rồi chuyển sang tư thế cầm ngược hai tay; nhấn **3** lần nữa phát múa cất dao rồi trở về hai tay không. **R** chỉ nạp súng. Chờ múa rút/cất kết thúc; khi sẵn sàng, chuột trái đánh luân phiên hai đòn gốc trong FBX (25 FPS). Idle giữ tư thế ổn định, ADS căn thước ngắm và chuyển động có blend. Dao hao 15 stamina, chém 35 damage và bị vật cản chặn. Tham khảo [triển khai và kiểm tra bộ BURNER](BURNER_PACK_IMPLEMENTATION.md) và [nguồn/ghi công](Assets/Art/BurnerPack/ASSET_CREDITS.md). Các ghi chép AK74U phía dưới là lịch sử trước khi thay bộ súng này.

## Bản tích hợp Quan và hai súng — 14/10/2026

**Khôi phục thắng bằng câu đố nhà:** tìm chìa tủ mảnh chìa dưới thảm/tấm sàn lỏng gần cửa, nhấn E mở tủ và lấy mảnh để thắng ngay. Cách này hoạt động cả ban ngày và khi đang đánh quái. Nếu không lấy mảnh, vẫn có thể thắng bằng ba đợt quái và BossNai. Menu kết quả phân biệt hai cách thắng; chơi lại đặt lại chìa/tủ.

Kiểm tra khôi phục: 21 mục ban ngày và 23 mục ban đêm đạt, gồm tủ khóa khi chưa có chìa, túi đầy vẫn lấy được chìa, mở tủ thắng ngay, quái ngừng đánh và chơi lại đặt lại câu đố. Đường combat vẫn đạt 75 mục combat và 222 mục luồng đêm/boss trên bản sao nền; bản sao cũng bỏ qua khóa con trỏ cho việc gọi tương tác tự động, project chính giữ nguyên kiểm tra con trỏ.

Đã ghép gameplay Đêm 1 và bộ quái mới của Quan với bản hai súng. AK74U nằm cạnh đồ tiếp tế tại điểm xuất phát, nhấn E để nhặt. Phím 1 chọn AK, phím 2 chọn súng lục; bấm lại phím khẩu đang cầm để cất, bấm phím khẩu kia để đổi trực tiếp. Nhấn N được khi đã sở hữu một trong hai khẩu. Cả hai súng nối vào IDamageable và phát tín hiệu tiếng súng cho AI; sát thương 25/phát theo cân bằng của Quan. AK bắn mỗi 0,10 giây, súng lục mỗi 0,22 giây.

Giữ tư thế tay AK đã chỉnh, animation FPS và tóc phủ gáy/tai của nhân vật. Nguồn AK: [Assets/Art/AK74U/ASSET_CREDITS.md](Assets/Art/AK74U/ASSET_CREDITS.md). Prefab và model đã có sẵn; dừng Play, chờ import/compile rồi Play lại.

Kiểm tra bản merge: Unity biên dịch thành công; 16 tổ hợp tư thế/trang bị, bốn phát bắn raycast thực bằng hai súng ở FPS/TPS, tường chặn đạn, giữ băng riêng, tín hiệu tiếng súng và hit marker đều đạt. Bộ kiểm tra của Quan đạt 75 mục combat và 224 mục luồng đêm (18 quái + boss, tiếp tế, bình minh). Chạy trên bản sao nền riêng; chỉ trong bản sao kiểm tra, điều kiện khóa con trỏ được bỏ qua cho batch mode vì không có cửa sổ Game được focus. Project chính vẫn giữ điều kiện khóa chuột và pause khi mất focus. Chưa chơi bằng chuột/bàn phím trọn lượt trên bản merge.

## Lấy bản chơi thử của team

Bản này dùng nhánh **main** của [MingoPTL/GameProjectCNM](https://github.com/MingoPTL/GameProjectCNM/tree/main).

Lần đầu:

```sh
git clone --branch main https://github.com/MingoPTL/GameProjectCNM.git
cd GameProjectCNM
```

Trong Unity Hub chọn **Add project from disk**, chọn thư mục có `Assets`, `Packages`, `ProjectSettings`. Mở bằng đúng Unity 6000.0.63f1, đợi import và compile xong rồi mở scene ForestPrototype. Không cần Blender hoặc các GLB gốc để chơi; prefab, mesh, texture và âm thanh cần thiết đã nằm trong repo.

Đã clone: dừng Play, lưu công việc và commit/stash thay đổi riêng trước khi cập nhật:

```sh
git fetch origin
git switch main
git pull --ff-only origin main
```

Nếu chưa có nhánh main ở máy, dùng `git switch --track origin/main`. Không cần Add project lại trong Unity Hub.

## Thay đổi quái — chốt ngày 13/10/2026

- Gỡ các prefab/controller quái cũ khỏi gameplay. Ba đợt 4/6/8 con luân phiên **Soi** và **ThayMa2**; sau đó là **BossNai**.
- Dùng đúng model và texture gốc do chủ dự án cung cấp. `thosan.glb` là bản gốc của ThayMa2. Mesh tĩnh được dựng rig 18 xương, skin và hai LOD.
- Animation bằng code: thở, đi/chạy theo vận tốc, lấy đà, ra đòn, giật khi trúng đạn, tích năng lượng và ngã chết. Chân chỉnh theo cao độ đất; lưỡi hái gắn riêng với từng tay.
- Sói chạy nhanh và chồm cạp; ThayMa2 vung luân phiên hai lưỡi hái; boss quật tay, bắn ba tia từ gạc và húc có cảnh báo.
- Damage theo đường quét của mõm/lưỡi hái/tay trong cửa sổ ra đòn. Khóa hướng sau lấy đà để né được; mỗi đòn chỉ gây damage một lần. Đã chỉnh khoảng cách AI bắt đầu đánh khớp tầm chạm thực của animation.
- Quái trúng đạn giật người và lùi có kiểm tra va chạm. Người chơi trúng đòn bị đẩy bằng CharacterController, rung camera nhẹ và hiện viền đỏ. Xác quái ngã rồi thu hồi sau 6 giây mô phỏng.
- Tường/cây chặn đòn gần, đạn và húc. Quái đứng cùng đàn không làm AI mất dấu người chơi. Túi đồ/menu tạm dừng combat.
- Dọn dấu xung đột merge trong script/package/README để team mở project và biên dịch được.

Xem [chi tiết triển khai quái](CREATURES_IMPLEMENTATION.md). Ghi chép đêm đầu trước khi đổi roster được giữ ở [NIGHT1_IMPLEMENTATION.md](NIGHT1_IMPLEMENTATION.md).

## Vòng chơi

1. **Ban ngày:** 180 giây để tìm súng, đạn, thức ăn và pin. Có súng thì nhấn **N** để vào đêm sớm.
2. **Căn nhà:** tìm chìa tủ súng ở giường/ngăn kéo/kệ sách; mở tủ để lấy đồ. Chìa tủ mảnh chìa nằm dưới thảm/tấm sàn lỏng gần cửa. Mở tủ mảnh chìa để **thắng ngay**; chìa nhiệm vụ không chiếm ô túi.
3. **Ba đợt quái:** 4/6/8 con, tối đa 8 con sống. Diệt hết đợt mới sang đợt tiếp theo. Giữa đợt nghỉ 8 giây và có tiếp tế; mỗi ba quái bị hạ rơi thêm đạn.
4. **BossNai:** xuất hiện sau cả ba đợt. Né ngang khi tích năng lượng từ gạc/húc; ra khỏi tầm quật tay. Dụ húc vào vật cản để boss choáng 2 giây.
5. **Bình minh:** nếu đi theo đường combat, hạ boss → chuyển sáng trong 5 giây → hoàn thành Đêm 1. Hết HP là thua. Đồng hồ không tự thắng; lấy mảnh chìa trong nhà là đường thắng sớm riêng.

| Quái | HP | Tốc độ | Sát thương |
| --- | --- | --- | --- |
| Soi | 75 | 4,8 m/s | Cạp 10 |
| ThayMa2 | 75 | 1,8 m/s | Lưỡi hái 12 |
| BossNai | 600 | 2,4 m/s | Quật 24, tia gạc 18, húc 32 |

Súng gây 25 damage/phát; ba phát hạ một quái thường. Tham số nằm trong `Assets/Resources/FirstNight.asset`. Tên field `zombie*` và `hunter*` giữ để tương thích dữ liệu, tương ứng ThayMa2 và BossNai.

## Điều khiển và tính năng hiện có

HUD ngày 16/10: sinh lực ở góc trái trên; súng, đạn, hồi máu và pin ở góc trái dưới; minimap ở góc phải trên; thanh máu boss ở giữa phía dưới. Font và bảng màu được đồng bộ với menu Bloodwood. Xem [thiết kế và trạng thái kiểm tra HUD](HUD_DESIGN.md).

Minimap luôn đánh dấu căn nhà và hiện khoảng cách tới nhà; đi xa quá tầm 50 m sẽ thấy dấu nhà ở mép bản đồ kèm mũi tên quay về. Thanh thể lực xanh nằm dưới thanh máu: chạy, nhảy và bắn đều hao thể lực. Nghỉ 1,1 giây thì bắt đầu hồi; cạn hẳn sẽ khóa ba hành động này tới khi hồi đủ 25/100, nhưng vẫn đi bộ, nhặt đồ và nạp đạn được. Mở túi/menu không làm thể lực hồi thêm.

| Phím | Hành động |
| --- | --- |
| WASD / chuột | Di chuyển / nhìn |
| Shift / Space / C | Chạy / nhảy / cúi |
| V | Đổi FPS/TPS |
| E | Tương tác, nhặt đồ |
| Chuột trái / chuột phải | Bắn / ngắm |
| 1 / 2 / 3 | Chọn AKM / Beretta / dao bướm; nhấn lại để cất về tay không |
| R | Nạp đạn khẩu đang cầm |
| F / B | Bật-tắt đèn / dùng pin dự phòng |
| Q | Tiêm hồi 35 HP; động tác 5,7 giây |
| N | Vào đêm sớm sau khi có súng |
| Tab / Esc | Túi đồ / tạm dừng |
| Enter | Chơi lại khi thắng/thua |

Khi tay không, chuột trái và R không tự rút súng. Nhấn phím 1/2 để rút hoặc đổi súng. Khi hết băng và còn đạn dự trữ sẽ tự nạp. Beretta: 12 viên, nạp 3,8 hoặc 3,47 giây; AKM: 30 viên, nạp 5,67 hoặc 6,4 giây theo động tác gốc. Hai băng được giữ riêng khi đổi súng và dùng chung đạn dự trữ. Khi cất súng ở TPS, giữ chuột phải để xoay camera quanh nhân vật. Đèn có sẵn, pin dự phòng hồi 50% năng lượng.

Túi có 12 ô: đạn 48 viên/ô, thức ăn và pin 5 món/ô. Có gộp/tách/đổi chỗ, dùng và bỏ vật phẩm. Túi đầy không xóa vật phẩm ngoài map; HP/pin đầy không tiêu hao đồ hồi phục. Minimap hiện hướng, tiếp tế, quái và boss. Phím M không mở bản đồ lớn.

Nhân vật Low Poly Soldier có khuôn mặt riêng, animation di chuyển và trang bị súng/đèn. Rừng dùng bộ ForestRoad, nhà dùng asset hiện có của team. Menu có âm lượng/độ nhạy, tạm dừng, cài đặt và chơi lại; cài đặt lưu bằng PlayerPrefs. Chơi lại đặt lại máu, quái, đồ và câu đố. Chưa lưu tiến độ lượt chơi hoặc chuyển sang Đêm 2–3.

## Xem và chỉnh animation

- **Forest Survival → Preview Creature Animations**: chọn quái, Idle/Run/Attack/Ranged/Hit/Death, góc camera và tốc độ phát. Ranged dành cho BossNai.
- **Forest Survival → Rebuild Night 1 Creatures**: dựng lại mesh tối ưu, rig, vật liệu và prefab từ asset đã có trong repo. Menu Rebuild Monsters cũng gọi bộ dựng mới.
- Prefab: `Assets/Resources/Creatures`. Animation: `Assets/Scripts/CreatureRig.cs`. AI/combat: `ForestEnemy.cs`, `CreatureCombat.cs`, `AntlerBolt.cs`.

Animation hiện được dựng bằng code cho các mesh gốc chưa có xương; động tác chết là ngã có điều khiển, chưa phải ragdoll Rigidbody toàn thân. Âm quái còn là âm tổng hợp tạm.

## Kiểm tra và chơi thử

Unity đã chạy qua **75 kiểm tra combat** và **222 kiểm tra luồng đêm đầu** sau khi khôi phục thắng bằng chìa. Combat bao gồm cả hai tay đánh ở khoảng cách AI bắt đầu vung, lấy đà, né đòn, vật cản, projectile/húc ở frame dài, pause, chết và quái không che tầm nhìn đồng đội. Luồng đêm kiểm tra 18 quái + 1 boss, tiếp tế, spawn có đường đi và bình minh. Đường thắng bằng chìa được kiểm tra riêng bằng `CabinVictoryValidation`.

Chạy Play một lượt mới, dùng **Forest Survival → Validate Creatures → Combat (Play Mode)**. Với luồng đêm, chạy **Validate Night 1 → Flow to Boss**, rồi **Boss and Victory**. Dừng/Play lại sau kiểm thử luồng. Log/ảnh QA nằm trong `Logs/Creatures` (không commit).

Team kiểm tra bằng tay:

1. Nhặt súng/đạn, thử bắn/ngắm, nạp, FPS/TPS và túi đồ.
2. Nhấn N; quan sát sói áp sát cạp và hai tay của ThayMa2 chém. Lùi/né ngang để kiểm tra hit thực tế.
3. Thử nấp sau nhà/cây, bị quái vây, mở Tab/Esc giữa đòn đánh và khi projectile đang bay.
4. Qua ba đợt, thử né tia gạc, dụ boss húc vật cản, hạ boss và chơi lại.
5. Báo lỗi kèm commit (`git rev-parse --short HEAD`), bước tái hiện, ảnh/video và Console.

Kiểm thử tự động không thay thế một lượt chơi tay để cân bằng độ khó. Chưa có benchmark FPS hoặc bản Windows build mới. Bản gửi team hiện chơi trong Unity Editor.

## Làm việc chung

Mỗi người commit thay đổi vào nhánh được phân công; kiểm tra `git status` và diff trước khi add. Commit cả file `.meta` cùng asset Unity. Không commit `Library`, `Temp`, `Logs`, bản build hoặc cache cá nhân. Không ghi đè nhánh của người khác bằng force-push.

| Thư mục | Nội dung |
| --- | --- |
| `Assets/Scenes/ForestPrototype.unity` | Scene chính |
| `Assets/Scripts` | Gameplay, nhân vật, combat, HUD |
| `Assets/Resources/Creatures` | Prefab/mesh/vật liệu quái mới |
| `Assets/Resources/FirstNight.asset` | Cân bằng đêm đầu |
| `Assets/Editor` | Công cụ dựng/preview/kiểm tra |
| `Packages`, `ProjectSettings` | Cấu hình chung |

Nguồn asset: [ASSET_CREDITS.md](ASSET_CREDITS.md), [AUDIO_CREDITS.md](AUDIO_CREDITS.md), [trang bị](Assets/Art/Equipment/ASSET_CREDITS.md). Thiết kế: [GAME_DESIGN.md](GAME_DESIGN.md).

## Lỗi thường gặp

- Scene trống ngoài Play: bình thường, mở đúng ForestPrototype rồi Play.
- Asset hồng: project dùng Built-in renderer; xem lỗi shader, không tự đổi pipeline sang URP/HDRP.
- Không điều khiển: bấm vào Game view; kiểm tra menu/túi đồ đang mở. Input Handling dùng Input Manager (Old) hoặc Both.
- Chưa thấy bản mới: kiểm tra nhánh main, pull đúng repo, chờ import/compile và dừng/Play lại.
- Không có âm: xem âm lượng trong game, âm lượng máy và Mute Audio ở Game view.
- Lỗi đỏ: gửi lỗi đầu tiên trong Console cùng phiên bản Unity và commit đang chơi.
