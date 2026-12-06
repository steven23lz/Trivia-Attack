"""Draws the graduation ceremony props in the style of the pack's UI icons (flat fills, a one-pixel bevel, a dark
outline), into Assets/TriviaAttack/Art/UI/Icons:
  diploma.png                 24x24  a rolled diploma tied with a red ribbon (flies into Quill's hand)
  cap.png                     20x20  a mortarboard with a gold tassel (tossed at the final graduation)
  medal_gold/silver/bronze    16x16  honour medals on a blue ribbon (With Highest / High / Honors; badges reuse them)

Run from the project root: python Docs/make_ceremony_art.py   (needs Pillow)
"""
from PIL import Image, ImageDraw

OUT = "Assets/TriviaAttack/Art/UI/Icons"
OUTLINE = (24, 20, 37)

CREAM = ((250, 240, 215), (255, 250, 236), (214, 196, 160))     # fill, highlight, shade
ROLL_END = ((232, 214, 176), (246, 232, 200), (196, 174, 132))
RED = ((220, 50, 60), (246, 110, 110), (160, 30, 44))
NAVY = ((46, 42, 72), (74, 70, 108), (32, 29, 52))
GOLD = ((255, 206, 58), (255, 235, 140), (222, 160, 30))
SILVER = ((214, 218, 230), (245, 246, 252), (160, 166, 186))
BRONZE = ((214, 140, 80), (240, 180, 120), (160, 96, 50))
BLUE = ((52, 110, 214), (92, 150, 240), (34, 72, 160))


def mask(size, draw_fn):
    m = Image.new("1", (size, size), 0)
    draw_fn(ImageDraw.Draw(m))
    return m


def render(size, layers, extra=None):
    """Paints (mask, colours) layers back to front, bevels the silhouette and outlines it."""
    union = Image.new("1", (size, size), 0)
    for m, _ in layers:
        union.paste(1, mask=m)
    inside = lambda x, y: 0 <= x < size and 0 <= y < size and union.getpixel((x, y))
    image = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    for y in range(size):
        for x in range(size):
            top = None
            for m, colours in layers:
                if m.getpixel((x, y)):
                    top = colours
            if top:
                if not inside(x - 1, y) or not inside(x, y - 1):
                    colour = top[1]
                elif not inside(x + 1, y) or not inside(x, y + 1):
                    colour = top[2]
                else:
                    colour = top[0]
                image.putpixel((x, y), colour + (255,))
            elif any(inside(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                image.putpixel((x, y), OUTLINE + (255,))
    if extra:
        extra(image)
    return image


def diploma():
    def details(img):
        for x, y in ((3, 11), (20, 11)):                 # the rolled ends' spirals
            img.putpixel((x, y), ROLL_END[2] + (255,))
        for x, y in ((10, 16), (13, 16), (9, 17), (14, 17)):   # the bow's tails
            img.putpixel((x, y), RED[0] + (255,))
            img.putpixel((x, y + 1), OUTLINE + (255,))
    return render(24, [
        (mask(24, lambda d: d.rectangle((4, 8, 19, 15), 1)), CREAM),
        (mask(24, lambda d: (d.ellipse((1, 8, 6, 15), 1), d.ellipse((17, 8, 22, 15), 1))), ROLL_END),
        (mask(24, lambda d: d.rectangle((11, 8, 12, 15), 1)), RED),
    ], details)


def cap():
    def tassel(img):
        for x, y in ((10, 7), (11, 7), (12, 8), (13, 8), (14, 9), (15, 9), (15, 10), (15, 11), (15, 12)):
            img.putpixel((x, y), GOLD[0] + (255,))
        img.putpixel((15, 13), GOLD[2] + (255,))
        img.putpixel((15, 14), OUTLINE + (255,))
    return render(20, [
        (mask(20, lambda d: d.rectangle((6, 9, 14, 14), 1)), NAVY),                    # the skull cap
        (mask(20, lambda d: d.polygon([(1, 7), (10, 3), (19, 7), (10, 11)], 1)), NAVY),  # the board
    ], tassel)


def medal(disc):
    def star(img):
        for x, y in ((7, 9), (6, 10), (7, 10), (8, 10), (7, 11), (6, 12), (8, 12)):
            img.putpixel((x, y), disc[1] + (255,))
    return render(16, [
        (mask(16, lambda d: d.polygon([(3, 0), (7, 0), (8, 7), (6, 7)], 1)), BLUE),    # left strap
        (mask(16, lambda d: d.polygon([(8, 0), (12, 0), (9, 7), (7, 7)], 1)), BLUE),    # right strap
        (mask(16, lambda d: d.ellipse((3, 6, 12, 15), 1)), disc),
    ], star)


def main():
    art = {
        "diploma": diploma(), "cap": cap(),
        "medal_gold": medal(GOLD), "medal_silver": medal(SILVER), "medal_bronze": medal(BRONZE),
    }
    for name, image in art.items():
        image.save(f"{OUT}/{name}.png")
        print(f"{OUT}/{name}.png")


if __name__ == "__main__":
    main()
