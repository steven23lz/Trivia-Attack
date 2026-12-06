"""Turns two generated images (Blueprint Studio asset generator, Docs/generated/) into game art, with make_world2_art.py's
steps:
  title_school.png      -> Art/Backgrounds/title_school/title_school_sky.png (the main menu's backdrop: a sunny
                           school campus; the grass is moved up 8 px so its top is 34 px above the bottom, where Quill
                           stands on the menu)
  mentor_owl_sheet.png  -> Art/UI/Tutorial/owl_{talk,point,cheer}.png (64x64 portraits of Ma'am Tala, the owl teacher
                           who guides the tutorial; three poses facing right, one shared palette, bottom-aligned)
  Docs/menu_art_preview.png (not imported)
It also draws Art/UI/Tutorial/highlight_frame.png (16x16, the glowing outline the tutorial puts around what it
explains; 9-sliced 5 px by ArtImportPostprocessor, with a clear middle).

Run from the project root: python Docs/make_menu_art.py (needs Pillow)
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from make_world2_art import ART, SRC, apply_palette, downscale, key_magenta, shared_palette, split_poses

TITLE_SHIFT_UP = 8   # the grass top is at y 154 once scaled to 320 wide; Quill's feet are at y 150
OWL_POSES = ["talk", "point", "cheer"]
OWL_SIZE = 64


def make_title():
    img = Image.open(f"{SRC}/title_school.png").convert("RGBA")
    img = apply_palette(img, shared_palette([img.resize((680, 384), Image.NEAREST)], 48))
    small = downscale(img, 320, round(img.height * 320 / img.width))   # 320x181
    out = Image.new("RGBA", (320, 180))
    out.paste(small.crop((0, TITLE_SHIFT_UP, 320, small.height)), (0, 0))
    # Fill the rows left at the bottom with more of the soil band (rows 166+ are all soil).
    filled = small.height - TITLE_SHIFT_UP
    out.paste(small.crop((0, 166, 320, 166 + 180 - filled)), (0, filled))
    destination = f"{ART}/Backgrounds/title_school/title_school_sky.png"
    os.makedirs(os.path.dirname(destination), exist_ok=True)
    out.save(destination)
    return out


def make_owl():
    poses = split_poses(key_magenta(Image.open(f"{SRC}/mentor_owl_sheet.png")))
    assert len(poses) == len(OWL_POSES), f"expected {len(OWL_POSES)} owl poses, found {len(poses)}"
    palette = shared_palette(poses, 32)
    # One scale for all three, so the owl doesn't change size between poses.
    fit = (OWL_SIZE - 2) / max(max(p.size) for p in poses)
    portraits = []
    os.makedirs(f"{ART}/UI/Tutorial", exist_ok=True)
    for name, pose in zip(OWL_POSES, poses):
        small = downscale(apply_palette(pose, palette), round(pose.width * fit), round(pose.height * fit))
        portrait = Image.new("RGBA", (OWL_SIZE, OWL_SIZE), (0, 0, 0, 0))
        portrait.paste(small, ((OWL_SIZE - small.width) // 2, OWL_SIZE - small.height), small)
        portrait.save(f"{ART}/UI/Tutorial/owl_{name}.png")
        portraits.append(portrait)
    return portraits


def make_highlight_frame():
    """A rounded outline: dark, then 2 px of bright yellow, then dark again, so it shows on light and dark UI alike."""
    size = 16
    frame = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    px = frame.load()
    dark, gold, light = (40, 24, 8, 255), (255, 214, 64, 255), (255, 246, 190, 255)
    for y in range(size):
        for x in range(size):
            ring = min(x, y, size - 1 - x, size - 1 - y)   # 0 at the edge
            corner = min(x, size - 1 - x) + min(y, size - 1 - y) < 2   # cut the corners round
            if corner:
                continue
            if ring == 0 or ring == 3:
                px[x, y] = dark
            elif ring == 1:
                px[x, y] = light
            elif ring == 2:
                px[x, y] = gold
    os.makedirs(f"{ART}/UI/Tutorial", exist_ok=True)
    frame.save(f"{ART}/UI/Tutorial/highlight_frame.png")
    return frame


def main():
    title = make_title()
    make_highlight_frame()
    owls = make_owl()
    preview = Image.new("RGBA", (320, 180 + OWL_SIZE), (200, 220, 255, 255))
    preview.alpha_composite(title, (0, 0))
    for i, owl in enumerate(owls):
        preview.alpha_composite(owl, (i * (OWL_SIZE + 8), 180))
    preview.resize((preview.width * 3, preview.height * 3), Image.NEAREST).save("Docs/menu_art_preview.png")
    print("wrote the title backdrop, the owl portraits and Docs/menu_art_preview.png")


if __name__ == "__main__":
    main()
