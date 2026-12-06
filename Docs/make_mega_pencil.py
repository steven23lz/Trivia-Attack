"""Draws the Mega Pencil VFX (9-sliceable horizontal pencil) and its 32x32 power-up icon
in the starter pack's palette. Run from the project root: python Docs/make_mega_pencil.py (needs Pillow).
Writes Art/VFX/vfx_mega_pencil.png, Art/PowerUps/powerup_mega_pencil.png and mega_pencil_preview.png (6x, not
imported). If you change the pencil's end lengths, update its 9-slice border in ArtImportPostprocessor."""
import math
from PIL import Image

ART = "Assets/TriviaAttack/Art/"
PREVIEW = ""

OUTLINE = (24, 20, 37, 255)
YELLOW_LIGHT = (255, 232, 130, 255)
YELLOW = (255, 206, 58, 255)
YELLOW_DARK = (222, 160, 30, 255)
PINK_LIGHT = (255, 172, 192, 255)
PINK = (246, 132, 160, 255)
PINK_DARK = (206, 96, 128, 255)
METAL_LIGHT = (214, 214, 228, 255)
METAL = (160, 160, 180, 255)
METAL_DARK = (110, 110, 130, 255)
WOOD_LIGHT = (255, 205, 160, 255)
WOOD = (240, 180, 130, 255)
GRAPHITE = (60, 60, 70, 255)
CYAN = (120, 230, 255, 255)
WHITE = (255, 255, 255, 255)
CLEAR = (0, 0, 0, 0)


def shade(v, light, mid, dark, height):
    """Colour for row v (0 = top edge) of a cylinder `height` rows tall: light top, dark bottom."""
    if v < height * 0.28:
        return light
    if v > height * 0.68:
        return dark
    return mid


def pencil_colour(u, v, length, height):
    """Colour of the pencil at distance u along it (0 = eraser end) and v across it, or None outside.
    Layout: eraser 4, ferrule 3, shaft, cone 7, graphite 3."""
    eraser, ferrule, cone, lead = 4, 3, 7, 3
    shaft_end = length - cone - lead
    if u < 0 or u >= length:
        return None
    if u >= shaft_end:  # cone tapers to a point along the centre line
        t = (u - shaft_end) / (cone + lead)
        half = (height / 2) * (1 - t)
        if abs(v - (height - 1) / 2) > half:
            return None
        if u >= length - lead:
            return GRAPHITE
        return WOOD_LIGHT if v < (height - 1) / 2 else WOOD
    if v < 0 or v >= height:
        return None
    if u < eraser:
        return shade(v, PINK_LIGHT, PINK, PINK_DARK, height)
    if u < eraser + ferrule:
        return METAL_DARK if u == eraser + 1 else shade(v, METAL_LIGHT, METAL, METAL_DARK, height)
    return shade(v, YELLOW_LIGHT, YELLOW, YELLOW_DARK, height)


def add_outline(img):
    """1 px outline on every clear pixel that touches the shape (4-neighbourhood)."""
    w, h = img.size
    src = img.copy()
    for y in range(h):
        for x in range(w):
            if src.getpixel((x, y))[3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src.getpixel((nx, ny))[3] and src.getpixel((nx, ny)) != OUTLINE:
                    img.putpixel((x, y), OUTLINE)
                    break


def make_vfx():
    """Horizontal pencil pointing right: 1 px outline around a 6 px tall body. The 9-slice borders keep the
    eraser end (left 8 px) and the tip (right 11 px) fixed while the yellow shaft stretches."""
    length, body = 34, 6
    img = Image.new("RGBA", (length + 2, body + 2), CLEAR)
    for x in range(length):
        for y in range(body):
            c = pencil_colour(x, y, length, body)
            if c:
                img.putpixel((x + 1, y + 1), c)
    add_outline(img)
    img.save(ART + "VFX/vfx_mega_pencil.png")
    return img


def make_icon():
    """32x32 icon: a big pencil pointing up-right, with cyan sparkles like the hourglass icon."""
    size, length, body = 32, 32, 9
    img = Image.new("RGBA", (size, size), CLEAR)
    angle = math.radians(-45)  # eraser bottom-left, tip top-right
    cx, cy = size / 2 - 0.5, size / 2 - 0.5
    for y in range(size):
        for x in range(size):
            # rotate the pixel centre into pencil space (u along, v across)
            dx, dy = x - cx, y - cy
            u = dx * math.cos(angle) + dy * math.sin(angle) + length / 2
            v = -dx * math.sin(angle) + dy * math.cos(angle) + body / 2
            c = pencil_colour(u, v, length, body)
            if c:
                img.putpixel((x, y), c)
    add_outline(img)
    for sx, sy, colour in ((6, 6, CYAN), (25, 25, CYAN)):
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            if not img.getpixel((sx + dx, sy + dy))[3]:
                img.putpixel((sx + dx, sy + dy), colour if (dx, dy) != (0, 0) else WHITE)
    img.save(ART + "PowerUps/powerup_mega_pencil.png")
    return img


def preview(vfx, icon):
    """Both images enlarged on the icons' grey background, plus the pencil stretched to 90 px as in game."""
    bg = (90, 90, 110, 255)
    stretched = Image.new("RGBA", (90, vfx.height), CLEAR)
    left, right = 8, 11
    stretched.paste(vfx.crop((0, 0, left, vfx.height)), (0, 0))
    mid = vfx.crop((left, 0, vfx.width - right, vfx.height)).resize((90 - left - right, vfx.height), Image.NEAREST)
    stretched.paste(mid, (left, 0))
    stretched.paste(vfx.crop((vfx.width - right, 0, vfx.width, vfx.height)), (90 - right, 0))
    sheet = Image.new("RGBA", (32 + 8 + vfx.width + 8 + 90, 32), bg)
    sheet.alpha_composite(icon, (0, 0))
    sheet.alpha_composite(vfx, (40, 12))
    sheet.alpha_composite(stretched, (40 + vfx.width + 8, 12))
    sheet.resize((sheet.width * 6, sheet.height * 6), Image.NEAREST).save(PREVIEW + "mega_pencil_preview.png")


if __name__ == "__main__":
    vfx = make_vfx()
    icon = make_icon()
    preview(vfx, icon)
    print("vfx", vfx.size, "icon", icon.size)
