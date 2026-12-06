"""Makes the Honours badges, 48x56 each: Assets/TriviaAttack/Art/UI/Badges/badge_<id>.png (the ids match Badges.cs)
and badges_preview.png (3x, into the current folder).

By default they come from the three generated sheets (Blueprint Studio asset generator, Docs/generated/badges_sheet_
1..3.png: medals, rosettes, laurels and crests on magenta), each piece fitted into the badge with its own palette.
With --drawn they are drawn instead: award rosettes in the style of the pack's icons (flat fills, a one-pixel bevel,
a dark outline), a scalloped ring in the badge's colours, a cream centre holding one of the game's own icons, and two
ribbon tails.

Run from the project root: python Docs/make_badge_art.py [--drawn]   (needs Pillow)
"""
import math
import os
import sys

from PIL import Image, ImageDraw

ART = "Assets/TriviaAttack/Art"
OUT = f"{ART}/UI/Badges"
W, H = 48, 56
CENTRE = (24, 22)
OUTLINE = (24, 20, 37)
CREAM = ((250, 240, 215), (255, 250, 236), (214, 196, 160))


def shades(fill, light=0.35, dark=0.3):
    """(fill, highlight, shade) from one colour."""
    up = tuple(min(255, int(c + (255 - c) * light)) for c in fill)
    down = tuple(int(c * (1 - dark)) for c in fill)
    return fill, up, down


GOLD, SILVER, BRONZE = (255, 206, 58), (214, 218, 230), (214, 140, 80)
RED, BLUE, GREEN, WHITE = (220, 50, 60), (52, 110, 214), (80, 180, 80), (240, 240, 248)
MAROON, NAVY, ORANGE, PURPLE = (150, 40, 60), (46, 42, 72), (240, 130, 40), (140, 90, 210)
STEEL, PLATINUM, YELLOW, DARK = (150, 160, 180), (200, 232, 255), (250, 214, 40), (60, 56, 80)

# id: (ring colour, tail colour, icon path under Art, how many copies of the icon side by side)
BADGES = {
    "math_genius": (GOLD, BLUE, "UI/SubjectIcons/subject_math.png"),
    "science_specialist": (GOLD, GREEN, "UI/SubjectIcons/subject_science.png"),
    "english_wordsmith": (GOLD, RED, "UI/SubjectIcons/subject_english.png"),
    "history_buff": (GOLD, MAROON, "UI/SubjectIcons/subject_history.png"),
    "geography_explorer": (GOLD, BLUE, "UI/SubjectIcons/subject_geography.png"),
    "arts_virtuoso": (GOLD, PURPLE, "UI/SubjectIcons/subject_arts.png"),
    "elementary_graduate": ((120, 214, 90), WHITE, "UI/Icons/cap.png"),
    "junior_high_completer": (MAROON, SILVER, "UI/Icons/cap.png"),
    "senior_high_graduate": (NAVY, GOLD, "UI/Icons/cap.png"),
    "college_graduate": ((44, 41, 50), MAROON, "UI/Icons/cap.png"),
    "doctorate": ((52, 86, 196), GOLD, "UI/Icons/diploma.png"),
    "cum_laude": (BRONZE, GOLD, "UI/Icons/star_full.png"),
    "magna_cum_laude": (SILVER, GOLD, "UI/Icons/star_full.png"),
    "summa_cum_laude": (PLATINUM, PURPLE, "PowerUps/powerup_starfall.png"),
    "perfect_attendance": (RED, WHITE, "PowerUps/powerup_extra_time.png"),
    "scholarship_grant": (GREEN, GOLD, "UI/Icons/coin.png"),
    "quiz_bee_champion": (YELLOW, DARK, "PowerUps/powerup_hint_bulb.png"),
    "streak_master": (ORANGE, RED, "PowerUps/powerup_combo_charm.png"),
    "iron_scholar": (STEEL, BLUE, "PowerUps/powerup_shield.png"),
    "thesis_defender": (PURPLE, GOLD, "PowerUps/powerup_mega_pencil.png"),
    "lucky_student": (GREEN, WHITE, "PowerUps/powerup_lucky_clover.png"),
    "class_valedictorian": (GOLD, RED, "PowerUps/powerup_phoenix_feather.png"),
}
STAR_COUNT = {"cum_laude": 1, "magna_cum_laude": 2}   # these show stars instead of a single big icon


def render(layers):
    """Paints (mask, (fill, highlight, shade)) layers back to front, bevels each layer's edge, outlines the whole."""
    union = Image.new("1", (W, H), 0)
    for m, _ in layers:
        union.paste(1, mask=m)
    inside_union = lambda x, y: 0 <= x < W and 0 <= y < H and union.getpixel((x, y))
    image = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for y in range(H):
        for x in range(W):
            top = None
            for m, colours in layers:
                if m.getpixel((x, y)):
                    top = (m, colours)
            if top:
                m, (fill, light, dark) = top
                inside = lambda px, py: 0 <= px < W and 0 <= py < H and m.getpixel((px, py))
                colour = light if not inside(x - 1, y) or not inside(x, y - 1) else \
                    dark if not inside(x + 1, y) or not inside(x, y + 1) else fill
                image.putpixel((x, y), colour + (255,))
            elif any(inside_union(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                image.putpixel((x, y), OUTLINE + (255,))
    return image


def mask(draw_fn):
    m = Image.new("1", (W, H), 0)
    draw_fn(ImageDraw.Draw(m))
    return m


def scallops(d):
    cx, cy = CENTRE
    points = []
    for i in range(48):
        r = 22 if i % 2 == 0 else 20
        a = math.pi * 2 * i / 48
        points.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    d.polygon(points, 1)


def tails(d):
    # Two ribbons hanging from behind the rosette, each ending in a V notch.
    d.polygon([(12, 34), (21, 38), (19, 55), (15, 51), (10, 55)], 1)
    d.polygon([(36, 34), (27, 38), (29, 55), (33, 51), (38, 55)], 1)


def badge(ring, tail, icon_path, stars):
    image = render([
        (mask(tails), shades(tail)),
        (mask(scallops), shades(ring)),
        (mask(lambda d: d.ellipse((CENTRE[0] - 16, CENTRE[1] - 16, CENTRE[0] + 16, CENTRE[1] + 16), 1)), CREAM),
    ])
    icon = Image.open(f"{ART}/{icon_path}").convert("RGBA")
    if icon.width <= 16:
        icon = icon.resize((icon.width * 2, icon.height * 2), Image.NEAREST) if not stars else icon
    if stars:
        width = icon.width * stars + (stars - 1)
        x0 = CENTRE[0] - width // 2
        for i in range(stars):
            image.alpha_composite(icon, (x0 + i * (icon.width + 1), CENTRE[1] - icon.height // 2))
    else:
        image.alpha_composite(icon, (CENTRE[0] - icon.width // 2, CENTRE[1] - icon.height // 2))
    return image


# The generated sheets (Blueprint Studio asset generator, Docs/generated/badges_sheet_<n>.png), pieces in reading order.
SHEETS = [
    ["math_genius", "science_specialist", "english_wordsmith", "history_buff", "geography_explorer", "arts_virtuoso",
     "elementary_graduate", "junior_high_completer"],
    ["senior_high_graduate", "college_graduate", "doctorate", "cum_laude", "magna_cum_laude", "summa_cum_laude",
     "perfect_attendance", "scholarship_grant"],
    ["quiz_bee_champion", "streak_master", "iron_scholar", "thesis_defender", "lucky_student", "class_valedictorian"],
]


def is_glow(p):
    """Summa's rainbow halo, blended into the magenta: pale, pinkish pixels the magenta key leaves behind."""
    r, g, b, a = p
    return a and r > 170 and b > 170 and g < r - 25 and g < b - 25


def generated():
    """Each piece shrunk to fit 46x54 (aspect kept) with its own 32-colour palette, centred in a 48x56 badge."""
    sys.path.insert(0, os.path.dirname(__file__))
    from make_world2_art import SRC, apply_palette, downscale, key_magenta, shared_palette
    from make_world3_art import split_grid
    images = {}
    for n, names in enumerate(SHEETS, 1):
        sheet = key_magenta(Image.open(f"{SRC}/badges_sheet_{n}.png"))
        px = sheet.load()
        for y in range(sheet.height):
            for x in range(sheet.width):
                if is_glow(px[x, y]):
                    px[x, y] = (0, 0, 0, 0)
        pieces = split_grid(sheet)
        assert len(pieces) == len(names), f"sheet {n}: expected {len(names)} badges, found {len(pieces)}"
        for badge_id, piece in zip(names, pieces):
            fit = min((W - 2) / piece.width, (H - 2) / piece.height)
            small = downscale(apply_palette(piece, shared_palette([piece], 32)),
                              max(1, round(piece.width * fit)), max(1, round(piece.height * fit)))
            image = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            image.paste(small, ((W - small.width) // 2, (H - small.height) // 2), small)
            images[badge_id] = image
    return [images[badge_id] for badge_id in BADGES], list(BADGES)


def main():
    os.makedirs(OUT, exist_ok=True)
    if "--drawn" in sys.argv:
        images = [badge(ring, tail, icon, STAR_COUNT.get(badge_id, 0)) for badge_id, (ring, tail, icon) in BADGES.items()]
    else:
        images, _ = generated()
    for badge_id, image in zip(BADGES, images):
        image.save(f"{OUT}/badge_{badge_id}.png")
    columns = 11
    preview = Image.new("RGBA", (columns * (W + 4), ((len(images) + columns - 1) // columns) * (H + 4)), (60, 56, 80, 255))
    for i, image in enumerate(images):
        preview.alpha_composite(image, ((i % columns) * (W + 4) + 2, (i // columns) * (H + 4) + 2))
    preview.resize((preview.width * 3, preview.height * 3), Image.NEAREST).save("badges_preview.png")
    print(f"wrote {len(images)} badges to {OUT}")


if __name__ == "__main__":
    main()
