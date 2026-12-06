"""Makes the battle-size Professor Blot. His starter-pack frames are 128x128 and he stands 97 px tall, but a fighter
has only ~60 px between the grass (y 30) and the question panel (y 91), so the strips are scaled to 80x80 (x0.625).
Plain nearest-neighbour scaling drops thin details (his pupils vanish), so each output pixel takes the colour of
the source pixels it covers: coverage-weighted average, snapped to the nearest colour actually present under it
(no new colours, no blending). Also cuts the "F" grade orb from the last cast frame as a thrown projectile.
Run from the project root: python Docs/make_battle_blot.py (needs Pillow). Writes
Art/Characters/Bosses/ProfessorBlot/battle/ (strips and _animations.json), Art/VFX/vfx_f_grade_orb.png, and
Docs/blot_battle_preview.png (not imported)."""
import glob
import json
import math
import os
from PIL import Image

SRC = "Assets/TriviaAttack/Art/Characters/Bosses/ProfessorBlot"
DST = f"{SRC}/battle"
ORB = "Assets/TriviaAttack/Art/VFX/vfx_f_grade_orb.png"
SOURCE_FRAME, FRAME = 128, 80
SCALE = FRAME / SOURCE_FRAME

# The orb in the last cast frame (128 px scale, centred at 26, 78): ring colour, fill and radius. The pencil
# overlaps it there, so it is redrawn from these rather than cut out.
ORB_RING = (160, 120, 255, 255)
ORB_FILL = (40, 30, 80, 230)
ORB_RADIUS = 14.5
ORB_BOX = 32   # source pixels square around the centre; becomes 20 px
# The art's thin "F" blurs away at 20 px, so a bold one is drawn on the scaled orb instead.
F_COLOUR = (242, 77, 80, 255)
F_GLYPH = ["####",
           "#...",
           "###.",
           "#...",
           "#..."]


def downscale(img, size):
    """Coverage-weighted downscale that only uses colours found under each output pixel."""
    src = img.load()
    ratio = img.width / size
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    dst = out.load()
    for oy in range(size):
        y0, y1 = oy * ratio, (oy + 1) * ratio
        for ox in range(size):
            x0, x1 = ox * ratio, (ox + 1) * ratio
            total = alpha = 0.0
            colour = [0.0, 0.0, 0.0]
            present = {}
            for sy in range(int(y0), math.ceil(y1)):
                wy = min(sy + 1, y1) - max(sy, y0)
                for sx in range(int(x0), math.ceil(x1)):
                    w = wy * (min(sx + 1, x1) - max(sx, x0))
                    r, g, b, a = src[sx, sy]
                    total += w
                    alpha += w * a
                    if a:
                        for i, c in enumerate((r, g, b)):
                            colour[i] += w * a * c
                        present[(r, g, b, a)] = present.get((r, g, b, a), 0) + w
            if alpha < total * 128:   # less than half covered
                continue
            mean = [c / alpha for c in colour]
            dst[ox, oy] = min(present, key=lambda p: sum((p[i] - mean[i]) ** 2 for i in range(3)))
    return out


def scale_strip(strip):
    frames = strip.width // SOURCE_FRAME
    out = Image.new("RGBA", (frames * FRAME, FRAME), (0, 0, 0, 0))
    for i in range(frames):
        frame = strip.crop((i * SOURCE_FRAME, 0, (i + 1) * SOURCE_FRAME, SOURCE_FRAME))
        out.alpha_composite(downscale(frame, FRAME), (i * FRAME, 0))
    return out


def make_orb():
    """The orb from the last cast frame (ring and fill), scaled like the strips, with a bold F."""
    orb = Image.new("RGBA", (ORB_BOX, ORB_BOX), (0, 0, 0, 0))
    opx = orb.load()
    half = ORB_BOX / 2
    for y in range(ORB_BOX):
        for x in range(ORB_BOX):
            d = math.hypot(x + 0.5 - half, y + 0.5 - half)
            if d <= ORB_RADIUS - 1.5:
                opx[x, y] = ORB_FILL
            elif d <= ORB_RADIUS + 0.5:
                opx[x, y] = ORB_RING
    small = downscale(orb, round(ORB_BOX * SCALE))
    spx = small.load()
    left = (small.width - len(F_GLYPH[0])) // 2
    top = (small.height - len(F_GLYPH)) // 2
    for y, row in enumerate(F_GLYPH):
        for x, cell in enumerate(row):
            if cell == "#":
                spx[left + x, top + y] = F_COLOUR
    return small


def main():
    os.makedirs(f"{DST}/strips", exist_ok=True)
    strips = {}
    for path in sorted(glob.glob(f"{SRC}/strips/*.png")):
        name = os.path.basename(path).replace("boss_professor_blot", "boss_professor_blot_battle")
        source = Image.open(path).convert("RGBA")
        strips[name] = scale_strip(source)
        strips[name].save(f"{DST}/strips/{name}")
    make_orb().save(ORB)

    with open(f"{SRC}/boss_professor_blot_animations.json", encoding="utf-8") as f:
        sheet = json.load(f)
    sheet["character"] = "boss_professor_blot_battle"
    sheet["frameWidth"] = sheet["frameHeight"] = FRAME
    sheet.pop("atlas", None)   # the game uses the strips
    for anim in sheet["animations"]:
        anim["strip"] = anim["strip"].replace("boss_professor_blot", "boss_professor_blot_battle")
        anim.pop("atlasRow", None)
        anim.pop("atlasRects", None)
    with open(f"{DST}/boss_professor_blot_battle_animations.json", "w", encoding="utf-8") as f:
        json.dump(sheet, f, indent=2)

    # 4x preview of every strip and the orb on a light background.
    rows = list(strips.values()) + [Image.open(ORB)]
    width, height = max(s.width for s in rows), sum(s.height for s in rows)
    preview = Image.new("RGBA", (width, height), (200, 220, 255, 255))
    y = 0
    for s in rows:
        preview.alpha_composite(s, (0, y))
        y += s.height
    preview.resize((width * 4, height * 4), Image.NEAREST).save("Docs/blot_battle_preview.png")
    print(f"wrote {len(strips)} strips to {DST} and {ORB}")


if __name__ == "__main__":
    main()
