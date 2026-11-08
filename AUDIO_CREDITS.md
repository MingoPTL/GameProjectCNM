# Audio sources

Assets below have individual provenance: CC0 assets, original synthesis, and user-provided recordings. User-provided recordings are not automatically covered by CC0.
License: https://creativecommons.org/publicdomain/zero/1.0/

## 1. Weapons & Equipment
| In-game asset | Creator / source | Original file | Notes |
|---|---|---|---|
| Audio/Weapons/PistolShot.wav | kurt — [Gunshots](https://opengameart.org/content/gunshots) | 22 Pistol.wav | 48 kHz mono, peak normalized. |
| Audio/Weapons/RifleShot.wav | User-provided `sungtruong.mp3` | Source 3.197–3.280 s | Isolated first shot before the next automatic-fire attack; 48 kHz mono PCM, peak −4 dBFS, 0.5 ms attack / 8 ms release fades. Replaces the previous rifle shot while preserving its Unity GUID. |
| Audio/Weapons/KnifeSwing.wav | artisticdude — [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack) | swish-1.wav | Fast melee swing / slash whoosh. |
| Audio/Weapons/KnifeHit.ogg | rubberduck — [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx) | hit_01.ogg | Melee blade impact on flesh. |
| Audio/Weapons/KnifeDeflect.wav | Original synthesis for this project | Tools/generate_knife_deflect.py | Metallic "keng", 44.1 kHz mono, 0.36 s; played once per successful melee/fireball deflect. No external recording. |
| Audio/Weapons/KnifeDraw.wav | Ben Jaszczak & Brian Nelson / MedicineStorm — [Weapon Textures](https://opengameart.org/content/medieval-sound-effects-weapon-textures) | Dagger Draw Fast | Sharp metallic flick / butterfly knife flip opening. |
| Audio/Weapons/RifleDraw.wav | SpringySpringo — [Gun reload sounds](https://opengameart.org/content/gun-reload-sounds) | Slide rack cut (0.38s) | Solid AKM charging handle pull & metallic draw. |
| Audio/Weapons/PistolDraw.wav | SpringySpringo — [Gun reload sounds](https://opengameart.org/content/gun-reload-sounds) | Hammer cock & slide cut (0.28s) | Crisp Beretta pistol draw & cock. |
| Audio/Weapons/Reload.wav | SpringySpringo — [Gun reload sounds](https://opengameart.org/content/gun-reload-sounds) | gunreload1.wav | Mono normalized. |
| Audio/Weapons/RifleMagazineOut.wav | User-provided `sungtruong.mp3` | Source 6.43–6.70 s | First reload handling cue; mono 48 kHz PCM, 3 ms edge fades, peak −4 dBFS. |
| Audio/Weapons/RifleMagazineIn.wav | User-provided `sungtruong.mp3` | Source 7.87–8.17 s | Magazine insertion cue, processed as above. |
| Audio/Weapons/RifleBolt.wav | User-provided `sungtruong.mp3` | Source 8.50–8.91 s | Final mechanical/charging cue, processed as above. |
| Audio/Weapons/EmptyClick.ogg | Kenney — [Interface Sounds](https://kenney.nl/assets/interface-sounds) | toggle_002.ogg | Dry fire click sound. |
| Audio/FlashlightOn.ogg | Kenney — [Interface Sounds](https://kenney.nl/assets/interface-sounds) | toggle_001.ogg | Flashlight switch on. |
| Audio/FlashlightOff.ogg | Kenney — [Interface Sounds](https://kenney.nl/assets/interface-sounds) | toggle_002.ogg | Flashlight switch off. |

### User rifle recording — 2026-11-04

Imported from `E:/record/MUSIC/sungtruong.mp3`, SHA-256 recorded in `AudioReferences/README.md`. The user identified the section before 6 s as automatic fire and the section after 6 s as reload. The three short reload cues are scheduled against the AKM's two original BURNER reload takes using `reload1SoundFrames` / `reload2SoundFrames` in its Definition.json; they retain their natural pitch. Switching weapons, canceling, or ending gameplay cancels pending cues. The Beretta retains the existing reload sound.

The file metadata identifies `PUBG - M762 Sound - [High Quality]`, artist `sebruka`; this records the supplied file's provenance, not a verified license. No CC0 status is asserted for these extracts.

The first reload take only swaps magazines: cues start at frames 233 and 330. The second take also works the charging handle: cues start at frames 460, 520 and 562. The bolt cue is omitted from the magazine-only take. Markers account for the short lead-ins before each recording's main transient.

Unity 6000.0.63f1 validation on 2026-11-04 passed both production reload variants, cue timing, pause/resume, weapon-swap and gameplay-stop cancellation, magazine completion, unchanged pistol fallback, and imported clip formats. Reload poses were rendered and inspected. This checks runtime wiring and visual timing; no subjective audio listening pass was available. Temporary validation scripts, logs and renders were removed afterward.

`AudioReferences/RifleBurst.wav` is the separate automatic-fire extract (3.197–6.000 s), retained outside `Assets` as an editing reference; it is not loaded by the game. Runtime AKM fire now uses the isolated first-shot extract from the same source at `Audio/Weapons/RifleShot.wav`, once per gameplay shot. The full burst is not replayed for each trigger event; pistol fire is unchanged.

## 2. Player

| In-game asset | Creator / source | Original file | Notes |
|---|---|---|---|
| Audio/Player/Footstep1..4.ogg | Fantozzi / qubodup — [Fantozzi's Footsteps](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone) | Fantozzi-SandL1, R1, L2, R2.ogg | Realistic footsteps on grass and forest dirt. |
| Audio/Player/Jump.ogg | Fantozzi / qubodup — [Fantozzi's Footsteps](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone) | Fantozzi-SandL3.ogg | Realistic ground liftoff sound. |
| Audio/Player/Hurt.ogg | rubberduck — [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx) | hit_03.ogg | Heavy body impact / damage grunt. |
| Audio/Player/Heal.ogg | Kenney — [Interface Sounds](https://kenney.nl/assets/interface-sounds) | confirmation_002.ogg | Syringe injection / health recovery sound. |
| Audio/Player/Interact.ogg | Kenney — [Interface Sounds](https://kenney.nl/assets/interface-sounds) | confirmation_001.ogg | Item pickup / interaction. |
| Audio/Player/KeyTurn.ogg | rubberduck — [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx) | key_open_01.ogg | Key turning in lock. |
| Audio/Player/CabinetOpen.ogg | rubberduck — [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx) | door_open.ogg | Gun cabinet door opening. |

## 3. Monsters (Wolf & Zombie)
| In-game asset | Creator / source | Original file | Notes |
|---|---|---|---|
| Audio/Monsters/Wolf/Wolf_Spawn.mp3 | Universfield | universfield-wolf-howl-140235.mp3 | Long eerie wolf howl for spawn. |
| Audio/Monsters/Wolf/Wolf_Attack.mp3 | Freesound Community | freesound_community-snarlwav-14497.mp3 | Vicious aggressive snarl / bite. |
| Audio/Monsters/Wolf/Wolf_Alert.mp3 | Dragon Studio | dragon-studio-wolf-howl-2-359870.mp3 | Secondary howl for distance alert. |
| Audio/Monsters/Wolf/Wolf_Hurt.wav | pauliuw — [Dog sounds](https://opengameart.org/content/dog-sounds) | Realistic canine pain yelp cut (0.85s) | Natural injured animal whimper / yelp. |
| Audio/Monsters/Wolf/Wolf_Death.wav | pauliuw — [Dog sounds](https://opengameart.org/content/dog-sounds) | Dying whimper & collapse cut (1.70s) | Natural dying whimper of defeated beast. |
| Audio/Monsters/Zombie/Zombie_Spawn.mp3 | Community | community-zombie-moan-44932.mp3 | Classic eerie zombie moan. |
| Audio/Monsters/Zombie/Zombie_Attack.mp3 | michael_t_p_l | michael_t_p_l-zombie-uttering-1-408078.mp3 | Terrifying zombie attack scream / uttering. |
| Audio/Monsters/Zombie/Zombie_Hurt.wav | artisticdude — [Zombies Sound Pack](https://opengameart.org/content/zombies-sound-pack) | zombie-3.wav, 5, 7, 13 (variations) | Gruesome, realistic zombie pain vocalizations / gasps. |
| Audio/Monsters/Zombie/Zombie_Death.wav | artisticdude — [Zombies Sound Pack](https://opengameart.org/content/zombies-sound-pack) | zombie-17.wav | Ghastly, agonizing zombie death collapse wail. |

## 4. Deer Boss (Boss Nai)

`Audio/Boss/DeerBossArrival.mp3` is the compatibility copy of `Audio/Monsters/BossNai/BossNai_Spawn.mp3`. The alternative OGG is retained as `Audio/Boss/DeerBossArrival_Legacy.ogg`, with its original Unity GUID preserved. Keeping separate resource names makes `Resources.Load<AudioClip>("Audio/Boss/DeerBossArrival")` resolve to the MP3.

| In-game asset | Creator / source | Original file | Notes |
|---|---|---|---|
| Audio/Monsters/BossNai/BossNai_Spawn.mp3 | Provided by user | sound_bossnai_xuathien.mp3 | Terrifying boss arrival sound on first encounter. |
| Audio/Monsters/BossNai/BossNai_Melee.ogg | rubberduck | roar_02.ogg | Heavy swipe / melee attack roar. |
| Audio/Monsters/BossNai/BossNai_Dash.ogg | rubberduck | troll_02.ogg | Anticipation roar for the leap / ground smash. |
| Audio/Monsters/BossNai/BossNai_Ranged.ogg | rubberduck | weird_02.ogg | Charge cue for the two fireballs. |
| Audio/Monsters/BossNai/BossNai_Hurt.wav | Derived from Boss Voice | Agony roar slice (0.85s) | Thunderous guttural roar of agony matching boss character. |
| Audio/Monsters/BossNai/BossNai_Death.wav | Derived from Boss Voice | Demise collapse slice (2.50s) | Epic monstrous death bellow as the beast collapses. |

## 5. Ambience & Music
| In-game asset | Creator / source | Original file | Notes |
|---|---|---|---|
| Audio/Ambience/DayAmbience.mp3 | TinyWorlds — [Forest Ambience](https://opengameart.org/content/forest-ambience) | Forest_Ambience.mp3 | Peaceful daytime forest atmosphere (birds, gentle wind, seamless loop). |
| Audio/Ambience/CrowCaw.wav | zeroisnotnull — [Crow caw](https://opengameart.org/content/crow-caw) | crow_caw.wav | Random night eerie crow caw. |
| Audio/Music/NightHorror.ogg | Juhani Junkala / SubspaceAudio — [Horror Atmosphere](https://opengameart.org/content/horror-atmosphere) | Post Apocalyptic Atmosphere.ogg | Dark, tense horror forest drone & ambience (seamless loop). |

The original Kenney license notice is retained in `Licenses/Kenney-Interface-Sounds.txt`.
No attribution is required by the listed CC0 1.0 terms; these credits preserve provenance.
