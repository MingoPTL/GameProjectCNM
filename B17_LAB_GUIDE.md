# B-17 / Military Biological Laboratory

## Chạy trên Windows không dùng Docker

Máy này dùng Ollama cho Windows và môi trường Python 3.11 riêng tại
`.local/emma-python` (được tạo bằng Miniconda, không sửa môi trường base).
Model là `qwen2.5:7b`, khoảng 4,7 GB, lưu tại `E:\Ollama\Models`.
Ứng dụng Ollama được cài tại `E:\Ollama\App`. Đường dẫn riêng của máy
được lưu trong `.local/emma-config.json` (không đưa lên Git).
Biến người dùng `OLLAMA_MODELS` cũng trỏ tới `E:\Ollama\Models`, để ứng dụng
Ollama dùng cùng model khi mở ngoài script. Ổ E cần có sẵn khi chạy Emma.

Mỗi lần chơi, nhấp đúp `start-emma.bat` ở thư mục gốc project.
Script tự khởi động Ollama nếu cần, kiểm tra model rồi chạy Emma tại
`http://127.0.0.1:8017`. Giữ cửa sổ service mở, sau đó mở Unity,
chạy `ForestPrototype`, New Game và nhấn T. Không cần mở IDE.

Nhấn Ctrl+C trong cửa sổ service để dừng Emma. Ollama là tiến trình riêng;
nếu đang dùng ứng dụng Ollama, chọn Quit tại biểu tượng khay hệ thống
khi không cần AI nữa. Nếu script tự chạy `ollama serve`, tiến trình đó
cũng sẽ được dừng khi script kết thúc bình thường.

Để dựng lại môi trường nếu chuyển máy (cần Miniconda/Conda và Ollama):

```powershell
# Tại thư mục gốc project; dùng terminal đã có lệnh conda.
conda create --prefix .local/emma-python python=3.11 pip --yes
.\.local\emma-python\python.exe -m pip install -r Tools/EmmaRadio/requirements.txt
ollama pull qwen2.5:7b
cd Tools/EmmaRadio
..\..\.local\emma-python\python.exe radio.py download
cd ../..
.\start-emma.bat
```

Kiểm tra từ PowerShell khác:
`Invoke-RestMethod http://127.0.0.1:8017/chat/health`.
Kết quả cần có `ready: True`, `model: qwen2.5:7b`.
Các biến kết nối được đặt trong script cho phiên chạy hiện tại;
không cần đổi endpoint trong Unity hay cấu hình Docker.

## Chạy thử cùng team

Mở Docker Desktop, chờ Engine chạy rồi mở PowerShell trong thư mục gốc của repo.

```powershell
git switch Quan
git pull --ff-only origin Quan
docker compose -f Tools/EmmaRadio/compose.yaml up --build -d
docker compose -f Tools/EmmaRadio/compose.yaml exec ollama ollama pull qwen2.5:7b
Invoke-RestMethod http://127.0.0.1:8017/chat/health
```

Lần đầu cần Internet và dung lượng trống cho Docker image cùng model Qwen 2.5 7B (~4,7 GB). Khi lệnh cuối trả `ready: True`, mở Unity 6000.0.63f1, chọn `Assets/Scenes/ForestPrototype.unity`, nhấn Play → New Game. Các lần sau chỉ cần lệnh `up -d`; model được giữ trong Docker volume. Không cần API key hay tài khoản AI trả phí.

Trên máy 16 GB chạy cả Unity Editor và Docker, có thể lưu dòng `EMMA_MODEL=qwen2.5:3b` vào `Tools/EmmaRadio/.env`. Khi đó dùng `ollama pull qwen2.5:3b` ở lệnh tải bên trên rồi kiểm tra tên model thực tế trong `/chat/health`. Cấu hình này chỉ áp dụng trên máy đó. Bản 7B nhớ đúng Mercer, điều kiện mở cổng và vị trí cứu Emma trong bốn lượt thử dịch vụ. Lượt đầu trên CPU mất 51 giây, ba lượt sau mất 15–23 giây.

Lấy súng tại xác máy bay. Mở bộ đàm bằng **T** và chọn **Hỏi hướng đi**, sau đó tìm ăng-ten trong rừng và nhấn **E** bật hai trạm tiếp sóng theo thứ tự. Nhấn **T**, nhập “Em ơi, anh đi đâu tiếp?” rồi nhấn **Enter**. Vượt qua các đợt quái, hạ boss giữ cửa, vào B-17, mở buồng cách ly tại máy tính và đến chỗ Emma nhấn **E** để cứu cô.

Kết thúc buổi thử, dùng `docker compose -f Tools/EmmaRadio/compose.yaml down` để dừng dịch vụ. Lần sau chạy lại lệnh `up` phía trên. Nếu bộ đàm báo mất sóng, kiểm tra bằng `docker compose -f Tools/EmmaRadio/compose.yaml logs --tail 30`.

## Play

Để xem thử đoạn kết, mở menu chính và chọn **Preview Ending / Xem thử đoạn kết**. Bạn sẽ đứng trước máy tính B-17 sau khi boss đã bị hạ. Nhấn **E** mở buồng cách ly, đi đến cạnh Emma rồi nhấn **E** lần nữa để xem phim.

- Main game: open `Assets/Scenes/ForestPrototype.unity`, Play, New Game.
- After the intro, use Emma’s radio to find the first relay in the forest.
- Use **Ask for directions** for a spoken bearing relative to your current view. Placement uses
  a complete NavMesh path and a clear area at the distant edge of the forest.
- T opens Emma's radio. Type in English or Vietnamese and press Enter. Escape closes the radio.
- Restore both relay masts in order with E. The first starts the forest combat waves.
- Clear the waves and approach within 32 m of B-17. The selected Night 1 boss spawns on reachable ground near the gate.
- Defeating the guardian unlocks the airlock. E enters the lift.
- Use E at the terminal, walk through the pressure door into Isolation 04, and press E beside Emma to rescue her.
- Rescuing Emma starts the extraction cinematic. Click advances one shot; the final shot leads to the results screen. The room preview is independent of quest progression.

## Inspect the room

Open `Assets/Scenes/BiologicalLabPreview.unity` and press Play.
WASD/mouse fly camera, Q/E height, Shift fast, Escape releases cursor.
The environment is generated on Play; an empty-looking edit scene is expected.
This preview is for inspecting art, not combat.

## Android AR demo

- In Unity, switch the active Build Profile to Android and choose **Forest Survival → B-17 → Build AR Demo APK**. The APK is saved to `Builds/Android/Bloodwood-B17-AR.apk`.
- Print `Assets/AR/B17Marker.png` with the image **13 cm wide** and place it flat on a well-lit table. Install the APK on an ARCore-supported Android device with Google Play Services for AR.
- Open the APK, allow camera access and frame the printed image. The open-roof lab appears on the card. Move around it to look inside or tap **Mở buồng cách ly** to open Emma's door.

### Camera-only AR demo (AprilTag)

- For Android phones without ARCore, switch to Android and choose **Forest Survival → B-17 → Build Camera Marker APK**. This creates `Builds/Android/Bloodwood-B17-Camera-AR.apk`, a separate app called **Bloodwood B-17 Camera**.
- Open or print `Assets/AR/B17CameraMarker.png` at **14 cm wide**. Allow the rear camera and point it at the full black-and-white square. This build uses [AprilTag](https://github.com/keijiro/jp.keijiro.apriltag), with tag 0 from the [Standard 41h12 tag set](https://github.com/AprilRobotics/apriltag-imgs/tree/master/tagStandard41h12).
- Khi lab xuất hiện trên thẻ, chụm hai ngón để thu nhỏ hoặc tách hai ngón để phóng to trong khoảng **50–250%**. Nút **Về 100%** trả lab về kích thước ban đầu. Kích thước được giữ nếu camera mất thẻ trong chốc lát rồi nhận diện lại.
- Kéo ngang bằng một ngón để xoay lab quanh thẻ, kéo dọc để nghiêng tối đa 60° mỗi chiều. Nút **Về góc gốc** đặt lại góc xoay và góc nghiêng. Chạm dấu **+** trên bể mẫu hoặc buồng Emma để xem hồ sơ.
- Boss Nai đi dọc lối chính và Boss Nhện đi vòng qua khu bể mẫu. Dùng **Ẩn quái** hoặc **Hiện quái** để tạm ẩn hay hiện lại cả hai.
- Nút **Mở buồng cách ly** trượt cửa sang bên. Nhấn **Đóng buồng cách ly** để đưa cửa về vị trí đóng.

## Contents and implementation

The 28 × 48 m research hall leads to a separate 9 × 8 m patient isolation suite.
Six wall benches and twelve island benches provide space for microscopy, centrifuges,
flow cabinets and computer workstations. Four upright freezers serve the sample stations.
The hall houses six containment tanks, including a cervid skull and antlers,
a spider forelimb and a wolf head taken from the game's creature meshes. Equipment includes
microscopes, reagent vials, keyboards, monitors, documents, archive racks,
pressure bottles, cargo, overhead conduits, structural panels, floor cables,
cyan utility lighting, red emergency lighting, culture bubbles, vent steam,
and procedural transformer hum. Collider-free decoration surrounds solid
walls, floor, benches and containment chambers. Entry/exit uses an airlock
transition, not a physically excavated terrain tunnel.

- `BiologicalLaboratory.cs`: modular geometry, materials, effects and ambient sound.
- `EmmaLabExpedition.cs`: reachable bunker placement, forest navigation, radio cues,
  bilingual UI, airlock and terminal interaction.
- `BiologicalLabPreview.cs`: standalone inspection controls.
- `BiologicalLabValidation.cs`: disposable-project integration checks and captures.

## Emma radio / Transformer LLM chatbot

From the project root with Docker Desktop running:

```powershell
docker compose -f Tools/EmmaRadio/compose.yaml up --build -d
docker compose -f Tools/EmmaRadio/compose.yaml exec ollama ollama pull qwen2.5:7b
Invoke-RestMethod http://127.0.0.1:8017/chat/health
```

Unity sends questions, up to six successful conversation turns (also capped by text length), and mission state to `POST http://127.0.0.1:8017/chat`. FastAPI builds Emma's character/canon prompt and calls Ollama's autoregressive Transformer LLM `qwen2.5:7b`. It generates a fresh reply in English and a Vietnamese translation. UI language selects which to display, including earlier messages. No questions leave this local Docker stack during inference.

The model receives relay count, gate/terminal/rescue status, combat phase, currently revealed boss and health. Unity alone changes gameplay state. The prompt instructs Emma to respect these facts and avoid invented objectives; a small LLM can still make dialogue mistakes, so evaluate answers before reporting accuracy. Chat memory lasts for this play session and is bounded to six user/assistant pairs. Starting a new mission resets it.

**Controls:** T opens the radio; Enter sends; Shift+Enter adds a line; Escape or CLOSE returns to gameplay. The chat stays open after a reply and scrolls through up to 60 messages. The world pauses while the radio is open, so typing and inference time do not expose the player to attacks. The UI has large responsive text, military teal panels, separate Bale/Emma messages, quick-question buttons and a waiting indicator. Inspector `EmmaLabExpedition > Chat Font Size` adjusts body text from 20–34 reference pixels (default 27).

Generated replies currently display as text. Existing English mission recordings still play for authored mission cues. Live text is not voiced by an unrelated existing recording; dynamic TTS would be a separate integration. If the LLM fails or takes over 150 seconds, the panel identifies the failure and shows a saved mission instruction. Retry with another message after checking `/chat/health` and Docker logs.

CPU is the default to leave GPU memory available for Unity. Optional NVIDIA mode:

```powershell
docker compose -f Tools/EmmaRadio/compose.yaml -f Tools/EmmaRadio/compose.gpu.yaml up -d
```

On a 4 GB GPU, Unity plus a model can compete for VRAM; use CPU on this machine. GPU mode is intended for machines with sufficient free VRAM. Switch back to CPU using the base compose command if necessary. Allow roughly 7–8 GB RAM for Docker with the 7B model; generation speed depends on CPU and available RAM. Change the model with `$env:EMMA_MODEL = 'qwen2.5:3b'` (lighter, lower dialogue quality) or another Ollama chat model, run `up -d`, then `exec ollama ollama pull <model-name>`. The initial 3B/4B trials confused Vietnamese wording and mission details, so the default was upgraded. Ollama runtime is pinned by image digest to the tested 0.40.16 release.

Implementation: `Tools/EmmaRadio/chat.py` (character prompt, context, generated bilingual output), `Assets/Scripts/EmmaRadioChat.cs` (Unity request, history, themed UI), `EmmaForestMission.cs` (mission cues). `/radio` and `/health` retain the original MiniLM classifier for older tooling; the new chat window uses `/chat`.

Contract checks and real-model smoke test:

```powershell
Get-Content -Raw Tools/EmmaRadio/test_chat.py | docker compose -f Tools/EmmaRadio/compose.yaml exec -T emma python -
Get-Content -Raw Tools/EmmaRadio/smoke_chat.py | docker compose -f Tools/EmmaRadio/compose.yaml exec -T emma python -
```

`ForestSurvival.Editor.EmmaRadioValidation.Run` opens the main scene, runs a real bilingual request in Play Mode, verifies pause/resume and saves chat screenshots. Run it in a disposable project copy, since it exits Unity when finished.

The 12 English temporary recordings use Microsoft Zira Desktop. Dialogue and both subtitle languages live in `Assets/Resources/BiologicalLab/Radio/Cues.json`. Replace the WAVs using their existing filenames for final voice acting. The original intro recordings are separate.

Chat model: https://ollama.com/library/qwen2.5:7b
Ollama API: https://docs.ollama.com/api/chat
Original classifier: https://huggingface.co/Xenova/paraphrase-multilingual-MiniLM-L12-v2

## Asset provenance

Metal Plates 006 from ambientCG, CC0:
https://ambientcg.com/view?id=MetalPlates006
https://docs.ambientcg.com/license/
Only the 1K color and OpenGL normal maps were imported. Other lab geometry,
effects and ambient hum were authored in-project. User images are visual references.

## Validation

Run `ForestSurvival.Editor.BiologicalLabValidation.Run` only in a disposable copy:
it opens scenes, enters Play Mode, captures PNGs and exits the Editor.
Checks cover a complete route to the entrance, module counts, unobstructed
entry and side aisles, and the airlock roundtrip. This is not a full playthrough
or a performance benchmark on a built player.

## B-17 Mission Control — dashboard Adafruit IO

Chạy trên cùng máy Windows với Unity Editor hoặc bản game Windows. Dùng một phiên game và một bridge cho mỗi buổi demo. Game lưu các mốc dưới dạng JSON trong `%LOCALAPPDATA%\Bloodwood\MissionControl`. Bridge gửi lần lượt lên Adafruit IO và chuyển yêu cầu từ dashboard về game. Máy chơi có thể mất mạng và gửi bù sau. Khóa AIO chỉ được dùng trong tiến trình Python.

1. Đăng nhập https://io.adafruit.com và mở **My Key** để xem username cùng Active Key. Cần đủ chỗ cho 7 feed mới trong tài khoản.
2. Từ thư mục project, chạy **start-mission-control.bat** trên máy có Python 3. Lần đầu trình chạy tạo môi trường Python trong Library và tải SDK. Nhập username rồi nhập key tại lời nhắc ẩn. Có thể dùng hai biến môi trường ADAFRUIT_IO_USERNAME và ADAFRUIT_IO_KEY. Giữ cửa sổ này mở.
3. Mở URL dashboard mà cửa sổ in ra. Script tạo dashboard riêng **B-17 Mission Control**, các feed và các block còn thiếu. Để xem dashboard riêng trên điện thoại, đăng nhập cùng tài khoản.
4. Chơi New Game. Sau khi intro kết thúc, kiểm tra ô trạng thái và nhật ký khi Bale khôi phục từng trạm. Khi boss xuất hiện rồi bị hạ, nhật ký ghi tên boss và thời gian trận đánh. Khi nhân vật chết, nhật ký ghi Bale fell.
5. Nhấn **Request Sitrep** trên dashboard trong lúc chơi. Bridge kiểm tra nút mỗi 8 giây. Unity lấy HP, số trạm và trạng thái ngay khi nhận lệnh. Ô **Bale's field report** hiện phản hồi sau khi bridge gửi xong các sự kiện đang xếp hàng.
6. Đồng hồ tính thời gian chơi từ lúc nhận điều khiển, dừng trong menu tạm dừng và chốt ở lúc mở cửa cách ly. Khi tương tác cứu được Emma, dashboard nhận thời gian hoàn thành dạng giây, biểu đồ các lần thắng và kỷ lục của máy chơi. Checkpoint xem phim mang nhãn **[DEMO]** và chỉ cập nhật trạng thái cùng nhật ký.
7. Khi báo cáo, chụp màn hình game cạnh dashboard, rồi mở hai feed b17-request và b17-sitrep để đối chiếu thời điểm yêu cầu và phản hồi. Dùng một lượt New Game hoàn chỉnh để có điểm thật trên biểu đồ.

Nếu chưa thấy dữ liệu, kiểm tra bridge đang chạy dưới cùng tài khoản Windows với game, tên tài khoản Adafruit, quyền của key và số feed còn trống. Bridge giãn các lần ghi và giữ sự kiện đang chờ khi mất mạng. Có thể cấu hình B17_SPOOL_DIR riêng ở cả hai tiến trình để tách dữ liệu kiểm thử.
