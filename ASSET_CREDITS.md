# Poly Haven nature trial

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

Giant Mutant was converted from the supplied GLB to FBX with Blender 4.5.9. The source archives remain outside Unity in `CharacterLab/MonsterCandidates` for review.
