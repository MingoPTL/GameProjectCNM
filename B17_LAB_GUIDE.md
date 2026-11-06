# B-17 / Military Biological Laboratory

## Chạy thử cùng team

Mở Docker Desktop, chờ Engine chạy rồi mở PowerShell trong thư mục gốc của repo.

```powershell
git switch Quan
git pull --ff-only origin Quan
docker compose -f Tools/EmmaRadio/compose.yaml up --build -d
Invoke-RestMethod http://127.0.0.1:8017/health
```

Lần đầu cần Internet để tải mô hình. Khi lệnh cuối trả về tên model và revision, mở Unity 6000.0.63f1, chọn `Assets/Scenes/ForestPrototype.unity`, nhấn Play → New Game.

Lấy súng tại xác máy bay. Theo cọc đèn xanh và nhấn **E** bật hai trạm tiếp sóng theo thứ tự. Nhấn **T**, nhập “Em ơi, anh đi đâu tiếp?” rồi nhấn **Enter**. Vượt qua các đợt quái, hạ boss giữ cửa, vào B-17, mở buồng cách ly tại máy tính và đến chỗ Emma nhấn **E** để cứu cô.

Kết thúc buổi thử, dùng `docker compose -f Tools/EmmaRadio/compose.yaml down` để dừng dịch vụ. Lần sau chạy lại lệnh `up` phía trên. Nếu bộ đàm báo mất sóng, kiểm tra bằng `docker compose -f Tools/EmmaRadio/compose.yaml logs --tail 30`.

## Play

- Main game: open `Assets/Scenes/ForestPrototype.unity`, Play, New Game.
- After the intro, Emma's text radio directs Bale along cyan service posts.
- Follow the posts away from the wreck to the surface airlock. Placement uses
  a complete NavMesh path and a clear area at the distant edge of the forest.
- T opens Emma's radio. Type in English or Vietnamese and press Enter. Escape closes the radio.
- Restore both relay masts in order with E. The first starts the forest combat waves.
- Clear the waves and approach within 32 m of B-17. The selected Night 1 boss spawns on reachable ground near the gate.
- Defeating the guardian unlocks the airlock. E enters the lift.
- Use E at the terminal, then approach Emma at the open isolation door and press E to rescue her.
- The normal ending now follows the rescue. The room preview is independent of quest progression.

## Inspect the room

Open `Assets/Scenes/BiologicalLabPreview.unity` and press Play.
WASD/mouse fly camera, Q/E height, Shift fast, Escape releases cursor.
The environment is generated on Play; an empty-looking edit scene is expected.
This preview is for inspecting art, not combat.

## Contents and implementation

14 x 24 m underground cell: six research benches, three containment tanks,
microscopes, reagent vials, keyboards, monitors, documents, archive racks,
pressure bottles, cargo, overhead conduits, structural panels, floor cables,
cyan utility lighting, red emergency lighting, culture bubbles, vent steam,
and procedural transformer hum. Collider-free decoration surrounds solid
walls, floor, benches and containment chambers. Entry/exit uses an airlock
transition, not a physically excavated terrain tunnel.

- `BiologicalLaboratory.cs`: modular geometry, materials, effects and ambient sound.
- `EmmaLabExpedition.cs`: reachable bunker placement, route posts, radio cues,
  bilingual UI, airlock and terminal interaction.
- `BiologicalLabPreview.cs`: standalone inspection controls.
- `BiologicalLabValidation.cs`: disposable-project integration checks and captures.

## Emma radio / Deep Learning

From the project root with Docker Desktop running:

```powershell
docker compose -f Tools/EmmaRadio/compose.yaml up --build -d
Invoke-RestMethod http://127.0.0.1:8017/health
```

Unity sends the typed question to loopback port 8017. A pretrained multilingual MiniLM transformer runs on CPU in ONNX Runtime. Masked mean pooling gives a sentence embedding. The closest authored examples select route, combat, Emma, or squad. A low cosine similarity asks for clarification. Unity selects the appropriate reply using actual relay, guardian and rescue state. Losing the service plays a clearly labeled cached instruction. The model downloads during the first image build; gameplay inference uses the local container.

The 12 English temporary recordings use Microsoft Zira Desktop. Dialogue and both subtitle languages live in `Assets/Resources/BiologicalLab/Radio/Cues.json`. Replace the WAVs using their existing filenames for final voice acting. The original intro recordings are separate.

Model: https://huggingface.co/Xenova/paraphrase-multilingual-MiniLM-L12-v2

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
