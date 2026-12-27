"""Draws the game's icon: the planet from the logo (needs Python with pillow).
Run from the project folder:  python Tools/make_icon.py [another folder to save it in]
Then in Unity: Orbital Janitors > Rebuild Prototype Scene.

Every size is drawn on its own, because the smallest ones need thicker lines and fewer things to stay readable.
"""
import math, os, sys
from PIL import Image, ImageChops, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "..", "Assets", "Textures", "Icon")
CREAM, INK, NIGHT = (250, 241, 218), (24, 26, 34), (18, 44, 58)
ORANGE, YELLOW, TEAL, RED = (226, 92, 30), (243, 178, 44), (24, 128, 130), (190, 44, 32)
SIZES = (1024, 512, 256, 128, 64, 48, 32, 16)
Z = 2048                    # drawn this big, on a grid of 1024, then shrunk for smooth edges
S = Z / 1024


def blank(): return Image.new("L", (Z, Z), 0)


def oval(cx, cy, rx, ry=None):
    ry, m = ry or rx, blank()
    ImageDraw.Draw(m).ellipse([(cx - rx) * S, (cy - ry) * S, (cx + rx) * S, (cy + ry) * S], fill=255)
    return m


def poly(points):
    m = blank()
    ImageDraw.Draw(m).polygon([(x * S, y * S) for x, y in points], fill=255)
    return m


def tile(edge, r):
    m = blank()
    ImageDraw.Draw(m).rounded_rectangle([edge * S, edge * S, Z - edge * S, Z - edge * S], r * S, fill=255)
    return m


def turn(m, angle, cx, cy): return m.rotate(angle, center=(cx * S, cy * S), resample=Image.BICUBIC)


def fat(m, w):
    """The same shape, w wider all round, with round corners: that's how everything gets its outline."""
    q = Z // 2
    small = m.resize((q, q), Image.BOX)
    grown = small
    for i in range(48):
        a = i * math.tau / 48
        grown = ImageChops.lighter(grown, ImageChops.offset(small, round(math.cos(a) * w * S / 2), round(math.sin(a) * w * S / 2)))
    return ImageChops.lighter(grown.resize((Z, Z), Image.BICUBIC).point(lambda v: max(0, min(255, (v - 96) * 4))), m)


def half_ring(cx, cy, rx, ry, w, angle, back):
    m = ImageChops.subtract(oval(cx, cy, rx, ry), oval(cx, cy, rx - w, ry - w * .62))
    half = blank()
    ImageDraw.Draw(half).rectangle([0, 0, Z, cy * S] if back else [0, cy * S, Z, Z], fill=255)
    return turn(ImageChops.multiply(m, half), angle, cx, cy)


def star(cx, cy, r, thin=.22):
    return poly([(cx + math.cos(i * math.pi / 4) * r * (thin if i % 2 else 1), cy + math.sin(i * math.pi / 4) * r * (thin if i % 2 else 1)) for i in range(8)])


def draw(px):
    small, tiny = px <= 48, px <= 16
    img = Image.new("RGBA", (Z, Z), (0, 0, 0, 0))
    def lay(mask, colour): img.paste(colour + (255,), (0, 0, Z, Z), mask)

    edge = 0 if tiny else 24
    inside = tile(edge + (0 if tiny else 24), 178)
    lay(tile(edge, 200), INK); lay(inside, NIGHT)
    if not tiny:                                    # the stripes from the signs in the hangar
        for i, c in enumerate((ORANGE, YELLOW, TEAL)):
            y = i * 78
            lay(ImageChops.multiply(inside, poly([(0, 781 + y), (1024, 549 + y), (1024, 629 + y), (0, 861 + y)])), c)

    cx, cy, r = (512, 512, 300) if tiny else (512, 505, 280) if small else (512, 500, 268)
    line, wide, tilt = 44 if tiny else 28 if small else 18, 130 if tiny else 88 if small else 74, 17
    reach = 1.62 if tiny else 1.6
    back, front = (half_ring(cx, cy, r * reach, r * .5, wide, tilt, b) for b in (True, False))
    lay(fat(back, line), INK); lay(back, YELLOW)
    planet = oval(cx, cy, r)
    lay(fat(planet, line), INK); lay(planet, ORANGE)
    bands = blank()
    for y0, y1 in ((-.62, -.22),) if tiny else ((-.66, -.38), (-.12, .14), (.46, .74)):
        ImageDraw.Draw(bands).rectangle([(cx - r) * S, (cy + y0 * r) * S, (cx + r) * S, (cy + y1 * r) * S], fill=255)
    lay(ImageChops.multiply(turn(bands, tilt, cx, cy), planet), RED)
    if not tiny:
        shade = ImageChops.subtract(planet, oval(cx - r * .2, cy - r * .2, r * 1.06))
        lay(shade.point(lambda v: int(v * .28)), INK)
    lay(fat(front, line), INK); lay(front, YELLOW)
    lay(ImageChops.subtract(back, fat(planet, line)), YELLOW)      # no seam where the ring turns

    for x, y, s in () if tiny else ((250, 238, 138),) if small else ((270, 250, 100), (790, 800, 66)):
        lay(fat(star(x, y, s), line * .8), INK); lay(star(x, y, s), CREAM)
    return img.resize((px, px), Image.LANCZOS)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for px in SIZES: draw(px).save(os.path.join(OUT, f"icon_{px}.png"))
    print("saved", len(SIZES), "sizes in", os.path.normpath(OUT))
