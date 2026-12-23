# Credits

Third-party assets and their licenses are listed here.

Third-party assets are not covered by the project's proprietary licenses
(`LICENSE` and `LICENSE-ASSETS`); they remain under the licenses listed below.
Only assets whose license permits commercial distribution as part of the game
may be added.

## Third-party assets

| Asset | Author | Source | License |
|-------|--------|--------|---------|
| `Assets/Art/Textures/Door/*.png`, `Assets/Art/Models/Door/Door_Adapted.asset`, `Door_Brass_Adapted.asset`, `Door_Glass_Adapted.asset`, `Assets/Art/Materials/Door_Painted.mat`, `Door_Glass.mat`, `Door_Brass.mat` — door skin, glass and handles for `HospitalCorridor` doors (adapted to the game style: repainted in the level's grey-teal palette, handles mirrored to both sides, meshes scaled to the 1.20 × 2.20 door panel; source `SM_Door_01` / `T_Door_01*` from *PBR - Hospital Horror Pack. Free*) | DNK_DEV | Unity Asset Store / Package Manager → My Assets (product 80117) | Unity Asset Store EULA (commercial use allowed) |
| `Assets/Art/Models/Wheelchair/Wheelchair.prefab`, `Wheelchair.fbx`, `Assets/Art/Materials/Wheelchair.mat`, `Assets/Art/Textures/Wheelchair/*.png` — wheelchair prop in the boss arena (adapted to the game style: converted to URP/Lit, tinted cool grey-blue, textures 2048 → 1024, single box collider; source `WhellChair`) | AK STUDIO ART | Unity Asset Store / Package Manager → My Assets (product 260547) | Unity Asset Store EULA (commercial use allowed) |
| `Assets/Art/Models/Syringe/Syringe.prefab`, `Syringe.fbx`, `Assets/Art/Materials/Syringe/M_*.mat`, `Assets/Art/Textures/Syringe/*.png`, `Assets/Art/Shaders/SyringeMarkedPlastic.shader` — syringes scattered on the level floor (used as-is, colliders removed from the prefab; source `Syringe_With_Water`) | David Agababyan | Unity Asset Store / Package Manager → My Assets (product 417356) | Unity Asset Store EULA (commercial use allowed) |

## Original project assets

These assets were made for the project and are covered by `LICENSE-ASSETS`.

| Asset | Author | Source | License |
|-------|--------|--------|---------|
| `Assets/Audio/SFX/*.wav`, `Assets/Audio/Ambience/*.wav` — P9 shot and reload, door creak and slam, radio static, scare screamer and boom, heartbeat, tape hiss, hospital ambience loop (procedurally synthesized, 16-bit mono PCM) | Тогги (зона B) | этот репозиторий, генератор в проекте | `LICENSE-ASSETS` |
| `Assets/Audio/Ambience/Ambient_Rain_Loop.wav`, `Assets/Audio/SFX/Sfx_Footstep_1..8.wav` — rain loop and footsteps (provided as `Rain-Sounds-15-seconds-soundtrack.m4a`, `Sound-Effects-Footsteps.m4a`; converted to 44.1 kHz WAV: rain is stereo, normalized, seamless 12.4 s loop; footsteps are 8 mono 0.46 s clips) | участник команды (файлы предоставлены владельцем проекта) | этот репозиторий | `LICENSE-ASSETS` |
| `Assets/Art/UI/*.png` — `UiWhite`, `UiPanel`, `UiCrosshair` (procedurally generated UI sprites) | Тогги (зона B) | этот репозиторий | `LICENSE-ASSETS` |
