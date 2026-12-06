"""Makes Quill's graduation animations: his victory frames redrawn in a full graduation gown (toga) with a stole,
one outfit per school level (each world ends in its own graduation, following Philippine K-12). The tunic, belt and
legs become one gown down to the boots; the red scarf takes the stole's colour.
  graduate             Senior High (World 3, the final one for now): dark gown, gold stole
  graduate_elementary  Elementary (World 1): white gown, green stole
  graduate_juniorhigh  Junior High moving-up (World 2): maroon gown, silver stole
  graduate_college     College (World 4): black gown, maroon stole
  graduate_doctorate   Doctorate (World 5, the final one): royal blue gown, gold stole
Run from the project root: python Docs/make_graduate_quill.py (needs Pillow). Writes
Art/Characters/Player/strips/player_quill_<name>.png, adds a looping animation of each name to
player_quill_animations.json, and saves graduate_preview.png (5x, not imported)."""
import json
from PIL import Image

PLAYER = "Assets/TriviaAttack/Art/Characters/Player"
FRAME = 64

OUTLINE = (24, 20, 37)

# name: ((gown light, gown, gown dark), (stole, stole dark))
OUTFITS = {
    "graduate": (((74, 70, 108), (46, 42, 72), (32, 29, 52)), ((255, 206, 58), (222, 160, 30))),
    "graduate_elementary": (((252, 252, 255), (226, 228, 238), (186, 188, 206)), ((120, 214, 90), (62, 150, 64))),
    "graduate_juniorhigh": (((184, 62, 84), (140, 36, 58), (100, 24, 42)), ((236, 238, 246), (168, 172, 192))),
    "graduate_college": (((70, 66, 78), (44, 41, 50), (28, 26, 34)), ((176, 46, 70), (120, 26, 46))),
    "graduate_doctorate": (((92, 126, 230), (52, 86, 196), (34, 58, 150)), ((255, 206, 58), (222, 160, 30))),
}

# Quill's own colours, as drawn in the pack.
TUNIC = [(92, 150, 240), (52, 110, 214), (34, 72, 160)]   # light, mid, dark
LEGS = [(48, 52, 92), (34, 36, 66)]                       # mid, dark
BELT = (110, 64, 36)
SCARF = [(232, 72, 60), (178, 44, 44)]
BOOTS = {(96, 56, 32), (128, 76, 44)}


def rows_with(frame, colours):
    return [y for y in range(FRAME) if any(frame.getpixel((x, y))[:3] in colours and frame.getpixel((x, y))[3]
                                           for x in range(FRAME))]


def dress(frame, outfit):
    """Redraws one 64x64 victory frame in the outfit's gown and stole."""
    (GOWN_LIGHT, GOWN, GOWN_DARK), (GOLD, GOLD_DARK) = outfit
    tunic = dict(zip(TUNIC, (GOWN_LIGHT, GOWN, GOWN_DARK)))
    legs = dict(zip(LEGS, (GOWN, GOWN_DARK)))
    scarf = dict(zip(SCARF, (GOLD, GOLD_DARK)))
    px = frame.load()
    belt_rows = rows_with(frame, {BELT})
    leg_rows = rows_with(frame, set(LEGS))
    boot_top = min(rows_with(frame, BOOTS))

    for y in range(FRAME):
        for x in range(FRAME):
            r, g, b, a = px[x, y]
            if not a:
                continue
            c = (r, g, b)
            if c in tunic:
                px[x, y] = tunic[c] + (255,)
            elif c in scarf:
                px[x, y] = scarf[c] + (255,)
            elif c in legs:
                px[x, y] = legs[c] + (255,)
            elif y in belt_rows and c != OUTLINE:
                px[x, y] = GOWN + (255,)   # belt and buckle disappear under the gown

    # Close the gap between the legs so the gown reads as one robe down to the boots.
    for y in range(min(leg_rows), boot_top):
        xs = [x for x in range(FRAME) if px[x, y][3]]
        left, right = min(xs), max(xs)
        for x in range(left + 1, right):
            px[x, y] = GOWN_DARK + (255,)
        px[left, y] = OUTLINE + (255,)
        px[right, y] = OUTLINE + (255,)

    # A gold stole hanging down the front (the right side, which faces the viewer) from the collar to the hem.
    gown = {GOWN_LIGHT, GOWN, GOWN_DARK}
    top = min(y for y in range(FRAME) if any(px[x, y][:3] in gown and px[x, y][3] for x in range(FRAME)))
    for y in range(top, boot_top):
        xs = [x for x in range(FRAME) if px[x, y][3] and px[x, y][:3] in gown]
        if len(xs) < 6:
            continue
        right = max(xs)
        px[right - 3, y] = GOLD + (255,)
        px[right - 2, y] = GOLD_DARK + (255,)


def main():
    victory = Image.open(f"{PLAYER}/strips/player_quill_victory.png").convert("RGBA")
    path = f"{PLAYER}/player_quill_animations.json"
    with open(path, encoding="utf-8") as f:
        sheet = json.load(f)

    strips = [victory]
    for name, outfit in OUTFITS.items():
        strip = victory.copy()
        for i in range(victory.width // FRAME):
            frame = strip.crop((i * FRAME, 0, (i + 1) * FRAME, FRAME))
            dress(frame, outfit)
            strip.paste(frame, (i * FRAME, 0))
        strip.save(f"{PLAYER}/strips/player_quill_{name}.png")
        strips.append(strip)
        sheet["animations"] = [a for a in sheet["animations"] if a["name"] != name]
        sheet["animations"].append({
            "name": name,
            "strip": f"strips/player_quill_{name}.png",
            "frames": victory.width // FRAME,
            "fps": 6,
            "loop": True,
        })
        print(f"wrote player_quill_{name}.png and its animation entry")
    with open(path, "w", encoding="utf-8") as f:
        json.dump(sheet, f, indent=2)

    preview = Image.new("RGBA", (victory.width, FRAME * len(strips)), (90, 90, 110, 255))
    for row, strip in enumerate(strips):
        preview.alpha_composite(strip, (0, row * FRAME))
    preview.resize((preview.width * 5, preview.height * 5), Image.NEAREST).save("graduate_preview.png")


if __name__ == "__main__":
    main()
