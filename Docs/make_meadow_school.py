"""Draws World 1's backdrop, the Meadow School, as one 320x180 pixel-art layer (no far or ground layer).

The pack's meadow (stage1_meadow sky/far/ground) was three flat layers that looked plain next to the generated
title campus. This one is drawn here, by code, so it costs no generator credits: a morning sky with soft clouds,
blue mountains, a tree line, the meadow with a little schoolhouse (bell tower, Philippine flag on its pole), a big
acacia on the left, a low wooden fence, and the grass the fighters stand on.

Layout rules shared with the other worlds' backdrops:
- the grass top is 35 px above the bottom (row 145), where the fighters' feet land;
- in battle the question panel hides everything above row ~88 and the HUD everything below row ~155, so the
  story is told between those rows, with a calm middle (x 150-215) between Quill and the enemy;
- the power-up slots cover x 5-110 between rows ~104-142, so the tree's trunk can hide behind them.

Usage:  python Docs/make_meadow_school.py [--preview out.png]
Writes Assets/TriviaAttack/Art/Backgrounds/stage1_school/stage1_school_sky.png.
"""
import math
import os
import random
import sys

from PIL import Image

W, H = 320, 180
GRASS_TOP = 145          # 35 px above the bottom, like the lab and the museum
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "TriviaAttack", "Art", "Backgrounds", "stage1_school", "stage1_school_sky.png")

# Palette: bright and friendly, close to the title campus.
SKY = [(74, 150, 230), (88, 162, 236), (104, 174, 240), (122, 186, 243), (142, 199, 246), (164, 212, 248),
       (186, 224, 250)]
CLOUD = (255, 255, 255)
CLOUD_SHADE = (214, 230, 246)
CLOUD_DEEP = (184, 208, 236)
MOUNT_FAR = (150, 176, 222)
MOUNT_FAR_LIT = (172, 196, 232)
MOUNT_NEAR = (104, 140, 196)
MOUNT_NEAR_LIT = (126, 160, 210)
TREES_DARK = (46, 112, 74)
TREES = (62, 136, 82)
TREES_LIT = (86, 162, 92)
FIELD_FAR = (128, 192, 96)
FIELD = (112, 182, 84)
FIELD_DARK = (96, 166, 74)
GRASS = (98, 186, 64)
GRASS_LIT = (138, 214, 84)
GRASS_DARK = (64, 146, 52)
SOIL = (122, 78, 52)
SOIL_DARK = (96, 58, 40)
SOIL_LIT = (146, 98, 66)
OUTLINE = (58, 40, 42)
WALL = (244, 230, 196)
WALL_SHADE = (220, 202, 166)
ROOF = (178, 70, 56)
ROOF_DARK = (140, 50, 44)
ROOF_LIT = (204, 96, 72)
WINDOW = (110, 168, 212)
WINDOW_LIT = (176, 216, 240)
DOOR = (60, 120, 88)
TRIM = (152, 104, 70)
WOOD = (150, 102, 64)
WOOD_DARK = (110, 72, 46)
WOOD_LIT = (182, 132, 86)
POLE = (214, 214, 220)
FLAG_BLUE = (40, 70, 170)
FLAG_RED = (200, 40, 50)
FLAG_WHITE = (250, 250, 250)
SUN_YELLOW = (250, 210, 60)
BARK = (104, 72, 50)
BARK_DARK = (78, 52, 38)
LEAF_DARK = (40, 104, 56)
LEAF = (60, 140, 66)
LEAF_LIT = (96, 176, 80)
LEAF_TOP = (136, 200, 98)
PATH = (214, 184, 132)
PATH_DARK = (190, 158, 108)
FLOWERS = [(250, 120, 150), (255, 220, 90), (255, 255, 255), (250, 160, 70), (196, 130, 230)]

img = Image.new("RGB", (W, H))
px = img.load()
rng = random.Random(1)   # fixed seed: the same picture every run


def put(x, y, c):
    if 0 <= x < W and 0 <= y < H:
        px[x, y] = c


def rect(x0, y0, x1, y1, c):
    """Fills x0..x1, y0..y1 (inclusive)."""
    for y in range(max(0, y0), min(H, y1 + 1)):
        for x in range(max(0, x0), min(W, x1 + 1)):
            px[x, y] = c


def disc(cx, cy, r, c, test=None):
    for y in range(int(cy - r) - 1, int(cy + r) + 2):
        for x in range(int(cx - r) - 1, int(cx + r) + 2):
            if (x - cx) ** 2 + (y - cy) ** 2 <= r * r and (test is None or test(x, y)):
                put(x, y, c)


def smooth_noise(n, seed, octaves):
    """A 1-D ridge line: a few sine waves with random phases, values about -1..1."""
    r = random.Random(seed)
    waves = [(r.uniform(0.6, 1.4) * f, r.uniform(0, math.tau), 1.0 / (i + 1)) for i, f in enumerate(octaves)]
    total = sum(a for _, _, a in waves)
    return [sum(a * math.sin(x * f + p) for f, p, a in waves) / total for x in range(n)]


# --- sky: a smooth gradient quantised to 14 shades, with a checker row where two shades meet ---
SKY_BOTTOM = 112
SKY_TOP, SKY_LOW = (70, 146, 228), (190, 226, 250)
SHADES = 14
band = SKY_BOTTOM / SHADES


def sky_shade(i):
    t = i / (SHADES - 1)
    return tuple(round(a + (b - a) * t) for a, b in zip(SKY_TOP, SKY_LOW))


for y in range(SKY_BOTTOM):
    i = min(SHADES - 1, int(y / band))
    edge = int((y + 1) / band) != i and i + 1 < SHADES
    for x in range(W):
        px[x, y] = sky_shade(i + 1) if edge and (x + y) % 2 == 0 else sky_shade(i)


# --- clouds: puffs of discs, lit on top, shaded underneath, flat bottoms ---
def cloud(cx, cy, puffs, scale=1.0):
    parts = [(cx + dx * scale, cy + dy * scale, r * scale) for dx, dy, r in puffs]
    bottom = cy + 3 * scale
    inside = lambda x, y: y <= bottom
    for x0, y0, r in parts:
        disc(x0, y0 + 1.5, r, CLOUD_DEEP, inside)
    for x0, y0, r in parts:
        disc(x0, y0 + 0.5, r - 0.5, CLOUD_SHADE, inside)
    for x0, y0, r in parts:
        disc(x0 - 0.5, y0 - 0.8, r - 1.4, CLOUD, inside)


cloud(40, 22, [(-14, 2, 6), (-6, -2, 8), (4, -4, 9), (14, 0, 7), (22, 2, 5)])
cloud(150, 14, [(-8, 1, 5), (0, -2, 7), (9, 0, 6), (16, 2, 4)], 0.9)
cloud(262, 28, [(-18, 2, 6), (-9, -3, 9), (2, -5, 10), (13, -1, 8), (23, 2, 6)])
cloud(205, 52, [(-6, 1, 4), (0, -1, 5), (7, 1, 4)], 0.8)
cloud(96, 58, [(-7, 1, 4), (0, -1, 5), (7, 1, 4)], 0.7)


# --- mountains: a far pale range and a nearer one; slopes facing the morning sun (left) are lit ---
def ridge(base, peaks, dark, lit):
    """peaks: (x, height, half-width). The ridge is the highest of the triangular peaks at each x."""
    tops = []
    for x in range(W):
        h = 0.0
        for px0, ph, hw in peaks:
            h = max(h, ph * (1 - abs(x - px0) / hw))
        h += math.sin(x * 0.35) * 0.8 + math.sin(x * 0.11 + 1) * 1.2   # a little roughness
        tops.append(int(base - max(0.0, h)))
    for x in range(W):
        rising = x + 1 < W and tops[x + 1] < tops[x]
        falling = x > 0 and tops[x - 1] < tops[x]
        for y in range(tops[x], SKY_BOTTOM + 8):
            # the lit face: right of a valley, up to the next summit, fading out a few px below the ridge
            px[x, y] = lit if rising and not falling and y < tops[x] + 10 else dark
    # fill the lit faces solidly between ridge and a diagonal, so they read as planes, not stripes
    for px0, ph, hw in peaks:
        for x in range(int(px0 - hw), int(px0) + 1):
            if not 0 <= x < W:
                continue
            depth = int((x - (px0 - hw)) * 0.55)
            for y in range(tops[x], min(tops[x] + depth, SKY_BOTTOM + 8)):
                if tops[x] <= y and px[x, y] == dark:
                    px[x, y] = lit
    return tops


ridge(100, [(30, 30, 46), (98, 40, 58), (170, 26, 40), (236, 44, 62), (305, 30, 44)], MOUNT_FAR, MOUNT_FAR_LIT)
ridge(106, [(-6, 18, 40), (62, 24, 44), (140, 16, 36), (205, 22, 42), (276, 26, 46)], MOUNT_NEAR, MOUNT_NEAR_LIT)


# --- the tree line behind the meadow: rows of round crowns ---
def crowns(y_base, count, rmin, rmax, seed, dark, mid, lit):
    r = random.Random(seed)
    for i in range(count):
        cx = i * W / count + r.uniform(-4, 4)
        rad = r.uniform(rmin, rmax)
        cy = y_base - rad * 0.6
        disc(cx, cy, rad, dark)
        disc(cx - 0.6, cy - 0.7, rad - 1.2, mid)
        disc(cx - 1.5, cy - rad * 0.45, rad * 0.45, lit)


crowns(112, 46, 5, 8, 11, TREES_DARK, TREES, TREES_LIT)
rect(0, 110, W - 1, 113, TREES_DARK)

# --- the meadow, from the tree line down to the grass the fighters stand on ---
for y in range(114, GRASS_TOP):
    t = (y - 114) / (GRASS_TOP - 114)
    base = FIELD_FAR if t < 0.35 else FIELD
    for x in range(W):
        c = base
        # mown stripes, gentle, so the middle stays calm
        if t >= 0.35 and ((x // 22 + (y // 3)) % 2 == 0) and (x + y) % 3 == 0:
            c = FIELD_DARK
        px[x, y] = c
rr = random.Random(21)
for _ in range(90):   # tiny flowers far away
    x, y = rr.randrange(W), rr.randrange(116, GRASS_TOP - 2)
    if 150 <= x <= 215:
        continue   # keep the middle between the fighters quiet
    put(x, y, rr.choice(FLOWERS))

# --- a dirt path from the front of the meadow to the school door ---
DOOR_X = 250
for y in range(127, GRASS_TOP):
    t = (y - 127) / (GRASS_TOP - 127)
    half = 3 + t * 12
    centre = DOOR_X + t * -14
    for x in range(int(centre - half), int(centre + half) + 1):
        edge = x <= centre - half + 1 or x >= centre + half - 1
        put(x, y, PATH_DARK if edge or (x * 7 + y * 3) % 11 == 0 else PATH)


# --- the schoolhouse: two storeys, red roof, bell tower with a clock ---
def school(x0, base):
    w, wall_h = 76, 24
    x1 = x0 + w
    top = base - wall_h
    rect(x0, top, x1, base, WALL)
    rect(x0, base - 3, x1, base, WALL_SHADE)            # plinth
    rect(x1 - 5, top, x1, base, WALL_SHADE)             # shaded right end
    rect(x0, top + 11, x1, top + 12, TRIM)              # floor band
    # windows: two rows of six, with a lit pane
    for row, wy in enumerate((top + 3, top + 15)):
        for i in range(6):
            wx = x0 + 5 + i * 11
            if row == 1 and i == 3:
                continue                                 # the door goes here
            rect(wx, wy, wx + 5, wy + 5, OUTLINE)
            rect(wx + 1, wy + 1, wx + 4, wy + 4, WINDOW)
            put(wx + 1, wy + 1, WINDOW_LIT)
            put(wx + 2, wy + 1, WINDOW_LIT)
            put(wx + 1, wy + 2, WINDOW_LIT)
    # door, centred under the tower
    dx = x0 + w // 2 - 3
    rect(dx, base - 10, dx + 6, base, OUTLINE)
    rect(dx + 1, base - 9, dx + 5, base, DOOR)
    rect(dx + 3, base - 9, dx + 3, base, OUTLINE)
    put(dx + 2, base - 5, SUN_YELLOW)
    put(dx + 4, base - 5, SUN_YELLOW)
    # steps
    rect(dx - 2, base + 1, dx + 8, base + 1, WALL_SHADE)
    rect(dx - 3, base + 2, dx + 9, base + 2, PATH_DARK)
    # outline of the walls
    for x in range(x0, x1 + 1):
        put(x, top, OUTLINE)
        put(x, base, OUTLINE)
    for y in range(top, base + 1):
        put(x0, y, OUTLINE)
        put(x1, y, OUTLINE)
    # roof: a shallow hip, overhanging the walls by 3 px
    roof_h = 11
    for i in range(roof_h):
        y = top - 1 - i
        left = x0 - 4 + i * 2
        right = x1 + 4 - i * 2
        for x in range(left, right + 1):
            c = ROOF
            if i == 0:
                c = ROOF_DARK
            elif (x - left) % 4 == 0:
                c = ROOF_DARK                            # tile lines
            elif x < left + 3:
                c = ROOF_LIT
            put(x, y, c)
        put(left, y, OUTLINE)
        put(right, y, OUTLINE)
    for x in range(x0 - 4 + (roof_h - 1) * 2, x1 + 5 - roof_h * 2):
        put(x, top - roof_h, OUTLINE)
    # bell tower on the ridge, with a clock and a little pointed roof
    tx = x0 + w // 2 - 6
    ty = top - roof_h - 12
    rect(tx, ty, tx + 12, top - roof_h, WALL)
    rect(tx + 10, ty, tx + 12, top - roof_h, WALL_SHADE)
    for y in range(ty, top - roof_h + 1):
        put(tx, y, OUTLINE)
        put(tx + 12, y, OUTLINE)
    disc(tx + 6, ty + 6, 3.6, OUTLINE)
    disc(tx + 6, ty + 6, 2.7, (252, 250, 240))
    put(tx + 6, ty + 5, OUTLINE)
    put(tx + 6, ty + 4, OUTLINE)
    put(tx + 7, ty + 6, OUTLINE)
    for i in range(9):
        y = ty - 1 - i
        for x in range(tx - 2 + i * 1, tx + 15 - i * 1):
            if x <= tx - 2 + i or x >= tx + 14 - i:
                put(x, y, OUTLINE)
            else:
                put(x, y, ROOF_LIT if x < tx + 6 else ROOF)
        if tx - 2 + i >= tx + 14 - i:
            break
    put(tx + 6, ty - 10, OUTLINE)
    put(tx + 6, ty - 11, SUN_YELLOW)


SCHOOL_X, SCHOOL_BASE = 212, 131
# a soft shadow on the grass first, so the school sits on the meadow
rect(SCHOOL_X - 2, SCHOOL_BASE + 1, SCHOOL_X + 80, SCHOOL_BASE + 2, FIELD_DARK)
school(SCHOOL_X, SCHOOL_BASE)

# bushes along the front of the school
for bx in range(SCHOOL_X + 2, SCHOOL_X + 76, 7):
    if abs(bx + 3 - DOOR_X) < 8:
        continue
    disc(bx + 3, SCHOOL_BASE - 1, 3.4, LEAF_DARK)
    disc(bx + 2.5, SCHOOL_BASE - 2, 2.4, LEAF)
    put(bx + 2, SCHOOL_BASE - 3, LEAF_LIT)
    if rr.random() < 0.6:
        put(bx + 4, SCHOOL_BASE - 2, rr.choice(FLOWERS[:3]))


# --- the flagpole left of the school, with the Philippine flag ---
def flagpole(x, base, top):
    for y in range(top, base + 1):
        put(x, y, POLE)
        put(x + 1, y, (170, 170, 180))
    put(x, top - 1, SUN_YELLOW)
    put(x + 1, top - 1, SUN_YELLOW)
    rect(x - 2, base, x + 3, base + 1, (150, 150, 160))
    # flag: blue over red, a white triangle at the hoist with a yellow sun, 13 x 8
    fx, fy, fw, fh = x + 2, top + 1, 13, 8
    for j in range(fh):
        for i in range(fw):
            wave = int(math.sin(i * 0.6) * 0.8)
            c = FLAG_BLUE if j < fh // 2 else FLAG_RED
            if i <= (fh // 2) - abs(j - (fh - 1) / 2) + 0.5:
                c = FLAG_WHITE
            put(fx + i, fy + j + wave, c)
    put(fx + 1, fy + 3, SUN_YELLOW)
    put(fx + 1, fy + 4, SUN_YELLOW)


flagpole(198, SCHOOL_BASE + 1, 92)


# --- a low wooden fence across the meadow, behind the fighters ---
FENCE_TOP, FENCE_BASE = 133, 142
for x in range(W):
    gate = 222 <= x <= 248                                # open where the path goes through
    if gate:
        continue
    for y in (FENCE_TOP + 2, FENCE_TOP + 6):              # two rails
        put(x, y, WOOD)
        put(x, y + 1, WOOD_DARK)
    if x % 10 == 0:                                       # posts
        rect(x, FENCE_TOP, x + 1, FENCE_BASE, WOOD)
        put(x, FENCE_TOP, WOOD_LIT)
        put(x + 1, FENCE_TOP, WOOD_LIT)
        rect(x + 1, FENCE_TOP + 1, x + 1, FENCE_BASE, WOOD_DARK)


# --- the big acacia on the left: a wide umbrella crown on a forked trunk (trunk behind the power-up slots) ---
def acacia(cx, base):
    fork = base - 36
    for y in range(fork, base + 1):                       # trunk, 8 px, lit on the left
        rect(cx - 4, y, cx + 3, y, BARK)
        put(cx - 4, y, BARK_DARK)
        put(cx - 3, y, (128, 92, 64))
        put(cx + 3, y, BARK_DARK)
        put(cx + 2, y, BARK_DARK)
    rect(cx - 7, base - 1, cx + 6, base, BARK_DARK)       # roots
    for side, length in ((-1, 26), (1, 30), (0, 14)):     # three limbs up into the crown
        for i in range(length):
            x = cx + side * i * (0.9 if side else 0)
            y = fork - i * (0.75 if side else 1)
            for k in (-1, 0, 1):
                put(int(x) + k, int(y), BARK if k < 1 else BARK_DARK)
    # crown: lumps along a wide dome, dark underneath, lit on top
    r = random.Random(31)
    lumps = []
    for i in range(30):
        a = -1 + 2 * i / 29 + r.uniform(-0.03, 0.03)
        lumps.append((cx + a * 46, fork - 26 + (a * a) * 10 + r.uniform(-5, 4), r.uniform(9, 13)))
    for x0, y0, rad in lumps:
        disc(x0, y0 + 3, rad, LEAF_DARK)
    for x0, y0, rad in lumps:
        disc(x0 - 0.5, y0, rad - 1.6, LEAF)
    for x0, y0, rad in lumps:
        disc(x0 - 1.5, y0 - rad * 0.35, rad * 0.55, LEAF_LIT)
    for x0, y0, rad in lumps:
        if r.random() < 0.55:
            disc(x0 - 2.5, y0 - rad * 0.6, rad * 0.22, LEAF_TOP)


acacia(30, GRASS_TOP)

# a smaller round tree at the right edge, framing the school
disc(318, 112, 13, LEAF_DARK)
disc(317, 111, 11, LEAF)
disc(314, 106, 6, LEAF_LIT)
rect(314, 118, 318, GRASS_TOP, BARK)
rect(317, 118, 318, GRASS_TOP, BARK_DARK)

# --- the grass the fighters stand on, and the soil band under it ---
rg = random.Random(41)
for x in range(W):
    tuft = rg.random()
    top = GRASS_TOP - (2 if tuft < 0.18 else 1 if tuft < 0.45 else 0)
    for y in range(top, GRASS_TOP + 7):
        c = GRASS
        if y < GRASS_TOP + 1:
            c = GRASS_LIT
        elif y >= GRASS_TOP + 5:
            c = GRASS_DARK
        elif (x * 5 + y * 3) % 13 == 0:
            c = GRASS_DARK
        put(x, y, c)
    # grass blades hanging over the soil
    if rg.random() < 0.35:
        put(x, GRASS_TOP + 7, GRASS_DARK)
for x in range(W):
    for y in range(GRASS_TOP + 7 + (1 if x % 7 == 0 else 0), H):
        c = SOIL
        if (x * 13 + y * 7) % 23 == 0 or (x * 3 + y * 11) % 29 == 0:
            c = SOIL_DARK
        elif (x * 7 + y * 5) % 31 == 0:
            c = SOIL_LIT
        put(x, y, c)
# pebbles
for _ in range(40):
    x, y = rg.randrange(W), rg.randrange(GRASS_TOP + 10, H - 1)
    put(x, y, SOIL_LIT)
    put(x + 1, y, SOIL_LIT)
    put(x, y + 1, SOIL_DARK)
    put(x + 1, y + 1, SOIL_DARK)
# flowers in the front grass, away from where the fighters stand
for _ in range(26):
    x = rg.randrange(W)
    if 95 <= x <= 290:
        continue
    y = GRASS_TOP + rg.randrange(1, 5)
    c = rg.choice(FLOWERS)
    put(x, y, c)
    put(x, y + 1, GRASS_DARK)

os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))

if "--preview" in sys.argv:
    out = sys.argv[sys.argv.index("--preview") + 1]
    img.resize((W * 4, H * 4), Image.NEAREST).save(out)
    print("preview", out)
