# Audio sources

All assets are licensed under **Creative Commons CC0 1.0 Universal (Public Domain Dedication)** or provided project assets.
License: https://creativecommons.org/publicdomain/zero/1.0/

## 1. Weapons & Equipment
| In-game asset | Creator / source | Original file | Notes |
|---|---|---|---|
| Audio/Weapons/PistolShot.wav | kurt — [Gunshots](https://opengameart.org/content/gunshots) | 22 Pistol.wav | 48 kHz mono, peak normalized. |
| Audio/Weapons/RifleShot.wav | kurt — [Gunshots](https://opengameart.org/content/gunshots) | Unkown.wav | First shot cut (0.38s), 48 kHz mono, normalized for AKM rifle. |
| Audio/Weapons/KnifeSwing.wav | artisticdude — [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack) | swish-1.wav | Fast melee swing / slash whoosh. |
| Audio/Weapons/KnifeHit.ogg | rubberduck — [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx) | hit_01.ogg | Melee blade impact on flesh. |
| Audio/Weapons/KnifeDeflect.wav | Original synthesis for this project | Tools/generate_knife_deflect.py | Metallic "keng", 44.1 kHz mono, 0.36 s; played once per successful melee/fireball deflect. No external recording. |
| Audio/Weapons/KnifeDraw.wav | Ben Jaszczak & Brian Nelson / MedicineStorm — [Weapon Textures](https://opengameart.org/content/medieval-sound-effects-weapon-textures) | Dagger Draw Fast | Sharp metallic flick / butterfly knife flip opening. |
| Audio/Weapons/RifleDraw.wav | SpringySpringo — [Gun reload sounds](https://opengameart.org/content/gun-reload-sounds) | Slide rack cut (0.38s) | Solid AKM charging handle pull & metallic draw. |
| Audio/Weapons/PistolDraw.wav | SpringySpringo — [Gun reload sounds](https://opengameart.org/content/gun-reload-sounds) | Hammer cock & slide cut (0.28s) | Crisp Beretta pistol draw & cock. |
| Audio/Weapons/Reload.wav | SpringySpringo — [Gun reload sounds](https://opengameart.org/content/gun-reload-sounds) | gunreload1.wav | Mono normalized. |
| Audio/Weapons/EmptyClick.ogg | Kenney — [Interface Sounds](https://kenney.nl/assets/interface-sounds) | toggle_002.ogg | Dry fire click sound. |
| Audio/FlashlightOn.ogg | Kenney — [Interface Sounds](https://kenney.nl/assets/interface-sounds) | toggle_001.ogg | Flashlight switch on. |
| Audio/FlashlightOff.ogg | Kenney — [Interface Sounds](https://kenney.nl/assets/interface-sounds) | toggle_002.ogg | Flashlight switch off. |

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
