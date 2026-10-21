# Poly Haven nature trial

## AK74U weapon

[AK74U | FREE ANIMATION.](https://sketchfab.com/3d-models/ak74u-free-animation-2ab66220c48b465e9501067667965569) by BURNER / Alexander_Ovelar; source page lists CC Attribution. Source links, attribution and project modifications are recorded in [Assets/Art/AK74U/ASSET_CREDITS.md](Assets/Art/AK74U/ASSET_CREDITS.md).

## Sketchfab forest replacement

Scene and textures are adapted from [a forest (3) with a road at night for game](https://sketchfab.com/3d-models/a-forest-3-with-a-road-at-night-for-game-61f8c7817fe6457fb26e4814cfc48a3f) on Sketchfab, licensed under [CC Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Credit belongs to the creator identified on the source model page. The complete stage preserves the source geometry, object placement and UVs. Its nine off-stage vegetation samples are excluded. Geometry is grouped into Ground, Foliage and Bark meshes for material assignment. The source ZIP is kept outside the Unity repository at `D:\Dow\GameProject\a-forest-3-with-a-road-at-night-for-game.zip`.

The game uniformly scales and repeats the complete scene in a 3 by 3 layout. The uneven source perimeter is extended to a rectangle; alternate tiles are reflected so the terrain edges meet. Ground rendering and collision use the same mesh, with corrected winding on reflected tiles. The full original ground texture includes the authored road; no procedural forest or extra rocks are scattered over this scene.

Source: [Poly Haven](https://polyhaven.com). Assets are released under [CC0](https://polyhaven.com/license).

This project contains a selected, modified subset; the original high-resolution source files are not required to open or build the game.

| Shipped models/materials | Original asset |
| --- | --- |
| Pine | https://polyhaven.com/a/pine_tree_01 |
| Fir | https://polyhaven.com/a/fir_tree_01 |
| YoungPine | https://polyhaven.com/a/pine_sapling_medium |
| YoungFir | https://polyhaven.com/a/fir_sapling |
| RockA, RockB, RockC | https://polyhaven.com/a/rock_moss_set_01 |
| Grass, GrassB | https://polyhaven.com/a/grass_medium_01 |
| Fern | https://polyhaven.com/a/fern_02 |
| Cliff, mountain material | https://polyhaven.com/a/mountainside |
| Ground material | https://polyhaven.com/a/forrest_ground_01 |

Models were selected from the source Blender/glTF files, recentered and simplified into two geometry LODs with Blender 4.5.9. Textures use the 1K downloads. Tree distant LODs use two crossed cutout cards baked from the reduced models. Materials target Unity's Built-in renderer, with a double-sided cutout shader for foliage. These conversions are project modifications, not official Poly Haven Unity prefabs.

All FBX models, textures, generated materials, billboards, prefab files and Unity metadata are included in the repository. No Blender installation, external download or asset-store account is needed by teammates. `NaturePackBuilder.Build` is an optional editor utility for regenerating the Unity prefabs from the included FBX files; billboard generation requires graphics support.

# Monster candidates

| In-game model | Source | License status |
| --- | --- | --- |
| BloodsacCrawler | [DuendeDS on itch.io](https://duendeds.itch.io/bloodsaccrawler-psx-blood-creature-animated-low-poly-monster) | Free download; the page lists game development as intended use but does not state an explicit license. Confirm redistribution terms before releasing the game. |
| MycoCrawler | [DuendeDS on itch.io](https://duendeds.itch.io/mycocrawler-psx-mushroom-monster-animated-low-poly-creature) | Free download; the page lists game development as intended use but does not state an explicit license. Confirm redistribution terms before releasing the game. |
| Giant Mutant | [OpenGameArt](https://opengameart.org/content/giant-mutant) | CC0. |
| InfectedSurvivor | [3D Zombie Apocalypse Survivor Male Character — codersan](https://codersan.itch.io/zombie-apocalypse-survivor-male-3d) | Free download. In the page comments, the author replied “yes, you can do whatever” to a question explicitly asking about modification and commercial use. This is author permission, not a named CC0 license. |

Giant Mutant was converted from the supplied GLB to FBX with Blender 4.5.9. The source archives remain outside Unity in `CharacterLab/MonsterCandidates` for review.

InfectedSurvivor uses the model, base-color texture, idle and run animation from the author's Unity package (downloaded 2026-10-10). Only the required assets were extracted; the package's demo scene, controllers, scripts and project settings were not imported. The material was adapted from URP to Built-in Standard, with a muted green tint, and a short humanoid melee swipe was authored for this game. The source archive and validation logs are kept in `CharacterLab/CodersanMonster` outside this repository.

# Personalized player soldier

[Low Poly Soldier by ManNeko](https://www.fab.com/listings/26aad830-2645-4188-a4ef-f7a6c79633e7), downloaded 2026-10-10 under the Fab Standard License with the user's approval. The game uses a modified body, a personalized head, adapted materials, and the supplied locomotion animations. Source and standalone exports remain in CharacterLab/SoldierPersonalized outside this repository. Do not redistribute the model as a standalone asset.


# Procedural fireball (2026-10-14)

Fireball addition (2026-10-14): all textures under `Assets/Art/Fireball` are generated by `FireballAssetBuilder` from procedural noise. Lava, particle, heat and lab bloom shaders are authored in this repository. The user's `quacaulua.png` was a visual reference only; it is not redistributed as a runtime texture. No EmberGen assets, external stock VFX, or downloaded art were used. See `FIREBALL_GUIDE.md`.

# Active Night 1 creatures (2026-10-11)

Soi, ThayMa2 and BossNai were supplied by the project owner as FBX/GLB files. ThayMa2 uses `thosan.glb` (the owner confirmed the alternate filename); Soi uses `soi.glb` from Downloads; BossNai uses `bossnai.glb`. Texture images were extracted from those GLBs and copied into `Assets/Art/Monsters/Textures`. No external asset was downloaded for this replacement.

The original static meshes were normalized, reduced into two LODs, skinned to 18-bone rigs and given procedural animations and combat sockets in this project. Active prefabs are in `Assets/Resources/Creatures`. Earlier monster candidates above are historical sources; their old gameplay prefabs/controllers were removed. See `CREATURES_IMPLEMENTATION.md` for the source mapping and rebuild workflow.

# Wendigo ground smash (2026-10-15)

The ground-smash animation, terrain-conforming shock front, faceted rock mesh, lava-emission shader and synthesized impact sound are authored in this project. Dust and embers reuse the project's procedural Fireball textures. No external VFX, EmberGen asset or audio recording was downloaded. The lava shader uses the owner-supplied BossNai albedo/normal textures. See `WENDIGO_SMASH_GUIDE.md` for the 18-bone rig's current limitations.

## Venom player skin — 17/10/2026

Marvel's Spider-Man 2 - Venom - (Rigged), Herohunter Pictures: https://sketchfab.com/3d-models/marvels-spider-man-2-venom-rigged-1a794762e12f40c4a09ad121103b7929 . Sketchfab metadata: CC Attribution (https://creativecommons.org/licenses/by/4.0/). User-supplied archive: marvels-spider-man-2-venom-rigged.zip; nested source: Venom 2018.fbx. Adapted scale, bone names, Built-in materials and retargeted existing soldier locomotion; original mesh/UVs/textures retained. See SKINS_IMPLEMENTATION.md.

## Spider boss lab — 18/10/2026

The project owner supplied `C:/Users/TUF/Downloads/bossnhen.glb` and the accompanying spider concept reference. Albedo and normal maps were extracted from that GLB. Mesh reduction, the 36-transform rig/skin, procedural basic animation, organic shader and lab were authored in this project; no additional model or animation was downloaded. The reference image is not redistributed as a game texture. The raw GLB remains outside the repository; its hash and prepared mesh recipe are in `Assets/Art/SpiderBoss/Rig.json`. This attribution records provenance, not a new third-party license grant. See `SPIDER_BOSS_LAB.md`.

## Toxic thorn projectile lab — 18/10/2026

The vine/thorn cage mesh, conforming acid disc, boiling core, rotten-vine, vapor-distortion and acid-pool shaders were authored procedurally in this project. Particles reuse the project's procedural Fireball Smoke, Spark and HeatNoise textures and particle/bloom shaders. The user-supplied toxic projectile image was used as visual direction only, not embedded or redistributed. No EmberGen, downloaded VFX or external texture was used. See `TOXIC_BALL_GUIDE.md`.

Liquid revision: the teardrop mesh, splash crown mesh/shader, ToxicCloud texture and AcidSplat sound were generated procedurally in this repository. The supplied Gemini reference image and MP4 informed shape, smoke and impact timing only; neither file is included in runtime assets. The newer smoke uses ToxicCloud; Fireball noise, particle and bloom shaders remain shared dependencies.

Charge/flight revision: the transparent-acid shader, volume-corrected elastic surface, flowing smoke-ribbon geometry and filament shader were authored in this repository. The supplied cropped smoke reference is visual direction only and is not used as a texture.

Six-leg arena revision (19/10/2026): duplicated the supplied model's middle-leg pair into a full rear pair, retaining UVs/textures and remapping skin weights. No external model added. Runtime combat uses the project's toxic projectile and production player; see SPIDER_BOSS_LAB.md.

Acid rain revision (19/10/2026): the elongated liquid needle, five sparse thorn strands, terrain-conforming warning geometry/shader, flight scheduling and abdomen pose were authored procedurally in this repository. Smoke, liquid materials, splash and pools reuse the existing ToxicBall assets. The supplied `Gemini_Generated_Image_r1h2crr1h2crr1h2.png` and `Gemini_Generated_Image_idlaheidlaheidla.png` are visual direction only; neither is redistributed. No EmberGen or additional external VFX asset was used. See `ACID_RAIN_GUIDE.md`.
