"""Turns the World 3 (History Halls) images and the new power-up icons made with the Blueprint Studio asset
generator (Docs/generated/) into game art, with the same steps as make_world2_art.py (whose helpers it uses).

Run from the project root: python Docs/make_world3_art.py (needs Pillow). Writes
  Art/Backgrounds/stage3_museum/stage3_museum_sky.png (the whole backdrop; the stage has no far or ground layer)
  Art/Characters/Bosses/Knightmare/ (96x96, faces left) strips and boss_knightmare_animations.json
  Art/VFX/vfx_bronze_shield.png (the shield Knightmare throws)
  Art/PowerUps/powerup_<name>.png (32x32, the eight power-ups added with tiers)
  Docs/world3_preview.png (not imported)
"""
import os
import sys
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from make_world2_art import (ART, SRC, Pose, apply_palette, centroid_x, downscale, faded, flash, frame, key_magenta,
                             scaled, save_character, shared_palette, split_poses)

# Museum: 1360x768 -> 320x181. The floorboards start at source row 578 (y 136 once scaled); moving the image down
# 9 px puts the floor's top edge 35 px above the bottom like the lab, so fighters stand 5 px into the floor. The
# rows this opens at the top repeat the first row (column tops), which the UI covers anyway.
MUSEUM_SHIFT_DOWN = 9

# The icon sheet's 4x2 grid, left to right then top to bottom.
ICON_NAMES = ["mega_potion", "lucky_clover", "counter_mirror", "combo_charm",
              "answer_key", "chrono_crystal", "phoenix_feather", "starfall"]


def make_backdrop(source, destination, shift_down, colours=48):
    img = Image.open(f"{SRC}/{source}").convert("RGBA")
    img = apply_palette(img, shared_palette([img.resize((680, 384), Image.NEAREST)], colours))
    small = downscale(img, 320, round(img.height * 320 / img.width))
    out = Image.new("RGBA", (320, 180))
    out.paste(small.crop((0, 0, 320, 180 - shift_down)), (0, shift_down))
    top_row = small.crop((0, 0, 320, 1))
    for y in range(shift_down):
        out.paste(top_row, (0, y))
    os.makedirs(os.path.dirname(destination), exist_ok=True)
    out.save(destination)
    return out


def make_knightmare():
    """96x96 boss (his sword reaches far forward). Poses: idle, attack, cast, hurt, then the thrown shield alone."""
    size, scale = 96, 0.2
    *poses, shield = split_poses(key_magenta(Image.open(f"{SRC}/knightmare_sheet.png")))
    palette = shared_palette(poses + [shield] * 10, 28)
    is_armour = lambda p: abs(p[0] - p[1]) < 18 and abs(p[1] - p[2]) < 18 and 110 < p[0] < 230   # silver plates
    made = []
    for img in poses:
        small = scaled(apply_palette(img, palette), scale)
        made.append(Pose(small, (centroid_x(small, is_armour), small.height)))
    idle, attack, cast, hurt = made
    # Stand him right of centre so the sword thrust (far out to the left) stays inside the frame.
    reach_left = max(p.anchor[0] for p in made) + 4
    spot = (min(size - 28, max(40, round(reach_left))), size)

    clips = [
        ("idle", [frame(size, idle, spot, dy=d) for d in (0, 0, 1, 1)], 4, True),
        # Hit on frame 3 (0-based), like the other bosses.
        ("attack", [frame(size, idle, spot), frame(size, idle, spot, dx=2), frame(size, attack, spot, dx=1),
                    frame(size, attack, spot, dx=-1), frame(size, attack, spot), frame(size, idle, spot)], 10, False),
        ("cast", [frame(size, idle, spot), frame(size, cast, spot, dy=1), frame(size, cast, spot),
                  frame(size, cast, spot, dy=-1)], 8, False),
        ("hurt", [frame(size, hurt, spot, dx=2, img=flash(hurt.img)), frame(size, hurt, spot, dx=1)], 10, False),
        ("death", [frame(size, hurt, spot, dy=d, img=faded(hurt.img, a))
                   for d, a in ((0, 1.0), (1, 0.85), (3, 0.7), (6, 0.5), (10, 0.3), (15, 0.15))], 7, False),
    ]
    strips = save_character(f"{ART}/Characters/Bosses/Knightmare", "boss_knightmare", size, clips)

    small = scaled(apply_palette(shield, palette), scale)
    side = max(small.size)
    disc = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    disc.paste(small, ((side - small.width) // 2, (side - small.height) // 2), small)
    disc.save(f"{ART}/VFX/vfx_bronze_shield.png")

    # Where the raised shield sits in the last cast frame, from the feet (pivot): EnemyData.castOrigin.
    last = frame(size, cast, spot, dy=-1).load()
    bronze = [(x, y) for y in range(size) for x in range(size)
              if last[x, y][3] and last[x, y][0] > 150 and last[x, y][0] > last[x, y][2] + 70 and last[x, y][1] > 90]
    top = min(y for _, y in bronze)
    blob = [(x, y) for x, y in bronze if y < top + 12]
    cx = sum(x for x, _ in blob) / len(blob)
    cy = sum(y for _, y in blob) / len(blob)
    print(f"Knightmare spot {spot}, castOrigin: ({cx + 0.5 - size / 2:.0f}, {size - (cy + 0.5):.0f})")
    return strips + [disc]


def split_grid(img):
    """Pieces of a sheet laid out in rows: split into rows by empty pixel rows, then each row into poses."""
    alpha = img.getchannel("A").load()
    filled = [any(alpha[x, y] for x in range(0, img.width, 2)) for y in range(img.height)]
    rows, start = [], None
    for y, f in enumerate(filled + [False]):
        if f and start is None:
            start = y
        elif not f and start is not None:
            if y - start > 6:
                rows.append(img.crop((0, start, img.width, y)))
            start = None
    return [piece for row in rows for piece in split_poses(row, merge_gap=20)]


def make_icons():
    """32x32 power-up icons: each piece shrunk to fit 30x30, centred, with its own 16-colour palette."""
    pieces = split_grid(key_magenta(Image.open(f"{SRC}/powerup_icons_sheet.png")))
    assert len(pieces) == len(ICON_NAMES), f"expected {len(ICON_NAMES)} icons, found {len(pieces)}"
    icons = []
    for name, piece in zip(ICON_NAMES, pieces):
        fit = 30 / max(piece.size)
        small = downscale(apply_palette(piece, shared_palette([piece], 16)),
                          max(1, round(piece.width * fit)), max(1, round(piece.height * fit)))
        icon = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
        icon.paste(small, ((32 - small.width) // 2, (32 - small.height) // 2), small)
        icon.save(f"{ART}/PowerUps/powerup_{name}.png")
        icons.append(icon)
    return icons


def main():
    backdrop = make_backdrop("world3_history_halls.png", f"{ART}/Backgrounds/stage3_museum/stage3_museum_sky.png",
                             MUSEUM_SHIFT_DOWN)
    boss = make_knightmare()
    icons = make_icons()

    scene = backdrop.copy()
    scene.alpha_composite(boss[0].crop((0, 0, 96, 96)), (230 - 48, 180 - 30 - 96))
    row = Image.new("RGBA", (32 * len(icons) + 4 * len(icons), 36), (80, 80, 96, 255))
    for i, icon in enumerate(icons):
        row.alpha_composite(icon, (i * 36 + 2, 2))
    rows = [scene] + boss + [row]
    width = max(r.width for r in rows)
    preview = Image.new("RGBA", (width, sum(r.height for r in rows)), (200, 220, 255, 255))
    y = 0
    for r in rows:
        preview.alpha_composite(r, (0, y))
        y += r.height
    preview.resize((preview.width * 3, preview.height * 3), Image.NEAREST).save("Docs/world3_preview.png")
    print("wrote World 3 art, the power-up icons and Docs/world3_preview.png")


if __name__ == "__main__":
    main()
