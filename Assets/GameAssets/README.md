# Pix Game Asset Index

Naming convention:

- Folder names use numbered top-level groups and English category names.
- File names use `pixgame_` prefix and lowercase snake_case.
- Character sprite sheets end with `_sheet`.
- UI assets use `pixgame_ui_*`.
- Scene layers use `pixgame_scene_*`.
- Character animation sheets are 4 x 4 grids. Their width and height must be divisible by 4 before importing into Unity. Current character sheets are padded to `1256 x 1256`, so each frame is `314 x 314`.
- To prepare future 4 x 4 sprite sheets without scaling pixels, run `MageAttackUnity/Tools/PadSpriteSheetToGrid.swift`.
- Character frames should also share a consistent in-cell foot anchor to avoid animation jitter. Current mage sheets have been normalized with `MageAttackUnity/Tools/NormalizeSpriteSheetAnchors.swift`.
- Finished non-sequence assets should be copied into their matching `GameAssets` folders. Sequence-frame sheets stay in `pix game png` only unless explicitly requested otherwise.

## Scene

- `01_Scene/Background/pixgame_scene_background_night_sky.png`
- `01_Scene/Far/pixgame_scene_far_castle_mountains.png`
- `01_Scene/Midground/pixgame_scene_midground_castle_ruins.png`
- `01_Scene/Foreground/pixgame_scene_foreground_ruins_frame.png`
- `01_Scene/Ground/pixgame_scene_ground_ruins_platform.png`
- `01_Scene/Props/pixgame_scene_props_ruins_gate_lanterns.png`

## Character

- `02_Character/Mage/Idle/pixgame_mage_idle_sheet.png`
- `02_Character/Mage/Run/pixgame_mage_run_sheet.png`
- `02_Character/Mage/Jump/pixgame_mage_jump_sheet.png`
- `02_Character/Mage/Attack/pixgame_mage_attack_sheet.png`
- `02_Character/Mage/Death/pixgame_mage_death_sheet.png`
- `02_Character/Mage/Skill/Ice/pixgame_mage_skill_ice.png`
- `02_Character/Mage/Skill/Fire/pixgame_mage_skill_fire.png`
- `02_Character/Mage/Skill/Lightning/pixgame_mage_skill_lightning.png`
- `02_Character/CrystalBug/pixgame_crystal_bug_sheet.png`
- `02_Character/CrystalBug/Walk/pixgame_crystal_bug_walk_sheet.png`
- `02_Character/CrystalBug/Death/pixgame_crystal_bug_death_sheet.png`

## VFX

- `03_VFX/Magic/pixgame_vfx_magic_projectile.png`

## UI

- `04_UI/AvatarFrame/pixgame_ui_avatar_frame.png`
- `04_UI/HPBar/pixgame_ui_hp_bar.png`
- `04_UI/MPBar/pixgame_ui_mp_bar.png`
- `04_UI/StatusBar/pixgame_ui_status_bar.png`
- `04_UI/MagicBottle/Ice/pixgame_ui_magic_bottle_ice.png`
- `04_UI/MagicBottle/Fire/pixgame_ui_magic_bottle_fire.png`
- `04_UI/MagicBottle/Lightning/pixgame_ui_magic_bottle_lightning.png`
- `04_UI/MonsterHPBar/pixgame_ui_monster_hp_bar.png`
- `04_UI/MonsterHPFrame/pixgame_ui_monster_hp_frame.png`

`HPBar` and `MPBar` include Unity `.meta` files with Sprite Border values for sliced UI scaling.
