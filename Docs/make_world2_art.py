"""Turns the World 2 (Science Lab) images made with the Blueprint Studio asset generator (Docs/generated/, 1360x768
pixel-art-style PNGs, characters on a flat magenta background) into game art that matches the starter pack:
point-filtered pixel art at 64 PPU with small palettes.

Per character: key out the magenta, split the sheet into its poses, reduce all poses together to one small palette,
shrink them with a coverage-weighted downscale that only uses colours found under each output pixel (no blending,
so outlines and eyes survive), then build the animation strips from the poses: idle bobs, attack winds up and
lunges, hurt flashes, death sinks and fades. The background is reduced to a palette, shrunk to 320x180 and moved so
its floor lines up with the battle ground line.

Run from the project root: python Docs/make_world2_art.py (needs Pillow). Writes
  Art/Backgrounds/stage2_lab/stage2_lab_sky.png (the whole backdrop; the stage has no far or ground layer)
  Art/Characters/Enemies/MoleculeMite/ (48x48, faces left) strips and enemy_molecule_mite_animations.json
  Art/Characters/Bosses/Erlenmayhem/ (80x80, faces left) strips and boss_erlenmayhem_animations.json
  Art/VFX/vfx_potion.png (the potion Erlenmayhem throws)
  Docs/world2_preview.png (not imported)
"""
import json
import math
import os
from PIL import Image, ImageFilter

ART = "Assets/TriviaAttack/Art"
SRC = "Docs/generated"

# Background: 1360x768 -> 320x181. The floor tiles start at source row 629 (y 148 once scaled); moving the image
# up 3 px puts the floor's top edge 35 px above the bottom, so fighters (feet at y 30) stand 5 px into the floor.
BACKGROUND_COLOURS = 48
BACKGROUND_SHIFT_UP = 3


# ---------------------------------------------------------------------------------------------- image helpers

def key_magenta(img, erode=2):
    """Magenta becomes transparent; the edge is then eroded a little to drop the pink fringe around the art."""
    img = img.convert("RGBA")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, _ = px[x, y]
            if r > 150 and b > 150 and g < 110 and abs(r - b) < 90:
                px[x, y] = (0, 0, 0, 0)
    alpha = img.getchannel("A").filter(ImageFilter.MinFilter(2 * erode + 1))
    img.putalpha(alpha)
    return img


def split_poses(img, min_width=6, merge_gap=8):
    """
    The sheet's poses, left to right: runs of opaque columns, each cropped to its bounding box. Runs closer than
    merge_gap belong to one pose (a bubble floating off it); the poses themselves are 14+ px apart.
    """
    alpha = img.getchannel("A").load()
    filled = [any(alpha[x, y] for y in range(0, img.height, 2)) for x in range(img.width)]
    spans, start = [], None
    for x, f in enumerate(filled + [False]):
        if f and start is None:
            start = x
        elif not f and start is not None:
            if spans and start - spans[-1][1] < merge_gap:
                spans[-1] = (spans[-1][0], x)
            else:
                spans.append((start, x))
            start = None
    poses = []
    for a, b in spans:
        if b - a > min_width:
            column = img.crop((a, 0, b, img.height))
            poses.append(column.crop(column.getbbox()))
    return poses


def shared_palette(images, colours):
    """One palette (as a P-mode image) from the opaque pixels of all the images."""
    pixels = [p[:3] for im in images for p in im.get_flattened_data() if p[3] >= 128]
    width = 512
    sample = Image.new("RGB", (width, math.ceil(len(pixels) / width)))
    sample.putdata(pixels + [pixels[-1]] * (sample.width * sample.height - len(pixels)))
    return sample.quantize(colors=colours, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)


def apply_palette(img, palette):
    """Maps every pixel to the palette; keeps the alpha, made fully opaque or fully clear."""
    rgb = img.convert("RGB").quantize(palette=palette, dither=Image.Dither.NONE).convert("RGBA")
    rgb.putalpha(img.getchannel("A").point(lambda a: 255 if a >= 128 else 0))
    return rgb


def downscale(img, width, height):
    """Coverage-weighted downscale that only uses colours found under each output pixel."""
    src = img.load()
    rx, ry = img.width / width, img.height / height
    out = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    dst = out.load()
    for oy in range(height):
        y0, y1 = oy * ry, (oy + 1) * ry
        for ox in range(width):
            x0, x1 = ox * rx, (ox + 1) * rx
            total = alpha = 0.0
            colour = [0.0, 0.0, 0.0]
            present = {}
            for sy in range(int(y0), min(img.height, math.ceil(y1))):
                wy = min(sy + 1, y1) - max(sy, y0)
                for sx in range(int(x0), min(img.width, math.ceil(x1))):
                    w = wy * (min(sx + 1, x1) - max(sx, x0))
                    r, g, b, a = src[sx, sy]
                    total += w
                    alpha += w * a
                    if a:
                        colour[0] += w * a * r
                        colour[1] += w * a * g
                        colour[2] += w * a * b
                        present[(r, g, b, a)] = present.get((r, g, b, a), 0) + w
            if alpha < total * 128:   # less than half covered
                continue
            mean = [c / alpha for c in colour]
            dst[ox, oy] = min(present, key=lambda p: sum((p[i] - mean[i]) ** 2 for i in range(3)))
    return out


def scaled(img, scale):
    return downscale(img, max(1, round(img.width * scale)), max(1, round(img.height * scale)))


def centroid_x(img, is_body):
    """Mean x of the pixels is_body picks (the body, so poses line up however their arms move)."""
    px = img.load()
    xs = [x for y in range(img.height) for x in range(img.width) if px[x, y][3] and is_body(px[x, y])]
    return sum(xs) / len(xs) if xs else img.width / 2


def flash(img, amount=0.6):
    """Hurt flash: every opaque pixel pulled towards white."""
    out = img.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = tuple(round(c + (255 - c) * amount) for c in (r, g, b)) + (a,)
    return out


def faded(img, alpha):
    out = img.copy()
    out.putalpha(img.getchannel("A").point(lambda a: round(a * alpha)))
    return out


# ------------------------------------------------------------------------------------------------ characters

class Pose:
    """A scaled pose and the point (body centre x, feet or body y) that lines it up in the frame."""

    def __init__(self, img, anchor):
        self.img, self.anchor = img, anchor


def frame(size, pose, spot, dx=0, dy=0, img=None):
    """A size x size frame with the pose's anchor at spot, moved by (dx, dy); anything outside is cut."""
    art = img or pose.img
    x = round(spot[0] - pose.anchor[0] + dx)
    y = round(spot[1] - pose.anchor[1] + dy)
    layer = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    layer.paste(art, (x, y), art)
    return layer


def strip(frames):
    size = frames[0].width
    out = Image.new("RGBA", (size * len(frames), size), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        out.alpha_composite(f, (i * size, 0))
    return out


def save_character(folder, name, size, clips):
    """clips: [(clip name, frames, fps, loop)]. Writes the strips and the _animations.json the game reads."""
    os.makedirs(f"{folder}/strips", exist_ok=True)
    animations = []
    for clip, frames, fps, loop in clips:
        path = f"strips/{name}_{clip}.png"
        strip(frames).save(f"{folder}/{path}")
        animations.append({"name": clip, "strip": path, "frames": len(frames), "fps": fps, "loop": loop})
    sheet = {"character": name, "frameWidth": size, "frameHeight": size, "pivot": "bottom-center (0.5, 0)",
             "pixelsPerUnit": 64, "animations": animations}
    with open(f"{folder}/{name}_animations.json", "w", encoding="utf-8") as f:
        json.dump(sheet, f, indent=2)
    return [strip(frames) for _, frames, _, _ in clips]


def make_molecule_mite():
    """48x48 floating enemy. Poses: idle, attack, hurt. Lined up on the big blue atom's centre."""
    # The blue atom sits right of centre: the attack pose swings the small atoms far out to the left.
    size, scale, spot = 48, 0.118, (27, 25)
    poses = split_poses(key_magenta(Image.open(f"{SRC}/molecule_mite_sheet.png")))
    palette = shared_palette(poses, 20)
    is_blue = lambda p: p[2] > p[0] + 60 and p[2] > p[1] + 20
    made = []
    for img in poses:
        small = scaled(apply_palette(img, palette), scale)
        px = small.load()
        blue = [(x, y) for y in range(small.height) for x in range(small.width) if px[x, y][3] and is_blue(px[x, y])]
        cx = sum(x for x, _ in blue) / len(blue)
        cy = sum(y for _, y in blue) / len(blue)
        made.append(Pose(small, (cx, cy)))
    idle, attack, hurt = made
    clips = [
        ("idle", [frame(size, idle, spot, dy=d) for d in (0, -1, -2, -1)], 6, True),
        # Hit on frame 2 (0-based), like the pack's enemies.
        ("attack", [frame(size, idle, spot, dx=2), frame(size, attack, spot), frame(size, attack, spot, dx=-2),
                    frame(size, attack, spot, dx=-1)], 10, False),
        ("hurt", [frame(size, hurt, spot, dx=1, img=flash(hurt.img)), frame(size, hurt, spot)], 10, False),
        ("death", [frame(size, hurt, spot, dy=d, img=faded(hurt.img, a))
                   for d, a in ((0, 1.0), (2, 0.75), (5, 0.5), (9, 0.25))], 8, False),
    ]
    return save_character(f"{ART}/Characters/Enemies/MoleculeMite", "enemy_molecule_mite", size, clips)


def make_erlenmayhem():
    """80x80 boss standing on the frame's bottom edge. Poses: idle, attack, cast, hurt, then the potion alone."""
    size, scale, spot = 80, 0.187, (40, 80)
    *poses, potion = split_poses(key_magenta(Image.open(f"{SRC}/erlenmayhem_sheet.png")))
    # The potion counts 20 times, or the flask's many greens take every slot and its blue turns teal.
    palette = shared_palette(poses + [potion] * 20, 32)
    is_liquid = lambda p: p[1] > 150 and p[1] > p[0] + 40 and p[1] > p[2] + 60   # the bright green inside
    made = []
    for img in poses:
        small = scaled(apply_palette(img, palette), scale)
        made.append(Pose(small, (centroid_x(small, is_liquid), small.height)))
    idle, attack, cast, hurt = made

    def breathe(pose):
        """The body above the feet sinks 1 px (a bubbling squash); the feet stay put."""
        feet = pose.img.height - 6
        out = Image.new("RGBA", pose.img.size, (0, 0, 0, 0))
        out.paste(pose.img.crop((0, feet, pose.img.width, pose.img.height)), (0, feet))
        body = pose.img.crop((0, 0, pose.img.width, feet))
        out.paste(body, (0, 1), body)
        return out

    clips = [
        ("idle", [frame(size, idle, spot), frame(size, idle, spot, img=breathe(idle))] * 2, 5, True),
        # Hit on frame 3 (0-based), like Professor Blot.
        ("attack", [frame(size, idle, spot), frame(size, idle, spot, dx=2), frame(size, attack, spot, dx=1),
                    frame(size, attack, spot, dx=-1), frame(size, attack, spot), frame(size, idle, spot)], 10, False),
        # The last frame holds the potion high; Combatant.Cast throws it from there.
        ("cast", [frame(size, idle, spot), frame(size, cast, spot, dy=1), frame(size, cast, spot),
                  frame(size, cast, spot, dy=-1)], 8, False),
        ("hurt", [frame(size, hurt, spot, dx=2, img=flash(hurt.img)), frame(size, hurt, spot, dx=1)], 10, False),
        ("death", [frame(size, hurt, spot, dy=d, img=faded(hurt.img, a))
                   for d, a in ((0, 1.0), (1, 0.85), (3, 0.7), (6, 0.5), (10, 0.3), (15, 0.15))], 7, False),
    ]
    strips = save_character(f"{ART}/Characters/Bosses/Erlenmayhem", "boss_erlenmayhem", size, clips)

    # The thrown potion, square so the VFX importer slices it as one frame.
    small = scaled(apply_palette(potion, palette), scale)
    side = max(small.size)
    orb = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    orb.paste(small, ((side - small.width) // 2, (side - small.height) // 2), small)
    orb.save(f"{ART}/VFX/vfx_potion.png")

    # Where the potion sits in the last cast frame, from the feet (pivot), in pixels: EnemyData.castOrigin.
    last = frame(size, cast, spot, dy=-1).load()
    blue = [(x, y) for y in range(size) for x in range(size)
            if last[x, y][3] and last[x, y][2] > 170 and last[x, y][2] > last[x, y][0] + 80]
    top = min(y for _, y in blue)
    blob = [(x, y) for x, y in blue if y < top + 14]
    cx = sum(x for x, _ in blob) / len(blob)
    cy = sum(y for _, y in blob) / len(blob)
    print(f"Erlenmayhem castOrigin: ({cx + 0.5 - size / 2:.0f}, {size - (cy + 0.5):.0f})")
    return strips + [orb]


def make_background():
    img = Image.open(f"{SRC}/world2_science_lab.png").convert("RGBA")
    img = apply_palette(img, shared_palette([img.resize((680, 384), Image.NEAREST)], BACKGROUND_COLOURS))
    small = downscale(img, 320, round(img.height * 320 / img.width))
    out = Image.new("RGBA", (320, 180))
    out.paste(small.crop((0, BACKGROUND_SHIFT_UP, 320, small.height)), (0, 0))
    # Repeat the last floor row into any rows left at the bottom.
    last_row = small.crop((0, small.height - 1, 320, small.height))
    for y in range(small.height - BACKGROUND_SHIFT_UP, 180):
        out.paste(last_row, (0, y))
    os.makedirs(f"{ART}/Backgrounds/stage2_lab", exist_ok=True)
    out.save(f"{ART}/Backgrounds/stage2_lab/stage2_lab_sky.png")
    return out


def main():
    background = make_background()
    mite = make_molecule_mite()
    boss = make_erlenmayhem()

    # Preview: the backdrop with each character's idle frame where battles put them, then every strip, at 3x.
    rows = [background.copy()]
    scene = rows[0]
    scene.alpha_composite(mite[0].crop((0, 0, 48, 48)), (244 - 24, 180 - 30 - 48 - 8))
    scene.alpha_composite(boss[0].crop((0, 0, 80, 80)), (150 - 40, 180 - 30 - 80))
    rows += mite + boss
    width = max(r.width for r in rows)
    preview = Image.new("RGBA", (width, sum(r.height for r in rows)), (200, 220, 255, 255))
    y = 0
    for r in rows:
        preview.alpha_composite(r, (0, y))
        y += r.height
    preview.resize((preview.width * 3, preview.height * 3), Image.NEAREST).save("Docs/world2_preview.png")
    print("wrote World 2 art and Docs/world2_preview.png")


if __name__ == "__main__":
    main()
