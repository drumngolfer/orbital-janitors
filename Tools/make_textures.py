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
    s.text(12.55, 3.62, "ORBITAL JANITORS", .62, CHAR); s.text(12.55, 2.72, "SPACE WON'T CLEAN ITSELF", .27, ORANGE)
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


def hotel():
    """The Grand Gravity: plum, gold and carpets that should not be looked at for long. It has its own dice, so nothing else changes."""
    global rng
    rng = np.random.default_rng(93)
    PLUM, PLUM2, GOLD, ROSE, AQUA, MUST = (104, 40, 70), (66, 24, 48), (222, 172, 78), (226, 140, 150), (120, 200, 204), (226, 178, 92)
    shade = lambda c, k: tuple(int(max(0, min(255, v * k))) for v in c)
    def pic(name, w, h, bg, fn, ppm=400):
        s = Sheet(w, h, ppm, bg); fn(s); s.rgb.save(os.path.join(OUT, name + ".png")); print(name)

    # ---- Walls, 4 m wide and 4 m high ----
    def wall(name, base, kick, paper, rail=1.0, panel=True, trim=GOLD):
        s = Sheet(4, 4, 256, base)
        paper(s)
        s.rect(0, 0, 4, rail, kick, height=128, gloss=.6)
        if panel:
            for i in range(4):                                  # wooden panels with a moulded edge
                s.rect(i + .1, .22, i + .9, rail - .14, shade(kick, .8), height=100, gloss=.6, r=.02); s.rect(i + .14, .26, i + .86, rail - .18, shade(kick, 1.16), height=165, gloss=.7, r=.02)
        s.rect(0, 0, 4, .12, INK, height=150)
        s.rect(0, rail, 4, rail + .07, trim, height=200, gloss=.95); s.rect(0, rail + .1, 4, rail + .125, trim, height=160, gloss=.95)
        s.rect(0, 3.66, 4, 3.72, trim, height=190, gloss=.95); s.rect(0, 3.72, 4, 4, shade(base, .86), height=140)
        s.save(name, scuffs=70, edge=0)
    def striped(a, b, n=16):
        def f(s):
            for i in range(n): s.rect(i * 4 / n, 1, (i + 1) * 4 / n, 3.66, a if i % 2 else b)
        return f
    def fan(base, c, r=.5, k=5):                                       # overlapping art deco scales
        def f(s):
            for row in range(8, -1, -1):
                for i in range(-1, 6 + int(2 / r)):
                    x, y = i * r * 2 + (row % 2) * r, .7 + row * r
                    s.disc(x, y, r, base)
                    for q in range(k): s.disc(x, y, r * (1 - q * .2) - .012, c, .018)
        return f
    wall("room_lobby", (240, 226, 200), PLUM, striped((240, 226, 200), (230, 212, 180), 20))
    wall("room_ballroom", (92, 48, 104), (58, 28, 40), fan((92, 48, 104), GOLD))
    wall("room_rooms", (232, 190, 116), (112, 58, 34), striped((236, 202, 138), (220, 166, 92), 32))
    wall("room_guest", (44, 118, 122), (96, 54, 34), fan((44, 118, 122), (116, 188, 184), 1 / 3, 4))
    def hearts(s):
        for j in range(12):
            for i in range(9):
                x, y, r = i * .5 + (j % 2) * .25, 1.2 + j * .25, .045
                s.disc(x - r * .8, y, r, ROSE); s.disc(x + r * .8, y, r, ROSE); s.poly([(x - r * 1.75, y - r * .3), (x + r * 1.75, y - r * .3), (x, y - r * 2.3)], ROSE)
    wall("room_suite", (250, 214, 210), (156, 44, 70), hearts)
    wall("room_gift", (250, 236, 204), (30, 112, 116), striped((252, 240, 214), (244, 204, 112), 16), trim=ORANGE)
    wall("room_shuttle", (206, 204, 212), PLUM2, lambda s: [s.seam(x + .007, 1.2, x + .007, 3.6) for x in range(4)], panel=False)
    s = Sheet(4, 4, 256, (226, 240, 238), .95)                   # the pool: tiles with a wave running round
    for i in range(32):
        for j in range(32):
            x, y = i / 8, j / 8; w = 1.5 + .22 * math.sin((x + .06) * math.pi)
            c = (34, 120, 150) if y + .06 < w - .34 else AQUA if y + .06 < w - .16 else (70, 160, 180) if y + .06 < w else (230, 242, 238)
            s.rect(x + .005, y + .005, x + .12, y + .12, shade(c, rng.uniform(.92, 1.06)), height=168, gloss=.98, r=.008)
    s.save("room_pool", scuffs=10, edge=0, wear=.05)
    s = Sheet(4, 4, 256, (236, 224, 202)); s.panels([0, 2, 4], [0, 2, 4], rivets=False)
    for x in (0, 2): s.rect(x + .3, .3, x + 1.7, 1.7, (228, 212, 184), height=150, r=.05); s.frame(x + .36, .36, x + 1.64, 1.64, GOLD, .02, .04); s.rect(x + .3, 2.3, x + 1.7, 3.7, (228, 212, 184), height=150, r=.05); s.frame(x + .36, 2.36, x + 1.64, 3.64, GOLD, .02, .04)
    s.save("upper_hotel", scuffs=30, edge=0)

    # ---- Floors ----
    s = Sheet(4, 4, 256, (150, 128, 96), .95)                    # marble, laid on the slant
    a = np.zeros((s.H, s.W, 3)); yy, xx = np.mgrid[0:s.H, 0:s.W] / s.ppm
    chk = (np.floor((xx + yy) / 1) + np.floor((xx - yy) / 1)) % 2
    v = noise(s.H, s.W, 6, 5)[..., None]; vein = np.exp(-np.abs(v - .5) * 60)
    a = np.where(chk[..., None] > 0, np.array((240, 232, 216)) * (1 - .22 * vein), np.array((112, 46, 74)) * (1 + .6 * vein))
    line = (np.abs((xx + yy) % 1 - .5) > .49) | (np.abs((xx - yy) % 1 - .5) > .49)
    a[line] = GOLD; s.set(np.clip(a, 0, 255), np.where(line, 90, 150)); s.save("floor_lobby", scuffs=80, edge=0, bump=1.2, wear=.05)
    s = Sheet(4, 4, 256, (150, 92, 48), .85)                     # parquet
    for i in range(8):
        for j in range(8):
            for k in range(4):
                c = shade((176, 112, 60), rng.uniform(.8, 1.12))
                if (i + j) % 2: s.rect(i * .5 + .004, j * .5 + k * .125 + .004, i * .5 + .496, j * .5 + k * .125 + .121, c, height=150, gloss=.85)
                else: s.rect(i * .5 + k * .125 + .004, j * .5 + .004, i * .5 + k * .125 + .121, j * .5 + .496, c, height=150, gloss=.85)
    s.save("floor_ballroom", scuffs=160, edge=0, bump=1.2)
    s = Sheet(4, 4, 256, (150, 170, 168), .8)
    for i in range(16):
        for j in range(16): s.rect(i * .25 + .008, j * .25 + .008, i * .25 + .242, j * .25 + .242, shade((AQUA, (232, 226, 206))[(i // 2 + j // 2) % 2], rng.uniform(.94, 1.05)), height=165, gloss=.85, r=.01)
    s.save("floor_pool", scuffs=60, edge=0, bump=1.4)
    def carpet(name, base, cols, step):                          # the kind you find in hotels
        s = Sheet(4, 4, 256, base, .12)
        n = int(4 / step)
        for j in range(-1, n + 1):
            for i in range(-1, n + 1):
                x, y = (i + (j % 2) * .5) * step + step / 2, j * step + step / 2
                for q, c in enumerate(cols):
                    r = step * (.62 - q * .15)
                    s.poly([(x + r * math.cos(t * math.pi / 3 + .5236), y + r * math.sin(t * math.pi / 3 + .5236)) for t in range(6)], c)
        z = 128 + (rng.random((s.H, s.W)) - .5) * 60
        s.set(hgt=z); s.save(name, scuffs=0, edge=0, wear=.07, bump=1.2)
    s = Sheet(4, 4, 256, PLUM2, .12)                             # the corridor's: rainbows that lost their way
    for i in range(4):
        for j in range(4):
            flip = (i + j) % 2
            cell = Sheet(1, 1, 256, (34, 98, 100))
            for q, c in enumerate(((236, 206, 150), (206, 92, 40), PLUM2, MUST, (176, 60, 40), PLUM2)): cell.disc(flip, 0, .96 - q * .155, c); cell.disc(1 - flip, 1, .3 - q * .1, c) if q < 3 else None
            s.rgb.paste(cell.rgb, (i * 256, j * 256))
    s.set(hgt=128 + (rng.random((s.H, s.W)) - .5) * 60); s.save("floor_carpet", scuffs=0, edge=0, wear=.07, bump=1.2)
    carpet("floor_guest", (28, 70, 76), [(36, 92, 98), (28, 70, 76), (202, 150, 70)], .4)
    carpet("floor_suite", (150, 40, 66), [(186, 62, 88), (150, 40, 66), (240, 170, 176)], 2 / 3)

    # ---- Signs ----
    def neon(s):
        s.rect(0, 0, 4.4, 1.1, (14, 8, 18)); s.text(2.2, .68, "THE GRAND GRAVITY", .3, (255, 120, 170)); s.text(2.2, .25, "HOTEL  *  BALLROOM  *  FLOATING POOL", .09, (110, 230, 235)); s.frame(.05, .05, 4.35, 1.05, (255, 196, 84), .03, .1)
    pic("sign_gravity", 4.4, 1.1, INK, neon, 256)
    def sign(name, t, c):
        def f(s): s.rect(0, 0, 1.6, .36, c); s.frame(.02, .02, 1.58, .34, GOLD, .012, .03); s.text(.8, .18, t, min(.16, 1.7 / len(t)), WHITE)
        pic("sign_" + name, 1.6, .36, c, f, 300)
    for n, t, c in (("shuttle", "SHUTTLE BAY", CHAR), ("lobby", "GRAND LOBBY", PLUM), ("ballroom", "BALLROOM", (92, 48, 104)), ("pool", "FLOATING POOL", (34, 120, 150)), ("rooms", "GUEST ROOMS", (150, 88, 40)), ("room101", "ROOM 101", (44, 108, 112)),
                    ("suite", "HONEYMOON SUITE", (176, 54, 82)), ("laundry", "LAUNDRY", TEAL), ("boiler", "BOILER ROOM", (184, 122, 16)), ("front", "FRONT OFFICE", (60, 60, 72)), ("gift", "GIFT SHOP", ORANGE)): sign(n, t, c)

    # ---- Things in frames ----
    def gravity(s):
        s.rect(0, 0, 1, 1.4, PLUM); s.disc(.5, .62, .34, GOLD); s.disc(.5, .62, .3, PLUM2)
        s.d.pieslice(s.box(.3, .42, .7, .82), 180, 360, fill=ROSE); s.rect(.28, .6, .72, .625, WHITE)
        for x in (.36, .5, .64): s.rect(x - .012, .68, x + .012, .9, WHITE); s.poly([(x - .04, .7), (x + .04, .7), (x, .64)], WHITE)
        s.text(.5, 1.27, "GRAVITY IN", .1, WHITE); s.text(.5, 1.13, "EVERY ROOM", .1, WHITE); s.text(.5, .18, "It works most of the time.", .042, GOLD, bold=False); s.text(.5, .09, "THE GRAND GRAVITY", .045, WHITE)
        s.frame(.03, .03, .97, 1.37, GOLD, .012)
    pic("poster_gravity", 1, 1.4, PLUM, gravity)
    def spa(s):
        s.rect(0, 0, 1, 1.4, (24, 104, 132)); s.disc(.5, .8, .3, (120, 210, 226)); s.disc(.42, .88, .08, (206, 242, 246)); s.disc(.62, .7, .05, (170, 230, 240))
        s.disc(.5, .84, .07, (240, 190, 150)); s.rect(.44, .62, .56, .78, ORANGE, r=.05); s.rect(.36, .7, .44, .73, (240, 190, 150)); s.rect(.56, .7, .64, .73, (240, 190, 150))
        s.text(.5, 1.25, "COME ON IN", .1, WHITE); s.text(.5, .34, "The water is all over the place.", .04, WHITE, bold=False); s.text(.5, .15, "FLOATING POOL", .075, YELLOW); s.frame(.03, .03, .97, 1.37, WHITE, .012)
    pic("poster_pool", 1, 1.4, TEAL, spa)
    def rules(s):
        s.rect(0, 0, 1.6, 1.1, WHITE); s.rect(0, .9, 1.6, 1.1, (24, 104, 132)); s.text(.8, .985, "POOL RULES", .1, WHITE)
        for i, t in enumerate(("1. Do not run. You will leave the floor.", "2. If you swim out of the pool, swim back in.", "3. Please do not drink the pool. It is the only one.", "4. The deep end moves about, so keep an eye on it.", "5. Lifeguards are off duty until gravity is back.")): s.text(.09, .77 - i * .145, t, .043, INK, "lm", bold=False)
        s.frame(.015, .015, 1.585, 1.085, CHAR, .02)
    pic("pool_rules", 1.6, 1.1, WHITE, rules, 500)
    def days(s):
        s.rect(0, 0, 1.4, .9, (30, 92, 60)); s.frame(.025, .025, 1.375, .875, WHITE, .014, .03); s.rect(.5, .3, .9, .66, WHITE, r=.03); s.text(.7, .48, "0", .25, RED)
        s.text(.7, .77, "THE GRAVITY HAS WORKED FOR", .06, WHITE); s.text(.7, .2, "DAYS IN A ROW", .07, WHITE); s.text(.7, .09, "Our record is three.", .042, YELLOW, bold=False)
    pic("days_since", 1.4, .9, TEAL, days, 500)
    def arrivals(s):
        s.rect(0, 0, 4, 1.7, (18, 18, 24)); s.rect(0, 1.38, 4, 1.7, GOLD); s.text(.14, 1.54, "ARRIVALS", .17, INK, "lm"); s.text(3.86, 1.54, "LOCAL TIME: NO", .1, INK, "rm")
        rows = (("09:15", "MOON SHUTTLE", "BAY 1", "LANDED", (120, 230, 130)), ("09:40", "MARS EXPRESS", "BAY 1", "LANDED ON BAY 1", ORANGE), ("10:05", "THE GREASY SPOON", "BAY 1", "HAD A BIG LUNCH", YELLOW), ("10:30", "YOUR CLEANER", "CEILING", "43 YEARS LATE", RED), ("11:00", "LOST LUGGAGE", "UNKNOWN", "PLEASE LOOK UP", (120, 200, 230)))
        for j, (a, b, c, d, col) in enumerate(rows):
            y = 1.23 - j * .25
            s.rect(.08, y - .105, 3.92, y + .105, (32, 32, 40), r=.01)
            s.text(.16, y, a, .095, WHITE, "lm"); s.text(.72, y, b, .095, YELLOW, "lm"); s.text(2.12, y, c, .095, WHITE, "lm"); s.text(3.84, y, d, .085, col, "rm")
            s.rect(.08, y - .004, 3.92, y + .004, (14, 14, 18))
    pic("arrivals", 4, 1.7, INK, arrivals, 256)
    def disturb(s):
        s.rect(0, 0, .3, .62, RED); s.disc(.15, .5, .06, INK); s.text(.15, .36, "DO NOT", .046, WHITE); s.text(.15, .29, "DISTURB", .046, WHITE); s.text(.15, .18, "I am holding on", .021, YELLOW, bold=False); s.text(.15, .14, "to the bed.", .021, YELLOW, bold=False); s.frame(.01, .01, .29, .61, WHITE, .006, .01)
    pic("do_not_disturb", .3, .62, RED, disturb, 900)
    def lift(s):
        s.rect(0, 0, .8, .5, WHITE); s.rect(0, .36, .8, .5, RED); s.text(.4, .42, "SORRY", .075, WHITE); s.text(.4, .25, "This lift only goes up.", .044, INK, bold=False); s.text(.4, .16, "Nobody has come back to", .034, INK, bold=False); s.text(.4, .1, "tell us how far.", .034, INK, bold=False); s.frame(.01, .01, .79, .49, INK, .008)
    pic("lift_sorry", .8, .5, WHITE, lift, 700)
    def stairs(s):
        s.rect(0, 0, 1.4, .5, PLUM); s.frame(.02, .02, 1.38, .48, GOLD, .01, .02); s.text(.7, .33, "UPPER FLOORS CLOSED", .085, WHITE); s.text(.7, .15, "The guests up there have floated off.", .043, GOLD, bold=False)
    pic("upstairs_closed", 1.4, .5, PLUM, stairs, 500)
    def service(s):
        s.rect(0, 0, .5, .7, WHITE); s.rect(0, .56, .5, .7, PLUM); s.text(.25, .63, "ROOM SERVICE", .044, GOLD)
        for i, (a, b) in enumerate((("Soup, held down with a lid", "7 cr"), ("Toast, thrown to order", "5 cr"), ("One grape in a glass of air", "9 cr"), ("A plate", "4 cr"))): s.text(.04, .47 - i * .1, a, .022, INK, "lm", bold=False); s.text(.46, .47 - i * .1, b, .024, RED, "rm")
        s.text(.25, .05, "Please catch your order at the door.", .018, INK, bold=False)
    pic("room_service", .5, .7, WHITE, service, 800)
    # Paintings for the corridor
    def art1(s):
        s.rect(0, 0, 1.1, .8, (28, 22, 48)); s.disc(.55, .36, .22, ORANGE); s.disc(.55, .36, .15, YELLOW); s.d.ellipse(s.box(.12, .28, .98, .44), outline=ROSE, width=int(.02 * s.ppm))
        for i in range(40): x, y = rng.random() * 1.1, rng.random() * .8; s.disc(x, y, .004, WHITE)
    def art2(s):
        s.rect(0, 0, 1.1, .8, (196, 220, 214)); s.rect(0, 0, 1.1, .28, (60, 140, 150)); s.d.ellipse(s.box(.3, .2, .74, .44), fill=(255, 206, 40)); s.disc(.72, .5, .11, (255, 206, 40)); s.poly([(.81, .52), (.81, .46), (.92, .48)], ORANGE); s.disc(.75, .53, .016, INK)
        s.rect(.62, .6, .82, .62, INK); s.rect(.66, .62, .78, .72, INK)
    def art3(s):
        s.rect(0, 0, 1.1, .8, (120, 150, 190)); s.poly([(0, .2), (.35, .62), (.6, .3), (.8, .55), (1.1, .15), (1.1, 0), (0, 0)], (70, 90, 80)); s.poly([(.26, .5), (.35, .62), (.43, .52), (.36, .54)], WHITE)
        s.disc(.88, .66, .07, YELLOW); s.rect(.1, .06, .34, .2, RED); s.poly([(.07, .2), (.37, .2), (.22, .32)], (120, 40, 30))
    for i, f in enumerate((art1, art2, art3)): pic(f"painting_{i}", 1.1, .8, WHITE, f)
    def card(s):
        cols = [(24, 104, 132), PLUM, ORANGE, (92, 48, 104)]; words = ["WISH YOU", "GREETINGS", "HELLO", "I FELL UP"]; under = ["WERE DOWN HERE", "FROM THE CEILING", "FROM ABOVE", "AND I LOVED IT"]
        for i in range(4):
            x, y = (i % 2) * .3, (i // 2) * .2; s.rect(x + .005, y + .005, x + .295, y + .195, cols[i]); s.disc(x + .22, y + .14, .03, YELLOW); s.text(x + .15, y + .09, words[i], .032, WHITE); s.text(x + .15, y + .045, under[i], .018, WHITE)
    pic("postcards", .6, .4, WHITE, card, 700)
    def washer(s):
        s.rect(0, 0, .7, .9, (236, 236, 230)); s.rect(.02, .74, .68, .88, (206, 212, 214), r=.01); s.disc(.12, .81, .035, CHAR); s.disc(.24, .81, .035, CHAR); s.rect(.34, .78, .5, .84, (20, 60, 50)); s.text(.42, .81, "0:43", .035, (120, 250, 160)); s.disc(.6, .81, .02, RED)
        s.text(.35, .06, "It takes one sock per load.", .024, INK, bold=False)
    pic("washer", .7, .9, WHITE, washer, 700)
    def telly(s):
        s.rect(0, 0, .8, .6, (24, 60, 78))
        for i in range(30): s.rect(0, i * .02, .8, i * .02 + .004, (18, 46, 60))
        s.text(.4, .42, "WELCOME, GUEST 43", .05, WHITE); s.text(.4, .3, "Your bed is on the floor today.", .035, YELLOW, bold=False); s.text(.4, .16, "CHECK-OUT: SOONER OR LATER", .028, (150, 220, 230))
    pic("hotel_tv", .8, .6, TEAL, telly, 700)
    def drive(s):
        s.rect(0, 0, .5, .2, YELLOW); s.text(.25, .13, "GRAVITY DRIVE", .045, INK); s.text(.25, .055, "THIS WAY DOWN", .032, RED); s.frame(.008, .008, .492, .192, INK, .008)
    pic("gravity_drive", .5, .2, YELLOW, drive, 800)
    for n in (102, 103, 104, 105, 106, 107, 201, 202, 203, 204):       # plates on the guest rooms
        def plate(s, n=n):
            s.rect(0, 0, .34, .17, GOLD, gloss=.95); s.rect(.012, .012, .328, .158, PLUM2, r=.01); s.text(.17, .083, str(n), .1, GOLD)
        pic("door_%d" % n, .34, .17, GOLD, plate, 800)
    def luggage(s):
        s.rect(0, 0, 1.24, .34, INK); s.text(.62, .22, "LUGGAGE", .13, YELLOW); s.text(.62, .08, "Yours fell upwards.", .06, WHITE, bold=False)
    pic("sign_luggage", 1.24, .34, INK, luggage, 500)

    # ---- Hiccup, the trunk nobody collected ----
    LEATH, DARK = (156, 92, 50), (84, 44, 26)
    def trunk(name, w, h, face=False, top=False):
        s = Sheet(w, h, 400, LEATH, .45); m = .1
        s.rect(0, 0, w, h, DARK, height=175, gloss=.5); s.rect(m, m, w - m, h - m, LEATH, height=120, gloss=.4, r=.04)
        s.frame(m + .05, m + .05, w - m - .05, h - m - .05, (206, 150, 92), .008, .03)
        xs = (w * .16, w * .84) if w > 2.5 else (w * .5,)
        for x in xs:
            s.rect(x - .09, 0, x + .09, h, DARK, height=190, gloss=.6)
            for k in range(int(h / .16)): s.disc(x - .065, .08 + k * .16, .006, (206, 150, 92)); s.disc(x + .065, .08 + k * .16, .006, (206, 150, 92))
            if not top: s.rect(x - .12, h * .62, x + .12, h * .62 + .16, GOLD, height=215, gloss=.95, r=.02); s.rect(x - .07, h * .62 + .035, x + .07, h * .62 + .125, DARK, height=150)
        def sticker(x, y, r, c, a, b):
            s.disc(x, y, r, WHITE); s.disc(x, y, r * .9, c); s.text(x, y + r * .18, a, r * .3, WHITE); s.text(x, y - r * .3, b, r * .2, YELLOW)
        if face:
            s.rect(.62, 1.12, 2.38, 1.5, WHITE, height=150, r=.04); s.text(1.5, 1.365, "LOST LUGGAGE", .17, INK); s.text(1.5, 1.2, "IT HAS BEEN HUNGRY SINCE CHECK-IN!", .062, RED)
            sticker(.76, .85, .15, TEAL, "MARS", "I GOT DUSTY"); sticker(2.22, .86, .15, ORANGE, "MOON", "NO CHEESE")
        elif not top:
            if w > 2.5: s.rect(1.0, .72, 2.0, 1.3, WHITE, height=150, r=.03); s.text(1.5, 1.12, "THIS WAY UP", .1, INK); s.text(1.5, .97, "THIS WAY UP", .1, INK, rot=180); s.text(1.5, .82, "WE GAVE UP", .05, RED)
            else: sticker(.42, 1.45, .2, (92, 48, 104), "SATURN", "NICE RINGS"); sticker(1.56, .5, .22, RED, "THE SUN", "NEVER AGAIN"); sticker(.4, .5, .18, (24, 104, 132), "EUROPA", "BRING A COAT")
        else: s.text(w / 2, h / 2, "PLEASE DO NOT SIT", .13, GOLD)
        s.save(name, scuffs=90, wear=.16, edge=.3)
    trunk("crate_t_face", 3, 2, face=True); trunk("crate_t_front", 3, 2); trunk("crate_t_side", 2, 2); trunk("crate_t_top", 3, 2, top=True)


def mall():
    """The Gravity Galleria: a mall from the decade of squiggles. It has its own dice too."""
    global rng
    rng = np.random.default_rng(311)
    PINK, MINT, SKY, SUN, GRAPE, NIGHT = (240, 128, 140), (134, 208, 190), (92, 170, 206), (248, 196, 72), (104, 66, 140), (26, 20, 46)
    GREEN = (120, 230, 130)
    shade = lambda c, k: tuple(int(max(0, min(255, v * k))) for v in c)
    def pic(name, w, h, bg, fn, ppm=400):
        s = Sheet(w, h, ppm, bg); fn(s); s.rgb.save(os.path.join(OUT, name + ".png")); print(name)
    def squiggle(s, x, y, w, c, thick, waves=3, up=.07):
        pts = [((x + w * i / 60) * s.ppm, s.H - (y + up * math.sin(i / 60 * waves * 2 * math.pi)) * s.ppm) for i in range(61)]
        s.d.line(pts, fill=c, width=max(1, int(thick * s.ppm)), joint="curve")
        for p in (pts[0], pts[-1]): r = thick * s.ppm / 2; s.d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=c)
    def shapes(s, y0, y1, n, cols, size=.16):
        """Triangles, rings and squiggles thrown about, none of them touching."""
        put = []
        for _ in range(4000):
            if len(put) >= n: break
            x, y = rng.uniform(.3, s.w - .3), rng.uniform(y0 + .22, y1 - .22)
            if any((x - a) ** 2 + (y - b) ** 2 < .62 ** 2 for a, b in put): continue
            put.append((x, y)); k = len(put); c = cols[k % len(cols)]; a = rng.uniform(0, 6.28); z = size
            if k % 4 == 0: s.poly([(x + z * math.cos(a + t * 2.094), y + z * math.sin(a + t * 2.094)) for t in range(3)], c)
            elif k % 4 == 1: squiggle(s, x - .2, y, .4, c, .035)
            elif k % 4 == 2: s.disc(x, y, z * .8, c, .035)
            else:
                for i in range(3):
                    for j in range(3): s.disc(x + (i - 1) * .07, y + (j - 1) * .07, .018, c)

    # ---- Walls, 4 m wide and 4 m high ----
    s = Sheet(4, 4, 256, (246, 236, 222)); shapes(s, 1.1, 3.6, 13, (PINK, MINT, SUN, SKY))
    for i in range(8):
        for j in range(2): s.rect(i * .5 + .008, .12 + j * .44 + .008, i * .5 + .492, .12 + j * .44 + .432, shade((22, 116, 118) if (i + j) % 2 else (30, 134, 134), rng.uniform(.94, 1.06)), height=168, gloss=.95, r=.012)
    s.rect(0, 0, 4, .12, INK, height=150); s.rect(0, 1.0, 4, 1.07, PINK, height=190, gloss=.9); s.rect(0, 3.66, 4, 3.74, SUN, height=185, gloss=.9); s.rect(0, 3.74, 4, 4, (22, 116, 118), height=140)
    s.save("room_mall", scuffs=60, edge=0)
    s = Sheet(4, 4, 256, (250, 220, 208)); shapes(s, 1.1, 3.6, 13, (SKY, SUN, WHITE, PINK))
    s.rect(0, 0, 4, 1.0, (216, 100, 110), gloss=.6)
    for i in range(20): s.rect(i * .2 + .05, .2, i * .2 + .15, .88, (232, 128, 134), height=185, r=.04)
    s.rect(0, 0, 4, .12, INK, height=150); s.rect(0, 1.0, 4, 1.07, WHITE, height=190, gloss=.9); s.rect(0, 3.66, 4, 3.74, MINT, height=185, gloss=.9); s.rect(0, 3.74, 4, 4, (216, 100, 110), height=140)
    s.save("room_mall2", scuffs=60, edge=0)
    s = Sheet(4, 4, 256, NIGHT)                                  # the arcade: a sunset on a grid
    for i in range(16):
        y = 1.0 + i * .06; s.rect(0, y, 4, y + .06, tuple(int(a + (b - a) * i / 15) for a, b in zip((214, 50, 130), NIGHT)))
    for cx in (1, 3):
        for k in range(9):
            y = 1.1 + k * .16; h = .16 * (.92 - k * .02)
            r = math.sqrt(max(0, .72 ** 2 - (y - 1.7) ** 2)); s.rect(cx - r, y, cx + r, y + h * .72, (255, 190 - k * 12, 70 + k * 10))
    for i in range(40): x, y = rng.random() * 4, rng.uniform(2.6, 3.6); s.disc(x, y, .008 + .01 * rng.random(), WHITE)
    s.rect(0, 0, 4, 1.0, (18, 12, 34))
    for i in range(17): x = i * .25; s.rect(x - .006, 0, x + .006, 1.0, (60, 220, 235))
    for y in (.12, .3, .52, .76, .985): s.rect(0, y, 4, y + .014, (60, 220, 235))
    s.rect(0, 0, 4, .1, INK, height=150); s.rect(0, 3.7, 4, 3.74, (255, 80, 170), height=180); s.save("room_arcade", scuffs=30, edge=0)
    s = Sheet(4, 4, 256, (250, 232, 176))                        # the food court
    for i in range(32):
        for j in range(3): s.rect(i * .125 + .004, 1.0 + j * .125 + .004, i * .125 + .121, 1.0 + j * .125 + .121, (WHITE, RED)[(i + j) % 2], height=168, gloss=.95)
    for i in range(16):
        for j in range(4): s.rect(i * .25 + .008, j * .25 + .008, i * .25 + .242, j * .25 + .242, shade(ORANGE, rng.uniform(.92, 1.06)), height=165, gloss=.95, r=.01)
    s.rect(0, 0, 4, .12, INK, height=150); s.rect(0, 3.66, 4, 3.74, RED, height=185)
    for i in range(5): squiggle(s, .15 + i * .8, 2.5 + (i % 2) * .4, .5, ORANGE, .05)
    s.save("room_food", scuffs=60, edge=0)
    s = Sheet(4, 4, 256, (42, 58, 92))                           # the suit shop: a very large pinstripe
    for i in range(32): x = i * .125; s.rect(x - .006, 1.0, x + .006, 3.66, (150, 160, 190))
    s.rect(0, 0, 4, 1.0, (92, 54, 34), gloss=.7)
    for i in range(4): s.rect(i + .1, .22, i + .9, .86, (112, 68, 42), height=165, gloss=.7, r=.02)
    s.rect(0, 0, 4, .12, INK, height=150); s.rect(0, 1.0, 4, 1.07, SUN, height=195, gloss=.95); s.rect(0, 3.66, 4, 3.74, SUN, height=190, gloss=.95); s.save("room_suits", scuffs=40, edge=0)
    s = Sheet(4, 4, 256, (238, 228, 212)); s.panels([0, 1, 2, 3, 4], [0, 2, 4], rivets=False)
    for x in range(4):
        for y in (0, 2): s.disc(x + .5, y + 1, .3, (MINT, PINK, SUN, SKY)[(x + y) % 4], .05); s.disc(x + .5, y + 1, .16, (MINT, PINK, SUN, SKY)[(x + y + 1) % 4])
    s.save("upper_mall", scuffs=30, edge=0)

    # ---- Floors ----
    def terrazzo(name, a, b, chips, n=4):
        s = Sheet(4, 4, 256, a, .95); t = 4 / n
        for i in range(n):
            for j in range(n): s.rect(i * t, j * t, i * t + t, j * t + t, (a, b)[(i + j) % 2])
        for _ in range(2600):
            x, y, r = rng.random() * 4, rng.random() * 4, rng.uniform(.008, .028); q = rng.random() * 6.28; c = chips[int(rng.integers(len(chips)))]
            for ox in (0, -4 if x > 2 else 4):
                for oy in (0, -4 if y > 2 else 4): s.poly([(x + ox + r * math.cos(q + e) * k, y + oy + r * math.sin(q + e) * k) for e, k in ((0, 1), (1.4, .8), (2.7, 1.1), (4.2, .7))], c)
        for i in range(n): s.seam(i * t + .004, 0, i * t + .004, 4, .012, .7); s.seam(0, i * t + .004, 4, i * t + .004, .012, .7)
        s.save(name, scuffs=120, edge=0, bump=1.2, wear=.05)
    terrazzo("floor_mall", (238, 228, 214), (198, 220, 212), (PINK, (30, 134, 134), SUN, (120, 110, 104), WHITE))
    terrazzo("floor_mall2", (244, 214, 204), (238, 230, 218), (GRAPE, PINK, SUN, (120, 110, 104), WHITE))

    # ---- Big signs ----
    def neon(s):
        s.rect(0, 0, 6, 1.5, (12, 8, 22)); s.text(3, .92, "THE GRAVITY GALLERIA", .35, (255, 110, 180)); s.text(3, .33, "SHOPS  *  SNACKS  *  A FLOATING FOUNTAIN", .125, (110, 235, 235)); s.frame(.06, .06, 5.94, 1.44, SUN, .035, .16); s.frame(.13, .13, 5.87, 1.37, (255, 110, 180), .014, .1)
    pic("sign_galleria", 6, 1.5, INK, neon, 256)
    def front(name, t, under, bg, c1, c2):
        def f(s): s.rect(0, 0, 3.4, .72, bg); s.text(1.7, .44, t, min(.3, 3.6 / len(t)), c1); s.text(1.7, .13, under, .066, c2, bold=False); s.frame(.025, .025, 3.375, .695, c2, .016, .08)
        pic("front_" + name, 3.4, .72, bg, f, 300)
    front("wash", "WASH AND SPIN", "We wash the clothes. You do the spinning.", (14, 60, 74), WHITE, MINT)
    front("toys", "THE TOY BOX", "Everything in here is looking at you.", (170, 40, 60), SUN, WHITE)
    front("beds", "THE SNOOZE BUTTON", "Beds for people who are not done yet.", (44, 40, 92), (210, 200, 255), PINK)
    front("cinema", "THE BIG SCREEN", "Now showing: a wall.", (90, 20, 34), SUN, (255, 220, 190))
    front("arcade", "INSERT COIN", "Your pockets are lighter in here.", NIGHT, (110, 235, 235), (255, 90, 170))
    front("suits", "SUITS IN SPACE", "Tailors to people of every shape, and to some gases.", (28, 40, 68), WHITE, SUN)
    front("food", "FOOD COURT", "Every meal gets a fair trial.", (190, 70, 24), (255, 240, 210), SUN)
    def sale(s):
        s.rect(0, 0, 6, 1.1, RED); s.rect(0, 0, 6, .07, SUN); s.rect(0, 1.03, 6, 1.1, SUN); s.text(3, .68, "CLOSING DOWN SALE", .36, WHITE); s.text(3, .23, "NINETEENTH YEAR!  EVERYTHING MUST GO, BUT NOTHING HAS GONE.", .105, SUN)
    pic("sale_banner", 6, 1.1, RED, sale, 256)
    def sign(name, t, c):
        def f(s): s.rect(0, 0, 1.6, .36, c); s.frame(.02, .02, 1.58, .34, SUN, .012, .03); s.text(.8, .18, t, min(.16, 1.7 / len(t)), WHITE)
        pic("sign_" + name, 1.6, .36, c, f, 300)
    for n, t, c in (("deck", "PARKING DECK", CHAR), ("hall", "MAIN HALL", (22, 116, 118)), ("washer", "LAUNDROMAT", (14, 80, 94)), ("toys", "TOY SHOP", (170, 40, 60)), ("beds", "BED SHOP", (70, 62, 140)), ("plant", "PLANT ROOM", (184, 122, 16)),
                    ("cinema", "CINEMA", (120, 26, 44)), ("arcade", "ARCADE", GRAPE), ("suits", "SUIT SHOP", (42, 58, 92)), ("food", "FOOD COURT", ORANGE), ("mall_office", "MALL OFFICE", (60, 60, 72)), ("balcony", "BALCONY", (120, 26, 44))): sign(n, t, c)

    # ---- Notices ----
    def full(s):
        s.rect(0, 0, 4, 1.7, (18, 18, 24)); s.rect(0, 1.32, 4, 1.7, SUN); s.text(2, 1.51, "CAR PARK FULL", .22, INK)
        for i, (a, b, c) in enumerate((("FLOOR", "FULL", RED), ("WALLS", "FULL", RED), ("CEILING", "1 SPACE LEFT", GREEN))):
            y = 1.08 - i * .3; s.rect(.1, y - .12, 3.9, y + .12, (34, 34, 42), r=.015); s.text(.26, y, a, .13, WHITE, "lm"); s.text(3.74, y, b, .13, c, "rm")
        s.text(2, .15, "Please turn the gravity off before you leave your vehicle.", .075, (200, 200, 190), bold=False)
    pic("parking_full", 4, 1.7, INK, full, 256)
    def ticket(s):
        s.rect(0, 0, .3, .42, SUN); s.rect(0, .33, .3, .42, INK); s.text(.15, .375, "PARKING FINE", .03, SUN)
        for i, t in enumerate(("Your ship has been here", "for nineteen years.", "You owe us 6,935 days,", "and we would like", "them back.")): s.text(.15, .285 - i * .042, t, .019, INK, bold=False)
        s.frame(.01, .01, .29, .41, RED, .006)
    pic("parking_ticket", .3, .42, SUN, ticket, 900)
    def escalator(s):
        s.rect(0, 0, .8, .6, WHITE); s.rect(0, .43, .8, .6, RED); s.text(.4, .515, "OUT OF ORDER", .078, WHITE); s.text(.4, .32, "This escalator has given up.", .038, INK, bold=False); s.text(.4, .24, "Please use your legs", .038, INK, bold=False); s.text(.4, .17, "or your jetpack.", .038, INK, bold=False); s.text(.4, .065, "THE MANAGEMENT", .03, RED)
        s.frame(.012, .012, .788, .588, CHAR, .012)
    pic("escalator_sorry", .8, .6, WHITE, escalator, 700)
    def plan(s):
        s.rect(0, 0, 1.8, 1.2, (24, 56, 74)); s.text(.9, 1.09, "WHERE AM I?", .1, SUN)
        for q, (x0, title, shops) in enumerate(((.08, "GROUND FLOOR", (("Laundromat", MINT), ("Toy Shop", PINK), ("Bed Shop", SKY), ("Plant Room", SUN), ("Cinema", RED))), (.94, "UPSTAIRS", (("Arcade", GRAPE), ("Suit Shop", SKY), ("Food Court", ORANGE), ("Mall Office", STEEL))))):
            s.rect(x0, .2, x0 + .78, 1.0, (34, 76, 96), r=.03); s.text(x0 + .39, .93, title, .058, WHITE)
            for i, (t, c) in enumerate(shops): s.disc(x0 + .1, .8 - i * .125, .035, c); s.text(x0 + .18, .8 - i * .125, t, .05, WHITE, "lm")
        s.text(.9, .1, "You are here. Everything else is somewhere else.", .046, WHITE, bold=False); s.frame(.015, .015, 1.785, 1.185, SUN, .018, .03)
    pic("mall_map", 1.8, 1.2, TEAL, plan)
    def info(s): s.rect(0, 0, 1.6, .36, SKY); s.text(.8, .23, "INFORMATION", .13, WHITE); s.text(.8, .08, "We do not know either.", .05, INK, bold=False)
    pic("sign_info", 1.6, .36, SKY, info)
    def tag(name, a, b, c):
        def f(s): s.rect(0, 0, .5, .34, c); s.text(.25, .23, a, min(.07, .56 / len(a)), WHITE); s.text(.25, .09, b, min(.034, .66 / len(b)), INK if c == SUN else SUN); s.frame(.01, .01, .49, .33, WHITE, .008, .02)
        pic("price_" + name, .5, .34, c, f, 700)
    tag("0", "NOW 9 CR", "It was also 9 cr before.", RED); tag("1", "HALF PRICE", "You get half of it.", TEAL); tag("2", "BUY 1, GET 1", "That is how shops work.", (150, 40, 110)); tag("3", "LAST ONE!", "We made it nineteen years ago.", ORANGE)
    def forty(s):
        s.rect(0, 0, 1, 1.4, (44, 40, 92)); s.disc(.72, 1.0, .15, SUN); s.disc(.79, 1.04, .13, (44, 40, 92))
        for i in range(24): x, y = rng.random(), rng.uniform(.66, 1.36); s.disc(x, y, .005, WHITE)
        s.text(.28, .98, "z", .07, WHITE); s.text(.38, 1.08, "Z", .1, WHITE); s.text(.52, 1.22, "Z", .13, WHITE)
        s.text(.5, .54, "TRY BEFORE", .1, WHITE); s.text(.5, .4, "YOU BUY", .1, WHITE); s.text(.5, .25, "The limit is forty winks", .042, SUN, bold=False); s.text(.5, .17, "per customer.", .042, SUN, bold=False); s.frame(.03, .03, .97, 1.37, PINK, .012)
    pic("poster_beds", 1, 1.4, GRAPE, forty)
    def fits(s):
        s.rect(0, 0, 1, 1.4, (240, 226, 196))
        for x, w, h in ((.22, .16, .34), (.5, .3, .52), (.8, .12, .72)): s.rect(x - w / 2, .5, x + w / 2, .5 + h * .72, SKY if w > .2 else ORANGE, r=.04); s.disc(x, .5 + h * .72 + w * .42, w * .44, (120, 200, 110))
        s.text(.5, 1.27, "ONE SIZE", .11, INK); s.text(.5, .35, "FITS ALL", .11, INK); s.text(.5, .22, "Some parts of you may have", .038, RED, bold=False); s.text(.5, .15, "to wait outside.", .038, RED, bold=False); s.frame(.03, .03, .97, 1.37, INK, .012)
    pic("poster_suits", 1, 1.4, WHITE, fits)

    # ---- At the cinema ----
    def film0(s):
        s.rect(0, 0, 1, 1.4, (18, 30, 60)); s.disc(.5, .84, .34, (206, 206, 214)); s.disc(.38, .94, .06, (176, 176, 190)); s.disc(.62, .72, .08, (176, 176, 190))
        s.rect(.48, .5, .52, 1.12, (150, 96, 54))
        for i in range(9): s.poly([(.42 + i * .02, .54), (.44 + i * .02, .54), (.3 + i * .05, .36), (.27 + i * .05, .36)], WHITE)
        s.text(.5, 1.27, "THE MOP", .12, WHITE); s.text(.5, .24, "WHO FELL TO EARTH", .072, SUN); s.text(.5, .12, "It landed on its head, as mops do.", .036, WHITE, bold=False)
    pic("film_0", 1, 1.4, INK, film0)
    def film1(s):
        s.rect(0, 0, 1, 1.4, (120, 20, 26)); s.disc(.5, .8, .3, SUN)
        s.d.ellipse(s.box(.28, .56, .72, .86), fill=(255, 214, 40)); s.disc(.62, .94, .13, (255, 214, 40)); s.poly([(.73, .96), (.73, .89), (.86, .92)], ORANGE); s.disc(.66, .97, .018, INK); s.rect(.55, 1.0, .74, 1.02, INK)
        s.text(.5, 1.27, "DUCK RAIN", .11, WHITE); s.text(.5, .38, "It never rains. It quacks.", .044, SUN, bold=False); s.text(.5, .2, "IN CINEMAS SOON", .07, WHITE); s.text(.5, .1, "Soon was nineteen years ago.", .036, WHITE, bold=False)
    pic("film_1", 1, 1.4, RED, film1)
    def film2(s):
        s.rect(0, 0, 1, 1.4, (16, 60, 48)); s.rect(.2, .5, .8, .92, (150, 156, 160), r=.04); s.rect(.26, .56, .74, .88, (40, 60, 70), r=.03); s.rect(.46, .92, .54, 1.06, STEEL); s.rect(.46, 1.02, .68, 1.08, STEEL, r=.02)
        for i in range(8): s.disc(.33 + i * .05, .6 + (i * 7 % 4) * .035, .045, WHITE)
        s.text(.5, 1.27, "THE SINK", .13, WHITE); s.text(.5, .34, "A FILM ABOUT A SINK", .06, SUN); s.text(.5, .22, "Eleven hours long,", .04, WHITE, bold=False); s.text(.5, .15, "with one break to do the dishes.", .04, WHITE, bold=False)
    pic("film_2", 1, 1.4, TEAL, film2)
    def screen(s):
        s.rect(0, 0, 7, 3.2, (226, 214, 184)); s.rect(3.48, 0, 3.52, 3.2, (150, 140, 120)); s.rect(0, 1.58, 7, 1.62, (150, 140, 120))
        s.disc(3.5, 1.6, 1.1, (60, 54, 48), .05); s.disc(3.5, 1.6, .95, (60, 54, 48), .03); s.text(3.5, 1.6, "19", .85, (50, 44, 40))
        s.text(3.5, 2.98, "THE FILM WILL START IN", .14, (50, 44, 40)); s.text(3.5, .2, "years, or when somebody has found the projectionist.", .13, (50, 44, 40), bold=False)
    pic("cinema_screen", 7, 3.2, WHITE, screen, 200)

    # ---- At the arcade ----
    names = (("BUCKET BLASTER", SKY), ("GREASE RACER", ORANGE), ("DUCKS FROM MARS", GREEN), ("MOP FIGHTER II", PINK))
    for i, (t, c) in enumerate(names):
        def marquee(s, t=t, c=c): s.rect(0, 0, .64, .17, NIGHT); s.text(.32, .085, t, min(.07, .7 / len(t)), c); s.frame(.008, .008, .632, .162, c, .008, .02)
        pic(f"marquee_{i}", .64, .17, NIGHT, marquee, 800)
    def dots(s, x, y, rows, c, z=.012):
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch != ".": s.rect(x + i * z, y - j * z, x + (i + 1) * z, y - (j + 1) * z, c)
    BUG = ("#..#..#.", ".######.", "##...###", "#.##..##", "##..##.#", "###...##", ".######.", ".#..#..#")   # a germ, seen through a microscope
    DUCK = ("...###..", "...#.###", "...####.", "#..###..", "#######.", ".######.", "..####..")
    def game0(s):
        s.rect(0, 0, .56, .42, (6, 8, 20)); s.text(.28, .395, "SCORE 000019", .02, WHITE)
        for j in range(3):
            for i in range(4): dots(s, .06 + i * .12, .35 - j * .09, BUG, (SKY, PINK, SUN)[j], .009)
        s.rect(.25, .03, .31, .07, SKY); s.rect(.27, .07, .29, .09, SKY); s.rect(.276, .11, .284, .16, WHITE)
    def game1(s):
        s.rect(0, 0, .56, .42, (110, 170, 210)); s.rect(0, 0, .56, .24, (150, 120, 60)); s.poly([(.0, 0), (.56, 0), (.31, .24), (.25, .24)], (70, 66, 64)); s.poly([(.26, 0), (.3, 0), (.283, .24), (.277, .24)], SUN)
        s.rect(.3, .03, .46, .09, RED, r=.01); s.rect(.33, .085, .43, .125, (60, 20, 20), r=.01); s.disc(.33, .03, .02, INK); s.disc(.43, .03, .02, INK); s.text(.28, .39, "LAP 1 OF 900", .022, WHITE)
    def game2(s):
        s.rect(0, 0, .56, .42, (60, 14, 24)); s.disc(.45, .32, .05, SUN)
        for i in range(3): dots(s, .06 + i * .16, .3 - (i % 2) * .06, DUCK, (GREEN, SUN, GREEN)[i], .014)
        s.rect(0, 0, .56, .06, (150, 60, 40)); s.text(.28, .1, "THEY COME IN PIECES", .022, WHITE)
    def game3(s):
        s.rect(0, 0, .56, .42, (36, 26, 70)); s.rect(0, 0, .56, .08, (90, 60, 120)); s.rect(.04, .36, .25, .385, GREEN); s.rect(.31, .36, .52, .385, RED); s.text(.28, .37, "VS", .025, WHITE)
        for x, k in ((.18, 1), (.38, -1)):
            s.rect(x - .008, .1, x + .008, .28, (170, 110, 60))
            for i in range(5): s.rect(x - .04 + i * .017, .07, x - .028 + i * .017, .13, WHITE)
            s.rect(x + k * .01, .2, x + k * .07, .215, SUN)
        s.text(.28, .31, "FIGHT, THEN RINSE", .02, SUN)
    for i, g in enumerate((game0, game1, game2, game3)): pic(f"game_{i}", .56, .42, INK, g, 700)
    def claw(s): s.rect(0, 0, 1, .24, (255, 90, 170)); s.text(.5, .15, "THE CLAW", .085, WHITE); s.text(.5, .05, "It has never let go of anything, and it has never picked anything up.", .0175, WHITE, bold=False); s.frame(.01, .01, .99, .23, SUN, .01, .02)
    pic("claw_sign", 1, .24, PINK, claw, 700)
    def change(s):
        s.rect(0, 0, .9, 1.8, GRAPE); s.text(.45, 1.62, "CHANGE", .13, SUN); s.text(.45, 1.47, "Insert your worries here.", .042, WHITE, bold=False)
        s.rect(.12, .95, .78, 1.36, NIGHT, r=.02); s.text(.45, 1.22, "PLEASE ACCEPT", .055, GREEN); s.text(.45, 1.09, "THAT NOTHING LASTS", .043, GREEN); s.rect(.3, .72, .6, .76, INK); s.rect(.2, .3, .7, .55, INK, r=.03); s.text(.45, .18, "COINS COME OUT WHEN THEY ARE READY", .026, WHITE)
        for i in range(5): s.disc(.3 + i * .075, .345, .035, SUN); s.disc(.3 + i * .075, .345, .024, (200, 150, 40))
    pic("change_machine", .9, 1.8, GRAPE, change)

    # ---- At the food court ----
    def stall(name, t, bg, c, rows, foot):
        def f(s):
            s.rect(0, 0, 2.6, 1.0, bg); s.frame(.02, .02, 2.58, .98, c, .03, .03); s.text(1.3, .84, t, .12, c)
            for i, (a, b) in enumerate(rows): y = .65 - i * .12; s.text(.14, y, a, .055, WHITE, "lm"); s.text(2.46, y, b, .055, c, "rm")
            s.text(1.3, .1, foot, .042, WHITE, bold=False)
        pic("menu_" + name, 2.6, 1.0, bg, f)
    stall("bagels", "BLACK HOLE BAGELS", (24, 20, 40), SUN, (("Plain bagel", "3 cr"), ("Bagel with an event horizon", "5 cr"), ("Just the hole", "4 cr"), ("Everything bagel (we mean everything)", "99 cr")), "Nothing escapes, so there are no refunds.")
    stall("noodles", "THE NOODLE NEBULA", (120, 26, 30), (255, 220, 150), (("Short noodle", "4 cr"), ("Long noodle", "8 cr"), ("One very long noodle", "20 cr"), ("Soup without the noodle", "2 cr")), "Please finish your noodle before you leave the galaxy.")
    def cctv(s):
        s.rect(0, 0, 1.2, .9, (10, 24, 20))
        for q in range(4):
            x, y = q % 2 * .6, q // 2 * .45; s.rect(x + .01, y + .01, x + .59, y + .44, (24, 60, 50)); s.poly([(x + .01, y + .01), (x + .59, y + .01), (x + .42, y + .2), (x + .18, y + .2)], (40, 90, 74)); s.text(x + .05, y + .4, "CAM %d" % (q + 1), .025, GREEN, "lm")
        s.rect(.25, .1, .35, .24, (90, 180, 140)); s.disc(.3, .27, .035, (90, 180, 140)); s.disc(.9, .16, .05, (90, 180, 140)); s.disc(.94, .22, .03, (90, 180, 140)); s.text(.9, .66, "NO SIGNAL,", .04, GREEN); s.text(.9, .6, "BUT IT IS WAVING", .03, GREEN)
        s.text(.3, .6, "STILL CLOSED", .035, GREEN)
        for i in range(45): s.rect(0, i * .02, 1.2, i * .02 + .004, (8, 18, 16))
    pic("cctv", 1.2, .9, INK, cctv, 500)
    def grease(s): s.rect(0, 0, .5, .2, SUN); s.text(.25, .125, "ELBOW GREASE", .046, INK); s.text(.25, .05, "Now with extra elbow.", .024, RED, bold=False)
    pic("elbow_grease", .5, .2, SUN, grease, 900)
    def token(s): s.disc(.1, .1, .098, (255, 196, 64)); s.disc(.1, .1, .08, (200, 140, 34), .006); s.d.ellipse(s.box(.05, .05, .14, .11), fill=(170, 112, 24)); s.disc(.12, .125, .026, (170, 112, 24)); s.poly([(.142, .13), (.142, .115), (.165, .12)], (170, 112, 24))
    pic("token", .2, .2, (255, 196, 64), token, 900)

    # ---- The lost property box, which has lost patience ----
    BOX, RIM = (62, 120, 170), (30, 62, 96)
    def lost(name, w, h, face=False, top=False):
        s = Sheet(w, h, 400, BOX, .5); s.rect(0, 0, w, h, RIM, height=175); s.rect(.09, .09, w - .09, h - .09, BOX, height=120, r=.03)
        n = max(2, round(w / .5))
        for i in range(n): x = .09 + (i + .5) * (w - .18) / n; s.rect(x - .03, .14, x + .03, h - .14, shade(BOX, .88), height=150, r=.02)
        def label(x, y, t, c, r=0): s.rect(x - .26, y - .1, x + .26, y + .1, c, height=160, r=.02); s.text(x, y + .035, t[0], .055, WHITE); s.text(x, y - .045, t[1], .036, WHITE, bold=False)
        if face:
            s.rect(.55, 1.1, 2.45, 1.52, SUN, height=160, r=.04); s.text(1.5, 1.37, "LOST PROPERTY", .17, INK); s.text(1.5, 1.2, "IT HAS BEEN HUNGRY SINCE CLOSING TIME!", .058, RED)
            label(.62, .8, ("GLOVES", "One of each"), PINK); label(2.4, .8, ("A SMALL DOG", "It is a hat."), (40, 130, 110))
        elif top: s.text(w / 2, h / 2, "FINDERS ARE NOT KEEPERS", .11, SUN)
        elif w > 2.5: s.rect(.9, .7, 2.1, 1.35, WHITE, height=155, r=.03); s.text(1.5, 1.17, "HAVE YOU LOST IT?", .085, INK); s.text(1.5, 1.0, "So have we.", .06, RED, bold=False); s.text(1.5, .84, "ASK AT THE DESK", .06, INK)
        else: label(.7, 1.4, ("UMBRELLA", "For indoor rain"), GRAPE); label(1.3, .6, ("A LEFT SOCK", "Still warm"), ORANGE)
        s.save(name, scuffs=120, wear=.14, edge=.3)
    lost("crate_g_face", 3, 2, face=True); lost("crate_g_front", 3, 2); lost("crate_g_side", 2, 2); lost("crate_g_top", 3, 2, top=True)


def flight():
    """Things you only see from the ship, in the stories between stations."""
    def pic(name, w, h, bg, fn, ppm=600):
        s = Sheet(w, h, ppm, bg); fn(s); s.rgb.save(os.path.join(OUT, name + ".png")); print(name)
    GREEN, DARK, AMBER = (120, 235, 150), (8, 26, 24), (255, 190, 80)
    def route(s):
        s.rect(0, 0, 1, .7, DARK)
        for i in range(1, 10): s.rect(i * .1 - .001, 0, i * .1 + .001, .7, (18, 48, 42))
        for i in range(1, 7): s.rect(0, i * .1 - .001, 1, i * .1 + .001, (18, 48, 42))
        s.text(.5, .62, "WHERE WOULD YOU LIKE TO GO?", .042, GREEN)
        s.text(.5, .535, "Somewhere greasier", .062, AMBER)
        pts = [(.14, .2), (.3, .33), (.48, .24), (.66, .36), (.84, .25)]
        for (a, b), (c, d) in zip(pts, pts[1:]):
            for k in range(9): s.disc(a + (c - a) * k / 9, b + (d - b) * k / 9, .005, GREEN)
        s.disc(*pts[0], .022, GREEN); s.disc(*pts[-1], .034, AMBER, .008); s.disc(*pts[-1], .012, AMBER)
        s.text(.14, .14, "YOU", .03, GREEN); s.text(.84, .175, "GRAVY", .03, AMBER)
        s.text(.5, .06, "ARRIVING IN 9 SONGS", .038, GREEN)
    pic("route", 1, .7, DARK, route, 900)
    def shops(s):
        s.rect(0, 0, 1, .7, DARK)
        for i in range(1, 10): s.rect(i * .1 - .001, 0, i * .1 + .001, .7, (18, 48, 42))
        for i in range(1, 7): s.rect(0, i * .1 - .001, 1, i * .1 + .001, (18, 48, 42))
        s.text(.5, .6, "NEXT STOP", .05, GREEN); s.text(.5, .47, "The shops", .1, AMBER)
        s.text(.5, .3, "SPENDING MONEY", .045, GREEN); s.text(.5, .22, "None", .06, AMBER)
        s.text(.5, .08, "ARRIVING IN 14 SONGS", .038, GREEN)
    pic("route_mall", 1, .7, DARK, shops, 900)
    PAPER = (244, 238, 222)
    def letter(s):
        s.rect(0, 0, .6, .8, PAPER); s.rect(0, .7, .6, .8, (22, 116, 118)); s.text(.3, .75, "HEAD OFFICE", .05, WHITE)
        s.text(.05, .64, "Dear janitor,", .034, INK, "lm", bold=False)
        s.text(.3, .53, "WELL DONE!", .068, ORANGE)
        s.text(.3, .43, "You are going to", .042, INK); s.text(.3, .375, "the shopping mall.", .042, INK)
        for i in range(3): s.rect(.06, .29 - i * .04, (.54, .5, .4)[i], .297 - i * .04, (150, 146, 136))
        s.text(.3, .13, "Please bring a mop.", .019, INK, bold=False)
        s.disc(.49, .08, .04, RED, .007); s.text(.49, .08, "OK", .03, RED)
    pic("letter_mall", .6, .8, PAPER, letter, 1200)
    def food(s):
        s.rect(0, 0, 3, 1.2, (24, 26, 36)); s.frame(.05, .05, 2.95, 1.15, AMBER, .035, .05)
        s.text(1.5, .84, "LAST FOOD FOR", .24, (244, 238, 222)); s.text(1.5, .52, "NINE LIGHT YEARS", .215, AMBER); s.text(1.5, .22, "You may still want to wait.", .11, (120, 220, 215), bold=False)
    pic("last_food", 3, 1.2, INK, food, 300)
    def dogs(s):
        s.rect(0, 0, 1.4, .4, RED); s.frame(.02, .02, 1.38, .38, AMBER, .02, .03); s.text(.7, .2, "HOT DOGS", .2, (244, 238, 222))
    pic("hot_dogs", 1.4, .4, RED, dogs, 500)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    jobs = dict(walls=walls, floor=floor, crates=crates, solar=solar, signs=signs, details=details, space=space, rooms=rooms, stations=stations, names=names, litter=litter, hotel=hotel, mall=mall, flight=flight)
    for name in (sys.argv[1:] or jobs): jobs[name]()   # e.g. "make_textures.py details" redraws only those
