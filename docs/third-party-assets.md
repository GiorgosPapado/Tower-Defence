# Third-party asset register

All packs are CC0 1.0 (https://creativecommons.org/publicdomain/zero/1.0/), free tier, downloaded 2026-12-20.
The licence file inside each archive was read at download time and is committed next to the files.
Sound effects and the ambient loop in `Assets/Art/Audio/` are not third-party: `Assets/Editor/AudioForge.cs`
synthesises them.
Archives are not committed. Lists below are everything taken from each archive.
All models are imported with Unity mesh LODs, and the editor assembler forces a reduced level on most of them to
stay inside the triangle budget. The source files are unchanged.

## Kenney: Tower Defense Kit 2.1

- Author: Kenney (www.kenney.nl)
- URL: https://kenney.nl/assets/tower-defense-kit (archive `kenney_tower-defense-kit.zip`, from kenney.nl)
- Archive SHA-256: `d4c887680b709218315e4e1c17ae18c160635dcdfc4199763eeba97c02c77f00`
- Folder: `Assets/ThirdParty/Kenney/TowerDefenseKit/`, licence file `License.txt`
- Files: `detail-crystal.fbx`, `detail-crystal-large.fbx`
- Modifications: material replaced in the editor (glowing mineral).

## Quaternius: Sci-Fi Essentials Kit [Standard]

- Author: Quaternius (quaternius.com)
- URL: https://quaternius.itch.io/sci-fi-essentials-kit (his itch.io page; file served by itch.io storage)
- Archive SHA-256: `a08346d538aa39fbea9fa492e03620d1860fc6214eedd62a4f5db373ac6fca01`
- Folder: `Assets/ThirdParty/Quaternius/SciFiEssentialsKit/`, licence file `License_Standard.txt`
- Models (from `FBX (Unity)/`): `Enemy_EyeDrone`, `Enemy_QuadShell`, `Enemy_Trilobite`, `Gun_Rifle`, `Gun_Sniper`,
  `Prop_Barrel1`, `Prop_Crate`, `Prop_Crate_Large`, `Prop_SatelliteDish`, `Prop_Mine`
- Textures (from `Textures/`): `T_Enemies_{BaseColor,Emissive,Normal}`, `T_Enemies_Large_{BaseColor,Emissive,Normal}`,
  `T_Guns_Batch1_{BaseColor,Emissive}`, `T_Guns_Batch2_{BaseColor,Emissive}`, `T_Props_Crates_BaseColor`,
  `T_Props_Batch1_BaseColor`, `T_Props_Batch2_BaseColor`, `T_Trim_01_BaseColor`, `T_Trim_02_BaseColor`, `T_Trim_03_Dark`
- Modifications: textures larger than the target were downscaled (enemy base colour 1024 px, all others 512 px);
  palette tints and emission set in Unity materials; loop flags set on idle, walk and run clips.

## Quaternius: Stylized Nature MegaKit [Standard]

- Author: Quaternius (quaternius.com)
- URL: https://quaternius.itch.io/stylized-nature-megakit (his itch.io page; file served by itch.io storage)
- Archive SHA-256: `298f6732b872e4cf7b30e6e7abf9641c7f6dc6b326df37ac089533ed7e3d58c9`
- Folder: `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/`, licence file `License_Standard.txt`
- Models (from `FBX (Unity)/`): `DeadTree_1`, `DeadTree_2`, `DeadTree_3`, `Pine_1`, `Pine_3`, `Rock_Medium_1`,
  `Rock_Medium_2`, `Rock_Medium_3`, `Pebble_Round_1`, `Pebble_Round_3`, `Grass_Wispy_Short`, `Grass_Wispy_Tall`
- Textures (from `Textures/`): `Bark_DeadTree`, `Bark_NormalTree`, `Leaf_Pine_C`, `Rocks_Diffuse`,
  `PathRocks_Diffuse`, `Grass`
- Modifications: textures downscaled to at most 512 px; darker tints set in Unity materials.
