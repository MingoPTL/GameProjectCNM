# Bloodwood title menu

Main menu uses a separate background plate and interactive IMGUI text in `GameMenu.cs`.
The 1280 × 720 composition scales uniformly and is centered with black margins on other aspect ratios, keeping text aligned with the tree. Title text automatically fits its 320-unit region. Settings opened from the title and the introduction page retain the forest background. Pause and results retain their gameplay backdrop.

Fonts are bundled under `Assets/Resources/Menu`: Bebas Neue for the condensed title, Noto Serif for Vietnamese labels. Both SIL Open Font License files are included beside the fonts. Sources:
- https://github.com/google/fonts/tree/main/ofl/bebasneue
- https://github.com/notofonts/noto-fonts/tree/main/hinted/ttf/NotoSerif

Background: created with the built-in imagegen tool from the Bloodwood concept, using the supplied Darkwood screenshot as a mood reference. No Darkwood screenshot is included in the game.

Final background prompt:
> Edit this game menu concept into a clean background plate. Remove ALL lettering and ALL menu interface graphics: remove BLOODWOOD, SURVIVAL, the four Vietnamese menu labels, the red selection bar, footer lettering and footer horizontal line. Replace their pixels seamlessly with natural dark tree bark matching surroundings. Preserve the small antler emblem at upper left, the exact framing, left dark tree, misty forest, cabin, amber window, distant deer silhouette and all lighting. No text anywhere. Landscape 16:9.

Validation: Unity 6000.0.63f1 imported both fonts and the background, compiled the project and exited batch mode successfully. Interactive Play Mode and visual inspection of the rendered Unity menu remain to be checked.
