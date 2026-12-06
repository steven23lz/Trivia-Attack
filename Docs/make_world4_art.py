"""Turns the World 4 (Globe Garden) images made with the Blueprint Studio asset generator (Docs/generated/) into game
art, with the same steps as make_world2_art.py (whose helpers it uses).

Run from the project root: python Docs/make_world4_art.py (needs Pillow). Writes
  Art/Backgrounds/stage4_garden/stage4_garden_sky.png (the whole backdrop; the stage has no far or ground layer)
  Art/Characters/Enemies/Brushling/ (48x48, faces left) strips and enemy_brushling_animations.json
  Art/Characters/Enemies/Mapmoth/ (56x56, faces left, flies) strips and enemy_mapmoth_animations.json
  Art/Characters/Bosses/Globulous/ (88x88, faces left) strips and boss_globulous_animations.json
  Art/VFX/vfx_paint_ball.png (the paint ball Globulous throws)
  Docs/world4_preview.png (not imported)
"""
import os
import sys
from collections import deque

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from make_world2_art import (ART, SRC, Pose, apply_palette, centroid_x, faded, flash, frame, key_magenta, scaled,
                             save_character, shared_palette, split_poses)
from make_world3_art import make_backdrop

# Garden: 1360x768 -> 320x181. The stone path's top edge lands at y 142; moving the image down 3 px puts it 35 px
# above the bottom like the lab and the museum, so fighters (feet at y 30) stand on the path.
GARDEN_SHIFT_DOWN = 3


def split_touching(img, count):
    """
    Splits poses that overlap in x (so split_poses keeps them as one) by 8-connected pieces: the `count` biggest
    pieces are the bodies, and every smaller piece (a leaf, a drop, a held paint ball) joins the body whose middle
    is nearest. Returns the poses left to right, each cropped to its bounding box.
    """
    alpha = img.getchannel("A").load()
    w, h = img.size
    label = [[-1] * w for _ in range(h)]
    pieces = []   # (pixel count, min x, max x, [(x, y)])
    for y0 in range(h):
        for x0 in range(w):
            if not alpha[x0, y0] or label[y0][x0] >= 0:
                continue
            index, pixels, queue = len(pieces), [], deque([(x0, y0)])
            label[y0][x0] = index
            while queue:
                x, y = queue.popleft()
                pixels.append((x, y))
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h and alpha[nx, ny] and label[ny][nx] < 0:
                            label[ny][nx] = index
                            queue.append((nx, ny))
            xs = [p[0] for p in pixels]
            pieces.append((len(pixels), min(xs), max(xs), pixels))
    bodies = sorted(sorted(pieces, key=lambda p: -p[0])[:count], key=lambda p: p[1])
    groups = [[b] for b in bodies]
    for piece in pieces:
        if any(piece is b for b in bodies):
            continue
        middle = (piece[1] + piece[2]) / 2
        nearest = min(range(count), key=lambda i: abs((bodies[i][1] + bodies[i][2]) / 2 - middle))
        groups[nearest].append(piece)
    src = img.load()
    poses = []
    for group in groups:
        out = Image.new("RGBA", img.size, (0, 0, 0, 0))
        px = out.load()
        for _, _, _, pixels in group:
            for x, y in pixels:
                px[x, y] = src[x, y]
        poses.append(out.crop(out.getbbox()))
    return poses


def globulous_poses():
    """idle, attack, cast, hurt and the paint ball, from the sheet (attack and cast touch, so they're split apart)."""
    columns = split_poses(key_magenta(Image.open(f"{SRC}/globulous_sheet.png")))
    widest = max(range(len(columns)), key=lambda i: columns[i].width)
    pieces = columns[:widest] + split_touching(columns[widest], 2) + columns[widest + 1:]
    assert len(pieces) == 5, f"expected idle, attack, cast, hurt and the ball; found {len(pieces)} pieces"
    return pieces


is_ocean = lambda p: p[2] > p[0] + 60 and p[2] > p[1] + 15          # the globe's blue seas
is_wood = lambda p: p[0] > p[2] + 40 and p[1] > p[2] and p[0] < 200   # the brush's wooden handle


def make_brushling():
    """48x48 enemy that hops on its little legs. Poses: idle, attack (with a paint splash), hurt."""
    size, scale = 48, 0.093
    poses = split_poses(key_magenta(Image.open(f"{SRC}/brushling_sheet.png")))
    palette = shared_palette(poses, 28)   # the rainbow bristles need the colours
    made = []
    for img in poses:
        small = scaled(apply_palette(img, palette), scale)
        made.append(Pose(small, (centroid_x(small, is_wood), small.height)))
    idle, attack, hurt = made
    spot = (28, size)   # the handle right of centre: the splash flies out to the left
    clips = [
        ("idle", [frame(size, idle, spot, dy=d) for d in (0, -1, -2, -1)], 6, True),
        # Hit on frame 2 (0-based), like the pack's enemies.
        ("attack", [frame(size, idle, spot, dx=2), frame(size, attack, spot), frame(size, attack, spot, dx=-2),
                    frame(size, attack, spot, dx=-1)], 10, False),
        ("hurt", [frame(size, hurt, spot, dx=1, img=flash(hurt.img)), frame(size, hurt, spot)], 10, False),
        ("death", [frame(size, hurt, spot, dy=d, img=faded(hurt.img, a))
                   for d, a in ((0, 1.0), (2, 0.75), (5, 0.5), (9, 0.25))], 8, False),
    ]
    return save_character(f"{ART}/Characters/Enemies/Brushling", "enemy_brushling", size, clips)


def make_mapmoth():
    """
    56x56 flying enemy whose wings are old maps. Its wings and body share the parchment colours, so the poses are
    lined up on its eye (measured on the scaled poses, as fractions of each pose's size). Poses: idle, attack (a dive
    with a golden dust trail behind it), hurt (wings folded).
    """
    size, scale = 56, 0.11
    poses = split_poses(key_magenta(Image.open(f"{SRC}/mapmoth_sheet.png")))
    palette = shared_palette(poses, 28)
    eyes = [(0.23, 0.67), (0.2, 0.69), (0.28, 0.46)]   # idle, attack, hurt
    made = []
    for img, (fx, fy) in zip(poses, eyes):
        small = scaled(apply_palette(img, palette), scale)
        made.append(Pose(small, (small.width * fx, small.height * fy)))
    idle, attack, hurt = made
    spot = (13, 38)   # the eye: wings and trail spread out to the right, its lowest point ~6 px above the foot
    clips = [
        ("idle", [frame(size, idle, spot, dy=d) for d in (0, -1, -2, -1)], 7, True),
        # Hit on frame 2 (0-based), like the pack's enemies.
        ("attack", [frame(size, idle, spot, dx=2, dy=-1), frame(size, attack, spot), frame(size, attack, spot, dx=-2),
                    frame(size, attack, spot, dx=-1)], 10, False),
        ("hurt", [frame(size, hurt, spot, dx=1, img=flash(hurt.img)), frame(size, hurt, spot)], 10, False),
        ("death", [frame(size, hurt, spot, dy=d, img=faded(hurt.img, a))
                   for d, a in ((0, 1.0), (3, 0.75), (7, 0.5), (12, 0.25))], 8, False),
    ]
    return save_character(f"{ART}/Characters/Enemies/Mapmoth", "enemy_mapmoth", size, clips)


def make_globulous():
    """
    88x88 boss on its globe stand. The sheet's cast pose holds the paint ball over its head, too high for the ~61 px
    under the question panel, so the cast grows the ball in front of the globe at chest height instead, and
    Combatant.Cast throws it from there.
    """
    size, scale = 88, 0.2
    idle_img, attack_img, _, hurt_img, ball_img = globulous_poses()
    palette = shared_palette([idle_img, attack_img, hurt_img] + [ball_img] * 6, 32)
    made = []
    for img in (idle_img, attack_img, hurt_img):
        small = scaled(apply_palette(img, palette), scale)
        made.append(Pose(small, (centroid_x(small, is_ocean), small.height)))
    idle, attack, hurt = made
    reach_left = max(p.anchor[0] for p in made) + 4
    spot = (min(size - 30, max(52, round(reach_left))), size)

    # The paint ball, and where it hangs while charging: in front of (left of) the globe, at its middle.
    ball = scaled(apply_palette(ball_img, palette), 24 / ball_img.height)
    globe_radius = idle.img.width / 2
    ball_centre = (round(spot[0] - globe_radius - ball.width / 2 - 2), round(size - idle.img.height * 0.62))

    def with_ball(base, fraction):
        art = ball if fraction >= 1 else scaled(ball, fraction)
        out = base.copy()
        out.alpha_composite(art, (ball_centre[0] - art.width // 2, ball_centre[1] - art.height // 2))
        return out

    def breathe(pose):
        """The globe above the stand's foot sinks 1 px; the foot stays put."""
        foot = pose.img.height - 8
        out = Image.new("RGBA", pose.img.size, (0, 0, 0, 0))
        out.paste(pose.img.crop((0, foot, pose.img.width, pose.img.height)), (0, foot))
        body = pose.img.crop((0, 0, pose.img.width, foot))
        out.paste(body, (0, 1), body)
        return out

    still = frame(size, idle, spot)
    clips = [
        ("idle", [still, frame(size, idle, spot, img=breathe(idle))] * 2, 5, True),
        # Hit on frame 3 (0-based), like the other bosses.
        ("attack", [still, frame(size, idle, spot, dx=2), frame(size, attack, spot, dx=1),
                    frame(size, attack, spot, dx=-1), frame(size, attack, spot), still], 10, False),
        # The last frame holds the full ball; Combatant.Cast throws it from there.
        ("cast", [still, with_ball(still, 0.45), with_ball(still, 0.75), with_ball(still, 1.0)], 8, False),
        ("hurt", [frame(size, hurt, spot, dx=2, img=flash(hurt.img)), frame(size, hurt, spot, dx=1)], 10, False),
        ("death", [frame(size, hurt, spot, dy=d, img=faded(hurt.img, a))
                   for d, a in ((0, 1.0), (1, 0.85), (3, 0.7), (6, 0.5), (10, 0.3), (15, 0.15))], 7, False),
    ]
    strips = save_character(f"{ART}/Characters/Bosses/Globulous", "boss_globulous", size, clips)

    side = max(ball.size)
    orb = Image.new("RGBA", (side, side), (0, 0, 0, 0))   # square, so the VFX importer slices it as one frame
    orb.paste(ball, ((side - ball.width) // 2, (side - ball.height) // 2), ball)
    orb.save(f"{ART}/VFX/vfx_paint_ball.png")
    print(f"Globulous spot {spot}, idle {idle.img.size}, castOrigin: "
          f"({ball_centre[0] + 0.5 - size / 2:.0f}, {size - (ball_centre[1] + 0.5):.0f})")
    return strips + [orb]


def main():
    backdrop = make_backdrop("world4_globe_garden.png", f"{ART}/Backgrounds/stage4_garden/stage4_garden_sky.png",
                             GARDEN_SHIFT_DOWN)
    brush = make_brushling()
    moth = make_mapmoth()
    boss = make_globulous()

    # Preview: the backdrop with each character's idle frame where battles put them, then every strip, at 3x.
    scene = backdrop.copy()
    scene.alpha_composite(brush[0].crop((0, 0, 48, 48)), (230 - 24, 180 - 30 - 48))
    scene.alpha_composite(boss[0].crop((0, 0, 88, 88)), (130 - 44, 180 - 30 - 88))
    scene.alpha_composite(moth[0].crop((0, 0, 56, 56)), (180 - 28, 180 - 30 - 56))
    rows = [scene] + brush + moth + boss
    width = max(r.width for r in rows)
    preview = Image.new("RGBA", (width, sum(r.height for r in rows)), (200, 220, 255, 255))
    y = 0
    for r in rows:
        preview.alpha_composite(r, (0, y))
        y += r.height
    preview.resize((preview.width * 3, preview.height * 3), Image.NEAREST).save("Docs/world4_preview.png")
    print("wrote World 4 art and Docs/world4_preview.png")


if __name__ == "__main__":
    if "--measure" in sys.argv:
        print("brushling", [p.size for p in split_poses(key_magenta(Image.open(f"{SRC}/brushling_sheet.png")))])
        print("globulous", [p.size for p in globulous_poses()])
    else:
        main()
