"""A small seventies space-funk band, played by numpy. The tunes themselves are in make_trailer_music.py.

Call start() with a length and the length of a beat, let the instruments put() their notes on the tracks, then save().
"""
import numpy as np
from scipy.io import wavfile
from scipy.signal import lfilter, butter, sosfilt, fftconvolve

SR = 48000
KINDS = ("kick", "snare", "hat", "bass", "guitar", "strings", "brass", "keys", "lead", "fx")
LENGTH, STEP, SWING, N = 0.0, 0.125, 0.012, 0
ORIGIN = 0.0     # where bar 0 is, in seconds
rng, tracks, last = None, {}, [None]

def start(seconds, beat, seed=1974):
    """Clean tape: how long, and how many seconds to a beat."""
    global LENGTH, STEP, N, rng
    LENGTH, STEP, N, rng = seconds, beat / 4, int(round(SR * seconds)), np.random.default_rng(seed)
    last[0] = None
    for k in KINDS: tracks[k] = np.zeros((N + SR * 4, 2))

NAMES = {n: i for i, n in enumerate("C C# D D# E F F# G G# A A# B".split())}
def hz(note): return 440.0 * 2 ** ((NAMES[note[:-1]] + 12 * (int(note[-1]) + 1) - 69) / 12)
def when(bar, step): return ORIGIN + (bar * 16 + step) * STEP + (SWING if step % 2 else 0)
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

def piano(at, notes, steps, v=1.0, pan=-0.1):
    """A bright upright piano: every note is three strings that don't quite agree."""
    seconds = steps * STEP; t = T(seconds + 0.12); x = np.zeros(len(t))
    for n in notes:
        for d in (-0.0011, 0.0, 0.0013):
            f = hz(n) * (1 + d)
            for k in range(1, 9):
                if f * k < 11000: x += np.sin(2 * np.pi * f * k * np.sqrt(1 + 0.0004 * k * k) * t) * np.exp(-t * (1.3 + 0.9 * k)) / k ** 1.05
    x = x / (3 * len(notes)) + 0.10 * filt(rng.standard_normal(len(t)), "band", [900, 3000]) * np.exp(-t / 0.006)
    x *= np.minimum(1, t / 0.002) * np.clip((seconds + 0.1 - t) / 0.1, 0, 1)
    put("keys", at, np.tanh(x * 2.0), 0.44 * v, pan)

def bell(at, note, v=1.0, pan=0.0):
    """A shop bell: something has been bought."""
    t = T(0.9); f = hz(note)
    x = np.sin(2 * np.pi * f * t + 2.2 * np.exp(-t / 0.12) * np.sin(2 * np.pi * f * 3.51 * t)) * np.exp(-t / 0.22)
    put("keys", at, fade(x), 0.34 * v, pan)

def whistle(at, note, steps, v=1.0, slide=0.0):
    """Somebody whistling while they work."""
    t = T(steps * STEP * 0.95 + 0.05); f1 = hz(note); f0 = last[0] or f1; last[0] = f1
    f = f1 * (f0 / f1) ** np.exp(-t / 0.03) * 2 ** (slide / 12 * np.clip(t / t[-1], 0, 1) ** 1.5) * (1 + 0.009 * np.sin(2 * np.pi * 5.4 * t) * np.clip(t * 4 - 0.4, 0, 1))
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.05 * filt(rng.standard_normal(len(t)), "band", [1500, 5000])
    put("lead", at, x * np.minimum(1, t / 0.02) * np.clip((t[-1] - t) / 0.05, 0, 1), 0.30 * v, 0.05)

# ---------------- The mixing desk ----------------
def save(path, hush=None, loud=0.80):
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
    for a, b, v in hush or (): # stop time: everything, echo included, goes quiet
        i, j, f = int(a * SR), min(int(b * SR), N), int(0.012 * SR); g = np.full(max(0, j - i), v)
        k = min(f, len(g)); g[:k] = np.linspace(1, v, k); mix[i:j] *= g[:, None]
    mix = np.tanh(mix * 1.05)
    mix *= loud / np.abs(mix).max()
    mix[-int(SR * .08):] *= np.linspace(1, 0, int(SR * .08))[:, None]
    wavfile.write(path, SR, (mix * 32767).astype(np.int16))
    print("wrote", path)
