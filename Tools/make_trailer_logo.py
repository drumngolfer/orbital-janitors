"""Draws the trailer's logo card (needs Python with pillow).
Run:  python Tools/make_trailer_logo.py [where to save it]
"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "..", "Assets", "Trailer", "TrailerLogo.png")
CREAM, INK = (250, 241, 218), (24, 26, 34)
ORANGE, YELLOW, TEAL, RED = (226, 92, 30), (243, 178, 44), (24, 128, 130), (190, 44, 32)
S = 2                       # drawn twice as big, then shrunk, for smooth edges
W, H = 2000 * S, 1000 * S


def font(px):
    f = ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf", px)
    f.set_variation_by_name("Bold")
    return f


def line(text, px, y, gap):
    """Letter shapes, evenly spaced and centred, as a mask. Returns the mask and each letter's box."""
    f, m = font(px), Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(m)
    widths = [d.textlength(c, font=f) for c in text]
    x = (W - sum(widths) - gap * (len(text) - 1)) / 2
    boxes = []
    for c, w in zip(text, widths):
        if c != "@": d.text((x, y), c, font=f, fill=255)
        boxes.append((x, w))
        x += w + gap
    return m, boxes, f


top, boxes, f1 = line("@RBITAL", 400 * S, 60 * S, 14 * S)
bottom, _, f2 = line("JANITORS", 400 * S, 430 * S, 10 * S)
letters = Image.new("L", (W, H), 0)
letters.paste(255, mask=top); letters.paste(255, mask=bottom)

# The O is a planet with a ring round it
ox, ow = boxes[0]
cap = ImageDraw.Draw(top).textbbox((0, 60 * S), "R", font=f1)
cy, r = (cap[1] + cap[3]) / 2, (cap[3] - cap[1]) / 2 * 1.04
cx = ox + ow - r - 2 * S
planet = Image.new("L", (W, H), 0)
ImageDraw.Draw(planet).ellipse([cx - r, cy - r, cx + r, cy + r], fill=255)


def ring(rx, ry, wide, back):
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], outline=255, width=wide)
    half = Image.new("L", (W, H), 0)
    ImageDraw.Draw(half).rectangle([0, 0, W, cy] if back else [0, cy, W, H], fill=255)
    m = Image.composite(m, Image.new("L", (W, H), 0), half)
    return m.rotate(17, center=(cx, cy), resample=Image.BICUBIC)


front = ring(r * 1.62, r * 0.42, int(r * .17), False)
behind = ring(r * 1.62, r * 0.42, int(r * .17), True)
shape = letters.copy()
for m in (planet, front, behind): shape.paste(255, mask=m)

img = Image.new("RGBA", (W, H), (0, 0, 0, 0))


def lay(colour, mask, dx=0, dy=0):
    layer = Image.new("RGBA", (W, H), colour + (255,))
    moved = Image.new("L", (W, H), 0); moved.paste(mask, (int(dx), int(dy)))
    img.paste(layer, (0, 0), moved)


# Three stripes of shadow, the way signs were painted in the seventies
step, bands = 13 * S, (ORANGE, YELLOW, TEAL)
deep = step * 3
fat = shape.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MaxFilter(9))
for k in range(deep + 10 * S, -1, -2): lay(INK, fat, k * .55, k)
for k in range(deep, 0, -2): lay(bands[min(2, (k - 1) // step)], shape, k * .55, k)
lay(INK, fat)
lay(YELLOW, behind)
lay(ORANGE, planet)
bandd = Image.new("L", (W, H), 0); q = ImageDraw.Draw(bandd)
for y0, y1 in ((-.62, -.40), (-.18, .10), (.52, .70)): q.rectangle([cx - r, cy + y0 * r, cx + r, cy + y1 * r], fill=255)
bandd = bandd.rotate(17, center=(cx, cy))
lay(RED, Image.composite(bandd, Image.new("L", (W, H), 0), planet))
edge = Image.composite(front.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MaxFilter(5)), Image.new("L", (W, H), 0), planet)
lay(INK, edge); lay(YELLOW, front)
lay(CREAM, letters)

d = ImageDraw.Draw(img)
def star(x, y, s):
    p = []
    for i in range(8):
        a, l = math.pi / 4 * i, s if i % 2 == 0 else s * .28
        p.append((x + math.sin(a) * l, y - math.cos(a) * l))
    d.polygon(p, fill=CREAM)
star(cx + r * .95, cy - r * 1.28, 34 * S); star(W - 150 * S, 90 * S, 40 * S); star(W - 90 * S, 190 * S, 20 * S)

img = img.resize((W // S, H // S), Image.LANCZOS)
img = img.crop(img.getbbox())
img.save(OUT)
print(OUT, img.size)
