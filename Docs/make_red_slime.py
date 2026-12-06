"""Makes the Red Slime enemy by recolouring the Typo Slime's strips: the green body (and the hurt
frame's yellow-green flash) are rotated towards red; the outline, eyes and mouth keep their colours.
Run from the project root: python Docs/make_red_slime.py (needs Pillow). Writes
Art/Characters/Enemies/RedSlime/strips/*.png, its _animations.json, and red_slime_preview.png (not imported)."""
import colorsys
import glob
import json
import os
from PIL import Image

SRC = "Assets/TriviaAttack/Art/Characters/Enemies/TypoSlime"
DST = "Assets/TriviaAttack/Art/Characters/Enemies/RedSlime"
# (lowest hue, highest hue, shift) in degrees
HUE_SHIFTS = [
    (85, 130, -105),   # body greens (97-113) -> red
    (45, 85, -45),     # the hurt frame's yellow-green flash (51-65) -> orange-red
]


def recolour(img):
    out = img.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s <= 0.08:
                continue
            for low, high, shift in HUE_SHIFTS:
                if low <= h * 360 <= high:
                    h = ((h * 360 + shift) % 360) / 360
                    r, g, b = (round(c * 255) for c in colorsys.hsv_to_rgb(h, s, v))
                    px[x, y] = (r, g, b, a)
                    break
    return out


def main():
    os.makedirs(f"{DST}/strips", exist_ok=True)
    strips = []
    for path in sorted(glob.glob(f"{SRC}/strips/*.png")):
        name = os.path.basename(path).replace("enemy_typo_slime", "enemy_red_slime")
        strip = recolour(Image.open(path).convert("RGBA"))
        strip.save(f"{DST}/strips/{name}")
        strips.append(strip)

    with open(f"{SRC}/enemy_typo_slime_animations.json", encoding="utf-8") as f:
        sheet = json.load(f)
    sheet["character"] = "enemy_red_slime"
    sheet.pop("atlas", None)   # no atlas for the recolour; the game uses the strips
    for anim in sheet["animations"]:
        anim["strip"] = anim["strip"].replace("enemy_typo_slime", "enemy_red_slime")
        anim.pop("atlasRow", None)
        anim.pop("atlasRects", None)
    with open(f"{DST}/enemy_red_slime_animations.json", "w", encoding="utf-8") as f:
        json.dump(sheet, f, indent=2)

    # 4x preview of every strip on a dark background.
    width, height = max(s.width for s in strips), sum(s.height for s in strips)
    preview = Image.new("RGBA", (width, height), (40, 40, 48, 255))
    y = 0
    for s in strips:
        preview.alpha_composite(s, (0, y))
        y += s.height
    preview.resize((width * 4, height * 4), Image.NEAREST).save("red_slime_preview.png")
    print(f"wrote {len(strips)} strips to {DST}")


if __name__ == "__main__":
    main()
