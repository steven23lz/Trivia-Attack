# TriviaAttack — Starter Asset Pack (v0.1)

Original pixel art made for TriviaAttack. Free to use and edit in your project.

## What's inside
| Folder | Contents | Frame size |
|---|---|---|
| Characters/Player | Quill (hero): idle 4, run 6, jump 4, attack 6, cast 6, hurt 3, death 6, victory 4, block 2 | 64x64 |
| Characters/Enemies/TypoSlime | idle 4, attack 4, hurt 2, death 4 | 48x48 |
| Characters/Enemies/GrimoireBat | fly 4, attack 4, hurt 2, death 4 | 48x48 |
| Characters/Enemies/PopQuizGhost | fly 4, attack 4, hurt 2, death 4 | 48x48 |
| Characters/Bosses/ProfessorBlot | idle 4, attack 6, cast 4, hurt 2, death 6 | 128x128 |
| PowerUps | 9 icons + sheet: heal, shield, double damage, time freeze, hint, 50/50, skip, extra life, extra time | 32x32 |
| UI | answer buttons (6 states, 9-slice), panels (9-slice), HP/time/combo bars, hearts, stars, coin, lock, 7 subject icons | various |
| VFX | hit burst, 4 frames | 32x32 |
| Backgrounds | 2 stages as parallax layers (sky / far / ground) | 320x180 |
| Tiles | tileable grass ground | 32x32 |
| Scripts | SpriteAnimator.cs — plays the strips from C# | — |

Each character folder has:
- `strips/<name>_<anim>.png` — one horizontal strip per animation (easiest to slice)
- `<name>_atlas.png` — all animations, one row each
- `<name>_animations.json` — frame counts, suggested FPS, loop flags, frame rects

`_previews/` holds 4x enlarged previews for viewing only. Don't import them.

## Unity import settings (important for crisp pixels)
Select the PNGs in the Project window and set:
- Texture Type: **Sprite (2D and UI)**
- Sprite Mode: **Multiple** (for strips/atlases/sheets), Single for single icons
- Pixels Per Unit: **64**
- Filter Mode: **Point (no filter)**
- Compression: **None**
- Pivot: **Bottom** (feet sit on the ground)

Then Sprite Editor → Slice → Grid By Cell Size → 64x64 (player), 48x48 (enemies), 128x128 (boss), 32x32 (power-ups/subjects/VFX).

For buttons and panels, open the Sprite Editor and set borders (buttons 6px, panels 8px), then use Image Type: Sliced.

Camera: Orthographic. Add a Pixel Perfect Camera (reference resolution 320x180, PPU 64) for sharp scaling.

## Facing
- Player art faces **right**.
- Enemy and boss art faces **left**, toward the player. Untick `artFacesRight` on their SpriteAnimator.

## Suggested event frames (for SpriteAnimator.eventFrame)
- Player attack: frame 3 (big slash) → apply damage
- Player cast: frame 3 (beam fires)
- Slime / Grimoire / Ghost attack: frame 2
- Boss attack: frame 3; boss cast: frame 3 (throw the "F" orb)
