"""Makes the app icon: Quill at 2x in front of the meadow schoolhouse, as 128x128 pixel art scaled up 8x (nearest)
to 1024x1024, the size Unity scales every platform's icons from.

Run from the project root: python Docs/make_app_icon.py   (needs Pillow)
Writes Assets/TriviaAttack/Icon/app_icon.png (outside Art/, so it keeps normal texture import settings).
"""
import os

from PIL import Image

ART = "Assets/TriviaAttack/Art"
OUT = "Assets/TriviaAttack/Icon/app_icon.png"
SIZE = 128
CROP_X = 120          # left edge of the square taken from the 320x180 meadow; the schoolhouse sits right of centre
FEET_Y = 110          # where Quill stands, inside the grass band (the ground's top is at 98 in the square)
QUILL_CENTRE_X = 42


def main():
    meadow = Image.open(f"{ART}/Backgrounds/stage1_meadow/stage1_meadow_composite_preview.png").convert("RGBA")
    icon = meadow.crop((CROP_X, 180 - SIZE, CROP_X + SIZE, 180))

    frame = Image.open(f"{ART}/Characters/Player/strips/player_quill_idle.png").convert("RGBA").crop((0, 0, 64, 64))
    left, top, right, bottom = frame.getbbox()
    quill = frame.crop((left, top, right, bottom))
    quill = quill.resize((quill.width * 2, quill.height * 2), Image.NEAREST)
    icon.alpha_composite(quill, (QUILL_CENTRE_X - quill.width // 2, FEET_Y - quill.height))

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    icon.convert("RGB").resize((SIZE * 8, SIZE * 8), Image.NEAREST).save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
