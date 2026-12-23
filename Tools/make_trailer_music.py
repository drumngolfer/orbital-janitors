"""Writes the trailer's music: an original seventies space-funk tune, 120 beats a minute, played by numpy.
Needs Python with numpy + scipy.  Run:  python Tools/make_trailer_music.py [where to save it]

One bar is two seconds, so the picture can cut on the beat. All the notes are in the lists below.
"""
import os, sys
import numpy as np
from scipy.io import wavfile
from scipy.signal import lfilter, butter, sosfilt, fftconvolve

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "..", "Assets", "Trailer", "TrailerMusic.wav")
SR, LENGTH = 48000, 70.0
STEP = 0.125                      # a sixteenth
SWING = 0.014                     # every other sixteenth comes a hair late
rng = np.random.default_rng(1974)
N = int(SR * LENGTH)
tracks = {k: np.zeros((N + SR * 4, 2)) for k in ("kick", "snare", "hat", "bass", "guitar", "strings", "brass", "keys", "lead", "fx")}

NAMES = {n: i for i, n in enumerate("C C# D D# E F F# G G# A A# B".split())}
def hz(note): return 440.0 * 2 ** ((NAMES[note[:-1]] + 12 * (int(note[-1]) + 1) - 69) / 12)
def when(bar, step): return bar * 2.0 + step * STEP + (SWING if step % 2 else 0)
def T(seconds): return np.arange(int(SR * seconds)) / SR
def env(t, a, d, hold=0.0): return np.minimum(1, t / a) * np.where(t < a + hold, 1, np.exp(-(t - a - hold) / d))
def fade(x, s=0.006):
    n = min(len(x), int(SR * s)); x = x.copy(); x[-n:] *= np.linspace(1, 0, n); return x
def filt(x, kind, f, order=2): return sosfilt(butter(order, np.array(f) / (SR / 2), kind, output="sos"), x)

def put(track, at, x, vol=1.0, pan=0.0):
    i = int(at * SR)
    if i < 0 or i >= N: return
    x = x[: len(tracks[track]) - i]
    l, r = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
    tracks[track][i:i + len(x), 0] += x * vol * l * 1.414
    tracks[track][i:i + len(x), 1] += x * vol * r * 1.414

def saw(f, t, phase=0.0, partials=None):
    """A sawtooth without the nasty overtones (sum of sines)."""
    n = min(partials or 40, int(SR * 0.42 / np.max(f)))
    p = 2 * np.pi * (np.cumsum(np.broadcast_to(f, t.shape)) / SR + phase)
    return sum(np.sin(k * p) / k for k in range(1, n + 1)) * 0.6

# ---------------- The band ----------------
def kick(at, v=1.0):
    t = T(0.34); f = 46 + 120 * np.exp(-t / 0.028)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.115) + 0.25 * filt(rng.standard_normal(len(t)), "high", 2500) * np.exp(-t / 0.004)
    put("kick", at, fade(np.tanh(x * 1.6)), 0.95 * v)

def snare(at, v=1.0, clap=True):
    t = T(0.3); n = rng.standard_normal(len(t))
    x = 0.5 * np.sin(2 * np.pi * 190 * t) * np.exp(-t / 0.05) + 0.6 * filt(n, "band", [1200, 7500]) * np.exp(-t / 0.075)
    if clap:
        for k, d in enumerate((0, 0.011, 0.022)):
            i = int(d * SR); m = filt(rng.standard_normal(len(t) - i), "band", [900, 3200]) * np.exp(-T(0.3)[: len(t) - i] / (0.007 if k < 2 else 0.07)); x[i:] += 0.8 * m
    put("snare", at, fade(x), 0.42 * v)

def hat(at, v=1.0, long=False):
    t = T(0.26 if long else 0.07); x = filt(rng.standard_normal(len(t)), "high", 7200, 4) * np.exp(-t / (0.09 if long else 0.018))
    put("hat", at, fade(x), 0.26 * v, 0.25)

def shaker(at, v=1.0):
    t = T(0.08); x = filt(rng.standard_normal(len(t)), "band", [5000, 11000]) * np.sin(np.pi * t / 0.08) ** 2
    put("hat", at, x, 0.16 * v, -0.4)

def tom(at, f, v=1.0, pan=0.0):
    t = T(0.4); x = np.sin(2 * np.pi * np.cumsum(f * (1 + 0.5 * np.exp(-t / 0.04))) / SR) * np.exp(-t / 0.14)
    put("snare", at, fade(np.tanh(x * 1.4)), 0.3 * v, pan)

def crash(at, v=1.0, length=2.4):
    t = T(length); x = filt(rng.standard_normal(len(t)), "high", 3800) * np.exp(-t / (length * 0.27)); y = filt(rng.standard_normal(len(t)), "high", 3800) * np.exp(-t / (length * 0.27))
    put("fx", at, fade(x), 0.2 * v, -0.6); put("fx", at, fade(y), 0.2 * v, 0.6)

def bass(at, note, steps, v=1.0, bite=1.0):
    t = T(steps * STEP * 0.92 + 0.03); f = hz(note)
    raw = saw(f, t, partials=24) + 0.35 * np.sign(np.sin(2 * np.pi * f * t))
    dark, bright = filt(raw, "low", min(420, f * 5)), filt(raw, "low", 1900)
    e = np.exp(-t / 0.075) * bite
    x = (dark * 0.9 + bright * e * 0.75 + 0.7 * np.sin(2 * np.pi * f * t)) * env(t, 0.004, 0.5, 0.05)
    put("bass", at, fade(np.tanh(x * 1.1), 0.02), 0.5 * v)

def pluck(f, length, damp=0.994, bright=6000):
    n = int(SR / f - 0.5); x = np.zeros(int(SR * length)); x[:n] = filt(rng.uniform(-1, 1, n + 200), "low", bright)[200:]
    a = np.zeros(n + 2); a[0] = 1; a[n] = -damp / 2; a[n + 1] = -damp / 2
    return lfilter([1], a, x)

def scratch(at, notes, wah, v=1.0, length=0.09, pan=-0.35):
    """Wah-wah guitar: short chopped chords through a filter that opens and closes."""
    x = sum(pluck(hz(n), length + 0.05, 0.97, 9000) for n in notes)
    x = filt(x, "band", [wah * 0.72, wah * 1.4]) * 2.2 + 0.25 * x
    t = np.arange(len(x)) / SR
    put("guitar", at, fade(x * env(t, 0.002, length * 0.5, length * 0.4)), 0.2 * v, pan)

def strings(at, notes, seconds, v=1.0, attack=0.12, bright=3200, slide=0.0):
    t = T(seconds + 0.35)
    for ch in (-0.7, 0.7):
        x = np.zeros(len(t))
        for n in notes:
            for d in (-0.007, 0.0, 0.0065):
                f = hz(n) * (1 + d + 0.003 * np.sin(2 * np.pi * (5.3 + d * 40) * t + ch * 2)) * (2 ** (slide / 12 * np.minimum(0, t / 0.18 - 1)) if slide else 1)
                x += saw(f, t, rng.random(), 18)
        x = filt(filt(x, "low", bright), "high", 260) / (len(notes) * 1.7)
        e = np.minimum(1, t / attack) * np.clip((seconds + 0.3 - t) / 0.3, 0, 1)
        put("strings", at, x * e, 0.26 * v, ch)

def brass(at, notes, steps, v=1.0):
    t = T(steps * STEP + 0.08); x = np.zeros(len(t))
    for i, n in enumerate(notes):
        f = hz(n) * (1 - 0.03 * np.exp(-t / 0.022)) * (1 + 0.004 * np.sin(2 * np.pi * 5.6 * t) * np.clip(t * 3 - 0.6, 0, 1))
        x += saw(f * (1 + 0.0025 * (i % 3 - 1)), t, rng.random(), 26)
    lo, hi = filt(x, "low", 1300), filt(x, "low", 5200)
    k = np.clip(t / 0.05, 0, 1) * (0.45 + 0.55 * np.exp(-t / 0.22))
    e = np.minimum(1, t / 0.014) * np.clip((steps * STEP + 0.05 - t) / 0.05, 0, 1)
    put("brass", at, np.tanh((lo * (1 - k) + hi * k) / len(notes) * 1.9) * e, 0.32 * v, 0.2)

def keys(at, notes, seconds, v=1.0):
    t = T(seconds + 0.5); x = np.zeros(len(t))
    for n in notes:
        f = hz(n); x += np.sin(2 * np.pi * f * t + 1.5 * np.exp(-t / 0.35) * np.sin(2 * np.pi * f * t) + 0.35 * np.exp(-t / 0.05) * np.sin(2 * np.pi * f * 14 * t)) * np.exp(-t / 1.5)
    x *= np.minimum(1, t / 0.004) * np.clip((seconds + 0.4 - t) / 0.4, 0, 1) / len(notes)
    trem = 0.35 * np.sin(2 * np.pi * 4.6 * t)
    i = int(at * SR); L = len(tracks["keys"][i:i + len(x)])
    tracks["keys"][i:i + L, 0] += (x * (1 + trem))[:L] * 0.42 * v; tracks["keys"][i:i + L, 1] += (x * (1 - trem))[:L] * 0.42 * v

last = [None]
def lead(at, note, steps, v=1.0):
    """A little analogue synth that slides from note to note."""
    t = T(steps * STEP * 0.96 + 0.04); f1 = hz(note); f0 = last[0] or f1; last[0] = f1
    f = f1 * (f0 / f1) ** np.exp(-t / 0.018) * (1 + 0.007 * np.sin(2 * np.pi * 5.8 * t) * np.clip(t * 5 - 0.7, 0, 1))
    p = np.cumsum(f) / SR; x = 0.5 * saw(f, t, 0, 22) + 0.35 * np.sign(np.sin(2 * np.pi * p)) * 0.6 + 0.4 * np.sin(2 * np.pi * p)
    x = filt(x, "low", 3600) * np.minimum(1, t / 0.006) * np.clip((t[-1] - t) / 0.04, 0, 1)
    put("lead", at, x, 0.24 * v, 0.08)

def pizz(at, note, v=1.0, pan=0.0):
    x = pluck(hz(note), 0.5, 0.985, 3500); t = np.arange(len(x)) / SR
    put("guitar", at, fade(x * np.exp(-t / 0.14)), 0.5 * v, pan)

def riser(at, seconds, v=1.0, f0=300, f1=7000):
    t = T(seconds); n = rng.standard_normal(len(t)); out = np.zeros(len(t)); size = SR // 50
    win = np.hanning(size * 2)
    for i in range(0, len(t) - size * 2, size):
        f = f0 * (f1 / f0) ** (i / len(t)); out[i:i + size * 2] += filt(n[i:i + size * 2], "band", [f * 0.8, f * 1.25]) * win
    out *= (t / seconds) ** 2
    put("fx", at, fade(out), 0.5 * v)

# ---------------- The tune ----------------
CH = {  # the chord for strings and brass, the guitar's little grip, and the bass's root
    "Em": (("G3", "B3", "D4", "F#4"), ("D4", "G4", "B4"), "E1"), "A7": (("G3", "C#4", "E4", "F#4"), ("C#4", "G4", "A4"), "A1"),
    "C": (("G3", "B3", "D4", "E4"), ("E4", "G4", "B4"), "C2"), "D": (("F#3", "A3", "D4", "E4"), ("D4", "F#4", "A4"), "D2"),
    "B7": (("F#3", "A3", "D#4", "F#4"), ("D#4", "A4", "B4"), "B1"), "E": (("G#3", "B3", "E4", "F#4"), ("E4", "G#4", "B4"), "E1"),
}
UP = lambda n, o=1: n[:-1] + str(int(n[-1]) + o)
def add(note, semis):
    i = NAMES[note[:-1]] + 12 * int(note[-1]) + semis; return "C C# D D# E F F# G G# A A# B".split()[i % 12] + str(i // 12)

BASS = (  # step, semitones above the root, length, loudness
    [(0, 0, 2, 1), (3, 12, 1, .8), (4, 0, 1, .7), (6, 10, 1, .8), (7, 12, 1, .9), (10, 0, 2, 1), (13, 7, 1, .7), (14, 10, 1, .8), (15, 12, 1, .7)],
    [(0, 0, 2, 1), (2, 12, 1, .7), (5, 0, 1, .8), (6, 12, 1, .8), (8, 0, 1, .9), (11, 7, 1, .8), (12, 10, 2, .9), (14, 12, 1, .8), (15, 0, 1, .6)],
)
GUITAR = "x.xXx.xX.xX.x.Xx"

def groove(bar, chord, chord2=None, drums=1.0, guitar=1.0, pad=0.0, low=1.0, hats=True):
    for s in range(16):
        at = when(bar, s)
        ch = CH[chord2 if chord2 and s >= 8 else chord]
        if drums:
            if s % 4 == 0: kick(at, drums)
            if s in (4, 12): snare(at, drums)
            if s == 15 and bar % 2: snare(at, 0.3 * drums, False)
        if hats:
            if s % 4 == 2: hat(at, 1.0, True)
            else: hat(at, 0.55 if s % 2 == 0 else 0.35)
            shaker(at, 1.0 if s % 4 == 0 else 0.6)
        g = GUITAR[s]
        if guitar and g != ".": scratch(at, ch[1], 900 + 900 * abs(np.sin(s * 0.9 + bar)), guitar * (1.0 if g == "X" else 0.6), 0.12 if g == "X" else 0.05)
    for s, up, n, v in BASS[bar % 2]:
        ch = CH[chord2 if chord2 and s >= 8 else chord]
        if low: bass(when(bar, s), add(ch[2], up), n, v * low)
    if pad:
        strings(when(bar, 0), [UP(n) for n in CH[chord][0]], 1.0 if chord2 else 2.0, pad, 0.05)
        if chord2: strings(when(bar, 8), [UP(n) for n in CH[chord2][0]], 1.0, pad, 0.05)

def stab(at, chord, steps=1.4, v=1.0, up=1): brass(at, [UP(n, up) for n in CH[chord][0]] + [UP(CH[chord][0][-1], up)], steps, v)

HOOK = [
    [("E5", 0, 2), ("G5", 3, 1), ("B5", 4, 3), ("A5", 8, 2), ("G5", 10, 1), ("A5", 11, 3), ("D5", 14, 2)],
    [("E5", 0, 5), ("C#5", 6, 2), ("E5", 8, 2), ("G5", 11, 2), ("F#5", 14, 2)],
    [("G5", 0, 3), ("E5", 3, 1), ("G5", 4, 2), ("B5", 6, 4), ("A5", 11, 1), ("G5", 12, 4)],
    [("A5", 0, 4), ("F#5", 4, 2), ("D5", 6, 2), ("F#5", 8, 2), ("A5", 11, 2), ("B5", 14, 2)],
]
def hook(bar, which, v=1.0):
    for n, s, l in HOOK[which]: lead(when(bar, s), n, l, v)

# 0:00  Alone in the dark: a low hum, an electric piano, a long way from home
t = T(8.3)
drone = (np.sin(2 * np.pi * 41.2 * t) + 0.6 * np.sin(2 * np.pi * 61.8 * t + np.sin(2 * np.pi * 0.21 * t)) + 0.25 * filt(saw(82.4, t, 0, 12), "low", 300)) * np.minimum(1, t / 1.5) * np.clip((8.0 - t) / 0.15, 0, 1)
put("fx", 0, drone, 0.10)
keys(0.5, ["E3", "B3", "D4", "F#4", "G4"], 2.4, 1.0); keys(2.25, ["B4"], 0.6, 0.45); keys(2.5, ["D5"], 0.9, 0.5)
keys(3.0, ["A2", "G3", "C#4", "F#4", "B4"], 2.6, 1.0); keys(4.75, ["E5"], 0.5, 0.4); keys(5.0, ["C#5"], 0.8, 0.45)
for s in range(12): pizz(3.0 + s * 0.25, ("E2", "E3")[s % 2], 0.30 + 0.02 * s, (-0.3, 0.3)[s % 2])
riser(5.5, 2.45, 0.9)
for i, s in enumerate((12, 13, 14, 15)): snare(when(3, s), 0.35 + 0.18 * i, i == 3)
tom(7.0, 150, 0.6, -0.4); tom(7.25, 120, 0.7, 0); tom(7.375, 95, 0.8, 0.4)

# 0:08  In comes the band
crash(8); stab(8, "Em", 2)
for bar, c in zip(range(4, 9), ("Em", "A7", "Em", "A7", "Em")): groove(bar, c, pad=0.55 if bar >= 6 else 0)
stab(when(5, 10), "A7", 1.2, .8); stab(when(5, 13), "A7", 2, .8)
hook(7, 0, 0.0 + 0.8); hook(8, 1, 0.8)
stab(when(7, 14), "A7", 1.5, .9)
# 0:18  A hit on every cut
crash(18, .8)
for k, c in enumerate(("C", "D", "Em", "A7")): stab(18 + k, c, 2.4, 1.0)
stab(21.5, "B7", 2.4, 1.0)
groove(9, "C", "D"); groove(10, "Em", "A7")
# 0:22  The time lapse winds upwards
crash(22, .8)
groove(11, "C", "D", pad=0.8); groove(12, "Em", "B7", pad=0.9)
CLIMB = "E4 G4 B4 C5 E5 G5 E5 B4  F#4 A4 D5 E5 F#5 A5 F#5 D5  G4 B4 E5 F#5 G5 B5 G5 E5  A4 B4 D#5 F#5 A5 B5 D#6 F#6".split()
for i, n in enumerate(CLIMB): lead(22 + i * STEP, n, 0.9, 0.45 + 0.012 * i)
riser(24, 1.95, 0.8)
# 0:26  Shopping: just bass, guitar and hats
crash(26, .6)
groove(13, "Em", drums=0, guitar=1.25)
for s in (0, 6, 8, 14): kick(when(13, s), .8)
for i, s in enumerate((8, 12)): keys(27 + i * .5, ["B4", "E5", "G5"], 0.3, 0.7)
groove(14, "A7", pad=0.5); crash(29, 1.0); stab(29, "A7", 2.5); snare(28.75, .8); snare(28.875, .9)
groove(15, "C", "D", pad=0.8); stab(30.5, "D", 2.5); stab(31.5, "B7", 1.2, .8); stab(31.75, "B7", 1.6, .9)
# 0:32  Up, up, up
crash(32, .9)
groove(16, "Em", "A7", pad=0.7); groove(17, "C", "D", pad=0.9); hook(16, 0, .9); hook(17, 3, .9)
strings(32, ["E5", "B5"], 1.9, .5, .4, slide=-5); strings(34, ["A5", "D6"], 1.9, .6, .4, slide=-5)
# 0:36  On tiptoe
stab(36, "Em", 1.0, .8)
for s, n in ((0, "E3"), (2, "G3"), (4, "A3"), (6, "A#3"), (8, "B3"), (10, "A#3"), (12, "A3"), (14, "G3")): pizz(when(18, s), n, 1.0, -0.2); pizz(when(18, s) + .004, UP(n), 0.5, 0.3)
for s in (0, 8): bass(when(18, s), "E1", 1, .9)
for s in range(0, 16, 2): hat(when(18, s + 0), .6)
# 0:38  ... and stop. Two shy little notes.
tom(38.0, 60, .8); pizz(39.5, "E3", .5); pizz(39.75, "E3", .4); pizz(41.0, "A#3", .5, .2)
for i, s in enumerate((12, 13, 14, 15)): snare(when(20, s), .5 + .15 * i, i > 1)
riser(41.0, 0.98, .6)
# 0:42  The whole crew
crash(42); stab(42, "Em", 2)
for bar, c, h in ((21, "Em", 0), (22, "A7", 1)): groove(bar, c, pad=.9); hook(bar, h, 1.0)
stab(when(22, 14), "A7", 1.6, .9)
# 0:46  Eight names, eight hits
groove(23, "C", "D"); groove(24, "Em", "B7")
for i, (c, top_) in enumerate(zip(("C", "C", "D", "D", "Em", "Em", "B7", "B7"), ("E5", "G5", "F#5", "A5", "G5", "B5", "A5", "D#6"))):
    stab(46 + i * .5, c, 1.8, .95); lead(46 + i * .5, top_, 2.5, .8); snare(46 + i * .5, .35, False)
crash(46, .6)
# 0:50
crash(50); 
for bar, c, h in ((25, "Em", 0), (26, "A7", 1), (27, "C", 2), (28, "D", 3)): groove(bar, c, pad=1.0); hook(bar, h, 1.0)
stab(54, "C", 2, .8); stab(56, "D", 2, .8); stab(when(28, 12), "B7", 1.2, .9); stab(when(28, 14), "B7", 1.4, 1)
# 0:58  Here it comes
crash(58)
groove(29, "C", "D", pad=1.2); groove(30, "B7", pad=1.2)
for i, n in enumerate(("E5", "F#5", "A5", "B5", "D#6")): strings(58 + (0, 1, 2, 3, 3.5)[i], [n, UP(n, -1)], (1, 1, 1, .5, .5)[i], .8, .05)
for i in range(16): snare(60 + i * STEP, .18 + .05 * i, i == 15)
riser(60, 1.98, 1.0)
# 0:62  The name of the game
kick(62); kick(62.005, .5); crash(62, 1.3, 4.0); stab(62, "E", 3.4, 1.1); bass(62, "E1", 12, 1.1)
strings(62, ["E4", "G#4", "B4", "F#5", "B5"], 3.0, 1.2, .03)
for n, s, l in (("B4", 4, 1), ("E5", 5, 1), ("G#5", 6, 2), ("F#5", 8, 2), ("B5", 11, 5)): lead(when(31, s), n, l, .9)
keys(63.0, ["E4", "G#4", "B4", "C#5", "F#5"], 2.6, .9)
# 1:06  One more thing
for i, n in enumerate(("E3", "G3", "A#3")): pizz(66.25 + i * .25, n, .55, -.2 + .2 * i)
kick(69.5, .8); snare(69.5, .5); stab(69.5, "E", 1.1, .8); bass(69.5, "E1", 1.5, 1)

# ---------------- The mixing desk ----------------
kicks = np.abs(tracks["kick"]).max(axis=1); duck = np.ones(len(kicks)); level = 0.0
block = 240
peak = kicks[: len(kicks) // block * block].reshape(-1, block).max(axis=1); g = np.zeros(len(peak))
for i, p in enumerate(peak): level = max(min(1, p * 1.2), level * 0.93); g[i] = level
duck = np.interp(np.arange(len(kicks)), np.arange(len(g)) * block, 1 - 0.42 * g)[:, None]
ir = np.stack([rng.standard_normal(int(SR * 1.5)) * np.exp(-T(1.5) / 0.32) for _ in range(2)], axis=1)
ir = np.stack([filt(filt(ir[:, c], "low", 5200), "high", 300) for c in (0, 1)], axis=1); ir /= np.sqrt((ir ** 2).sum(axis=0))
gain = dict(kick=.58, snare=1.75, hat=.85, bass=.44, guitar=2.3, strings=1.15, brass=1.8, keys=.95, lead=.95, fx=1.0)
send = dict(kick=0, snare=.16, hat=.05, bass=0, guitar=.12, strings=.30, brass=.22, keys=.28, lead=.20, fx=.25)
mix, wet = np.zeros((N + SR * 4, 2)), np.zeros((N + SR * 4, 2))
for k, x in tracks.items():
    y = x * gain[k] * (duck if k in ("bass", "strings", "guitar", "lead", "keys") else 1)
    mix += y; wet += y * send[k]
for c in (0, 1): mix[:, c] += fftconvolve(wet[:, c], ir[:, c])[: len(mix)] * 0.9
mix = np.stack([filt(mix[:, c], "high", 28) for c in (0, 1)], axis=1)[:N]
mix[int(38.03 * SR):int(38.4 * SR)] *= np.linspace(1, .25, int(38.4 * SR) - int(38.03 * SR))[:, None]
mix[int(38.4 * SR):int(39.4 * SR)] *= .25
mix = np.tanh(mix * 1.05)
mix *= 0.80 / np.abs(mix).max()
wavfile.write(OUT, SR, (mix * 32767).astype(np.int16))
if "-stems" in sys.argv:
    for k, x in tracks.items(): print(f"{k:8s} rms {20 * np.log10(np.sqrt((x[8 * SR:36 * SR] ** 2).mean()) * gain[k] + 1e-9):6.1f} dB")
print("wrote", OUT)
