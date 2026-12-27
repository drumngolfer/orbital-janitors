"""Writes the music for the trailer and the short clips: original space disco, played by the band in band.py.
Needs Python with numpy + scipy.  Run:  python Tools/make_trailer_music.py [name ...]   (Trailer, HiddenSunset ...)

A beat is 28 frames of a 60 a second video, so four beats to a bar is 1.8667 seconds and every cut can be on a beat.
"""
import os, sys
import numpy as np
from band import *
import band

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Assets", "Trailer")
os.makedirs(os.path.join(OUT, "Shorts"), exist_ok=True)
BEAT = 28 / 60

CHORDS = {  # for the strings and the brass, a grip for the guitar and the piano, and the bass's note
    "Am": ("G3 C4 E4 A4", "A4 C5 E5", "A1"), "D9": ("F#3 C4 E4 A4", "A4 C5 F#5", "D2"), "F": ("A3 C4 E4 G4", "A4 C5 F5", "F1"),
    "G": ("G3 B3 D4 A4", "G4 B4 D5", "G1"), "E7": ("G#3 B3 D4 E4", "G#4 B4 E5", "E1"), "C": ("G3 C4 E4 G4", "G4 C5 E5", "C2"),
    "A": ("A3 C#4 E4 B4", "A4 C#5 E5", "A1"), "Dm": ("F3 A3 C4 E4", "A4 D5 F5", "D2"),
}
NOTES = "C C# D D# E F F# G G# A A# B".split()
key = 0     # semitones up from A minor

def up(note, semis):
    i = NOTES.index(note[:-1]) + 12 * int(note[-1]) + semis
    return NOTES[i % 12] + str(i // 12)
def T_(note): return up(note, key)
def pads(c, o=0): return [T_(up(n, 12 * o)) for n in CHORDS[c][0].split()]
def grip(c, o=0): return [T_(up(n, 12 * o)) for n in CHORDS[c][1].split()]
def root(c): return T_(CHORDS[c][2])

BASS = (  # step, semitones up from the chord's note, length, loudness
    [(0, 0, 2, 1), (2, 12, 1, .75), (4, 0, 2, .95), (6, 12, 1, .8), (7, 12, 1, .5), (8, 0, 2, 1), (10, 12, 1, .8), (12, 0, 1, .9), (13, 7, 1, .7), (14, 10, 1, .8), (15, 12, 1, .7)],
    [(0, 0, 2, 1), (3, 12, 1, .8), (4, 0, 1, .8), (6, 12, 2, .85), (8, 0, 2, 1), (10, 7, 1, .7), (11, 12, 1, .8), (12, 10, 2, .8), (14, 7, 1, .75), (15, 5, 1, .6)],
)
GUITAR = "X.xx.Xx.X.xx.XxX"
PIANO = (0, 3, 6, 10, 13)

def drums(bar, v=1.0, clap=True, hats=1.0, share=16):
    for s in range(share):
        at = when(bar, s)
        if v and s % 4 == 0: kick(at, v)
        if v and clap and s in (4, 12): snare(at, v)
        if hats:
            if s % 4 == 2: hat(at, 1.05 * hats, True)
            else: hat(at, (0.5 if s % 2 == 0 else 0.3) * hats)
            shaker(at, (1.0 if s % 4 == 0 else 0.55) * hats)

def low(bar, c, c2=None, v=1.0, share=16):
    for s, semis, n, loud in BASS[bar % 2]:
        if s < share: bass(when(bar, s), up(root(c2 if c2 and s >= 8 else c), semis), n, loud * v)

def wah(bar, c, c2=None, v=1.0, share=16):
    for s in range(share):
        g = GUITAR[s]
        if g != ".": scratch(when(bar, s), grip(c2 if c2 and s >= 8 else c), 800 + 1100 * abs(np.sin(s * 0.7 + bar * 1.3)), v * (1.0 if g == "X" else 0.6), 0.12 if g == "X" else 0.05)

def tinkle(bar, c, c2=None, v=1.0, share=16):
    for s in PIANO:
        if s < share: piano(when(bar, s), [up(root(c2 if c2 and s >= 8 else c), 24)] + grip(c2 if c2 and s >= 8 else c), 2, v * (1 if s in (0, 6) else .8))

def sweep(bar, c, c2=None, v=1.0, o=1):
    strings(when(bar, 0), pads(c, o), BEAT * (2 if c2 else 4), v, 0.05)
    if c2: strings(when(bar, 8), pads(c2, o), BEAT * 2, v, 0.05)

def band_in(bar, c, c2=None, pad=0.0, pno=0.0, gtr=1.0, d=1.0):
    drums(bar, d); low(bar, c, c2)
    if gtr: wah(bar, c, c2, gtr)
    if pno: tinkle(bar, c, c2, pno)
    if pad: sweep(bar, c, c2, pad)

def hit(at, c, steps=1.5, v=1.0, o=1): brass(at, pads(c, o) + [up(pads(c, o)[-1], 12)], steps, v)

HOOK = (
    [("E5", 0, 2), ("E5", 3, 1), ("D5", 4, 1), ("C5", 6, 2), ("A4", 8, 2), ("C5", 11, 1), ("D5", 12, 2), ("E5", 14, 2)],
    [("F#5", 0, 4), ("E5", 6, 2), ("D5", 8, 2), ("C5", 11, 1), ("A4", 12, 4)],
    [("A5", 0, 3), ("G5", 3, 1), ("F5", 4, 2), ("E5", 6, 2), ("C5", 8, 3), ("E5", 11, 1), ("F5", 12, 2), ("G5", 14, 2)],
    [("B5", 0, 3), ("A5", 3, 1), ("G5", 4, 2), ("D5", 6, 2), ("E5", 8, 6), ("G#5", 14, 2)],
)
def hook(bar, which, v=1.0, play=lead):
    for n, s, l in HOOK[which % 4]: play(when(bar, s), T_(n), l, v)
def roll(at, steps, v=1.0):
    for i in range(steps): snare(at + i * band.STEP, v * (.2 + .75 * i / steps), i == steps - 1)
def b(beats): return beats * BEAT
TURN = ("Am", None), ("D9", None), ("F", None), ("G", "E7")

# ---------------- The trailer, 46 bars ----------------
def trailer():
    global key
    key = 0
    start(46 * 4 * BEAT, BEAT)
    # Bars 0 and 1: a long way from home, somebody whistles to keep their spirits up
    t = T(b(12)); hum = (np.sin(2 * np.pi * 55 * t) + .5 * np.sin(2 * np.pi * 82.4 * t + np.sin(2 * np.pi * .2 * t))) * np.minimum(1, t / 1.2) * np.clip((b(8) - t) / .1, 0, 1)
    put("fx", 0, hum, .09)
    piano(b(.5), ["A2", "E3", "C4", "G4"], 14, .5); piano(b(4), ["D3", "A3", "F#4", "C5"], 14, .5)
    for n, s, l in (("E5", 4, 3), ("D5", 8, 1), ("C5", 10, 3), ("A4", 14, 5)): whistle(when(0, s), n, l, .8)
    for n, s, l in (("C5", 4, 2), ("D5", 6, 2), ("E5", 8, 6)): whistle(when(1, s), n, l, .8, -1.0 if s == 8 else 0)
    for i in range(6): pizz(when(1, 4 + i * 2), ("A2", "E2")[i % 2], .3 + .04 * i, (-.3, .3)[i % 2])
    # Bar 2: a fanfare for a very small gun
    hit(b(8), "A", 1.6, .9); kick(b(8)); crash(b(8), .5, 1.4); hit(b(8.75), "A", .8, .7); hit(b(9), "D9", 1.0, .8); hit(b(9.5), "E7", 4.0, 1.0); kick(b(9.5))
    pizz(b(11.5), "E6", .5, .3)
    # Bar 3: a small squirt, and then something comes up from below
    whistle(b(12.9), "E5", 5, .7, -7); pizz(b(14), "A2", .4); pizz(b(14.5), "E2", .4)
    riser(b(14), b(2) - .02, 1.0); roll(b(15), 4, .9); tom(b(15.25), 150, .7, -.4); tom(b(15.5), 120, .8); tom(b(15.75), 90, .9, .4)
    # Bars 4 to 9: six guns
    crash(b(16)); hit(b(16), "Am", 2)
    for i in range(6):
        c, c2 = TURN[i % 4]
        band_in(4 + i, c, c2, pad=.0 if i < 2 else .6, pno=.0 if i < 4 else .8)
        hook(4 + i, i, .9)
        hit(when(4 + i, 0), c, 1.6, .85)
        if i % 2: hit(when(4 + i, 13), c2 or c, 1.0, .7); hit(when(4 + i, 14), c2 or c, 1.6, .8)
    crash(b(32), .7)
    # Bars 10 and 11: shopping. A bell for everything that is bought
    crash(b(40), .5)
    for i in (10, 11):
        c = ("F", "G")[i - 10]
        drums(i, 0, hats=.8); low(i, c, v=.85); wah(i, c, v=1.2)
        for s in (0, 8): kick(when(i, s), .8)
    for at, n in zip((3, 4, 5, 5.5, 6, 6.5, 7), "C5 D5 E5 G5 A5 C6 D6".split()): bell(b(40 + at), n, .9, .2); snare(b(40 + at), .25, False)
    riser(b(46), b(2) - .02, .6)
    # Bars 12 and 13: walls, floors ... and, yes
    crash(b(48), .7); band_in(12, "Am", "D9", pad=.6, pno=.8); hit(b(48), "Am", 2.4); hit(b(50), "D9", 2.4)
    for s, n in ((0, "A1"), (3, "C2"), (6, "D2"), (8, "D#2"), (10, "E2"), (13, "G2"), (14, "E2")): bass(when(13, s), n, 1.4, .95)
    for s in range(0, 16, 4): hat(when(13, s), .7); hat(when(13, s + 2), .9, True)
    snare(when(13, 4), .6); snare(when(13, 12), .8); scratch(when(13, 3), grip("Am"), 1500, 1.4, .2); scratch(when(13, 11), grip("D9"), 1900, 1.4, .2)
    # Bars 14 and 15: up the ladder while the dirt comes off
    crash(b(56), .8); band_in(14, "F", "G", pad=.8, pno=.7); band_in(15, "Am", "E7", pad=1.0, pno=.7)
    for i, n in enumerate("A4 C5 E5 F5 A5 C6 A5 E5 G4 B4 D5 G5 B5 D6 B5 G5 A4 C5 E5 A5 C6 E6 C6 A5 G#4 B4 D5 E5 G#5 B5 D6 E6".split()): lead(b(56) + i * band.STEP, n, .9, .42 + .012 * i)
    riser(b(60), b(4) - .02, .8); bell(b(62.3), "E6", .8)
    # Bars 16 to 19: something in the crate
    hit(b(64), "Am", 1.0, .8); kick(b(64))
    for bar in (16, 17):
        for s, n in enumerate("A2 C3 D3 D#3 E3 D#3 D3 C3".split()): pizz(when(bar, s * 2), n, 1.0, -.2); pizz(when(bar, s * 2) + .004, up(n, 12), .5, .3)
        for s in range(2, 16, 4): hat(when(bar, s), .6)
        for s in (0, 8): bass(when(bar, s), "A1", 1, .8)
    for k in (1, 2, 3): bell(b(64 + k), ("E5", "G5", "A5")[k - 1], .6, -.3)
    strings(b(68), ["D#4", "A4"], b(3.6), .5, 1.2, slide=0); tom(b(71), 70, .8); tom(b(71.5), 62, .9)
    band_in(18, "D9", gtr=1.1); hook(18, 1, .7); hit(b(72), "D9", 1.2, .8)
    band_in(19, "F", "G", pad=.6); roll(b(79), 4, .8); riser(b(78), b(2) - .02, .6)
    for k in range(4): bell(b(76 + k), ("A5", "C6", "D6", "E6")[k], .5, .3)
    # Bars 20 and 21: a costume on every beat
    crash(b(80), .8); band_in(20, "Am", "F"); band_in(21, "D9", "E7")
    for i, (c, n) in enumerate(zip(("Am", "Am", "F", "F", "D9", "D9", "E7", "E7"), "E5 A5 C6 A5 F#5 A5 B5 G#5".split())): hit(b(80 + i), c, 1.7, .95); lead(b(80 + i), n, 3, .8)
    # Bars 22 and 23: a cactus, a cat, a slice of toast and a jelly
    for i, c in enumerate(("F", "G")): drums(22 + i, 1); low(22 + i, c); wah(22 + i, c); tinkle(22 + i, c, v=.9); hook(22 + i, 2 + i, .8, whistle)
    for i in range(4): hit(b(88 + i * 2), ("F", "F", "G", "E7")[i], 1.0, .7)
    roll(b(95), 4, .9)
    # Bars 24 to 27: the dance, and then the whole crew
    crash(b(96)); crash(b(104), .8)
    for i in range(4):
        c, c2 = TURN[i]
        band_in(24 + i, c, c2, pad=1.0, pno=1.0); hook(24 + i, i, 1.0); hit(when(24 + i, 0), c, 1.4, .7)
        strings(when(24 + i, 0), [up(pads(c, 2)[-1], 0)], b(3.7), .6, .3, slide=-3)
    hit(when(27, 12), "E7", 1.2, .9); hit(when(27, 14), "E7", 1.6, 1)
    # Bars 28 to 31: the ship
    crash(b(112), .5)
    drums(28, .8, hats=.8); low(28, "Am"); wah(28, "Am", v=1.2)
    drums(29, .8, hats=.8, share=8); low(29, "D9", share=8); wah(29, "D9", v=1.2, share=8)
    for k in (1.1, 3.1, 5.1): bell(b(112 + k), ("A5", "C6", "E6")[int(k // 2)], .8, .2)
    for k, c in enumerate(("F", "G", "A")): hit(b(118 + k), c, 2.6, 1); kick(b(118 + k)); snare(b(118.5 + k), .5); bass(b(118 + k), root(c), 3, 1); strings(b(118 + k), pads(c, 1), b(.95), .7, .05)
    kick(b(121)); roll(b(121), 4, .8)
    crash(b(122), .7)
    for n, s, l in (("E5", 0, 4), ("D5", 4, 1), ("C5", 5, 1), ("A4", 6, 4), ("C5", 11, 1), ("D5", 12, 1), ("E5", 13, 5)): lead(b(122) + s * band.STEP, n, l, .85)
    for k in range(6): kick(b(122 + k), .9); hat(b(122.5 + k), 1, True); bass(b(122 + k), ("A1", "A2", "F1", "F2", "E1", "E2")[k], 3, .95)
    for k in (1, 3, 5): snare(b(122 + k), .9)
    strings(b(122), pads("Am", 1), b(1.9), .8, .1); strings(b(124), pads("F", 1), b(1.9), .8, .1); strings(b(126), pads("E7", 1), b(1.95), .9, .1)
    riser(b(125), b(3) - .02, .9); roll(b(126), 8, .9)
    # Bars 32 and 33: the mall has music of its own, and nobody has ever found the switch
    for k, n in enumerate(("E5", "C5", "G5")): bell(b(128 + k * .5), n, .9, .3)
    for k, c in enumerate(("F", "G", "C", "E7")):
        at = b(128 + 2 * k)
        for s in (0, 3, 6): keys(at + s * band.STEP, pads(c), .3, .8 if s == 0 else .6)
        bass(at, root(c), 3, .55); bass(at + 3 * band.STEP, up(root(c), 7), 1, .4); bass(at + 4 * band.STEP, up(root(c), 7), 3, .5); bass(at + 7 * band.STEP, root(c), 1, .4)
        for s in range(8): shaker(at + s * band.STEP, .9 if s % 4 == 2 else .5)
        for s in (0, 3, 6): pizz(at + s * band.STEP, "A5", .25, .4)
    for n, s, l in (("A4", 4, 2), ("C5", 6, 2), ("E5", 8, 3), ("D5", 11, 1), ("B4", 12, 3), ("G4", 15, 1), ("G5", 16, 3), ("E5", 19, 2), ("C5", 21, 1), ("D5", 22, 2), ("B4", 24, 2), ("G#4", 26, 3)): whistle(b(128) + s * band.STEP, n, l, .75)
    roll(b(135), 4, .8); riser(b(134), b(2) - .02, .6)
    # Bars 34 and 35: up to the second floor, and round the shops
    crash(b(136), .9); band_in(34, "Am", "D9", pad=.9, pno=.9); hook(34, 0, .9); hit(b(136), "Am", 1.6, .85)
    strings(b(136), ["A4", "E5"], b(3.6), .7, .2, slide=7)
    band_in(35, "F", "G", pad=.8, pno=.9); hit(b(140), "F", 2.4, .9); hit(b(142), "G", 2.4, .9); hook(35, 2, .8)
    # Bars 36 and 37: the gravity goes, and the band goes with it
    kick(b(144), .9); hit(b(144), "Am", 1.0, .7); strings(b(145), ["A4", "E5", "A5"], b(1.3), .8, .05, slide=-14)
    strings(b(145.6), pads("D9", 1), b(5), .8, 1.0); strings(b(146), ["B4", "F#5"], b(4.8), .5, 1.6, slide=2)
    for k, n in enumerate("E6 B5 F#6 A5 D6 G#5 E6 C6 F#5 B5 E6".split()): bell(b(145.75 + k * .5 + (.12 if k % 3 == 1 else 0)), n, .6, (-.6, .5, -.1, .7)[k % 4])
    whistle(b(146.2), "A5", 7, .6, 5); whistle(b(148.4), "E5", 8, .6, 7)
    riser(b(149.5), b(2.5) - .02, .8); roll(b(151), 4, .9)
    # Bars 38 and 39: six janitors and a very large floor
    crash(b(152), 1.0); band_in(38, "F", "G", pad=1.0, pno=.9); band_in(39, "Am", "E7", pad=1.1, pno=.9)
    for i, n in enumerate("F4 A4 C5 F5 A5 C6 A5 F5 G4 B4 D5 G5 B5 D6 B5 G5 A4 C5 E5 A5 C6 E6 C6 A5 G#4 B4 D5 E5 G#5 B5 D6 E6".split()): lead(b(152) + i * band.STEP, n, .9, .5 + .012 * i)
    for k, c in enumerate(("F", "F", "G", "G", "Am", "Am", "E7", "E7")): hit(b(152 + k), c, 1.2 if k % 2 == 0 else .8, .6)
    riser(b(156), b(4) - .02, .9); roll(b(158), 8, .9); bell(b(158.3), "E6", .8)
    # Bars 40 and 41: everybody at once, a tone higher
    key = 2
    crash(b(160), 1.2)
    band_in(40, "Am", "D9", pad=1.2, pno=1.0); band_in(41, "F", "E7", pad=1.2, pno=1.0); hook(40, 0, 1.0); hook(41, 3, 1.0)
    for k, c in enumerate(("Am", "Am", "D9", "D9", "F", "F", "E7", "E7")): hit(b(160 + k), c, 1.6 if k % 2 == 0 else .9, .8)
    for i, n in enumerate("E5 F#5 A5 B5".split()): strings(b(160 + 2 * i), [T_(n), T_(up(n, -12))], b(1.95), .8, .05)
    riser(b(164), b(4) - .02, 1.0); roll(b(166), 8, 1.0)
    # Bars 42 and 43: the name of the game
    at = b(168)
    kick(at); kick(at + .005, .5); crash(at, 1.3, 4.0); hit(at, "A", 5, 1.1); bass(at, root("A"), 14, 1.1); strings(at, pads("A", 1) + [T_("E5")], b(6.4), 1.2, .03); tinkle(42, "A", v=.9)
    for n, s, l in (("E5", 4, 1), ("A5", 5, 1), ("C#6", 6, 2), ("B5", 8, 2), ("E6", 11, 7)): lead(at + s * band.STEP, T_(n), l, .9)
    piano(b(172), [T_(n) for n in ("A3", "E4", "B4", "C#5", "E5")], 12, .7)
    # Bars 44 and 45: one more thing
    key = 0
    for s, n in enumerate("A2 C3 D3 D#3 E3 D#3 D3 C3 A2 C3".split()): pizz(b(176) + s * b(.5), n, .8 + .03 * s, -.2); pizz(b(176) + s * b(.5) + .004, up(n, 12), .4, .3)
    strings(b(178), ["D#4", "A4", "D#5"], b(3.2), .7, 1.4, slide=0)
    kick(b(183)); snare(b(183), .6); hit(b(183), "A", 1.2, .9); bass(b(183), "A1", 1.6, 1)
    save(os.path.join(OUT, "TrailerMusic.wav"), hush=[(b(10.9), b(11.45), .25), (b(181.35), b(182.95), .0)])

# ---------------- The short clips ----------------
def play(beat, beats, turn, pad=0.0, pno=0.0, gtr=1.0, d=1.0, hats=1.0, bs=1.0, tune=None, tv=.9, first=0, clap=True):
    """The band from one beat to another, going round the chords in turn."""
    band.ORIGIN = b(beat)
    k = 0
    while beats * 4 > k * 16:
        share = min(16, int(beats * 4 - k * 16)); c, c2 = turn[k % len(turn)]
        drums(k, d, clap, hats, share)
        if bs: low(k, c, c2, bs, share)
        if gtr: wah(k, c, c2, gtr, share)
        if pno: tinkle(k, c, c2, pno, share)
        if pad:
            strings(when(k, 0), pads(c, 1), BEAT * min(share / 4, 2 if c2 else 4), pad, .05)
            if c2 and share > 8: strings(when(k, 8), pads(c2, 1), BEAT * (share - 8) / 4, pad, .05)
        if tune:
            for n, s, l in HOOK[(k + first) % 4]:
                if s < share: tune(when(k, s), T_(n), min(l, share - s), tv)
        k += 1
    band.ORIGIN = 0.0

def creep(beat, beats, v=1.0, semis=0):
    """Somebody tiptoes past a crate."""
    for s in range(int(beats * 2)):
        n = up("A2 C3 D3 D#3 E3 D#3 D3 C3".split()[s % 8], semis)
        pizz(b(beat + s / 2), n, v, -.2); pizz(b(beat + s / 2) + .004, up(n, 12), .5 * v, .3)

def sign_off(beat, beats=4, v=1.0):
    """The name of the game."""
    at = b(beat)
    kick(at); kick(at + .005, .5); crash(at, 1.0 * v, b(beats)); hit(at, "A", 4, v); bass(at, root("A"), beats * 4 - 2, v)
    strings(at, pads("A", 1) + [T_("E5")], b(beats) - .15, v, .03)
    for n, s, l in (("E5", 3, 1), ("A5", 4, 1), ("C#6", 5, 2), ("B5", 7, 1), ("E6", 8, 5)): lead(at + s * band.STEP, T_(n), l, .8 * v)

def begin(beats):
    global key
    key = 0
    start(b(beats), BEAT)

def finish(name, **how): save(os.path.join(OUT, "Shorts", name + ".wav"), **how)

def hidden_sunset():
    begin(32)   # The water is what you came for, so the band stays out of its way.
    play(0, 8, TURN, gtr=.8, d=.55, hats=.5, clap=False)
    play(8, 8, TURN[2:], gtr=.8, d=.6, hats=.6, pno=.5, tune=whistle, tv=.6, first=2)
    play(16, 7, TURN, gtr=.8, d=.7, hats=.7, pno=.6, pad=.4, tune=whistle, tv=.7)
    riser(b(21), b(2) - .02, .5); crash(b(23), .7)
    play(23, 5, (("F", "G"),), d=.9, pno=.9, pad=1.2)
    for n, s, l in (("A5", 0, 4), ("G5", 4, 1), ("F5", 5, 1), ("E5", 6, 4), ("G5", 11, 1), ("A5", 12, 1), ("B5", 13, 6)): lead(b(23) + s * band.STEP, n, l, .8)
    sign_off(28)
    finish("HiddenSunset", loud=.46)

def hungry_crate():
    begin(30)
    creep(0, 6, 1.0); strings(b(3), ["D#4", "A4"], b(2.9), .5, 1.0)
    creep(6, 3.5, 1.1, 3); tom(b(6), 70, .9); tom(b(8), 62, .9); bass(b(6), "C2", 3, .8); bass(b(8), "D#2", 3, .8)
    roll(b(9), 4, .8)
    play(10, 4, (("D9", None),), tune=lead, first=1, tv=.7)
    for k in range(3): bell(b(11 + k), ("A5", "C6", "E6")[k], .7, .2)
    crash(b(14), .8); play(14, 8, (("Am", "F"), ("D9", "E7")), pno=.7)
    for i, (c, n) in enumerate(zip(("Am", "Am", "F", "F", "D9", "D9", "E7", "E7"), "E5 A5 C6 A5 F#5 A5 B5 G#5".split())): hit(b(14 + i), c, 1.7, .95); lead(b(14 + i), n, 3, .8)
    kick(b(22)); tom(b(22), 60, .8); creep(22, 3.5, 1.0); strings(b(23), ["D#4", "A4", "D#5"], b(2.6), .5, 1.2)
    sign_off(26)
    finish("HungryCrate")

def small_gun_big_gun():
    begin(40)
    pizz(b(0), "A3", .8); play(0, 6, (("Am", None),), d=0, hats=.5, bs=0, gtr=0, tune=whistle, tv=.8)
    for k in range(12): pizz(b(k / 2), ("A2", "E3")[k % 2], .7, (-.3, .3)[k % 2])
    crash(b(6), .5); play(6, 6, (("D9", None), ("D9", None)), d=.8, gtr=1.2)
    crash(b(12), .7); play(12, 6, (("F", None), ("G", None)), pno=.8, tune=lead, first=2, tv=.7)
    roll(b(17), 4, .7); crash(b(18), .9); play(18, 6, (("Am", "D9"), ("F", None)), pno=.8, pad=.8)
    for k in (0, 1.5, 3, 4.5): hit(b(18 + k), ("Am", "Am", "D9", "F")[int(k / 1.5)], 1.4, .9)
    riser(b(22), b(2) - .02, .8); roll(b(23), 4, .9)
    crash(b(24), 1.2); play(24, 6, TURN[2:], pno=1.0, pad=1.2, tune=lead, first=2, tv=1.0)
    for k in range(6): hit(b(24 + k), ("F", "F", "F", "F", "G", "E7")[k], 1.5, .85)
    kick(b(30)); hit(b(30), "Am", 1.4, .8); play(30.0, 6, (("Am", None), ("D9", None)), d=.7, gtr=1.0, tune=whistle, tv=.7)
    roll(b(35), 4, .7); sign_off(36)
    finish("SmallGunBigGun")

def six_janitors():
    begin(42)
    creep(0, 4, .9)
    for k in range(4): kick(b(4 + k), .9); snare(b(4.5 + k), .35, False); bass(b(4 + k), ("A1", "A1", "C2", "E2")[k], 3, .9)
    roll(b(6), 8, .9); riser(b(6), b(2) - .02, .8)
    global key
    crash(b(8)); play(8, 8, (("Am", "D9"), ("F", "E7")), pno=.8, tune=lead, tv=.8)
    crash(b(16), .8); play(16, 8, (("Am", "D9"), ("F", "E7")), pno=.9, pad=.8, tune=lead, first=2, tv=.9)
    key = 1; crash(b(24)); play(24, 6, (("Am", "D9"), ("F", None)), pno=1.0, pad=1.1)
    for i, n in enumerate("A4 C5 E5 F#5 A5 C6 A5 E5 A4 C5 E5 A5 C6 E6 C6 A5 A4 C5 F5 A5 C6 F6 C6 A5".split()): lead(b(24) + i * band.STEP, T_(n), .9, .7)
    for k in range(0, 6): hit(b(24 + k), ("Am", "Am", "D9", "D9", "F", "E7")[k], 1.0, .6)
    key = 2; crash(b(30), 1.2)
    for k, c in enumerate(("F", "G", "A")): hit(b(30 + k), c, 2.4, 1); kick(b(30 + k)); snare(b(30.5 + k), .5); bass(b(30 + k), root(c), 3, 1); strings(b(30 + k), pads(c, 1), b(.95), .9, .05)
    kick(b(33)); hit(b(33), "A", 1.2, .9)
    key = 0; creep(34, 3.5, 1.0); strings(b(35), ["D#4", "A4"], b(2.6), .5, 1.0)
    sign_off(38)
    finish("SixJanitors")

def birth_month():
    begin(48)
    play(0, 4, (("Am", None),), d=.9, gtr=1.2); roll(b(3), 4, .8)
    for part in range(3):
        crash(b(4 + part * 12), .8)
        play(4 + part * 12, 12, (("Am", None), ("D9", None), ("F", "E7")), pno=(0, .8, 1.0)[part], pad=(0, .5, 1.0)[part], tune=(whistle, lead, lead)[part], tv=(.7, .75, .9)[part])
        for k in range(4): hit(b(4 + part * 12 + k * 3), ("Am", "Am", "D9", "F")[k], 1.3, .8)
    crash(b(40)); play(40, 4, (("F", "G"),), pno=1.0, pad=1.0, tune=lead, first=3, tv=.9); sign_off(44)
    finish("BirthMonth")

def rule_number_one():
    begin(24)
    for k in range(5): snare(b(k), .5, False); snare(b(k + .5), .25, False); snare(b(k + .75), .25, False)
    for n, s, l in (("A4", 0, 2), ("A4", 3, 1), ("E5", 4, 3), ("C5", 8, 2), ("E5", 11, 1), ("A5", 12, 6)): whistle(b(0) + s * band.STEP, n, l, .9)
    creep(5, 8, 1.0); strings(b(8), ["D#4", "A4", "D#5"], b(5), .9, 2.0); riser(b(9), b(4), .5)
    for k in range(6): tom(b(10 + k / 2), 60 + 4 * k, .4 + .08 * k)
    kick(b(13)); snare(b(13), .5); tom(b(13), 55, 1)
    creep(16, 3.5, .9)
    for n, s, l in (("E5", 0, 3), ("D5", 4, 1), ("C5", 6, 3), ("A4", 10, 4)): whistle(b(16) + s * band.STEP, n, l, .7)
    sign_off(20)
    finish("RuleNumberOne", hush=[(b(13.5), b(15.95), 0.0)])

def clean_the_floor():
    begin(28)
    for k in range(5): snare(b(k), .5, False); snare(b(k + .5), .25, False); snare(b(k + .75), .25, False)
    for n, s, l in (("A4", 0, 2), ("A4", 3, 1), ("E5", 4, 3), ("C5", 8, 2), ("E5", 11, 1), ("A5", 12, 6)): whistle(b(0) + s * band.STEP, n, l, .9)
    crash(b(5), .7); play(5, 6, (("Am", None), ("D9", None)), gtr=1.2, tune=whistle, tv=.7); roll(b(10), 4, .8)
    crash(b(11)); play(11, 9, (("Am", "D9"), ("F", "G"), ("E7", None)), pno=1.0, pad=1.0, tune=lead, tv=.95)
    for k in range(8): hit(b(11 + k), ("Am", "Am", "D9", "D9", "F", "F", "G", "G")[k], 1.2, .6)
    hit(b(20), "Am", 1.0, .9); kick(b(20)); creep(20.5, 3, .9)
    sign_off(24)
    finish("CleanTheFloor", hush=[(b(20.3), b(20.48), 0.0)])

TUNES = {"Trailer": trailer, "HiddenSunset": hidden_sunset, "HungryCrate": hungry_crate, "SmallGunBigGun": small_gun_big_gun, "SixJanitors": six_janitors,
         "BirthMonth": birth_month, "RuleNumberOne": rule_number_one, "CleanTheFloor": clean_the_floor}

if __name__ == "__main__":
    for name in sys.argv[1:] or TUNES: TUNES[name]()
