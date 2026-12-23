"""Draws all of Hangar Bay 7's artwork (needs Python with pillow + numpy + scipy).
Run from the project folder:  python Tools/make_textures.py
Then in Unity: Orbital Janitors > Rebuild Prototype Scene.

Every surface gets NAME.png (RGB = paint, alpha = how shiny) and NAME_n.png (normal map).
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter, zoom

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Textures", "Theme")
FONTS = "C:/Windows/Fonts/"

# ---- The palette: change these to re-theme the whole bay ----
CREAM, CREAM2 = (232, 221, 194), (212, 199, 168)
ORANGE, YELLOW, TEAL = (222, 92, 30), (240, 176, 44), (22, 116, 118)
CHAR, STEEL, WHITE = (44, 47, 56), (122, 130, 140), (246, 240, 226)
RED, INK = (190, 44, 32), (28, 30, 36)
rng = np.random.default_rng(7)


def font(px, name="bahnschrift.ttf", bold=True):
    f = ImageFont.truetype(FONTS + name, max(6, int(px)))
    if name.startswith("bahn"):
        try: f.set_variation_by_name("Bold" if bold else "SemiBold Condensed")
        except Exception: pass
    return f


def noise(h, w, cells, octaves=4):
    out, amp, tot = np.zeros((h, w)), 1.0, 0.0
    for o in range(octaves):
        c = cells * 2 ** o
        ch, cw = max(2, int(c * h / max(h, w)) + 2), max(2, int(c * w / max(h, w)) + 2)
        g = zoom(rng.random((ch, cw)), (h / ch * 1.02 + .01, w / cw * 1.02 + .01), order=1)[:h, :w]
        out += g * amp; tot += amp; amp *= .5
    return out / tot


class Sheet:
    """A surface measured in metres, y up. Draws paint, height and gloss together."""
    def __init__(s, w, h, ppm, base, gloss=.75):
        s.w, s.h, s.ppm = w, h, ppm
        s.W, s.H = int(w * ppm), int(h * ppm)
        s.rgb = Image.new("RGB", (s.W, s.H), base)
        s.hgt = Image.new("L", (s.W, s.H), 128)
        s.gls = Image.new("L", (s.W, s.H), int(gloss * 255))
        s.d, s.dh, s.dg = map(ImageDraw.Draw, (s.rgb, s.hgt, s.gls))

    def box(s, x0, y0, x1, y1):
        p = s.ppm
        return [min(x0, x1) * p, s.H - max(y0, y1) * p, max(x0, x1) * p - 1, s.H - min(y0, y1) * p - 1]

    def rect(s, x0, y0, x1, y1, c=None, height=None, gloss=None, r=0):
        b, rr = s.box(x0, y0, x1, y1), r * s.ppm
        for d, v in ((s.d, c), (s.dh, height), (s.dg, None if gloss is None else int(gloss * 255))):
            if v is not None: d.rounded_rectangle(b, rr, fill=v)

    def frame(s, x0, y0, x1, y1, c, width, r=0):
        s.d.rounded_rectangle(s.box(x0, y0, x1, y1), r * s.ppm, outline=c, width=max(1, int(width * s.ppm)))

    def seam(s, x0, y0, x1, y1, w=.018, dark=.55):
        b = s.box(min(x0, x1) - w / 2, min(y0, y1) - w / 2, max(x0, x1) + w / 2, max(y0, y1) + w / 2)
        s.dh.rectangle(b, fill=70)
        cx, cy = int((b[0] + b[2]) / 2), int((b[1] + b[3]) / 2)
        c = s.rgb.getpixel((min(max(cx, 0), s.W - 1), min(max(cy, 0), s.H - 1)))
        s.d.rectangle(b, fill=tuple(int(v * dark) for v in c))

    def panels(s, xs, ys, rivets=True):
        """Seams on a grid, coloured from whatever paint is underneath."""
        a = np.asarray(s.rgb).copy(); ha = np.asarray(s.hgt).copy(); w = max(2, int(.014 * s.ppm))
        for x in xs:
            i = int(np.clip(x * s.ppm, 0, s.W - w)); y0, y1 = s.H - int(ys[-1] * s.ppm), s.H - int(ys[0] * s.ppm)
            a[y0:y1, i:i + w] = a[y0:y1, i:i + w] * .5; ha[y0:y1, i:i + w] = 60
        for y in ys:
            j = int(np.clip(s.H - y * s.ppm, 0, s.H - w)); x0, x1 = int(xs[0] * s.ppm), int(xs[-1] * s.ppm)
            a[j:j + w, x0:x1] = a[j:j + w, x0:x1] * .5; ha[j:j + w, x0:x1] = 60
        s.set(a, ha)
        if rivets:
            for x0, x1 in zip(xs, xs[1:]):
                for y0, y1 in zip(ys, ys[1:]):
                    for x in (x0 + .09, x1 - .09):
                        for y in (y0 + .09, y1 - .09): s.rivet(x, y)

    def set(s, rgb=None, hgt=None):
        if rgb is not None: s.rgb = Image.fromarray(rgb.astype(np.uint8))
        if hgt is not None: s.hgt = Image.fromarray(hgt.astype(np.uint8))
        s.d, s.dh = ImageDraw.Draw(s.rgb), ImageDraw.Draw(s.hgt)

    def rivet(s, x, y, r=.018):
        b = s.box(x - r, y - r, x + r, y + r)
        c = s.rgb.getpixel((int(np.clip(x * s.ppm, 0, s.W - 1)), int(np.clip(s.H - y * s.ppm, 0, s.H - 1))))
        s.d.ellipse(b, fill=tuple(int(v * .78) for v in c)); s.dh.ellipse(b, fill=190)

    def text(s, x, y, t, size, c, anchor="mm", name="bahnschrift.ttf", rot=0, bold=True):
        f = font(size * s.ppm * 1.36, name, bold)   # size = cap height in metres, roughly
        if rot == 0:
            s.d.text((x * s.ppm, s.H - y * s.ppm), t, font=f, fill=c, anchor=anchor); return
        l, tt, r, b = f.getbbox(t); m = Image.new("L", (r + 8, b + 8)); ImageDraw.Draw(m).text((4, 4), t, font=f, fill=255)
        m = m.rotate(rot, expand=True)
        s.rgb.paste(c, (int(x * s.ppm - m.width / 2), int(s.H - y * s.ppm - m.height / 2)), m)

    def hazard(s, x0, y0, x1, y1, c1=YELLOW, c2=INK, pitch=.32):
        b = [int(v) for v in s.box(x0, y0, x1, y1)]
        w, h = max(1, b[2] - b[0]), max(1, b[3] - b[1])
        yy, xx = np.mgrid[0:h, 0:w]
        k = (((xx + yy) / s.ppm) % pitch < pitch / 2)[..., None]
        s.rgb.paste(Image.fromarray(np.where(k, c1, c2).astype(np.uint8)), (b[0], b[1]))

    def disc(s, x, y, r, c=None, width=None, height=None):
        b = s.box(x - r, y - r, x + r, y + r)
        if c is not None:
            if width: s.d.ellipse(b, outline=c, width=int(width * s.ppm))
            else: s.d.ellipse(b, fill=c)
        if height is not None: s.dh.ellipse(b, fill=height)

    def poly(s, pts, c): s.d.polygon([(x * s.ppm, s.H - y * s.ppm) for x, y in pts], fill=c)

    def stripes(s, path, cols, w=.24, gap=.05, r=.9):
        """70s supergraphic: parallel bands following an axis-aligned path with round corners."""
        n = len(cols); step = w + gap
        for k, c in enumerate(cols):
            off = (k - (n - 1) / 2) * step
            pts = []
            for i, p in enumerate(path):
                a = np.subtract(path[i], path[i - 1]) if i else np.subtract(path[1], path[0])
                b = np.subtract(path[i + 1], path[i]) if i < len(path) - 1 else a
                a, b = a / np.linalg.norm(a), b / np.linalg.norm(b)
                na, nb = np.array([-a[1], a[0]]), np.array([-b[1], b[0]])
                if abs(np.dot(a, b)) > .99 or i in (0, len(path) - 1): pts.append(tuple(np.add(p, na * off))); continue
                turn = np.sign(a[0] * b[1] - a[1] * b[0]); cen = np.add(p, -a * r + na * turn * r)
                rr = r - turn * off; st = -na * turn * rr; en = -nb * turn * rr
                for t in np.linspace(0, math.pi / 2, 40): pts.append(tuple(cen + st * math.cos(t) + a * rr * math.sin(t)))
            for a, b in zip(pts, pts[1:]):
                s.d.line([(a[0] * s.ppm, s.H - a[1] * s.ppm), (b[0] * s.ppm, s.H - b[1] * s.ppm)], fill=c, width=int(w * s.ppm))
                rr = w / 2 - .003
                if len(pts) > 2 and a is not pts[0]: s.disc(a[0], a[1], rr, c)

    def save(s, name, wear=.10, edge=.35, bump=3.0, scuffs=60, normal=True):
        a = np.asarray(s.rgb).astype(float); H, W = a.shape[:2]
        n = noise(H, W, 6 * max(s.w, s.h) / 3, 5)
        a *= (1 - wear + 2 * wear * n)[..., None]
        # Corner darkening: cheap ambient occlusion where surfaces meet.
        yy, xx = np.mgrid[0:H, 0:W] / s.ppm
        dist = np.minimum(np.minimum(xx, W / s.ppm - xx), np.minimum(yy, H / s.ppm - yy))
        a *= (1 - edge * np.exp(-dist / (.06 * max(1, min(s.w, s.h)))))[..., None]
        g = np.asarray(s.gls).astype(float) * (.72 + .5 * noise(H, W, 10 * max(s.w, s.h) / 3, 4))
        im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
        for _ in range(int(scuffs)):   # small old scratches
            x, y, an, l = rng.random() * W, rng.random() * H, rng.random() * 6.3, rng.random() * .25 * s.ppm
            px = im.getpixel((int(x), int(y))); k = rng.choice([.86, 1.08])
            d.line([x, y, x + l * math.cos(an), y + l * math.sin(an)], fill=tuple(int(min(255, v * k)) for v in px), width=1)
        im.putalpha(Image.fromarray(np.clip(g, 0, 255).astype(np.uint8)))
        im.save(os.path.join(OUT, name + ".png"))
        if normal:
            z = gaussian_filter(np.asarray(s.hgt).astype(float) / 255, max(.7, s.ppm * .004))
            gy, gx = np.gradient(z); nx, ny = -gx * bump * 4, gy * bump * 4; l = np.sqrt(nx * nx + ny * ny + 1)
            Image.fromarray(np.dstack([(nx / l * .5 + .5) * 255, (ny / l * .5 + .5) * 255, (1 / l * .5 + .5) * 255]).astype(np.uint8)).save(os.path.join(OUT, name + "_n.png"))
        print(name, im.size)


def emblem(s, x, y, r, bg=TEAL, ring=ORANGE):
    """Crew badge: ringed planet with crossed mop."""
    s.disc(x, y, r, WHITE); s.disc(x, y, r * .93, bg)
    S = int(r * 2 * s.ppm); im = Image.new("RGBA", (S * 2, S * 2)); d = ImageDraw.Draw(im); c = S
    d.ellipse([c - .52 * S, c - .52 * S, c + .52 * S, c + .52 * S], fill=YELLOW)
    for k, col in ((-.2, ORANGE), (.12, ORANGE)): d.chord([c - .52 * S, c - .52 * S, c + .52 * S, c + .52 * S], 0, 0, fill=col)
    lay = Image.new("RGBA", im.size); ld = ImageDraw.Draw(lay)
    ld.ellipse([c - .86 * S, c - .2 * S, c + .86 * S, c + .2 * S], outline=ring + (255,), width=int(.075 * S))
    back = lay.copy(); ImageDraw.Draw(back).ellipse([c - .52 * S, c - .56 * S, c + .52 * S, c + .02 * S], fill=(0, 0, 0, 0))
    im.alpha_composite(back.rotate(0)); im = im.rotate(18)
    mop = Image.new("RGBA", im.size); md = ImageDraw.Draw(mop)
    md.rounded_rectangle([c - .035 * S, c - .80 * S, c + .035 * S, c + .35 * S], .03 * S, fill=WHITE)
    md.rounded_rectangle([c - .2 * S, c + .3 * S, c + .2 * S, c + .4 * S], .03 * S, fill=CHAR)
    for i in range(7):
        xx = c - .2 * S + i * .4 * S / 6
        md.line([xx, c + .4 * S, c + (xx - c) * 1.45, c + .74 * S], fill=WHITE, width=int(.06 * S))
    im.alpha_composite(mop.rotate(-38)); im = im.resize((S, S), Image.LANCZOS)
    s.rgb.paste(im, (int(x * s.ppm - S / 2), int(s.H - y * s.ppm - S / 2)), im)


def wall_base():
    s = Sheet(20, 5, 204.8, CREAM)
    s.rect(0, 4.62, 20, 5, CREAM2)
    s.rect(0, 0, 20, 1.0, CHAR, gloss=.5)                       # kick panel
    for i in range(100):                                        # ribs
        s.rect(i * .2 + .06, .16, i * .2 + .14, .84, tuple(int(v * 1.22) for v in CHAR), height=185, r=.03)
    s.rect(0, 1.0, 20, 1.07, WHITE)
    return s


def finish_wall(s, name):
    s.panels([0, 2.5, 5, 7.5, 10, 12.5, 15, 17.5, 20], [1.07, 2.85, 4.62])
    for i in range(8):                                          # vents along the top
        x = i * 2.5 + .55
        s.rect(x, 4.72, x + 1.4, 4.9, (70, 70, 72), height=80, r=.04)
        for k in range(9): s.rect(x + .08 + k * .15, 4.745, x + .15 + k * .15, 4.875, INK, height=30)
    s.save(name, scuffs=500, edge=.30)


BANDS = [TEAL, YELLOW, ORANGE]

def walls():
    s = wall_base()                                             # NORTH: the big bay number
    s.stripes([(0, 1.75), (5.2, 1.75), (5.2, 3.7), (20, 3.7)], BANDS, r=.75)
    s.rect(6.6, 1.25, 13.4, 4.55, CREAM)
    s.text(8.55, 2.85, "BAY", 1.3, CHAR); s.disc(12.1, 2.85, 1.42, ORANGE); s.disc(12.1, 2.85, 1.27, WHITE, .06)
    s.text(12.1, 2.82, "7", 1.75, WHITE)
    s.text(16.9, 2.45, "CARGO & REPAIRS", .30, CHAR); s.text(16.9, 2.0, "KEEP IT SHINY", .20, ORANGE)
    s.text(2.5, 3.6, "TO ALL ROOMS", .26, ORANGE)
    finish_wall(s, "wall_north")

    s = wall_base()                                             # SOUTH: crew wall
    s.stripes([(0, 3.8), (3.4, 3.8), (3.4, 1.75), (20, 1.75)], BANDS, r=.75)
    emblem(s, 6.6, 3.3, 1.15)
    s.text(12.55, 3.62, "ORBITAL JANITORS", .62, CHAR); s.text(12.55, 2.72, "NO JOB TOO SPACEY", .27, ORANGE)
    finish_wall(s, "wall_south")

    s = wall_base()                                             # EAST: airlock. left edge is z=+10
    s.stripes([(0, 1.75), (20, 1.75)], BANDS)
    s.text(4.2, 3.45, "FUEL", .55, CHAR); s.text(4.2, 2.8, "NO SPARKS. NO SMOKING. NO SINGING.", .15, RED)
    s.hazard(7.75, 1.07, 8.05, 4.62); s.hazard(11.95, 1.07, 12.25, 4.62); s.rect(8.05, 1.07, 11.95, 4.62, CREAM2)
    s.text(15.6, 3.45, "AIRLOCK 2", .52, CHAR)
    s.poly([(13.35, 3.45), (13.85, 3.8), (13.85, 3.1)], ORANGE); s.text(15.6, 2.8, "SUIT ON BEFORE DOOR OPEN", .16, RED)
    finish_wall(s, "wall_east")

    s = wall_base()                                             # WEST: mural. left edge is z=-10
    s.stripes([(0, 1.75), (20, 1.75)], BANDS)
    s.text(4.5, 3.75, "CREW LOCKERS", .34, CHAR)
    cx, cy = 13.0, 1.16                                         # setting planet behind the bands
    for r, c in ((3.3, CREAM2), (2.75, YELLOW), (2.2, ORANGE), (1.6, RED)):
        s.d.pieslice(s.box(cx - r, cy - r, cx + r, cy + r), 180, 360, fill=c)
    s.stripes([(0, 1.4), (20, 1.4)], [TEAL], w=.5)
    for x, y, r in ((8.3, 3.9, .07), (9.1, 3.2, .05), (17.2, 3.8, .08), (18.4, 3.1, .05), (17.8, 2.5, .05), (7.6, 3.0, .04), (19.0, 4.1, .05)):
        s.poly([(x, y + r * 3), (x + r * .7, y + r * .7), (x + r * 3, y), (x + r * .7, y - r * .7), (x, y - r * 3), (x - r * .7, y - r * .7), (x - r * 3, y), (x - r * .7, y + r * .7)], CHAR)
    finish_wall(s, "wall_west")


def floor():
    base = (134, 139, 144); s = Sheet(20, 20, 204.8, base, .55)
    P = lambda x, z: (x + 10, z + 10)
    for i in range(10):
        for j in range(10):
            k = rng.uniform(.93, 1.06); s.rect(i * 2, j * 2, i * 2 + 2, j * 2 + 2, tuple(int(v * k) for v in base))
    # tread pattern
    t = .125; n = int(t * s.ppm); yy, xx = np.mgrid[0:s.H, 0:s.W]
    u, v = (xx + yy) / 1.414 / n, (xx - yy) / 1.414 / n
    chk = (np.floor(u / 1) + np.floor(v / 1)) % 2
    fu, fv = u % 1 - .5, v % 1 - .5
    tread = np.where(chk > 0, (fu / .42) ** 2 + (fv / .12) ** 2, (fu / .12) ** 2 + (fv / .42) ** 2) < 1
    s.set(hgt=np.where(tread, 158, 128))
    # perimeter walkway
    s.frame(*P(-8.6, -8.6), *P(8.6, 8.6), YELLOW, .11, r=.8)
    # landing pad
    x, y = P(0, 0)
    s.disc(x, y, 3.3, (92, 98, 106)); s.disc(x, y, 3.3, WHITE, .10); s.disc(x, y, 3.02, ORANGE, .26); s.disc(x, y, 2.55, TEAL, .10)
    s.text(x, y, "OJ", 1.7, WHITE)
    for a in range(0, 360, 45):
        c, q = math.cos(math.radians(a)), math.sin(math.radians(a))
        s.d.line([((x + c * 3.45) * s.ppm, s.H - (y + q * 3.45) * s.ppm), ((x + c * 3.85) * s.ppm, s.H - (y + q * 3.85) * s.ppm)], fill=WHITE, width=int(.12 * s.ppm))
    # parking corners round the cargo
    for cx, cz, w, d, tag in ((-5, 3, 2, 2, "A"), (-2.9, 4.2, 1.5, 1.5, "B"), (5, -2, 3, 2, "C"), (4, 6, 3.2, 2, "SOLAR")):
        x0, y0 = P(cx - w / 2 - .22, cz - d / 2 - .22); x1, y1 = P(cx + w / 2 + .22, cz + d / 2 + .22)
        for (px, sx) in ((x0, 1), (x1, -1)):
            for (py, sy) in ((y0, 1), (y1, -1)):
                s.rect(px, py, px + sx * .5, py + sy * .09, YELLOW); s.rect(px, py, px + sx * .09, py + sy * .5, YELLOW)
        s.text((x0 + x1) / 2, y0 - .2, tag, .2, YELLOW)
    s.hazard(*P(8.75, -2.2), *P(9.95, 2.2), pitch=.6)           # airlock apron
    for z in (-6.6, -5.3):                                      # way in
        for k in (-1, 1): s.poly([P(k * .0, z + .55), P(k * .55, z), P(k * .55, z - .3), P(0, z + .25)], WHITE)
    s.text(*P(0, -8.05), "MIND THE GAP. IT IS SPACE.", .17, WHITE)
    s.panels([i * 2 for i in range(11)], [i * 2 for i in range(11)])
    s.save("floor", scuffs=2500, wear=.13, edge=.4, bump=1.6)


def crate(name, w, h, col, dark, big, line1, line2, top=False, logo=None):
    s = Sheet(w, h, 400, dark, .6); m = .11
    s.rect(0, 0, w, h, dark, height=170)
    s.rect(m, m, w - m, h - m, col, height=110, r=.05)
    n = max(2, round((w - 2 * m) / .32))
    step = (w - 2 * m) / n
    for i in range(1, n):                                       # pressed ribs
        x = m + i * step; s.rect(x - .035, m + .1, x + .035, h - m - .1, tuple(int(v * .93) for v in col), height=150, r=.03)
    if top:
        s.rect(w * .5 - .35, h * .5 - .25, w * .5 + .35, h * .5 + .25, dark, height=140, r=.06)
        s.text(w / 2, h / 2, big, .22, YELLOW)
        for x in (m + .06, w - m - .30): s.hazard(x, h / 2 - .3, x + .24, h / 2 + .3, pitch=.2)
    else:
        lw, lh = min(w - .42, 1.55), min(h - .5, .86); cx, cy = w / 2, h / 2 + .02
        s.rect(cx - lw / 2, cy - lh / 2, cx + lw / 2, cy + lh / 2, WHITE, height=150, r=.04)
        s.rect(cx - lw / 2, cy - lh / 2, cx + lw / 2, cy - lh / 2 + lh * .26, dark, r=.0)
        f = min(lh * .30, lw / max(1, len(line1)) * 1.12)
        s.text(cx, cy + lh * .2, line1, f, INK); s.text(cx, cy - lh * .1, line2, min(lh * .1, lw / len(line2) * 1.25), RED if "!" in line2 else dark)
        s.text(cx, cy - lh * .375, "OJ FREIGHT  " + big, lh * .1, YELLOW)
    for x in (.055, w - .055):
        for k in range(int(h / .25)): s.rivet(x, .12 + k * (h - .24) / max(1, int(h / .25) - 1), .02)
    s.save(name, scuffs=40, wear=.10, edge=.25)


def crates():
    A = ((224, 98, 34), (120, 44, 20), "A-01", "NOODLES", "9,000 PORTIONS. KEEP UPRIGHT")
    B = ((30, 128, 128), (12, 58, 62), "B-07", "MOPS", "SPARE HEADS, ASSORTED")
    C = ((230, 218, 188), (58, 62, 72), "C-22", "DO NOT OPEN", "WE MEAN IT THIS TIME!")
    D = ((240, 178, 48), (112, 74, 16), "D-03", "PLANTS", "TALK TO THEM NICELY")
    for n, (w, d, h), k in (("a", (2, 2, 1.5), A), ("b", (1.5, 1.5, 1.0), B), ("c", (3, 2, 2), C), ("ctop", (1.5, 1.5, 1.2), D)):
        crate(f"crate_{n}_front", w, h, *k)
        if w != d: crate(f"crate_{n}_side", d, h, *k)
        crate(f"crate_{n}_top", w, d, *k, top=True)


def solar():
    s = Sheet(3, 1.8, 400, (196, 200, 204), .9); s.rect(.05, .05, 2.95, 1.75, (10, 18, 44))
    nx, ny = 10, 6; cw, ch = 2.88 / nx, 1.68 / ny
    for i in range(nx):
        for j in range(ny):
            x, y = .06 + i * cw, .06 + j * ch; k = rng.uniform(.85, 1.2)
            s.rect(x + .012, y + .012, x + cw - .012, y + ch - .012, tuple(int(v * k) for v in (22, 48, 122)), height=140, r=.03)
            for q in (1, 2, 3): s.rect(x + cw * q / 4 - .002, y + .012, x + cw * q / 4 + .002, y + ch - .012, (120, 140, 180))
    s.save("solar", scuffs=10, edge=.1, wear=.05)


def signs():
    def glow(name, w, h, bg, fn):
        s = Sheet(w, h, 300, bg); fn(s); s.rgb.save(os.path.join(OUT, name + ".png")); print(name)
    def spill(s):
        s.frame(.03, .03, 2.37, .97, ORANGE, .03, .06)
        s.text(.85, .67, "DAYS SINCE", .17, WHITE); s.text(.85, .33, "LAST SPILL", .17, WHITE)
        s.rect(1.68, .16, 2.22, .84, (70, 8, 4), r=.05); s.text(1.95, .5, "0", .48, (255, 70, 36))
    glow("sign_spill", 2.4, 1.0, (16, 18, 24), spill)
    def screen(s):
        s.rect(0, 0, 1.2, .8, (4, 34, 36)); s.rect(0, .66, 1.2, .8, (20, 130, 128)); s.text(.6, .73, "UPGRADE TERMINAL", .055, WHITE)
        for i, (t, w) in enumerate((("GADGETS", .7), ("REGRETS", .45), ("COFFEE", .06))):
            y = .54 - i * .16; s.text(.07, y, t, .045, (130, 240, 226), "lm"); s.rect(.6, y - .03, 1.12, y + .03, (8, 66, 68)); s.rect(.6, y - .03, .6 + .52 * w, y + .03, YELLOW if w > .1 else RED)
        s.text(.6, .07, "COME IN, WE ARE OPEN", .045, YELLOW)
    glow("screen_terminal", 1.2, .8, INK, screen)
    def exitl(s):
        s.rect(0, 0, 1.6, .4, (6, 60, 58)); s.text(.8, .2, "AIRLOCK 2", .17, (170, 255, 240))
    glow("sign_airlock", 1.6, .4, INK, exitl)
    def poster1(s):
        s.rect(0, 0, 1, 1.4, YELLOW); s.disc(.5, .82, .38, ORANGE); s.disc(.5, .82, .27, RED); emblem(s, .5, .82, .22)
        s.text(.5, 1.29, "MOP. RINSE.", .085, CHAR); s.text(.5, .27, "REPEAT.", .15, CHAR); s.text(.5, .1, "UNION OF ORBITAL JANITORS", .035, CHAR); s.frame(.02, .02, .98, 1.38, WHITE, .02)
    glow("poster_repeat", 1, 1.4, YELLOW, poster1)
    def poster2(s):
        s.rect(0, 0, 1, 1.4, TEAL)
        for i in range(12):
            a, b = math.radians(i * 30), math.radians(i * 30 + 15)
            s.poly([(.5, .78), (.5 + 1.5 * math.cos(a), .78 + 1.5 * math.sin(a)), (.5 + 1.5 * math.cos(b), .78 + 1.5 * math.sin(b))], (30, 134, 134))
        s.rect(0, 0, 1, .36, CREAM); s.rect(0, 1.2, 1, 1.4, CREAM)
        s.disc(.5, .76, .24, WHITE); s.rect(.33, .68, .67, .88, INK, r=.09); s.rect(.38, .8, .5, .84, (120, 220, 230), r=.02)
        s.text(.5, 1.3, "SMILE!", .1, ORANGE); s.text(.5, .24, "DUST CAN", .09, CHAR); s.text(.5, .1, "SENSE FEAR", .09, CHAR)
    glow("poster_smile", 1, 1.4, TEAL, poster2)
    for i, (c, t) in enumerate(((ORANGE, "1"), ((60, 150, 200), "2"), ((110, 170, 70), "3"), ((206, 82, 134), "4"))):
        def lk(s, c=c, t=t):
            s.rect(0, 0, .7, 2.1, c); s.frame(.03, .03, .67, 2.07, tuple(int(v * .72) for v in c), .015)
            for k in range(5): s.rect(.18, 1.78 + k * .045, .52, 1.80 + k * .045, tuple(int(v * .4) for v in c))
            s.disc(.35, 1.4, .17, WHITE); s.text(.35, 1.4, t, .19, CHAR); s.rect(.56, .95, .61, 1.15, INK, r=.02)
        glow(f"locker_{t}", .7, 2.1, c, lk)
    def cone(s):
        s.rect(0, 0, .3, .5, YELLOW); s.poly([(.15, .46), (.03, .25), (.27, .25)], INK); s.text(.15, .315, "!", .09, YELLOW)
        s.text(.15, .18, "CAUTION", .035, INK); s.text(.15, .11, "WET", .05, INK); s.text(.15, .045, "VACUUM", .035, INK)
    glow("sign_wet", .3, .5, YELLOW, cone)
    def hull(s):
        s.rect(0, 0, 1.8, .5, CREAM); s.text(.95, .25, "OJ-07", .3, CHAR); s.rect(0, 0, .12, .5, ORANGE); s.rect(.14, 0, .2, .5, TEAL)
    glow("tug_name", 1.8, .5, CREAM, hull)
    def screen_off(s):
        s.rect(0, 0, 1.2, .8, (6, 9, 11)); s.text(.6, .47, "NO POWER", .1, (150, 60, 30)); s.text(.6, .3, "OR POSSIBLY JUST FILTHY", .038, (96, 60, 40))
    glow("screen_off", 1.2, .8, INK, screen_off)
    # generic painted metal, tinted by material colour
    s = Sheet(2, 2, 256, (236, 236, 236), .75); s.panels([0, 1, 2], [0, 1, 2]); s.save("metal", edge=0, scuffs=60, wear=.08)


def rooms():
    """Tiling walls, floors and ceilings for every room that isn't the hangar."""
    def wall(name, base, kick, bands, tiles=None, h=4, hazard=False):
        s = Sheet(4, h, 256, base)
        s.rect(0, 0, 4, .9, kick, gloss=.5)
        if tiles:                                               # glazed tiles below the stripes
            for i in range(16):
                for j in range(6): k = rng.uniform(.9, 1.08); s.rect(i * .25 + .008, .15 + j * .25 + .008, i * .25 + .242, .15 + j * .25 + .242, tuple(int(min(255, v * k)) for v in tiles), height=165, gloss=.95, r=.012)
        else:
            for i in range(20): s.rect(i * .2 + .06, .16, i * .2 + .14, .76, tuple(int(min(255, v * 1.2)) for v in kick), height=185, r=.03)
        s.rect(0, 0, 4, .12, INK, height=150)                   # skirting
        y = 1.72 if tiles else 1.1
        for k, c in enumerate(bands): s.rect(0, y + k * .17, 4, y + k * .17 + .13, c)
        if hazard: s.hazard(0, .9, 4, 1.06)
        for x in (0, 1, 2, 3): s.seam(x + .007, y + .6, x + .007, h - .3)
        s.rect(0, h - .32, 4, h - .28, tuple(int(v * .6) for v in base), height=70)
        for x in (0, 2):
            for q in (y + .7, h - .4): s.rivet(x + .1, q); s.rivet(x + 1.9, q)
        s.save(name, scuffs=90, edge=0)
    wall("room_corridor", CREAM, CHAR, [ORANGE, YELLOW]); wall("room_canteen", (240, 226, 190), (150, 64, 32), [ORANGE], tiles=(30, 128, 126))
    wall("room_crew", (226, 196, 150), (96, 58, 38), [YELLOW, ORANGE, RED]); wall("room_machine", (150, 156, 156), CHAR, [], hazard=True)
    wall("room_office", (206, 220, 208), (22, 82, 84), [TEAL, YELLOW]); wall("room_dock", (196, 202, 204), (90, 30, 26), [RED, WHITE])
    wall("room_diner", (248, 222, 204), (120, 26, 30), [WHITE, RED], tiles=(196, 48, 40)); wall("room_kitchen", (238, 238, 230), (190, 192, 188), [RED], tiles=(236, 236, 226))
    wall("room_wash", (214, 232, 230), (60, 120, 124), [TEAL], tiles=(126, 190, 192)); wall("room_cold", (206, 224, 236), (72, 104, 130), [(90, 150, 190), WHITE])

    s = Sheet(4, 4, 256, CREAM); s.panels([0, 1, 2, 3, 4], [0, 2, 4]); s.save("upper", scuffs=60, edge=0)
    def checks(name, a, b, n, gloss=.85, grout=None):
        s = Sheet(4, 4, 256, grout or INK, gloss); t = 4 / n
        for i in range(n):
            for j in range(n):
                k = rng.uniform(.93, 1.05); g = .006 if grout is None else .012
                s.rect(i * t + g, j * t + g, i * t + t - g, j * t + t - g, tuple(int(min(255, v * k)) for v in ((a, b)[(i + j) % 2])), height=160, gloss=gloss)
        s.save(name, scuffs=160, edge=0, bump=1.5)
    checks("floor_canteen", (232, 221, 194), (24, 108, 110), 8); checks("floor_crew", (176, 92, 44), (150, 74, 38), 4, .5)
    checks("floor_office", (188, 160, 96), (170, 140, 80), 4, .5); checks("floor_diner", (236, 232, 222), (184, 40, 36), 8)
    checks("floor_kitchen", (206, 196, 176), (196, 184, 162), 16, .8, (120, 112, 100)); checks("floor_wash", (228, 238, 236), (70, 150, 152), 16, .9, (150, 156, 154))
    s = Sheet(4, 4, 256, (120, 126, 132), .55)                  # deck plate
    yy, xx = np.mgrid[0:s.H, 0:s.W]; n = 32; u, v = (xx + yy) / n, (xx - yy) / n   # whole repeats, so it tiles
    fu, fv = u % 1 - .5, v % 1 - .5; chk = (np.floor(u) + np.floor(v)) % 2
    s.set(hgt=np.where(np.where(chk > 0, (fu / .42) ** 2 + (fv / .14) ** 2, (fu / .14) ** 2 + (fv / .42) ** 2) < 1, 165, 128))
    s.panels([0, 2, 4], [0, 2, 4]); s.save("floor_deck", scuffs=160, edge=0, bump=1.6)
    s = Sheet(4, 4, 256, (214, 208, 194), .5)
    s.panels([0, 1, 2, 3, 4], [0, 1, 2, 3, 4], rivets=False)
    for i in range(4):
        for j in range(4):
            if (i + j) % 2: 
                for k in range(8): s.rect(i + .2, j + .2 + k * .08, i + .8, j + .235 + k * .08, (120, 116, 108), height=80, r=.01)
    s.save("ceiling", scuffs=20, edge=0)


ORDERS = [(2, 0, 3, 1), (3, 1, 0, 2), (1, 3, 2, 0), (0, 3, 1, 2), (2, 1, 3, 0), (3, 0, 2, 1)]   # same as CrewData.BreakerOrders
BREAKERS = [("ORANGE", ORANGE), ("YELLOW", YELLOW), ("TEAL", (20, 140, 140)), ("RED", RED)]


def stations():
    """Everything with writing on it that the open stations needed."""
    def pic(name, w, h, bg, fn, ppm=400):
        s = Sheet(w, h, ppm, bg); fn(s); s.rgb.save(os.path.join(OUT, name + ".png")); print(name)
    for n, order in enumerate(ORDERS):
        def chart(s, order=order):
            s.rect(0, 0, 1.8, 1.2, WHITE); s.rect(0, .96, 1.8, 1.2, CHAR); s.text(.9, 1.08, "GENERATOR START-UP ORDER", .085, YELLOW)
            for i, b in enumerate(order):
                x = .27 + i * .42; s.disc(x, .6, .165, INK); s.disc(x, .6, .15, BREAKERS[b][1]); s.text(x, .6, str(i + 1), .16, WHITE); s.text(x, .36, BREAKERS[b][0], .05, INK)
                if i < 3: s.poly([(x + .18, .64), (x + .18, .56), (x + .24, .6)], INK)
            s.text(.9, .2, "Any other order and it sulks. We have tried being nice to it.", .038, INK, bold=False); s.text(.9, .09, "KEEP THIS SIGN CLEAN!", .05, RED); s.frame(.015, .015, 1.785, 1.185, CHAR, .02)
        pic(f"power_order_{n}", 1.8, 1.2, WHITE, chart)
    for i, (t, c) in enumerate(BREAKERS):
        pic(f"breaker_{i}", .3, .1, c, lambda s, t=t, c=c: (s.rect(0, 0, .3, .1, c), s.text(.15, .05, t, .045, WHITE)), 600)
    pic("fuse_label", .6, .15, YELLOW, lambda s: (s.rect(0, 0, .6, .15, YELLOW), s.text(.3, .075, "FUSES x3", .075, INK)), 500)
    def sign(name, t, c):
        def f(s): s.rect(0, 0, 1.6, .36, c); s.frame(.02, .02, 1.58, .34, WHITE, .012, .03); s.text(.8, .18, t, min(.16, 1.7 / len(t)), WHITE)
        pic("sign_" + name, 1.6, .36, c, f, 300)
    for a in (("canteen", "CANTEEN", TEAL), ("crew", "CREW QUARTERS", (150, 74, 38)), ("generator", "GENERATOR", (184, 122, 16)), ("supply", "SUPPLY OFFICE", (22, 90, 92)), ("bay", "BAY 7", ORANGE), ("corridor", "ALL ROOMS", CHAR),
              ("dock", "SHIP DOCK", CHAR), ("diner", "DINER", RED), ("kitchen", "KITCHEN", (150, 40, 34)), ("cold", "COLD STORE", (60, 110, 150)), ("wash", "WASHROOMS", TEAL), ("office", "MANAGER", (60, 60, 72)), ("closet", "JANITOR'S CLOSET", (184, 122, 16))): sign(*a)
    def vend(s):
        s.rect(0, 0, .9, 1.8, RED); s.rect(.06, .5, .62, 1.5, (24, 28, 34)); s.text(.45, 1.65, "SNAX", .17, YELLOW)
        for j in range(5):
            for i in range(4): s.rect(.1 + i * .13, .55 + j * .19, .19 + i * .13, .68 + j * .19, (ORANGE, YELLOW, TEAL, WHITE, (120, 80, 160))[(i * 2 + j) % 5], r=.01)
            s.rect(.06, .52 + j * .19, .62, .535 + j * .19, STEEL)
        s.rect(.68, .9, .84, 1.4, CREAM2, r=.02); s.text(.76, 1.3, "EXACT", .028, INK); s.text(.76, 1.25, "SPOONS", .028, INK); s.text(.76, 1.2, "ONLY", .028, INK)
        for i in range(6): s.rect(.7 + i % 2 * .065, .95 + i // 2 * .07, .755 + i % 2 * .065, 1.005 + i // 2 * .07, CHAR, r=.005)
        s.rect(.1, .12, .62, .36, INK, r=.02); s.text(.36, .24, "PUSH", .06, STEEL)
    pic("vending", .9, 1.8, RED, vend)
    def juke(s):
        s.rect(0, 0, 1, 1.5, (120, 30, 60)); s.d.pieslice(s.box(.05, .45, .95, 1.45), 180, 360, fill=ORANGE); s.d.pieslice(s.box(.13, .53, .87, 1.37), 180, 360, fill=YELLOW); s.d.pieslice(s.box(.21, .61, .79, 1.29), 180, 360, fill=(30, 20, 40))
        s.rect(.05, .7, .95, .95, WHITE); 
        for i, t in enumerate(("A1  ROCKET MAN-AGEMENT", "A2  DUST IN THE VENT", "A3  MOP AROUND THE CLOCK", "A4  THE CRATE (LIVE)")): s.text(.5, .91 - i * .055, t, .03, INK)
        for i in range(8): s.rect(.1 + i * .105, .12, .16 + i * .105, .6, (60, 14, 30), r=.02)
    pic("jukebox", 1, 1.5, (120, 30, 60), juke)
    def menu(s):
        s.rect(0, 0, 2.4, 1, (24, 40, 36)); s.frame(.02, .02, 2.38, .98, (150, 96, 54), .035); s.text(1.2, .85, "TODAY'S MENU", .1, YELLOW)
        for i, (a, b) in enumerate((("SOUP (IT KNOWS)", "4 cr"), ("SPACE EGGS, ANY STYLE EXCEPT GOOD", "6 cr"), ("BURGER WITH A WINDOW SEAT", "9 cr"), ("YESTERDAY'S MENU", "2 cr"), ("WATER FROM THE NICE PIPE", "1 cr"))):
            y = .69 - i * .125; s.text(.12, y, a, .055, WHITE, "lm"); s.text(2.28, y, b, .055, ORANGE, "rm")
    pic("menu_board", 2.4, 1, (24, 40, 36), menu)
    def neon(s):
        s.rect(0, 0, 4, 1, (14, 10, 16)); s.text(2, .6, "THE GREASY SPOON", .3, (255, 90, 60)); s.text(2, .2, "OPEN UNTIL FURTHER NOTICE", .1, (90, 230, 220)); s.frame(.04, .04, 3.96, .96, (255, 176, 60), .03, .1)
    pic("sign_neon", 4, 1, INK, neon, 256)
    def rota(s):
        s.rect(0, 0, .9, 1.2, (250, 246, 234)); s.text(.45, 1.1, "CLEANING ROTA", .075, INK)
        for i, (a, b) in enumerate((("MON", "DAVE"), ("TUE", "DAVE"), ("WED", "DAVE"), ("THU", "DAVE"), ("FRI", "DAVE LEFT"))): s.rect(.06, .86 - i * .17, .84, .865 - i * .17, STEEL); s.text(.1, .94 - i * .17, a, .06, TEAL, "lm"); s.text(.4, .94 - i * .17, b, .06, INK if i < 4 else RED, "lm")
        s.text(.45, .08, "Volunteers? Anyone?", .04, RED)
    pic("rota", .9, 1.2, WHITE, rota)
    def wash(s): s.rect(0, 0, 1, .6, TEAL); s.text(.5, .4, "NOW WASH", .1, WHITE); s.text(.5, .25, "ALL YOUR HANDS", .09, YELLOW); s.text(.5, .1, "Species with 6+ hands: use both sinks.", .028, WHITE)
    pic("wash_hands", 1, .6, TEAL, wash)
    def hole(s): s.rect(0, 0, .5, .3, (150, 156, 160)); s.text(.25, .2, "PATCHED", .05, INK); s.text(.25, .1, "PROBABLY", .035, RED)
    pic("patched", .5, .3, STEEL, hole)


def loop_noise(n, size, seed):
    """Seamless noise, 0..1, with blobs about `size` pixels across."""
    r = np.random.default_rng(seed).normal(size=(n, n)); g = gaussian_filter(r, size, mode="wrap")
    lo, hi = np.percentile(g, [1, 99]); return np.clip((g - lo) / (hi - lo), 0, 1)


def normal_from(z, name, bump):
    gx = (np.roll(z, -1, 1) - np.roll(z, 1, 1)) / 2; gy = (np.roll(z, -1, 0) - np.roll(z, 1, 0)) / 2
    nx, ny = -gx * bump, gy * bump; l = np.sqrt(nx * nx + ny * ny + 1)
    Image.fromarray(np.dstack([(nx / l * .5 + .5) * 255, (ny / l * .5 + .5) * 255, (1 / l * .5 + .5) * 255]).astype(np.uint8)).save(os.path.join(OUT, name + "_n.png"))


def details():
    """Tiling paint wear + suit fabric, and the small stickers and dials stuck on props."""
    n = 1024
    big, mid, fine = loop_noise(n, 60, 1), loop_noise(n, 14, 2), loop_noise(n, 2.2, 3)
    lum = .90 + .10 * big - .07 * mid * (big < .6) + .03 * (fine - .5)
    scr = Image.new("L", (n * 3, n * 3), 0); d = ImageDraw.Draw(scr); r = np.random.default_rng(5)
    for _ in range(150):                                        # scratches that wrap round the edges
        x, y, a, l = r.random() * n, r.random() * n, r.normal(.5, .5), r.random() ** 2 * 170 + 12
        for ox in (0, n, 2 * n):
            for oy in (0, n, 2 * n): d.line([x + ox, y + oy, x + ox + l * math.cos(a), y + oy + l * math.sin(a)], fill=int(r.integers(70, 230)), width=1)
    scr = np.asarray(scr)[n:2 * n, n:2 * n] / 255.
    chip = np.clip((loop_noise(n, 7, 8) - .86) * 14, 0, 1) * np.clip((loop_noise(n, 45, 9) - .55) * 5, 0, 1)
    lum = lum * (1 - .24 * scr) * (1 - .42 * chip)
    gloss = np.clip(.95 - .30 * mid - .25 * (big < .4) * mid - .35 * scr - .5 * chip, .15, 1)
    rgb = np.clip(lum, 0, 1)[..., None] * np.array([255, 253, 249])
    Image.fromarray(np.dstack([rgb, gloss * 255]).astype(np.uint8)).save(os.path.join(OUT, "wear.png"))
    normal_from(1 - .6 * chip - .25 * scr + .05 * mid, "wear", 2.2); print("wear")

    yy, xx = np.mgrid[0:n, 0:n]; k = 2 * np.pi / 16             # quilted canvas for the suits
    weave = .5 + .25 * np.sin(xx * k) * np.where((yy // 8) % 2, 1, -1) + .25 * np.sin(yy * k)
    fold = loop_noise(n, 40, 11)
    lum = .82 + .13 * fold + .07 * weave + .03 * (fine - .5)
    Image.fromarray((np.clip(lum, 0, 1)[..., None] * np.array([255, 254, 252])).astype(np.uint8)).save(os.path.join(OUT, "fabric.png"))
    normal_from(.10 * weave + 1.6 * fold, "fabric", 3.0); print("fabric")

    def pic(name, w, h, bg, fn, ppm=400):
        s = Sheet(w, h, ppm, bg); fn(s); s.rgb.save(os.path.join(OUT, name + ".png")); print(name)
    pic("patch", 1, 1, WHITE, lambda s: emblem(s, .5, .5, .5), 256)
    def back(s):
        s.rect(.02, .02, .98, .48, ORANGE, r=.06); s.text(.5, .31, "JANITOR", .17, WHITE); s.text(.5, .1, "IN SPACE", .07, CHAR)
    pic("back_label", 1, .5, CREAM, back, 256)
    def gauge(s):
        s.disc(.5, .5, .5, WHITE)
        for i in range(11):
            a = math.radians(225 - i * 27); c, q = math.cos(a), math.sin(a)
            s.d.line([(.5 + c * .34) * s.ppm, s.H - (.5 + q * .34) * s.ppm, (.5 + c * .44) * s.ppm, s.H - (.5 + q * .44) * s.ppm], fill=RED if i > 7 else INK, width=6)
        s.text(.5, .27, "OOMPH", .07, INK); a = math.radians(20)
        s.d.line([.5 * s.ppm, s.H - .5 * s.ppm, (.5 + math.cos(a) * .36) * s.ppm, s.H - (.5 + math.sin(a) * .36) * s.ppm], fill=RED, width=9); s.disc(.5, .5, .06, INK)
    pic("gauge", 1, 1, WHITE, gauge, 256)
    def blaster(s):
        s.rect(0, 0, 1, .26, TEAL); s.rect(0, 0, 1, .035, YELLOW); s.text(.5, .15, "SUDSLINGER", .11, WHITE)
    pic("blaster_label", 1, .26, TEAL, blaster, 512)
    def bumper(s):
        s.rect(0, 0, 1.2, .32, WHITE); s.rect(.02, .02, 1.18, .3, RED); s.text(.6, .21, "HOW'S MY ORBITING?", .075, WHITE); s.text(.6, .085, "CALL 1-800-OOPS", .055, YELLOW)
    pic("bumper", 1.2, .32, RED, bumper)
    def baby(s):
        s.rect(0, 0, .6, .6, CREAM); s.poly([(.3, .6), (.6, .3), (.3, 0), (0, .3)], YELLOW); s.text(.3, .37, "ROOKIE", .068, INK); s.text(.3, .27, "ON BOARD", .054, INK)
    pic("rookie", .6, .6, CREAM, baby)
    def keypad(s):
        s.rect(0, 0, .3, .4, INK); s.rect(.03, .29, .27, .37, (8, 66, 68)); s.text(.15, .33, "NOPE", .045, (130, 240, 226))
        for i in range(9):
            x, y = .07 + i % 3 * .08, .22 - i // 3 * .075; s.rect(x - .03, y - .028, x + .03, y + .028, CREAM2, r=.01); s.text(x, y, str(i + 1), .03, INK)
    pic("keypad", .3, .4, INK, keypad, 600)
    def flame(s):
        s.rect(0, 0, 1, 1, CREAM); s.poly([(.5, 1), (1, .5), (.5, 0), (0, .5)], RED); s.poly([(.5, .9), (.9, .5), (.5, .1), (.1, .5)], WHITE)
        s.text(.5, .56, "SPICY", .15, RED); s.text(.5, .38, "FUEL", .11, INK)
    pic("spicy", 1, 1, CREAM, flame, 256)
    def drum(t1, t2, c):
        def f(s): s.rect(0, 0, .5, .36, WHITE); s.rect(0, .28, .5, .36, c); s.text(.25, .32, "OJ SUPPLY", .035, WHITE); s.text(.25, .18, t1, .062, INK); s.text(.25, .08, t2, .028, RED)
        return f
    pic("drum_soap", .5, .36, WHITE, drum("SPACE SOAP", "DO NOT DRINK (AGAIN)", TEAL)); pic("drum_goo", .5, .36, WHITE, drum("MISC. GOO", "PROBABLY FINE", ORANGE)); pic("drum_lemon", .5, .36, WHITE, drum("LEMON SCENT", "MAY CONTAIN LEMON", CHAR))
    def note(s):
        s.rect(0, 0, .3, .3, (250, 226, 110)); s.text(.15, .2, "PASSWORD IS", .025, INK); s.text(.15, .13, "\"PASSWORD\"", .03, RED); s.text(.15, .06, "tell no one", .022, INK)
    pic("note", .3, .3, YELLOW, note, 600)
    def job(s):
        s.rect(0, 0, .5, .7, (250, 246, 234)); s.text(.25, .62, "TODO", .06, INK)
        for i, (x, on) in enumerate((("CLEAN BAY", 0), ("CLEAN BAY AGAIN", 0), ("LUNCH", 1), ("DEFEAT DUST", 0), ("SECOND LUNCH", 1))):
            y = .5 - i * .1; s.frame(.04, y - .02, .08, y + .02, INK, .005); s.text(.11, y, x, .025, INK, "lm")
            if on: s.text(.06, y + .005, "X", .05, RED)
    pic("todo", .5, .7, WHITE, job)


def fbm3(p, freq, octaves, seed):
    r = np.random.default_rng(seed); out = np.zeros(p.shape[:-1], np.float32); amp = 1.; tot = 0.; g = r.random((64, 64, 64)).astype(np.float32)
    for o in range(octaves):
        q = p * freq * 2 ** o + 31.7 * o + 100; i = np.floor(q).astype(int); f = (q - i).astype(np.float32); f = f * f * (3 - 2 * f); v = 0
        for c in range(8):
            b = [(c >> k) & 1 for k in range(3)]
            w = np.prod([f[..., k] if b[k] else 1 - f[..., k] for k in range(3)], axis=0)
            v = v + w * g[tuple((i[..., k] + b[k]) % 64 for k in range(3))]
        out += v * amp; tot += amp; amp *= .55
    return out / tot


def sphere(W, H):
    lon, lat = np.meshgrid((np.arange(W) + .5) / W * 2 * np.pi, (.5 - (np.arange(H) + .5) / H) * np.pi)
    return np.stack([np.cos(lat) * np.sin(lon), np.sin(lat), np.cos(lat) * np.cos(lon)], -1).astype(np.float32), lat


def space():
    W, H = 4096, 2048; p, lat = sphere(W // 2, H // 2)
    n = fbm3(p + .35 * fbm3(p, 2, 4, 3)[..., None], 1.6, 6, 1); m = fbm3(p, 1.1, 5, 2); d = fbm3(p, 4.0, 5, 9)
    band = np.exp(-((p @ np.array([.35, .85, .4], np.float32)) / .38) ** 2)
    neb = np.clip((n - .42) * 3.4, 0, 1) * (.25 + band) * np.clip(1.5 - d * 1.5, .2, 1)
    col = neb[..., None] * (np.clip((m - .35) * 3, 0, 1)[..., None] * np.array([150, 60, 66]) + np.clip((.65 - m) * 3, 0, 1)[..., None] * np.array([24, 92, 112]))
    img = np.asarray(Image.fromarray(np.clip(col * .75 + [3, 4, 9], 0, 255).astype(np.uint8)).resize((W, H), Image.BICUBIC)).astype(np.float32)
    N = 9000; v = rng.normal(size=(N, 3)); v /= np.linalg.norm(v, axis=1)[:, None]
    for q in v:
        la, lo = math.asin(q[1]), math.atan2(q[0], q[2]) % (2 * math.pi); x, y = int(lo / 2 / math.pi * W), int((.5 - la / math.pi) * H)
        b = min(255, 40 + 26 * rng.pareto(1.3)); t = np.array([[1, .86, .7], [.75, .87, 1], [1, 1, 1]][rng.integers(3)]) * b
        wx = max(1, int(round(1 / max(.12, math.cos(la)))))
        img[y, [(x + k) % W for k in range(wx)]] += t
        if b > 170:
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): img[min(H - 1, max(0, y + dy)), (x + dx) % W] += t * .45
    Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).save(os.path.join(OUT, "space_sky.png")); print("sky")

    W, H = 2048, 1024; p, lat = sphere(W, H); w1 = fbm3(p * [1, 3, 1], 2.2, 5, 5); w2 = fbm3(p * [1, 5, 1], 5, 5, 6)
    t = np.sin(lat) * 5.2 + (w1 - .5) * 1.5 + (w2 - .5) * .55
    stops = np.array([[18, 78, 92], [44, 140, 142], [196, 214, 190], [240, 206, 150], [58, 150, 150], [16, 96, 112], [120, 190, 178], [226, 150, 92], [24, 100, 112]], float)
    k = (t * .5 + 4) % (len(stops) - 1); i = k.astype(int); f = (k - i)[..., None]; f = f * f * (3 - 2 * f)
    c = stops[i] * (1 - f) + stops[i + 1] * f; c *= (.8 + .4 * w2)[..., None]
    Image.fromarray(np.clip(c, 0, 255).astype(np.uint8)).save(os.path.join(OUT, "planet.png"))
    x = np.linspace(0, 1, 1024); a = np.clip(.55 + .5 * np.interp(x, np.linspace(0, 1, 60), rng.random(60)) + .2 * (rng.random(1024) - .5), 0, 1)
    a *= np.clip(x * 14, 0, 1) * np.clip((1 - x) * 14, 0, 1); a[(x > .58) & (x < .64)] *= .08
    cc = np.array([230, 196, 150])[None] * (.75 + .35 * np.interp(x, np.linspace(0, 1, 25), rng.random(25)))[:, None]
    Image.fromarray(np.repeat(np.clip(np.dstack([cc[None], a[None, :, None] * 215]), 0, 255).astype(np.uint8), 4, 0)).save(os.path.join(OUT, "planet_ring.png")); print("planet")


def names():
    """Stitched name tags for the janitors (same order as Cast in CrewDoor.cs) and a sticker for the blaster."""
    def pic(name, w, h, bg, fn, ppm):
        s = Sheet(w, h, ppm, bg); fn(s); s.rgb.save(os.path.join(OUT, name + ".png")); print(name)
    for i, who in enumerate(("GUS", "DOT", "PIP", "MOE", "BEEP", "ZIB", "NAN", "FINN", "SPIKE", "MITZI", "CRISPIN", "GLOOP")):
        def tag(s, who=who):
            s.frame(.006, .006, .114, .044, RED, .003, .008); s.text(.06, .025, who, .03 if len(who) < 6 else .024, (30, 44, 74))
            for x in range(18): s.rect(.008 + x * .006, .0015, .011 + x * .006, .003, RED); s.rect(.008 + x * .006, .047, .011 + x * .006, .0485, RED)
        pic("name_%d" % (i + 1), .12, .05, (246, 240, 224), tag, 4000)
    pic("soap_sticker", .1, .1, (250, 226, 110), lambda s: (s.frame(.006, .006, .094, .094, INK, .004, .01), s.text(.05, .066, "99%", .034, RED), s.text(.05, .036, "SOAP", .024, INK), s.text(.05, .017, "1% HOPE", .013, INK)), 3000)


def litter():
    """The box monsters' faces, the incinerator's sign and what's printed on the trash and the ship parts."""
    def pic(name, w, h, bg, fn, ppm=600):
        s = Sheet(w, h, ppm, bg); fn(s); s.rgb.save(os.path.join(OUT, name + ".png")); print(name)
    G = ((230, 218, 188), (58, 62, 72), "C-22", "DO NOT OPEN", "WE MEAN IT THIS TIME!")
    B = ((150, 62, 92), (66, 26, 48), "M-13", "STAFF LUNCH", "DO NOT LET IT SEE YOURS!")
    for name, (col, dark, big, one, two) in (("crate_c_face", G), ("crate_m_face", B)):
        s = Sheet(3, 2, 400, dark, .6); m = .11
        s.rect(0, 0, 3, 2, dark, height=170); s.rect(m, m, 3 - m, 2 - m, col, height=110, r=.05)
        for i in range(1, 9):
            x = m + i * (3 - 2 * m) / 9; s.rect(x - .035, m + .1, x + .035, 2 - m - .1, tuple(int(v * .93) for v in col), height=150, r=.03)
        s.rect(.62, 1.12, 2.38, 1.52, WHITE, height=150, r=.04)      # the label, above the eyes
        s.text(1.5, 1.375, one, .2, INK); s.text(1.5, 1.2, two, .078, RED)
        for x in (.055, 2.945):
            for k in range(8): s.rivet(x, .12 + k * 1.76 / 7, .02)
        s.save(name, scuffs=40, wear=.10, edge=.25)
    crate("crate_m_front", 3, 2, *B); crate("crate_m_side", 2, 2, *B); crate("crate_m_top", 3, 2, *B, top=True)

    def sign(s):
        s.rect(.01, .01, 1.19, .41, (120, 34, 24), r=.03); s.frame(.025, .025, 1.175, .395, YELLOW, .012, .025)
        s.text(.6, .275, "TRASH IN, CASH OUT", .1, YELLOW)
        s.text(.6, .13, "PLEASE KEEP YOUR EYEBROWS OUTSIDE", .046, WHITE)
    pic("sign_incinerator", 1.2, .42, (28, 30, 36), sign, 1100)

    def note(s):
        s.text(.27, .315, "FEED ME", .07, INK); s.text(.27, .215, "TRASH", .085, RED)
        s.text(.27, .125, "I HAVE HATS.", .042, INK); s.text(.27, .06, "NO REFUNDS.", .024, (120, 110, 96))
        for x in (.05, .49): s.disc(x, .06, .022, (96, 76, 48), .004)
    pic("sign_monster", .54, .4, (244, 236, 206), note, 1400)

    def pizza(s):
        s.frame(.01, .01, .35, .35, RED, .006, .01); s.disc(.18, .2, .1, RED); s.disc(.18, .2, .085, (244, 200, 96))
        for x, y in ((.15, .23), (.21, .22), (.17, .16), (.22, .17)): s.disc(x, y, .016, RED)
        s.text(.18, .06, "SPACE PIZZA", .036, INK); s.text(.18, .325, "NOW WITH GRAVITY", .017, RED)
    pic("pizza_box", .36, .36, (226, 204, 166), pizza, 1400)

    def manual(s):
        s.rect(0, 0, .22, .3, (22, 92, 118)); s.rect(.015, .175, .205, .285, WHITE, r=.006)
        s.text(.11, .252, "HOW TO FLY", .03, INK); s.text(.11, .216, "A SPACESHIP", .026, INK); s.text(.11, .188, "FOR BEGINNERS", .015, RED)
        s.disc(.11, .1, .045, YELLOW); s.text(.11, .1, "?", .07, INK); s.text(.11, .03, "PAGES 1 TO 3 ARE MISSING", .0115, WHITE)
    pic("manual", .22, .3, (22, 92, 118), manual, 2200)

    def board(s):
        r = np.random.default_rng(5)
        for i in range(16):
            y = .015 + i * .0125; x0, x1 = sorted(r.uniform(.01, .29, 2)); s.rect(x0, y, x1, y + .003, (120, 196, 110))
            s.disc(x0, y + .0015, .004, (226, 190, 96)); s.disc(x1, y + .0015, .004, (226, 190, 96))
        for i in range(9): x = .02 + i * .0325; s.rect(x, .03, x + .003, .17, (92, 170, 92))
    pic("circuit", .3, .2, (20, 84, 52), board, 2400)

    def tag(s):
        s.frame(.004, .004, .096, .056, (150, 120, 80), .002, .004); s.text(.05, .039, "LOST PROPERTY", .0105, INK); s.text(.05, .021, "OWNER: NOBODY", .0085, RED)
    pic("lost_tag", .1, .06, (232, 206, 156), tag, 5000)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    jobs = dict(walls=walls, floor=floor, crates=crates, solar=solar, signs=signs, details=details, space=space, rooms=rooms, stations=stations, names=names, litter=litter)
    for name in (sys.argv[1:] or jobs): jobs[name]()   # e.g. "make_textures.py details" redraws only those
