"""Turns the Grade Reaper sheet (Blueprint Studio asset generator, Docs/generated/grade_reaper_sheet.png) into game
art, with make_world2_art.py's steps. He is Boss Rush's secret last boss: no Adventure stage uses him.

Run from the project root: python Docs/make_grade_reaper.py (needs Pillow). Writes
  Art/Characters/Bosses/GradeReaper/ (96x96, faces left, floats) strips and boss_grade_reaper_animations.json
  Art/VFX/vfx_red_crescent.png (the crescent of red ink he throws)
  Art/Backgrounds/reaper_lair/reaper_lair_sky.png (his Boss Rush arena from reaper_lair.png, a haunted exam hall at
    midnight; its front ledge is already 35 px above the bottom, where fighters stand, so it isn't moved)
  Docs/grade_reaper_preview.png (not imported)
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from make_world2_art import (ART, SRC, Pose, apply_palette, centroid_x, faded, flash, frame, key_magenta, scaled,
                             save_character, shared_palette, split_poses)
from make_world3_art import make_backdrop
from make_world4_art import split_touching

is_robe = lambda p: p[2] > p[1] + 30 and p[0] > p[1] + 10 and p[2] > 70   # the purple robe
is_red = lambda p: p[0] > 170 and p[1] < 90 and p[2] < 100                # red ink


def make_grade_reaper():
    """96x96 floating boss (his scythe swing reaches far forward). Poses: idle, attack, cast, hurt, then the crescent."""
    size, scale = 96, 0.17
    columns = split_poses(key_magenta(Image.open(f"{SRC}/grade_reaper_sheet.png")))
    # The first three poses overlap (the scythe swings across), so they come out of the sheet as one column.
    idle_img, attack_img, cast_img = split_touching(columns[0], 3)
    hurt_img, crescent_img = columns[1], columns[2]
    palette = shared_palette([idle_img, attack_img, cast_img, hurt_img] + [crescent_img] * 4, 32)
    made = []
    for img in (idle_img, attack_img, cast_img, hurt_img):
        small = scaled(apply_palette(img, palette), scale)
        made.append(Pose(small, (centroid_x(small, is_robe), small.height)))
    idle, attack, cast, hurt = made
    reach_left = max(p.anchor[0] for p in made) + 4
    spot = (min(size - 26, max(48, round(reach_left))), size)

    def drift(pose, dy):
        return frame(size, pose, spot, dy=dy)

    clips = [
        ("idle", [drift(idle, d) for d in (0, -1, -2, -1)], 5, True),
        # Hit on frame 3 (0-based), like the other bosses.
        ("attack", [drift(idle, 0), frame(size, idle, spot, dx=3), frame(size, attack, spot, dx=1),
                    frame(size, attack, spot, dx=-2), frame(size, attack, spot), drift(idle, 0)], 10, False),
        # The last frame holds the crescent in front of him; Combatant.Cast throws it from there.
        ("cast", [drift(idle, 0), drift(cast, 1), drift(cast, 0), drift(cast, -1)], 8, False),
        ("hurt", [frame(size, hurt, spot, dx=2, img=flash(hurt.img)), frame(size, hurt, spot, dx=1)], 10, False),
        ("death", [frame(size, hurt, spot, dy=d, img=faded(hurt.img, a))
                   for d, a in ((0, 1.0), (1, 0.85), (3, 0.7), (6, 0.5), (10, 0.3), (15, 0.15))], 7, False),
    ]
    strips = save_character(f"{ART}/Characters/Bosses/GradeReaper", "boss_grade_reaper", size, clips)

    crescent = scaled(apply_palette(crescent_img, palette), 24 / crescent_img.height)
    side = max(crescent.size)
    vfx = Image.new("RGBA", (side, side), (0, 0, 0, 0))   # square, so the VFX importer slices it as one frame
    vfx.paste(crescent, ((side - crescent.width) // 2, (side - crescent.height) // 2), crescent)
    vfx.save(f"{ART}/VFX/vfx_red_crescent.png")

    # The crescent in the last cast frame (red, below the scythe's blade at the top), from the feet: castOrigin.
    last = frame(size, cast, spot, dy=-1).load()
    top = min(y for y in range(size) for x in range(size) if last[x, y][3])
    red = [(x, y) for y in range(top + 18, size) for x in range(spot[0]) if last[x, y][3] and is_red(last[x, y])]
    cx = sum(x for x, _ in red) / len(red)
    cy = sum(y for _, y in red) / len(red)
    print(f"Grade Reaper spot {spot}, idle {idle.img.size}, castOrigin: ({cx + 0.5 - size / 2:.0f}, {size - (cy + 0.5):.0f})")
    return strips + [vfx]


def main():
    lair = make_backdrop("reaper_lair.png", f"{ART}/Backgrounds/reaper_lair/reaper_lair_sky.png", 0)
    strips = make_grade_reaper()
    scene = lair.copy()
    scene.alpha_composite(strips[0].crop((0, 0, 96, 96)), (230 - 48, 180 - 30 - 96))
    strips = [scene] + strips
    width = max(s.width for s in strips)
    preview = Image.new("RGBA", (width, sum(s.height for s in strips)), (200, 220, 255, 255))
    y = 0
    for s in strips:
        preview.alpha_composite(s, (0, y))
        y += s.height
    preview.resize((preview.width * 3, preview.height * 3), Image.NEAREST).save("Docs/grade_reaper_preview.png")
    print("wrote the Grade Reaper and Docs/grade_reaper_preview.png")


if __name__ == "__main__":
    main()
