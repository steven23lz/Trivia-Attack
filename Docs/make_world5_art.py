"""Turns the World 5 (Inkwell Library) enemy made with the Blueprint Studio asset generator (Docs/generated/) into game
art, with make_world2_art.py's steps. The backdrop and Professor Blot come from the starter pack.

Run from the project root: python Docs/make_world5_art.py (needs Pillow). Writes
  Art/Characters/Enemies/Inkling/ (56x56, faces left, floats) strips and enemy_inkling_animations.json
  Docs/world5_preview.png (not imported)
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from make_world2_art import (ART, SRC, Pose, apply_palette, faded, flash, frame, key_magenta, scaled, save_character,
                             shared_palette, split_poses)

is_ink = lambda p: p[2] > p[0] + 15 and p[0] < 90 and p[1] < 100   # the deep blue-black body


def ink_centre(img):
    """The middle of the ink body (not the gold nib or the splash), so the poses line up however it moves."""
    px = img.load()
    ink = [(x, y) for y in range(img.height) for x in range(img.width) if px[x, y][3] and is_ink(px[x, y])]
    # The splash is ink too: keep the biggest column band, the body, by using the right-hand ink (it faces left).
    right = max(x for x, _ in ink)
    body = [(x, y) for x, y in ink if x > right - img.height * 0.55]
    return sum(x for x, _ in body) / len(body), sum(y for _, y in body) / len(body)


def make_inkling():
    """
    56x56 floating enemy (a little bigger than the pack's 48 px ones so its eyes and grin survive and it reads against
    the dark shelves). Poses: idle, attack (with an ink splash), hurt. Its drips float 4 px above the frame's foot.
    """
    size, scale = 56, 0.105
    poses = split_poses(key_magenta(Image.open(f"{SRC}/inkling_sheet.png")))
    palette = shared_palette(poses, 28)
    made = []
    for img in poses:
        small = scaled(apply_palette(img, palette), scale)
        made.append(Pose(small, ink_centre(small)))
    idle, attack, hurt = made
    below = idle.img.height - idle.anchor[1]   # from the body's middle down to the lowest drip
    spot = (36, round(size - 4 - below))      # body right of centre: the splash flies out to the left
    clips = [
        ("idle", [frame(size, idle, spot, dy=d) for d in (0, -1, -2, -1)], 6, True),
        # Hit on frame 2 (0-based), like the pack's enemies.
        ("attack", [frame(size, idle, spot, dx=2), frame(size, attack, spot), frame(size, attack, spot, dx=-2),
                    frame(size, attack, spot, dx=-1)], 10, False),
        ("hurt", [frame(size, hurt, spot, dx=1, img=flash(hurt.img)), frame(size, hurt, spot)], 10, False),
        ("death", [frame(size, hurt, spot, dy=d, img=faded(hurt.img, a))
                   for d, a in ((0, 1.0), (2, 0.75), (5, 0.5), (9, 0.25))], 8, False),
    ]
    print(f"Inkling spot {spot}, idle {idle.img.size}, attack {attack.img.size}")
    return save_character(f"{ART}/Characters/Enemies/Inkling", "enemy_inkling", size, clips)


def main():
    strips = make_inkling()
    library = Image.new("RGBA", (320, 180))
    for layer in ("sky", "far", "ground"):
        library.alpha_composite(Image.open(f"{ART}/Backgrounds/stage_boss_library/stage_boss_library_{layer}.png").convert("RGBA"))
    library.alpha_composite(strips[0].crop((0, 0, 56, 56)), (230 - 28, 180 - 30 - 56))
    rows = [library] + strips
    width = max(r.width for r in rows)
    preview = Image.new("RGBA", (width, sum(r.height for r in rows)), (200, 220, 255, 255))
    y = 0
    for r in rows:
        preview.alpha_composite(r, (0, y))
        y += r.height
    preview.resize((preview.width * 3, preview.height * 3), Image.NEAREST).save("Docs/world5_preview.png")
    print("wrote the Inkling and Docs/world5_preview.png")


if __name__ == "__main__":
    main()
