"""Makes the Unggois Corporation logo, Assets/TriviaAttack/Art/Studio/unggois_logo.png (512x512), shown by the intro
and the credits:
  default  the "Monkey Cool" photo the user asked for (Docs/generated/monkey_cool.png, from the Blueprint Studio
           generator, 2026-10-01): its black background is cut out by a flood fill from the edges, so the black
           sunglasses stay, with a soft edge so the fur doesn't look clipped
  --pixel  the earlier stand-in: a cool monkey in sunglasses drawn as 32x32 pixel art and scaled 16x

Run from the project root: python Docs/make_studio_logo.py [--pixel]   (needs Pillow)
"""
import os
import sys
from collections import deque

from PIL import Image, ImageDraw

OUT = "Assets/TriviaAttack/Art/Studio/unggois_logo.png"
SIZE = 32
SCALE = 16

OUTLINE = (24, 20, 37)
FUR = ((139, 90, 53), (176, 122, 76), (104, 64, 38))        # fill, highlight, shade
FACE = ((238, 196, 150), (250, 222, 186), (206, 160, 116))
EAR = ((220, 150, 130), (236, 176, 156), (196, 124, 108))
GLASS = ((26, 26, 38), (60, 60, 84), (18, 18, 26))
SHINE = (190, 230, 255)
MOUTH = (120, 40, 50)


def layer(draw_fn):
    mask = Image.new("1", (SIZE, SIZE), 0)
    draw_fn(ImageDraw.Draw(mask))
    return mask


PHOTO = "Docs/generated/monkey_cool.png"


def from_photo():
    """The photo at 512x512, its background (near-black, touching the edges) made transparent with a soft edge."""
    img = Image.open(PHOTO).convert("RGBA").resize((SCALE * SIZE, SCALE * SIZE), Image.LANCZOS)
    w, h = img.size
    px = img.load()
    dark = lambda x, y: max(px[x, y][:3]) <= 14
    background = [[False] * w for _ in range(h)]
    # Seeds on the top edge and the upper sides only: the monkey's dark shoulders fill the bottom edge.
    queue = deque((x, 0) for x in range(w) if dark(x, 0))
    queue.extend((x, y) for y in range(int(h * 0.6)) for x in (0, w - 1) if dark(x, y))
    for x, y in queue:
        background[y][x] = True
    while queue:
        x, y = queue.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h and not background[ny][nx] and dark(nx, ny):
                background[ny][nx] = True
                queue.append((nx, ny))
    for y in range(h):
        for x in range(w):
            if background[y][x]:
                px[x, y] = (0, 0, 0, 0)
            elif any(0 <= x + dx < w and 0 <= y + dy < h and background[y + dy][x + dx]
                     for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                # A soft rim: dark edge pixels fade out, so the fur blends into whatever is behind.
                r, g, b, _ = px[x, y]
                px[x, y] = (r, g, b, min(255, 80 + max(r, g, b) * 3))
    return img


def main():
    if "--pixel" not in sys.argv:
        os.makedirs(os.path.dirname(OUT), exist_ok=True)
        from_photo().save(OUT)
        print(f"{OUT} (from {PHOTO})")
        return
    # Painted back to front; each layer is (mask, colours).
    layers = [
        (layer(lambda d: (d.ellipse((1, 11, 8, 19), 1), d.ellipse((23, 11, 30, 19), 1))), FUR),       # ears
        (layer(lambda d: (d.ellipse((3, 13, 6, 17), 1), d.ellipse((25, 13, 28, 17), 1))), EAR),       # inner ears
        (layer(lambda d: (d.ellipse((5, 3, 26, 29), 1), d.rectangle((14, 1, 17, 4), 1))), FUR),      # head, tuft
        (layer(lambda d: (d.ellipse((8, 8, 16, 18), 1), d.ellipse((15, 8, 23, 18), 1),
                          d.ellipse((9, 15, 22, 27), 1))), FACE),                                     # face and muzzle
        (layer(lambda d: (d.rounded_rectangle((6, 11, 14, 16), 2, 1), d.rounded_rectangle((17, 11, 25, 16), 2, 1),
                          d.rectangle((14, 12, 17, 13), 1), d.rectangle((6, 11, 25, 11), 1))), GLASS),  # sunglasses
    ]
    union = Image.new("1", (SIZE, SIZE), 0)
    for mask, _ in layers:
        union.paste(1, mask=mask)
    inside = lambda x, y: 0 <= x < SIZE and 0 <= y < SIZE and union.getpixel((x, y))

    image = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    for y in range(SIZE):
        for x in range(SIZE):
            top = None
            for mask, colours in layers:
                if mask.getpixel((x, y)):
                    top = colours
            if top:
                # A one-pixel bevel on the silhouette: light up-left, dark down-right.
                if not inside(x - 1, y) or not inside(x, y - 1):
                    colour = top[1]
                elif not inside(x + 1, y) or not inside(x, y + 1):
                    colour = top[2]
                else:
                    colour = top[0]
                image.putpixel((x, y), colour + (255,))
            elif any(inside(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                image.putpixel((x, y), OUTLINE + (255,))

    for x, y in ((8, 12), (9, 12), (8, 13), (19, 12), (20, 12), (19, 13)):   # glints on the lenses
        image.putpixel((x, y), SHINE + (255,))
    for x, y in ((14, 20), (17, 20)):                                        # nostrils
        image.putpixel((x, y), OUTLINE + (255,))
    for x, y in ((11, 23), (12, 24), (13, 24), (14, 24), (15, 24), (16, 24), (17, 24), (18, 23), (19, 23), (20, 22)):
        image.putpixel((x, y), MOUTH + (255,))                               # a confident smirk

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    image.resize((SIZE * SCALE, SIZE * SCALE), Image.NEAREST).save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
