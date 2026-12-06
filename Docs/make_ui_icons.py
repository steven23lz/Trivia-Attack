"""Draws the 16x16 settings icons in the style of the pack's UI icons (Art/UI/Icons: flat fills, a one-pixel
bevel, a dark outline): gear (the Settings button), speaker (sound effects) and music (a pair of notes).

Run from the project root: python Docs/make_ui_icons.py   (needs Pillow)
"""
import math

from PIL import Image, ImageDraw

OUT = "Assets/TriviaAttack/Art/UI/Icons"
SIZE = 16
OUTLINE = (24, 20, 37, 255)   # the pack's icon outline


def shape_mask(draw_fn):
    mask = Image.new("1", (SIZE, SIZE), 0)
    draw_fn(ImageDraw.Draw(mask))
    return mask


def paint(mask, fill, highlight, shade, extra=None):
    """Colours a mask with a bevel (light where the pixel up-left is empty, dark where the one down-right is) and
    a one-pixel outline round it."""
    inside = lambda x, y: 0 <= x < SIZE and 0 <= y < SIZE and mask.getpixel((x, y))
    image = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    for y in range(SIZE):
        for x in range(SIZE):
            if inside(x, y):
                if not inside(x - 1, y) or not inside(x, y - 1):
                    colour = highlight
                elif not inside(x + 1, y) or not inside(x, y + 1):
                    colour = shade
                else:
                    colour = fill
                image.putpixel((x, y), colour)
            elif any(inside(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                image.putpixel((x, y), OUTLINE)
    if extra:
        extra(image)
    return image


def gear(draw):
    """Eight teeth round a ring, with a hole in the middle."""
    centre = 7.5
    for y in range(SIZE):
        for x in range(SIZE):
            covered = 0
            for sy in range(4):
                for sx in range(4):
                    px, py = x + (sx + 0.5) / 4 - centre, y + (sy + 0.5) / 4 - centre
                    r = math.hypot(px, py)
                    angle = (math.atan2(py, px) + math.pi / 8) % (math.pi / 4)
                    outer = 6.6 if angle < math.pi / 8 else 5.0   # a tooth, then a gap
                    covered += 2.3 < r <= outer
            if covered >= 8:
                draw.point((x, y), 1)


def speaker(draw):
    draw.rectangle((2, 6, 4, 9), 1)
    draw.polygon([(5, 6), (9, 2), (9, 13), (5, 9)], 1)


def speaker_waves(image):
    for x, y in ((11, 6), (11, 7), (11, 8), (11, 9), (13, 4), (14, 5), (14, 6), (14, 7), (14, 8), (14, 9), (14, 10), (13, 11)):
        image.putpixel((x, y), OUTLINE)


def notes(draw):
    draw.ellipse((1, 10, 5, 13), 1)       # left head
    draw.ellipse((8, 8, 12, 11), 1)       # right head
    draw.rectangle((5, 3, 5, 11), 1)      # stems
    draw.rectangle((12, 1, 12, 9), 1)
    draw.polygon([(5, 3), (12, 1), (12, 3), (5, 5)], 1)   # the beam


def main():
    grey = dict(fill=(170, 175, 190, 255), highlight=(225, 228, 238, 255), shade=(120, 124, 145, 255))
    blue = dict(fill=(80, 170, 250, 255), highlight=(170, 215, 255, 255), shade=(45, 110, 200, 255))
    gold = dict(fill=(255, 200, 50, 255), highlight=(255, 235, 140, 255), shade=(215, 140, 30, 255))
    icons = {
        "gear": paint(shape_mask(gear), **grey),
        "speaker": paint(shape_mask(speaker), **blue, extra=speaker_waves),
        "music": paint(shape_mask(notes), **gold),
    }
    for name, image in icons.items():
        image.save(f"{OUT}/{name}.png")
        print(f"{OUT}/{name}.png")


if __name__ == "__main__":
    main()
