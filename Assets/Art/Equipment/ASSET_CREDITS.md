# Equipment assets

## Pistol
- Author: Quaternius, Ultimate Guns Pack / Pistol.
- Author page: https://quaternius.com/packs/ultimategun.html
- Downloaded model: https://poly.pizza/m/Jyn9qex4ba
- License: CC0 1.0, https://creativecommons.org/publicdomain/zero/1.0/
- Changes: converted GLB to FBX, scaled to approximately 25 cm, oriented forward, added wrist origin and muzzle marker; Unity Standard materials.

## Signal flashlight
- Author: Jiří Ptáček / Poly Haven.
- Source: https://polyhaven.com/a/signal_flashlight
- License: CC0, https://polyhaven.com/license
- Downloaded the 1K Blender model and textures using the public Poly Haven files API.
- Changes: converted to FBX, wrist origin and lens marker, Unity Standard materials. Texture resolution limited to 1K. Movable coloured-filter sliders omitted for a white-light version.

## Animation and arms
- First-person arms are extracted from this project's Survivor v01 mesh and share its original materials and rig.
- Holding, aiming, walking bob, recoil and reload motion are procedural Unity animation with two-bone arm IK in SurvivorEquipment.cs; no third-party animation clips or paid packages are required.
- Added Grip.L / Grip.R shape keys for closing the fingers. The rig has no individual finger bones; these are prototype arm poses, not motion-captured reload or detailed finger animation.
- Downloads, source conversions and preview renders are stored in D:/Dow/GameProject/CharacterLab/Equipment, outside Assets. Only runtime FBX, textures, materials, arms mesh and prefabs are imported by the game.
