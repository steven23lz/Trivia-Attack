"""Draws the enemy gimmicks' animations (GimmickEffects) as pixel-art strips in the starter pack's style:
flat colours, the pack's dark plum outline, one shade and one highlight per colour.

    python Docs/make_gimmick_art.py [--preview <folder>]

Writes to Assets/TriviaAttack/Art/VFX:
  vfx_ghost_fog_6f.png        6 frames of 146x18: the Pop-Quiz Ghost's sheet over the answer it hides (loops)
  vfx_ghost_fog_clear_5f.png  5 frames of 146x18: the sheet blowing away when the answer comes back
  vfx_ink_splat_8f.png        8 frames of 96x28: the Inkling's blot (3 splat, 2 wobble, 3 shrink away)
  vfx_speed_clock.png         4 frames of 12x12: the Grimoire Bat's winged clock by the timer (loops)
  vfx_regen.png               6 frames of 32x32: bubbles and plus signs rising over the regrowing Red Slime

A name ending in _<N>f tells ArtImportPostprocessor to cut N frames that aren't square. Needs Pillow. Random
shapes use fixed seeds, so the output is the same every run.
"""
import math
import os
import random
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
VFX = os.path.join(ROOT, "Assets", "TriviaAttack", "Art", "VFX")

# The pack's palette (sampled from the Pop-Quiz Ghost, the Inkling and the UI).
OUTLINE = (24, 20, 37, 255)
GHOST = (230, 236, 255, 255)
GHOST_SHADE = (170, 180, 220, 255)
GHOST_MIST = (205, 212, 245, 255)
QUESTION_ORANGE = (255, 120, 60, 255)
INK_DARK = (8, 14, 40, 255)
INK = (14, 26, 74, 255)
INK_SHADE = (31, 62, 163, 255)
INK_SHINE = (201, 219, 215, 255)
GOLD = (253, 222, 36, 255)
GOLD_SHADE = (188, 143, 48, 255)
FACE = (250, 243, 222, 255)
WING = (126, 70, 180, 255)
WING_SHADE = (84, 44, 128, 255)
GREEN = (120, 226, 120, 255)
GREEN_SHADE = (52, 150, 82, 255)
SLIME = (236, 110, 110, 255)
SLIME_SHINE = (255, 196, 190, 255)
CLEAR = (0, 0, 0, 0)


def strip(frames):
    """Frames side by side in one row."""
    width, height = frames[0].size
    out = Image.new("RGBA", (width * len(frames), height), CLEAR)
    for i, frame in enumerate(frames):
        out.paste(frame, (i * width, 0))
    return out


def outline(image, colour=OUTLINE):
    """A 1 px outline around every opaque pixel (4-neighbour), drawn under it."""
    w, h = image.size
    src = image.load()
    out = image.copy()
    dst = out.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3]:
                    dst[x, y] = colour
                    break
    return out


def disc(px, w, h, cx, cy, r, colour):
    for y in range(max(0, int(cy - r - 1)), min(h, int(cy + r + 2))):
        for x in range(max(0, int(cx - r - 1)), min(w, int(cx + r + 2))):
            if (x - cx) ** 2 + (y - cy) ** 2 <= r * r:
                px[x, y] = colour


# --- Pop-Quiz Ghost: a ghost sheet draped over the answer ---------------------------------------------------------

FOG_W, FOG_H = 146, 18


def ghost_sheet(phase, blink=False):
    """The sheet: rounded top, a scalloped hem that ripples with phase, mist swirls, and a peeking ghost face."""
    img = Image.new("RGBA", (FOG_W, FOG_H), CLEAR)
    px = img.load()
    inner_w, inner_h = FOG_W - 2, FOG_H - 2   # leave room for the outline
    for x in range(inner_w):
        # The hem: 3 px scallops, like the Pop-Quiz Ghost's tail, drifting sideways.
        wave = 1.0 + math.sin((x + phase * 3) * 2 * math.pi / 12) * 1.2
        bottom = inner_h - 1 - max(0, round(wave))
        for y in range(inner_h):
            # Rounded top corners (radius 3).
            corner = min(x, inner_w - 1 - x)
            if corner < 3 and y < 3 - corner:
                continue
            if y > bottom:
                continue
            colour = GHOST
            if y >= bottom - 1:
                colour = GHOST_SHADE   # the hem's shadow
            elif x >= inner_w - 3:
                colour = GHOST_SHADE   # the right side, shaded like the ghost's body
            px[x + 1, y + 1] = colour

    # Mist swirls drifting right: short soft streaks.
    rng = random.Random(7)
    for i in range(9):
        base_x = rng.randrange(0, FOG_W)
        y = rng.randrange(4, FOG_H - 6)
        length = rng.randrange(6, 14)
        x0 = (base_x + phase * 4) % (FOG_W + 20) - 10
        for dx in range(length):
            x = int(x0 + dx)
            yy = y + (1 if dx > length // 2 else 0)
            if 3 <= x < FOG_W - 4 and px[x, yy][3] and px[x, yy] == GHOST:
                px[x, yy] = GHOST_MIST

    # The face in the middle: two eyes and a little "o", like the Pop-Quiz Ghost's own.
    cx, cy = FOG_W // 2, FOG_H // 2 - 1
    bob = (0, 0, -1, -1, 0, 0)[phase % 6]
    for ex in (cx - 6, cx + 4):   # 2 px wide eyes, 3 tall (1 when blinking)
        for ey in ((cy + 1,) if blink else (cy - 1, cy, cy + 1)):
            px[ex, ey + bob] = OUTLINE
            px[ex + 1, ey + bob] = OUTLINE
    for (mx, my) in ((cx - 1, cy + 3), (cx, cy + 3), (cx - 1, cy + 4), (cx, cy + 4)):   # the little "o"
        px[mx, my + bob] = OUTLINE

    # Orange question marks floating up at the sides, the Pop-Quiz Ghost's own colour.
    mark = ["XX.", "..X", ".X.", "...", ".X."]
    for i, mx in enumerate((22, FOG_W - 26)):
        my = 5 + ((phase + i * 3) % 6 >= 3)
        for ry, row in enumerate(mark):
            for rx, c in enumerate(row):
                if c == "X":
                    px[mx + rx, my + ry - 1] = QUESTION_ORANGE
    return outline(img)


def ghost_fog():
    return [ghost_sheet(i, blink=(i == 4)) for i in range(6)]


def ghost_fog_clear():
    """
    Poof: the sheet bursts into a row of round puffs (the pack's cloud shape), which rise, shrink and thin into
    sparkles as the answer underneath comes back.
    """
    frames = []
    rng = random.Random(11)
    puffs = [(x, rng.uniform(-1.5, 1.5), rng.uniform(0.85, 1.15)) for x in range(8, FOG_W - 4, 13)]
    for k, (radius, rise) in enumerate(((7.5, 0), (6.5, 2), (5, 4), (3, 6), (0, 7))):
        img = Image.new("RGBA", (FOG_W, FOG_H), CLEAR)
        px = img.load()
        cy = FOG_H / 2
        for (x, wobble, scale) in puffs:
            r = radius * scale
            if r >= 1:
                disc(px, FOG_W, FOG_H, x, cy - rise + wobble, r, GHOST if k < 2 else GHOST_MIST)
                if r >= 3:   # a shaded underside, like the ghost's hem
                    disc(px, FOG_W, FOG_H, x + 1, cy - rise + wobble + r * 0.45, r * 0.55, GHOST_SHADE)
                    disc(px, FOG_W, FOG_H, x, cy - rise + wobble - r * 0.15, r * 0.75, GHOST if k < 2 else GHOST_MIST)
        frame = outline(img) if radius >= 3 else img
        px = frame.load()
        for _ in range((0, 6, 10, 14, 12)[k]):   # sparkles where it was
            sx, sy = rng.randrange(3, FOG_W - 3), rng.randrange(2, FOG_H - 2)
            if not px[sx, sy][3]:
                px[sx, sy] = (255, 255, 255, 255)
        frames.append(frame)
    return frames


# --- Inkling: an ink blot over the question ---------------------------------------------------------------------

INK_W, INK_H = 96, 28


def blob(size, seed, drips=0, drip_length=0, spray=0):
    """
    An ink splash of the given size (0..1): a cluster of round lumps (wide, to cover a line of the question), pointed
    spikes and flying drops, and drips running off the bottom. Shaded like the Inkling: a darker underside, a blue
    sheen along the top and a pale shine.
    """
    img = Image.new("RGBA", (INK_W, INK_H), CLEAR)
    px = img.load()
    rng = random.Random(seed)
    cx, cy = INK_W / 2, INK_H / 2 - 1
    lumps = [(0, 0, 10.5), (-13, 1, 8.5), (13, -1, 8.5), (-25, 2, 6), (24, 1, 6.5), (-34, 3, 3.5), (33, 2, 4)]
    lumps = [(cx + dx * size + rng.uniform(-1, 1), cy + dy * size, r * size * rng.uniform(0.92, 1.08))
             for (dx, dy, r) in lumps]
    for (lx, ly, r) in lumps:
        disc(px, INK_W, INK_H, lx, ly, r, INK)
    # Spikes: tapering rays out of the main lumps, with a drop beyond some of them.
    for _ in range(spray):
        lx, ly, r = rng.choice(lumps[:5])
        a = rng.choice((rng.uniform(-2.9, -0.25), rng.uniform(0.25, 2.9)))   # up or down, not along the line
        length = r + rng.uniform(2, 5) * size + 1
        for t in range(int(length)):
            w = max(0.5, 1.6 * (1 - t / length))
            disc(px, INK_W, INK_H, lx + math.cos(a) * t, ly + math.sin(a) * t * 0.8, w, INK)
        if rng.random() < 0.6:
            d = length + rng.uniform(2, 4)
            disc(px, INK_W, INK_H, lx + math.cos(a) * d, ly + math.sin(a) * d * 0.8, rng.choice((0.8, 1.2)), INK)
    # Drips running down from the underside.
    drip_rng = random.Random(seed + 100)
    for _ in range(drips):
        lx, ly, r = drip_rng.choice(lumps[:5])
        x = int(lx + drip_rng.uniform(-0.5, 0.5) * r)
        top = int(ly + r * 0.8)
        bottom = min(INK_H - 3, top + drip_length + drip_rng.randrange(0, 2))
        for y in range(top, bottom - 1):   # a 1 px run...
            px[x, y] = INK
        px[x, bottom - 1] = INK
        px[x + 1, bottom] = px[x, bottom] = INK   # ...ending in a small drop
    # Shading.
    w, h = INK_W, INK_H
    shaded = img.copy().load()
    for y in range(h):
        for x in range(w):
            if px[x, y] != INK:
                continue
            below = y + 2 >= h or not px[x, y + 2][3]
            above = y - 2 < 0 or not px[x, y - 2][3]
            if below:
                shaded[x, y] = INK_DARK                       # the underside
            elif above and (x + y) % 3 != 0:
                shaded[x, y] = INK_SHADE                      # the sheen along the top
    out = Image.new("RGBA", (w, h), CLEAR)
    out_px = out.load()
    for y in range(h):
        for x in range(w):
            out_px[x, y] = shaded[x, y]
    if size > 0.5:   # the shine on the biggest lump
        sx, sy = int(lumps[0][0] - lumps[0][2] * 0.45), int(lumps[0][1] - lumps[0][2] * 0.5)
        for (ox, oy) in ((0, 0), (1, 0), (0, 1), (3, -1)):
            out_px[sx + ox, sy + oy] = INK_SHINE
    return outline(out, INK_DARK)


def ink_splat():
    frames = [
        blob(0.35, 3, spray=3),                       # it lands
        blob(0.8, 3, spray=8),                        # and splashes out
        blob(1.0, 3, spray=7, drips=2, drip_length=2),
        blob(1.0, 4, spray=6, drips=3, drip_length=3),   # wobbling while it covers the question
        blob(0.97, 5, spray=6, drips=3, drip_length=4),
    ]
    # Then it shrinks away as it slides down the panel (GimmickEffects fades it too).
    for k, size in enumerate((0.8, 0.58, 0.35)):
        frame = blob(size, 6 + k, spray=2 - k if k < 2 else 0)
        shifted = Image.new("RGBA", frame.size, CLEAR)
        shifted.paste(frame, (0, 1 + k * 2))
        frames.append(shifted)
    return frames


# --- Grimoire Bat: a winged clock -------------------------------------------------------------------------------

CLOCK = 12


def winged_clock(wing):
    """A gold alarm clock with the Grimoire Bat's purple wings; wing 0..3 = up, middle, down, middle."""
    img = Image.new("RGBA", (CLOCK, CLOCK), CLEAR)
    px = img.load()
    # Wings first, so the clock sits over them.
    shapes = {
        0: [(0, 2), (1, 2), (1, 3), (2, 3), (2, 4), (1, 4)],   # raised
        1: [(0, 5), (1, 5), (1, 4), (2, 4), (2, 5), (0, 6)],   # level
        2: [(0, 8), (1, 8), (1, 7), (2, 7), (2, 6), (1, 6)],   # lowered
    }[(0, 1, 2, 1)[wing]]
    for (x, y) in shapes:
        px[x, y] = WING
        px[CLOCK - 1 - x, y] = WING
    for (x, y) in shapes[-2:]:
        px[x, y] = WING_SHADE
        px[CLOCK - 1 - x, y] = WING_SHADE
    # The clock: a gold ring round a cream face, with two bells on top.
    cx, cy = 5.5, 6.0
    for y in range(CLOCK):
        for x in range(CLOCK):
            d = (x - cx) ** 2 + (y - cy) ** 2
            if d <= 3.2 ** 2:
                px[x, y] = FACE if d <= 2.0 ** 2 else (GOLD if x + y < 12 else GOLD_SHADE)
    px[4, 2] = GOLD
    px[7, 2] = GOLD
    # The hands, spinning a quarter turn each frame: it reads fast.
    px[5, 6] = OUTLINE
    hand = ((5, 4), (7, 6), (5, 7), (3, 6))[wing]
    px[hand] = OUTLINE
    px[6, 5] = OUTLINE if wing % 2 == 0 else FACE
    return outline(img)


def speed_clock():
    return [winged_clock(i) for i in range(4)]


# --- Red Slime: regrowing -----------------------------------------------------------------------------------------

REGEN = 32


def plus(px, cx, cy, arm, colour, shade):
    """A plus sign with arms of the given length, a white heart and a shaded lower edge."""
    for d in range(-arm, arm + 1):
        for t in (0, 1):   # 2 px thick
            px[cx + d, cy + t] = colour
            px[cx + t, cy + d] = colour
    px[cx, cy] = px[cx + 1, cy] = px[cx, cy + 1] = px[cx + 1, cy + 1] = (255, 255, 255, 255)
    px[cx + arm, cy + 1] = shade
    px[cx + 1, cy + arm] = shade


def regen():
    """
    Green plus signs (healing, as on the potions) float up out of the Red Slime with small slime bubbles: it knits
    itself back together. Each plus pops in big, then shrinks as it rises.
    """
    frames = []
    pluses = [(9, 0), (20, 1), (14, 2), (23, 3)]   # x, the frame it appears on
    bubbles = [(6, 0), (26, 1), (17, 2), (11, 3), (22, 4)]
    for f in range(6):
        img = Image.new("RGBA", (REGEN, REGEN), CLEAR)
        px = img.load()
        for (bx, start) in bubbles:
            age = f - start
            if 0 <= age <= 2:
                y = 27 - age * 5
                r = (1.5, 2.2, 1.6)[age]
                disc(px, REGEN, REGEN, bx, y, r, SLIME)
                px[int(bx), int(y - r + 1)] = SLIME_SHINE
        for (cx, start) in pluses:
            age = f - start
            if 0 <= age <= 2:
                plus(px, cx, 21 - age * 7, (3, 2, 1)[age], GREEN, GREEN_SHADE)
        frames.append(outline(img))
    return frames


def save(frames, name):
    path = os.path.join(VFX, name)
    strip(frames).save(path)
    print(f"{name}: {len(frames)} x {frames[0].size[0]}x{frames[0].size[1]}")
    return path


def preview(paths, folder):
    """Every strip at 4x on the battle's sky blue, for checking by eye."""
    images = [Image.open(p) for p in paths]
    scale = 4
    width = max(i.width for i in images) * scale
    height = sum(i.height * scale + 12 for i in images)
    out = Image.new("RGBA", (min(width, 2400), height), (92, 148, 206, 255))
    y = 0
    for image in images:
        big = image.resize((image.width * scale, image.height * scale), Image.NEAREST)
        out.alpha_composite(big.crop((0, 0, min(big.width, out.width), big.height)), (0, y))
        y += big.height + 12
    out.save(os.path.join(folder, "gimmick_art_preview.png"))


def main():
    paths = [
        save(ghost_fog(), "vfx_ghost_fog_6f.png"),
        save(ghost_fog_clear(), "vfx_ghost_fog_clear_5f.png"),
        save(ink_splat(), "vfx_ink_splat_8f.png"),
        save(speed_clock(), "vfx_speed_clock.png"),
        save(regen(), "vfx_regen.png"),
    ]
    if "--preview" in sys.argv:
        preview(paths, sys.argv[sys.argv.index("--preview") + 1])


if __name__ == "__main__":
    main()
