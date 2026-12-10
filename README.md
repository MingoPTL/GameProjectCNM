# Bloodwood Survival — Đêm đầu tiên

**[Tải Bloodwood Survival 1.0.8 cho Android (APK, 348 MB)](https://github.com/MingoPTL/GameProjectCNM/releases/download/android-1.0.8/Bloodwood-Survival.apk)**

Bản đầy đủ dành cho điện thoại ARM64 chạy Android 7.0 trở lên, gồm chơi đơn, Camera AR B-17 và LAN co-op hai người. Khi chơi LAN, hãy cập nhật cả hai máy để đồng đội có đủ HUD và nút điều khiển. [Hướng dẫn cài đặt, chơi qua Wi-Fi hoặc USB và tải các APK chuyên dụng](Distribution/Android/README.md).

**[Hướng dẫn chơi nhiệm vụ cứu Emma và chạy Docker](B17_LAB_GUIDE.md)**


Unity **6000.0.63f1**, chơi đơn FPS/TPS và co-op LAN hai người. Mở `Assets/Scenes/ForestPrototype.unity`, nhấn Play → **CHƠI MỚI**. Rừng, nhân vật, vật phẩm và NavMesh được tạo lúc chạy; scene trong Editor chỉ có đối tượng điều khiển là bình thường.

Khi đã có súng, nhấn **N** một lần để vào đêm sớm; nhấn **N hai lần trong 0,4 giây** để vào thẳng boss ngẫu nhiên, bỏ qua các đợt quái. Dùng được khi đang chuẩn bị hoặc đang đánh quái. Quái bị bỏ qua được dọn ngay, không cộng lượt hạ hay rơi vật phẩm; hạ boss vẫn thắng theo luồng bình thường.

**Parry đạn boss:** cầm dao bằng **3**, canh nhấn **chuột phải** khi đạn tới. Cầu độc và viên Mưa Axit của boss nhện nay phản lại như cầu lửa boss nai, gây sát thương gấp ba (54/66 HP mặc định), không tạo vũng độc sau khi phản. Với Mưa Axit, hướng mặt về boss và canh lúc viên đạn rơi chạm người. Giữ chuột phải không tự đỡ liên tục; vũng axit đã nằm dưới đất vẫn cần tránh.

## Boss ngẫu nhiên đêm đầu — 21/10/2026

Sau khi dọn hết ba đợt quái, game chọn **50% Boss Nai / 50% Boss Nhện**, chỉ một boss mỗi lượt. Chọn một lần khi vào pha boss; thử lại vị trí spawn không đổi kết quả. Boss Nhện sáu chân dùng đánh gần, Cầu Độc Gai và Mưa Axit; Boss Nai giữ cầu lửa và nhảy đập đất. Hạ boss nào cũng chuyển sang bình minh, rồi hoàn thành đêm sau 5 giây. HUD, mục tiêu và màn hình thắng hiển thị đúng boss. Hai arena tập riêng vẫn giữ boss cố định.

Bản push bao gồm model/rig boss nhện, các skill độc, arena/lab, phản hồi knockback và hiệu ứng nhận sát thương của những lượt làm trước. Hướng dẫn skill: [ACID_RAIN_GUIDE.md](ACID_RAIN_GUIDE.md), [TOXIC_BALL_GUIDE.md](TOXIC_BALL_GUIDE.md).

Kiểm tra ngày 21/10: biên dịch C# runtime/Editor bằng Roslyn với reference Unity. Đã cập nhật bộ kiểm tra Play Mode cho cả nhánh nai và nhện, gồm không spawn trùng và chỉ ghi nhận thắng một lần; chưa chạy lại Play Mode vì phiên này không có công cụ điều khiển Unity. Để thử: mở scene chính, menu **Forest Survival → Validate Night 1 → Flow to Deer / Flow to Spider (Fresh Play Mode)**, sau đó **Boss and Victory**; dùng phiên Play mới cho từng boss.

## Trang phục người lính / Venom — 17/10/2026

Menu chính hoặc Esc → **TRANG PHỤC** → TRƯỚC/TIẾP → **TRANG BỊ**. Có preview 3D và nút xoay nhân vật; lựa chọn lưu trên máy và giữ qua lượt chơi mới. Có thể đổi lại người lính bất cứ lúc nào ở menu. Skin đổi model TPS, không đổi chỉ số, túi đồ hoặc trang bị. Chọn Venom sẽ đổi tay FPS sang đen hơi bóng cho súng, dao, ống tiêm và tay không; chọn người lính trả lại màu tay gốc. Giữ nguyên mesh/animation BURNER và màu vũ khí.

Venom dùng file chủ dự án tải, texture thân đen có nhện trắng, rig và bốn animation Idle/Walk/Run/Air retarget từ nhân vật cũ. Nhân vật và animation cũ được giữ nguyên. Đã đạt 49 kiểm tra trang phục và chạy lại bộ kiểm tra gameplay; đã xem ảnh pose/cầm súng, chưa chơi tay trọn lượt. Chi tiết, nguồn và cách thêm skin: [SKINS_IMPLEMENTATION.md](SKINS_IMPLEMENTATION.md).

## Tích hợp âm thanh từ feature/game-sound — 17/10/2026

Đã ghép nhánh âm thanh vào bản có Venom, tay FPS đen và boss mới. Bổ sung tiếng AKM/Beretta, rút/nạp súng, dao, bước chân, nhảy, nhận sát thương, tiêm máu, nhặt đồ, chìa/tủ và từng loại quái. Ban ngày có nền rừng; ban đêm chuyển dần sang nhạc kinh dị và tiếng quạ. Âm thanh tạm dừng khi mở menu/túi đồ.

Giữ thời gian tích hai cầu lửa và cơ chế nhảy đập đất của boss; gắn tiếng chiêu vào các trạng thái mới. Bước chân dựa trên chuyển động thực, tránh phát khi giữ phím đi vào tường. Menu kết quả dừng tiếng vũ khí/di chuyển nhưng cho tiếng bị thương hoặc mở tủ cuối cùng phát hết.

Boss dùng MP3 xuất hiện. File OGG cũ vẫn có trong project với tên `DeerBossArrival_Legacy.ogg`, giữ nguyên GUID để tránh trùng đường dẫn Resources. Chi tiết nguồn âm thanh: [AUDIO_CREDITS.md](AUDIO_CREDITS.md).

Kiểm tra trên bản sao Unity riêng: 110 mục âm thanh đạt, 61 clip import hợp lệ và không còn trùng khóa Resources; 49 mục trang phục đạt. Bộ gameplay BURNER/stamina, bắn FPS/TPS, chặn hành động khi choáng, cầu lửa, smash, combat và luồng đêm/thắng boss đều đạt lại. Log tại `Logs/GameSoundMerge` (không commit). Chưa nghe thử và chơi tay trọn lượt trong Editor.

## Tích hợp BossNai từ Quan — 17/10/2026

Đã ghép nhánh Quan (`ef4b71a`) vào bản main có HUD mới, stamina và bộ BURNER. Boss có 3000 HP, scale 1,6; tích hai cầu lửa trong 2 giây và nhảy đập đất bằng hai tay thay chiêu húc. Tâm cú đập gây 42 damage, vùng rìa đẩy văng/choáng 0,65 giây. Giữ bố cục HUD, minimap chỉ hướng nhà, AKM/Beretta, dao bướm và animation tiêm hồi máu của main. Khi bị choáng không chạy/nhảy/bắn/chém/tương tác; đòn dao đang chờ gây sát thương được hủy và không hao stamina cho hành động bị chặn.

Mở `Assets/Scenes/BossNaiPractice.unity` để thử trực tiếp boss bằng AKM; hoặc `BossAnimationLab.unity` để xem/tua animation. Hướng dẫn: [cầu lửa](FIREBALL_GUIDE.md), [nhảy đập đất](WENDIGO_SMASH_GUIDE.md). Các ghi chép kiểm tra theo ngày bên dưới là lịch sử từng lần triển khai.

Kiểm tra bản merge: Unity biên dịch thành công; 293 mục BURNER, 371 mục stamina/chỉ hướng nhà, 22 mục cầu lửa, 81 mục smash, 88 mục combat, 222 mục luồng đêm/boss và 21/23 mục thắng bằng chìa ban ngày/ban đêm đều đạt. Bắn raycast thực bằng hai súng ở FPS/TPS, tường chặn đạn, choáng chặn bắn/chém mà không hao stamina và hoạt động lại sau choáng đều đạt. Animation lab đạt 241 mẫu; live smash có một impact, HP 100 → 58, nhảy cao 3,283 m, đẩy người chơi 0,606 m và tự hết choáng. Bài kiểm tra gameplay chạy trên bản sao riêng, chỉ bỏ qua yêu cầu khóa chuột khi chạy batch mode trong bản sao; project chính giữ kiểm tra khóa chuột. Log tại `Logs/QuanMerge`, không commit. Đã xem ảnh pose; chưa chơi tay trọn lượt hoặc benchmark FPS/Windows build.

## Bộ vũ khí BURNER — 16/10/2026

Đã thay AK74U bằng **AKM**, thay súng lục bằng **Beretta**, thêm **dao bướm** và **animation ống tiêm hồi máu**. Nhấn **1/2/3** để chọn hoặc cất AKM/Beretta/dao; **Q** tiêm hồi máu. Dao ở cạnh đồ khởi đầu, nhấn E để nhặt. Mỗi lần reload súng chọn ngẫu nhiên một trong hai động tác gốc và giữ lựa chọn đó tới khi nạp xong; FPS/TPS dùng cùng động tác.

Ống tiêm phát động tác 4,75 giây (tốc độ 1,2×), cộng 35 HP tại thời điểm tiêm; không bắn/đổi súng/nạp trong lúc tiêm. Dao phát animation xuất hiện/mở dao gốc khi chọn, rồi chuyển sang tư thế cầm ngược hai tay; nhấn **3** lần nữa phát múa cất dao rồi trở về hai tay không. **R** chỉ nạp súng. Chờ múa rút/cất kết thúc; khi sẵn sàng, chuột trái đánh luân phiên hai đòn gốc trong FBX (25 FPS). Idle giữ tư thế ổn định, ADS căn thước ngắm và chuyển động có blend. Dao hao 15 stamina, chém 35 damage và bị vật cản chặn. Tham khảo [triển khai và kiểm tra bộ BURNER](BURNER_PACK_IMPLEMENTATION.md) và [nguồn/ghi công](Assets/Art/BurnerPack/ASSET_CREDITS.md). Các ghi chép AK74U phía dưới là lịch sử trước khi thay bộ súng này.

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
- Dùng đúng model và texture gốc do chủ dự án cung cấp. `thosan.glb` là bản gốc của ThayMa2. Mesh tĩnh được dựng rig (Soi/ThayMa2: 18 xương; BossNai: 58 xương), skin và hai LOD.
- Animation bằng code: thở, đi/chạy theo vận tốc, lấy đà, ra đòn, giật khi trúng đạn, tích năng lượng và ngã chết. Chân chỉnh theo cao độ đất; lưỡi hái gắn riêng với từng tay.
- Sói chạy nhanh và chồm cạp; ThayMa2 vung luân phiên hai lưỡi hái; boss quật tay, giơ hai tay tích hai cầu lửa trong 2 giây rồi ném; chiêu húc đã thay bằng lao tới đấm đất. Không còn vạch/vòng cảnh báo dưới đất hoặc chữ nhắc né.
- Damage theo đường quét của mõm/lưỡi hái/tay trong cửa sổ ra đòn. Khóa hướng sau lấy đà để né được; mỗi đòn chỉ gây damage một lần. Đã chỉnh khoảng cách AI bắt đầu đánh khớp tầm chạm thực của animation.
- Quái trúng đạn giật người và lùi có kiểm tra va chạm. Người chơi trúng đòn bị đẩy bằng CharacterController, rung camera nhẹ và hiện viền đỏ. Xác quái ngã rồi thu hồi sau 6 giây mô phỏng.
- Tường/cây chặn đòn gần, đạn và cú lao đấm đất. Quái đứng cùng đàn không làm AI mất dấu người chơi. Túi đồ/menu tạm dừng combat.
- Dọn dấu xung đột merge trong script/package/README để team mở project và biên dịch được.

Xem [chi tiết triển khai quái](CREATURES_IMPLEMENTATION.md). Ghi chép đêm đầu trước khi đổi roster được giữ ở [NIGHT1_IMPLEMENTATION.md](NIGHT1_IMPLEMENTATION.md).

## Vòng chơi

1. **Ban ngày:** 180 giây để tìm súng, đạn, thức ăn và pin. Có súng thì nhấn **N** để vào đêm sớm.
2. **Căn nhà:** tìm chìa tủ súng ở giường/ngăn kéo/kệ sách; mở tủ để lấy đồ. Chìa tủ mảnh chìa nằm dưới thảm/tấm sàn lỏng gần cửa. Mở tủ mảnh chìa để **thắng ngay**; chìa nhiệm vụ không chiếm ô túi.
3. **Ba đợt quái:** 4/6/8 con, tối đa 8 con sống. Diệt hết đợt mới sang đợt tiếp theo. Giữa đợt nghỉ 8 giây và có tiếp tế; mỗi ba quái bị hạ rơi thêm đạn.
4. **BossNai:** xuất hiện sau cả ba đợt. Quan sát động tác giơ tay và hai cầu lửa lớn dần để né; cầu bay thẳng, không tự đuổi theo người chơi. Khi boss hạ thấp người và kéo tay ra sau, né ngang ra khỏi tâm đấm đất; tránh đứng gần mép sóng vì có đẩy văng/choáng. Boss khóa hướng từ lúc lấy đà và không gây damage bằng thân khi lao.
5. **Bình minh:** nếu đi theo đường combat, hạ boss → chuyển sáng trong 5 giây → hoàn thành Đêm 1. Hết HP là thua. Đồng hồ không tự thắng; lấy mảnh chìa trong nhà là đường thắng sớm riêng.

| Quái | HP | Tốc độ | Sát thương |
| --- | --- | --- | --- |
| Soi | 75 | 4,8 m/s | Cạp 10 |
| ThayMa2 | 75 | 1,8 m/s | Lưỡi hái 12 |
| BossNai | 3000 | 2,4 m/s | Quật 24, mỗi cầu lửa 18, tâm đấm đất 42 |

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
| Q | Tiêm hồi 35 HP; động tác 4,75 giây (tốc độ 1,2×) |
| N | Vào đêm sớm sau khi có súng |
| Tab / Esc | Túi đồ / tạm dừng |
| Enter | Chơi lại khi thắng/thua |

Khi tay không, bấm **chuột trái** để đấm luân phiên tay phải và trái. Mỗi đòn gây 15 sát thương và dùng 6 thể lực. Nhấn phím 1/2 để rút hoặc đổi súng. Khi hết băng và còn đạn dự trữ sẽ tự nạp. Beretta: 12 viên, nạp 3,8 hoặc 3,47 giây; AKM: 30 viên, nạp 5,67 hoặc 6,4 giây theo động tác gốc. Hai băng được giữ riêng khi đổi súng và dùng chung đạn dự trữ. Khi tay không ở TPS, giữ **chuột phải** để xoay camera quanh nhân vật. Đèn có sẵn, pin dự phòng hồi 50% năng lượng.

Túi có 12 ô: đạn 48 viên/ô, thức ăn và pin 5 món/ô. Có gộp/tách/đổi chỗ, dùng và bỏ vật phẩm. Túi đầy không xóa vật phẩm ngoài map; HP/pin đầy không tiêu hao đồ hồi phục. Minimap hiện hướng, tiếp tế, quái và boss. Phím M không mở bản đồ lớn.

Nhân vật Low Poly Soldier có khuôn mặt riêng, animation di chuyển và trang bị súng/đèn. Rừng dùng bộ ForestRoad, nhà dùng asset hiện có của team. Menu có âm lượng/độ nhạy, tạm dừng, cài đặt và chơi lại; cài đặt lưu bằng PlayerPrefs. Chơi lại đặt lại máu, quái, đồ và câu đố. Chưa lưu tiến độ lượt chơi hoặc chuyển sang Đêm 2–3.

## Xem và chỉnh animation

- **Forest Survival → Preview Creature Animations**: chọn quái, Idle/Run/Attack/Ranged/Hit/Death/Smash, góc camera và tốc độ phát. Ranged và Smash dành cho BossNai.
- **Forest Survival → Rebuild Night 1 Creatures**: dựng lại mesh tối ưu, rig, vật liệu và prefab từ asset đã có trong repo. Menu Rebuild Monsters cũng gọi bộ dựng mới.
- Prefab: `Assets/Resources/Creatures`. Animation: `Assets/Scripts/CreatureRig.cs`. AI/combat: `ForestEnemy.cs`, `ForestEnemySmash.cs`, `CreatureCombat.cs`, `FireballController.cs`.

Animation hiện được dựng bằng code cho các mesh gốc chưa có xương; động tác chết là ngã có điều khiển, chưa phải ragdoll Rigidbody toàn thân. Âm quái còn là âm tổng hợp tạm.

## Kiểm tra và chơi thử

Ngày 15/10/2026, Unity đạt **88 kiểm tra combat + 46 kiểm tra đấm đất**, **22 kiểm tra controller cầu lửa** và **222 kiểm tra luồng đêm đầu**. Combat gồm hai tay tích cầu, lớn dần, giữ đủ 2 giây, nhả đúng hai cầu, né ngang sau khóa hướng, tường chặn đạn, pause và hủy cầu khi boss chết. Lượt chạy thực ghi nhận nhả ở 2,001 giây, 2 cầu/2 impact, lõi xoay, không còn projectile sau đòn. Luồng đêm kiểm tra 18 quái + 1 boss, tiếp tế, spawn có đường đi và bình minh. Đường thắng bằng chìa đã được kiểm tra riêng bằng `CabinVictoryValidation` trong lượt trước.

Chạy Play một lượt mới, dùng **Forest Survival → Validate Creatures → Combat (Play Mode)**. Với luồng đêm, chạy **Validate Night 1 → Flow to Boss**, rồi **Boss and Victory**. Dừng/Play lại sau kiểm thử luồng. Log/ảnh QA nằm trong `Logs/Creatures` (không commit).

Team kiểm tra bằng tay:

1. Nhặt súng/đạn, thử bắn/ngắm, nạp, FPS/TPS và túi đồ.
2. Nhấn N; quan sát sói áp sát cạp và hai tay của ThayMa2 chém. Lùi/né ngang để kiểm tra hit thực tế.
3. Thử nấp sau nhà/cây, bị quái vây, mở Tab/Esc giữa đòn đánh và khi projectile đang bay.
4. Qua ba đợt, thử né hai cầu lửa khi boss hạ tay ném, né cú đấm đất, thử vùng rìa và núp sau vật cản, hạ boss và chơi lại.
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

Demo cầu lửa tự sinh (không EmberGen): mở `Assets/Scenes/FireballLab.unity` rồi Play. Hiệu ứng đã thay chiêu bắn cũ của BossNai trong ForestPrototype; lab vẫn dùng để xem riêng. Hướng dẫn Inspector, C#, VFX Graph và Shader Graph: [FIREBALL_GUIDE.md](FIREBALL_GUIDE.md). Không gán thêm phím cho người chơi.

## Lỗi thường gặp

- Scene trống ngoài Play: bình thường, mở đúng ForestPrototype rồi Play.
- Asset hồng: project dùng Built-in renderer; xem lỗi shader, không tự đổi pipeline sang URP/HDRP.
- Không điều khiển: bấm vào Game view; kiểm tra menu/túi đồ đang mở. Input Handling dùng Input Manager (Old) hoặc Both.
- Chưa thấy bản mới: kiểm tra nhánh main, pull đúng repo, chờ import/compile và dừng/Play lại.
- Không có âm: xem âm lượng trong game, âm lượng máy và Mute Audio ở Game view.
- Lỗi đỏ: gửi lỗi đầu tiên trong Console cùng phiên bản Unity và commit đang chơi.

## Wendigo: lao tới đấm đất (15/10/2026)

Boss dùng **smash hai tay**, thay chiêu húc và smash một tay cũ: tụ lực 2,05 s, hạ trọng tâm và đưa hai tay ra sau → bật lên khoảng 3,3 m, ưỡn ngực và đưa hai nắm đấm trên đầu → cùng đập xuống, chân giữ độ rộng bình thường, khuỷu gập tự nhiên → rút tay và hồi 1,4 s. Aura hai tay tăng 2,5 lần khi bay. Impact có shockwave, 110 hạt bụi, 56 mảnh đá, rung camera và decal nứt đất 12 s. Một vùng sát thương tại trung điểm hai tay; không có cảnh báo trước. Rig 58 xương có blendshape nắm tay và skin weight chuyển tiếp mềm.

Tâm bán kính 1,5 m gây 42 HP; vành ngoài đến 3,8 m không trừ HP, nhưng đẩy văng và choáng 0,65 s. Lực đẩy dùng CharacterController nên vẫn bị địa hình/tường chặn. Boss có 3000 HP (gấp 5), kích thước nhân 1,6 (cao khoảng 5,6 m gồm gạc). Hai cầu lửa tích đúng 2 giây, kích thước nhân 1,8 và lõi tiếp tục xoay khi bay.

Chi tiết timeline, Inspector, event và giới hạn rig: [WENDIGO_SMASH_GUIDE.md](WENDIGO_SMASH_GUIDE.md). Xem nhanh pose bằng **Preview Creature Animations → BossNai → Smash**. Kiểm thử trực tiếp: lượt Play mới → **Forest Survival → Wendigo → Validate Smash Live**. Log/ảnh ở `Logs/Wendigo` (Git bỏ qua). Live probe đã xác nhận một lần impact, HP 100 → 58, bụi/đá phát ra và tự thu hồi, có di chuyển do knockback và stun tự kết thúc; chưa phải playtest cân bằng hoặc benchmark FPS.

Scene thử riêng: mở `Assets/Scenes/BossNaiPractice.unity` và Play. F6 thử cú nhảy đấm đất, F7 thử hai cầu lửa, F8 bật/tắt AI, G bật/tắt bất tử, L đèn xem động tác, F5 chơi lại. Scene dùng cấu hình riêng `Assets/Settings/BossNaiPractice.asset`; thông số mới cũng đã áp dụng cho boss trong game chính.

Cập nhật animation 16/10/2026: smash hai tay qua 88 kiểm tra combat + 71 kiểm tra smash và live probe (nhảy 3,28 m, đúng một impact, HP 100 → 58, knockback/stun, VFX thu hồi và decal còn lại). Ảnh pose tại `Logs/Wendigo/TwinSmash`; xem giới hạn rig trong hướng dẫn.

Cập nhật đơn giản hóa tay: lấy đà với hai tay phía sau, chỉ nâng tay giống chiêu cầu lửa sau khi bật khỏi đất rồi đập xuống, bỏ IK ép khuỷu và biến dạng xoắn/corrective cẳng tay. Không dang rộng chân khi đáp. Phòng tập dùng H để bật/tắt tên và thanh máu boss, mặc định ẩn; không ảnh hưởng HUD trận chính.


### Lab chỉnh animation BossNai

Mở `Assets/Scenes/BossAnimationLab.unity` rồi Play. Có dừng/tua từng pha lấy đà–trên không–đập đất, tốc độ 0,05–1,5x, góc trước/bên/sau, zoom, hiện xương và bật/tắt aura. Phòng nền trơn không có HUD boss. Menu: **Forest Survival → Wendigo → Open Animation Lab**.

Đã căn lại khớp vai/khuỷu/cổ tay và chân theo model, sửa skin ở lưng/hông và giữ bàn tay thẳng trục cẳng tay lúc đập đất. Cùng rig được dùng trong game. Kiểm tra sau sửa: 81 smash + 88 combat; quét 241 mẫu animation không có đầu gối xuyên sàn, cổ tay lệch trục tối đa 0,028°, chuyển tiếp chân lúc đáp đất khoảng 0,001 m. Chi tiết và giới hạn: [WENDIGO_SMASH_GUIDE.md](WENDIGO_SMASH_GUIDE.md).

Cập nhật nhịp nhảy: giữ phần lấy đà, duỗi cả hai chân lúc đạp và suốt pha bay; gối chỉ gập chịu lực sau khi đáp đất. Hai nắm tay hoàn tất cú đập sau 0,13 s, sát thương và VFX đồng bộ theo contact.

### Lab boss nhện — 18/10/2026

Mở `Assets/Scenes/SpiderBossLab.unity` rồi Play, hoặc **Forest Survival → Spider Boss → Open Animation Lab**. Model `bossnhen.glb` đã có rig 36 xương, hai LOD, nghỉ/đi/chạy/xoay/trúng đòn và đánh thường bằng chân trước trái hoặc phải. Lab có tua animation, tốc độ, camera, hiện xương và bia kiểm tra sát thương. Bản 19/10 có sáu chân hoàn chỉnh và arena chiến đấu với cầu độc: mở `Assets/Scenes/SpiderBossArena.unity`, Play. F6 đánh gần, F7 cầu độc, F9 Mưa Axit, F8 AI, G bất tử, H thanh máu, F5 thử lại. Dùng nhân vật/vũ khí/hệ damage của game; được chọn ngẫu nhiên cùng Boss Nai trong đêm đầu từ bản 21/10. Chi tiết: [SPIDER_BOSS_LAB.md](SPIDER_BOSS_LAB.md).

### Mưa Axit — 19/10/2026

Thêm `BossAcidRain` và `AcidRaindrop`: phóng 10 viên từ bụng, cách nhau 0.28 s; vòng cảnh báo khóa điểm rơi khoảng 1.79 s, sau đó đạn dài nhọn rơi thẳng 28 m/s. Hình ảnh gồm lõi dịch xanh, lớp nước ướt, năm dây gai quay và hai lớp khói xám xanh/đen. Nổ bán kính 1.8 m gây 22 HP, knockback/camera/viền đỏ; để vũng 5 s gây 8 DPS với nhịp độc xanh. AI luân phiên mưa axit và cầu độc; F9 thử riêng trong arena.

Hướng dẫn Inspector, các script, công thức VFX Graph/Shader Graph và kiểm tra: [ACID_RAIN_GUIDE.md](ACID_RAIN_GUIDE.md). Runtime/Editor C# đã biên dịch bằng compiler riêng. Chưa chạy Play Mode hoặc xác nhận shader/hình ảnh của chiêu mới vì công cụ Unity bị giới hạn sử dụng; menu kiểm tra mới là **Validate Acid Rain (Play Mode)**. Bản chỉnh quãng đường knockback ở FPS thấp cũng cần thử lại bằng CharacterController thực tế.

### Lab Cầu Độc Gai — 18/10/2026

Bản charge/flight: tụ lực 2 s ở dạng cầu, lõi sáng nhỏ trong lớp acid xanh trong suốt có khúc xạ. Khi phóng, lớp nước biến dạng đàn hồi thành giọt theo vận tốc thực và có lực cản không khí; giảm tốc thì co lại. Khói pha đen, 8 dải dài cuộn quanh thân và kéo về sau, thêm sương bao quanh cầu. Chọn **Tụ lực → bay** trong lab. Qua 31 kiểm tra gồm va chạm/DoT, trạng thái charge, lực cản, độ ổn định bước thời gian và bảo toàn thể tích gần đúng.

Cập nhật theo ảnh/video tham khảo: lõi thành giọt dịch kéo dài, đầu tròn/đuôi nhọn và gợn nhẹ; vỏ gai mảnh màu rêu sáng hơn. Đuôi có hai lớp khói xám xanh, giọt acid mesh thay tia lửa. Impact thêm vành dịch bắn, âm splash tự tổng hợp và rung camera nhẹ trong lab. Chọn **Theo dõi bay** để camera đi theo viên đạn. Gameplay damage/DoT giữ nguyên.

Mở `Assets/Scenes/ToxicBallLab.unity` rồi Play, hoặc **Forest Survival → Toxic Ball → Open Lab**. Có lõi dịch độc cuộn sáng, vỏ rễ/gai mesh xoay, đuôi khói, giọt acid, distortion và ánh sáng xanh. Chuyển giữa xem cầu/bắn tường/bắn bia/bắn sàn; Space bắn, có chỉnh tốc độ/kích thước/camera và bia thử DoT. Va chạm gây 18 HP, để vũng bán kính 1.8 m tồn tại 6 s, gây 4 HP mỗi 0.5 s; nhiều vũng cộng dồn. Đã qua 19 kiểm tra logic và thử DoT thực tế 48 HP/vũng. Skill đã nối vào boss nhện trong SpiderBossArena, tụ ở miệng 2 giây rồi bắn theo hướng đã chốt. Bản chạy dùng Built-in Particle System + shader riêng, không EmberGen; hướng dẫn Inspector, C# và công thức VFX/Shader Graph: [TOXIC_BALL_GUIDE.md](TOXIC_BALL_GUIDE.md).

### Boss nai — model mới trong game chính (26/10/2026)

Mở `Assets/Scenes/BossNaiModelTrialArena.unity` rồi Play. Model FBX mới có rig và 3 LOD riêng, giữ 3.000 HP và bộ chiêu boss nai. Bản chỉnh giảm kích thước 30% còn scale 1,12, cao khoảng 3,918 m; đòn thường cào luân phiên từng tay, giảm cúi thân và bỏ ép hai tay xuống bằng IK. Cầu lửa bay nhanh hơn 50% (13,5 m/s), xoay nhanh hơn 40%; vụ nổ lớn thêm 40% so với bản thử trước (2,8 lần hiệu ứng gốc). Knockback 3,9, rung/nháy đỏ khi trúng và ngực đỏ khi gồng chiêu 2 được giữ lại. **Đã thay boss nai trong game chính**, giữ cơ chế ngẫu nhiên nai/nhện 50/50. Đòn cào tăng tốc 70% (`bossMeleeSpeed = 1,7`), thời lượng 1,75 s → 1,029 s, giữ nguyên tư thế và damage. F6 thử đập đất, F7 hai cầu lửa, F8 bật/tắt AI, G bất tử, H ẩn/hiện máu boss. Chi tiết và cách dựng lại: [hướng dẫn arena mới](Assets/Art/BossNaiTrial/README.md).

Đã kiểm tra trong Unity Play Mode: hai đạn thả sau khoảng 2 s, hai impact, nhận 18 HP từ lượt cầu lửa, knockback 3,9 đẩy khoảng 0,59 m, nháy đỏ 0,75; một smash, nhảy cao 3,32 m, ngực tăng sáng đúng pha. Cả hai tay gây 24 HP trong tầm mới 1,79 m, contact phase 0,49; đứng cách 3,6 m không bị trúng. Kiểm tra 30 tư thế phát hiện kéo nhọn mesh, giữ chiều dài tay/chân và giới hạn cúi thân. Console không có lỗi trong lượt kiểm tra. Chưa xuất standalone build cho arena này.

Ngày 26/10: đã kiểm tra cào 1,7x cho cả hai tay, trúng 24 HP trong tầm và không trúng ngoài tầm; chạy luồng đêm đầu tới chiến thắng với cả boss nai mới và boss nhện. Baseline dựng asset được lưu riêng trong Editor để không nhân lặp kích thước/tốc độ khi dựng lại.

## Adafruit IO · B-17 Mission Control

1. Trên máy Windows chạy game, cài Python 3 có lệnh `python` trong PATH. Chuẩn bị tài khoản Adafruit IO và dung lượng cho 7 feed. Mỗi buổi demo dùng một máy chạy bridge.
2. Mở [start-mission-control.bat](start-mission-control.bat). Lần đầu script tạo môi trường Python và cài SDK. Nhập username và Active Key tại lời nhắc ẩn trên máy. Giữ cửa sổ mở và truy cập đường dẫn dashboard được in ra. Không đưa key vào Git.
3. Chọn **New Game**. Khi Bale tỉnh lại, kiểm tra **Mission status**. Khôi phục trạm để thấy **Mission log** thay đổi. Nhấn **Request Sitrep** rồi xem HP và số trạm trong **Bale's field report**. Bridge kiểm tra lệnh mỗi 8 giây.
4. Hạ boss để xem **Guardian encounters**. Mở buồng cách ly và cứu Emma để cập nhật **Last rescue and personal best** cùng biểu đồ **Rescue times (seconds)**. Lượt xem nhanh đoạn kết được đánh dấu DEMO và loại khỏi thành tích.

Unity và bridge cần chạy dưới cùng tài khoản Windows. Nếu dashboard trống, xem lỗi ở cửa sổ bridge và kiểm tra hàng đợi tại `%LOCALAPPDATA%\Bloodwood\MissionControl`. [Hướng dẫn demo và xử lý sự cố](B17_LAB_GUIDE.md).

## LAN co-op trên Windows và Android

Kết nối hai máy vào cùng Wi-Fi hoặc điểm phát sóng rồi mở **LAN CO-OP**. Một máy chọn **Tạo phòng**, máy còn lại chọn phòng vừa xuất hiện. Nếu danh sách trống, nhập IPv4 hiển thị trên máy chủ rồi chọn **Vào bằng IP**. Phòng nhận một đồng đội. Game dùng UDP 27817 để tìm phòng và TCP 27817 khi vào trận. Khi Windows hỏi về tường lửa, cho phép game trên mạng riêng mà bạn tin cậy.

Khi kết nối thành công, host bắt đầu lượt chơi tại xác máy bay. Host điều khiển Bale và tương tác với các trạm, cửa và Emma. Khách điều khiển lính hỗ trợ bằng WASD, ngắm bằng chuột, giữ chuột trái để bắn và dùng Esc để rời. Host tính chuyển động, raycast và sát thương của lính hỗ trợ trên chính quái trong trận. Khi host tạm dừng, cả hai cùng dừng. Khi host chuyển xuống căn cứ ngầm, lính hỗ trợ theo sang. Kết thúc nhiệm vụ hoặc Bale gục ngã sẽ hiện trạng thái trên màn hình khách.

Bản game cập nhật truyền hình 640 × 360 từ camera của đồng đội và gửi thao tác độc lập với hình. Máy chủ ưu tiên khung hình mới khi mạng chậm. Đồng đội dùng súng hỗ trợ riêng, có thể ngắm, nạp đạn, chạy, nhảy và bật đèn. Bale quản lý kho đồ, máu và tương tác nhiệm vụ, đồng thời là mục tiêu AI của quái. Nếu kết nối bị ngắt giữa trận, game thử vào lại cùng phòng.

## Android và kết nối USB

Tải [LAN Support](Distribution/Android/Bloodwood-LAN-Support.apk) hoặc [Camera AR](Distribution/Android/Bloodwood-B17-Camera-AR.apk). Xem [hướng dẫn cài đặt, Wi-Fi, USB, tường lửa và build lại](Distribution/Android/README.md).
