# Rebuild the BURNER equipment

The game ships converted assets in `Assets/Resources/BurnerPack`. Rebuilding is optional and requires Blender 4.5 plus the original archives, which are not distributed in this repository. Do not execute scripts supplied in downloaded archives.

Extract the four owner-downloaded archives into a source directory with this structure (nested source ZIPs also need extraction):

```text
AKM/source/Unpacked/AK ANIMACION.fbx
AKM/textures/...
Beretta/source/Unpacked/pistolanim.fbx
Beretta/textures/...
ButterflyKnife/source/mariposa.fbx
ButterflyKnife/textures/...
Syringe/source/Unpacked/BRAZO.fbx
Syringe/textures/...
```

From the repository root, run these with your Blender executable. Replace the source-directory argument with the actual path. `--project-root .` selects the current repository:

```text
blender --background --factory-startup --python Tools/BurnerPack/inspect_pack.py -- --source-root "D:/Dow/GameProject/CharacterLab/BurnerPack"
blender --background --factory-startup --python Tools/BurnerPack/export_pack.py -- --source-root "D:/Dow/GameProject/CharacterLab/BurnerPack" --project-root .
```

Then run `finalize_pack.py` with Blender's bundled Python (which includes NumPy), passing the same `--source-root` and `--project-root` arguments. This fills the world muzzle/weapon mesh metadata, validates the binary assets, and generates missing Unity `.meta` files while preserving existing GUIDs.

Open Unity 6000.0.63f1 and let it import, then run **Forest Survival → Validate Burner Pack** outside Play Mode. For batch validation use `ForestSurvival.Editor.BurnerPackValidation.Run`; `Capture` additionally renders the FPS assets into `Logs/BurnerPack` and checks that the two reload previews differ. `Capture` requires a graphics device, so do not use `-nographics` with it.

Timeline ranges are in `export_pack.py` and each output `Definition.json`. The exporter captures bind-space mesh transforms before sampling animated frames; this is required for the syringe's animated object root. The data format `BWV1` is read by `BurnerModel.cs`: header, bone names/parents/inverse rest matrices, per-frame local TRS, mesh vertices/normals/UV/skin weights and per-material triangle lists. The code preserves both original rigs and flips triangle winding when converting to Unity's camera coordinates.

Retain the source notices in `Assets/Art/BurnerPack/ASSET_CREDITS.md` when rebuilding or distributing these assets.
