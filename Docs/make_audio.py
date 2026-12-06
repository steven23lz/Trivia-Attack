"""Makes the game's chiptune sound effects and music loops from scratch (no samples, no outside assets), in the
style of an 8-bit console: square waves (anti-aliased with PolyBLEP), a triangle bass, noise drums and simple
envelopes.

Run from the project root: python Docs/make_audio.py (plain Python, no packages). Writes
  Assets/TriviaAttack/Resources/Audio/SFX/sfx_<name>.wav     short effects (the names match the Sfx enum in AudioManager.cs)
  Assets/TriviaAttack/Resources/Audio/Music/music_<name>.wav  loops of a whole number of bars, so they loop without a seam
Mono, 16-bit, 32 kHz; Unity compresses them on import. Any file can be swapped for a better one with the same name.
"""
import math
import os
import random
import struct
import wave

RATE = 32000
OUT = "Assets/TriviaAttack/Resources/Audio"
random.seed(7)   # the same noise every run, so the files only change when the design does

NOTE_INDEX = {"C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4, "F": 5, "F#": 6, "Gb": 6, "G": 7,
              "G#": 8, "Ab": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11}


def midi(name):
    """\"C#5\" -> 73."""
    return 12 * (int(name[-1]) + 1) + NOTE_INDEX[name[:-1]]


def hz(note):
    m = note if isinstance(note, (int, float)) else midi(note)
    return 440.0 * 2 ** ((m - 69) / 12)


# ------------------------------------------------------------------------------------------------ oscillators

def _blep(t, dt):
    """PolyBLEP: smooths the jump of a square wave so high notes don't alias into harsh noise."""
    if t < dt:
        t /= dt
        return t + t - t * t - 1.0
    if t > 1.0 - dt:
        t = (t - 1.0) / dt
        return t * t + t + t + 1.0
    return 0.0


def osc(kind, phase, dt, duty):
    if kind == "square":
        v = 1.0 if phase < duty else -1.0
        return v + _blep(phase, dt) - _blep((phase - duty) % 1.0, dt)
    if kind == "triangle":
        return 4.0 * abs(phase - 0.5) - 1.0
    if kind == "sine":
        return math.sin(2 * math.pi * phase)
    raise ValueError(kind)


def tone(buf, start, length, f0, f1=None, kind="square", duty=0.5, vol=0.3, attack=0.004, release=0.02,
         decay=None, vibrato=(0.0, 0.0)):
    """Adds one note to buf: pitch glides from f0 to f1 (exponentially), with an attack/release envelope and an
    optional exponential decay (seconds to fall to 1/e) and vibrato (rate in Hz, depth in semitones)."""
    f1 = f1 or f0
    first, count = int(start * RATE), max(1, int(length * RATE))
    phase = 0.0
    for i in range(count):
        n = first + i
        if n >= len(buf):
            break
        t = i / RATE
        f = f0 * (f1 / f0) ** (i / count)
        if vibrato[1]:
            f *= 2 ** (vibrato[1] * math.sin(2 * math.pi * vibrato[0] * t) / 12)
        dt = f / RATE
        env = min(1.0, t / attack) if attack else 1.0
        left = length - t
        if left < release:
            env *= max(0.0, left / release)
        if decay:
            env *= math.exp(-t / decay)
        buf[n] += vol * env * osc(kind, phase, dt, duty)
        phase = (phase + dt) % 1.0


def noise(buf, start, length, vol=0.3, decay=0.05, hold=1, highpass=False, attack=0.001):
    """Adds a noise burst. hold > 1 repeats each random value, which lowers and roughens the sound."""
    first, count = int(start * RATE), max(1, int(length * RATE))
    value, prev = 0.0, 0.0
    for i in range(count):
        n = first + i
        if n >= len(buf):
            break
        if i % hold == 0:
            value = random.uniform(-1.0, 1.0)
        t = i / RATE
        env = min(1.0, t / attack) * (math.exp(-t / decay) if decay else 1.0)
        sample = value - prev if highpass else value   # a crude high-pass for hi-hats
        prev = value
        buf[n] += vol * env * sample


def lowpass(buf, cutoff):
    a = 1 - math.exp(-2 * math.pi * cutoff / RATE)
    y = 0.0
    for i, x in enumerate(buf):
        y += a * (x - y)
        buf[i] = y


def save(path, buf, peak=0.89):
    """Normalises to the peak level (about -1 dB) and writes 16-bit mono WAV."""
    top = max(1e-9, max(abs(x) for x in buf))
    scale = peak / top
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(b"".join(struct.pack("<h", int(max(-1.0, min(1.0, x * scale)) * 32767)) for x in buf))
    return len(buf) / RATE


def blank(seconds):
    return [0.0] * int(seconds * RATE)


# ------------------------------------------------------------------------------------------------ sound effects

def sfx_click():
    b = blank(0.05)
    tone(b, 0, 0.035, 1400, 1700, duty=0.25, vol=0.5, release=0.015)
    return b


def sfx_correct():
    b = blank(0.4)
    tone(b, 0.00, 0.07, hz("C6"), duty=0.5, vol=0.45)
    tone(b, 0.07, 0.30, hz("G6"), duty=0.25, vol=0.5, decay=0.18)
    tone(b, 0.07, 0.30, hz("G5"), kind="triangle", vol=0.3, decay=0.2)
    return b


def sfx_wrong():
    b = blank(0.35)
    tone(b, 0, 0.3, 220, 140, duty=0.5, vol=0.4, release=0.06)
    tone(b, 0, 0.3, 227, 145, duty=0.5, vol=0.3, release=0.06)   # slightly off, for a buzz
    return b


def sfx_hit():
    """An enemy is struck."""
    b = blank(0.2)
    noise(b, 0, 0.12, vol=0.6, decay=0.03)
    tone(b, 0, 0.14, 180, 60, kind="sine", vol=0.8, decay=0.06)
    tone(b, 0, 0.05, 900, 400, duty=0.25, vol=0.2)
    return b


def sfx_hurt():
    """Quill is struck."""
    b = blank(0.25)
    tone(b, 0, 0.2, 520, 180, duty=0.5, vol=0.45, release=0.05)
    noise(b, 0, 0.1, vol=0.35, decay=0.04, hold=3)
    return b


def sfx_block():
    """A shield blocks the hit: a metallic clank."""
    b = blank(0.35)
    for f, v in ((1180, 0.4), (1717, 0.3), (2512, 0.2)):
        tone(b, 0, 0.3, f, kind="sine", vol=v, decay=0.09, attack=0.001)
    noise(b, 0, 0.03, vol=0.4, decay=0.01)
    return b


def sfx_coin():
    b = blank(0.4)
    tone(b, 0.00, 0.06, hz("B5"), duty=0.5, vol=0.4)
    tone(b, 0.06, 0.32, hz("E6"), duty=0.5, vol=0.4, decay=0.15)
    return b


def sfx_powerupget():
    b = blank(0.45)
    for i, note in enumerate(("C5", "E5", "G5", "C6", "E6")):
        tone(b, i * 0.055, 0.08 if i < 4 else 0.2, hz(note), duty=0.25, vol=0.35, decay=None if i < 4 else 0.12)
    return b


def sfx_powerupuse():
    b = blank(0.4)
    tone(b, 0, 0.3, 400, 1600, duty=0.25, vol=0.35, vibrato=(28, 0.6), release=0.08)
    tone(b, 0.05, 0.3, 800, 3200, kind="sine", vol=0.15, release=0.1)
    return b


def sfx_heal():
    b = blank(0.6)
    for i, note in enumerate(("G5", "B5", "D6", "G6")):
        tone(b, i * 0.08, 0.3, hz(note), kind="triangle", vol=0.5, decay=0.2)
        tone(b, i * 0.08, 0.3, hz(note), kind="sine", vol=0.2, decay=0.2)
    return b


def sfx_victory():
    """Stage clear fanfare."""
    b = blank(1.6)
    melody = (("G4", 0.11), ("C5", 0.11), ("E5", 0.11), ("G5", 0.22), ("E5", 0.11), ("G5", 0.75))
    t = 0.0
    for note, length in melody:
        tone(b, t, length * 0.95, hz(note), duty=0.25, vol=0.35, release=0.03)
        t += length
    tone(b, 0.0, 0.33, hz("C3"), kind="triangle", vol=0.5)
    tone(b, 0.33, 0.33, hz("G3"), kind="triangle", vol=0.5)
    tone(b, 0.66, 0.85, hz("C3"), kind="triangle", vol=0.5, release=0.3)
    tone(b, 0.66, 0.85, hz("E5"), duty=0.125, vol=0.15, release=0.3)
    return b


def sfx_defeat():
    b = blank(1.5)
    for i, note in enumerate(("G4", "F#4", "F4", "E4")):
        last = i == 3
        tone(b, i * 0.28, 0.6 if last else 0.26, hz(note), kind="square", duty=0.5, vol=0.3,
             release=0.3 if last else 0.02, vibrato=(5, 0.3) if last else (0, 0))
        tone(b, i * 0.28, 0.6 if last else 0.26, hz(note) / 2, kind="triangle", vol=0.4, release=0.3 if last else 0.02)
    return b


def sfx_tick():
    b = blank(0.05)
    tone(b, 0, 0.025, 1000, kind="square", duty=0.5, vol=0.4, release=0.01)
    return b


def sfx_starfall():
    b = blank(1.3)
    noise(b, 0, 1.2, vol=0.12, decay=0.5, hold=2)
    for i in range(14):
        start = i * 0.07 + random.uniform(0, 0.03)
        tone(b, start, 0.25, random.uniform(1500, 3200), kind="sine", vol=0.25, decay=0.08, attack=0.002)
    tone(b, 0, 1.0, 1800, 300, duty=0.125, vol=0.12, release=0.3)
    return b


def sfx_whoosh():
    """The Mega Pencil shooting out."""
    b = blank(0.4)
    first = int(0.02 * RATE)
    for i in range(int(0.35 * RATE)):
        t = i / (0.35 * RATE)
        b[first + i] += 0.5 * math.sin(math.pi * t) * random.uniform(-1, 1)
    lowpass(b, 2500)
    tone(b, 0, 0.3, 200, 1200, duty=0.5, vol=0.2, release=0.1)
    return b


def sfx_bossappear():
    b = blank(1.4)
    for start, note in ((0.0, "A2"), (0.4, "G#2")):
        tone(b, start, 0.9 if start else 0.38, hz(note), duty=0.5, vol=0.4, release=0.3 if start else 0.03)
        tone(b, start, 0.9 if start else 0.38, hz(note) / 2, kind="triangle", vol=0.6, release=0.3 if start else 0.03)
    noise(b, 0, 1.3, vol=0.25, decay=0.6, hold=12)
    return b


def sfx_throw():
    """A boss throws something."""
    b = blank(0.3)
    tone(b, 0, 0.22, 900, 300, duty=0.25, vol=0.3, release=0.05)
    noise(b, 0, 0.2, vol=0.25, decay=0.08, hold=2)
    return b


def sfx_enemydefeat():
    b = blank(0.4)
    noise(b, 0, 0.3, vol=0.45, decay=0.08, hold=4)
    tone(b, 0, 0.3, 600, 150, duty=0.5, vol=0.3, release=0.05)
    return b


SFX = {
    "click": sfx_click, "correct": sfx_correct, "wrong": sfx_wrong, "hit": sfx_hit, "hurt": sfx_hurt,
    "block": sfx_block, "coin": sfx_coin, "powerupget": sfx_powerupget, "powerupuse": sfx_powerupuse,
    "heal": sfx_heal, "victory": sfx_victory, "defeat": sfx_defeat, "tick": sfx_tick, "starfall": sfx_starfall,
    "whoosh": sfx_whoosh, "bossappear": sfx_bossappear, "throw": sfx_throw, "enemydefeat": sfx_enemydefeat,
}


# ------------------------------------------------------------------------------------------------ music

def chord_notes(symbol):
    """\"Am\" -> [57, 60, 64] (root in octave 3), \"G7\" -> [55, 59, 62, 65]."""
    root = symbol[:2] if len(symbol) > 1 and symbol[1] in "#b" else symbol[:1]
    quality = symbol[len(root):]
    base = midi(root + "3")
    steps = [0, 3, 7] if quality.startswith("m") else [0, 4, 7]
    if quality.endswith("7"):
        steps.append(10)
    return [base + s for s in steps]


def song(bpm, chords, melody, bass="quarter", drums=None, lead_duty=0.25, gate=0.9, arp=True, pad=False):
    """
    Renders a loop. chords: one symbol per bar ("F G" splits a bar in half). melody: (note or "-", sixteenths).
    bass: "quarter" (root, octave, fifth, octave), "eighth" (root and octave in eighths), "half" or "pump" (root
    in driving eighths). drums: {"K": "x...x...", "S": ..., "H": ...} 16 steps per bar, repeated every bar.
    """
    step = 60.0 / bpm / 4
    bars = len(chords)
    buf = [0.0] * int(round(bars * 16 * step * RATE))

    t = 0
    for note, steps in melody:
        if note != "-":
            tone(buf, t * step, steps * step * gate, hz(note), duty=lead_duty, vol=0.22, attack=0.005,
                 release=0.03, vibrato=(5.5, 0.12) if steps >= 8 else (0, 0))
        t += steps
    assert t == bars * 16, f"melody has {t} sixteenths, expected {bars * 16}"

    for bar, symbol in enumerate(chords):
        parts = symbol.split()
        span = 16 // len(parts)
        for p, part in enumerate(parts):
            notes = chord_notes(part)
            root = notes[0] - 12   # octave 2
            fifth = root + 7
            begin = bar * 16 + p * span
            if bass == "quarter":
                pattern = [(0, root), (4, root + 12), (8, fifth), (12, root + 12)]
                length = 3.6
            elif bass == "eighth":
                pattern = [(i * 2, root if i % 2 == 0 else root + 12) for i in range(8)]
                length = 1.8
            elif bass == "pump":
                pattern = [(i * 2, root) for i in range(8)]
                length = 1.6
            else:   # half
                pattern = [(0, root), (8, fifth)]
                length = 7.5
            for offset, note in pattern:
                if offset < span:
                    tone(buf, (begin + offset) * step, min(length, span - offset) * step, hz(note), kind="triangle",
                         vol=0.42, attack=0.004, release=0.02)
            if arp:
                tones = notes + [notes[0] + 12]
                order = [0, 1, 2, 3, 2, 1] if len(tones) > 3 else [0, 1, 2, 1]
                for i in range(span):
                    note = tones[order[i % len(order)]] + 12
                    tone(buf, (begin + i) * step, step * 0.8, hz(note), duty=0.125, vol=0.055, release=0.01)
            if pad:
                for note in notes:
                    tone(buf, begin * step, span * step * 0.97, hz(note + 12), kind="triangle", vol=0.08,
                         attack=0.05, release=0.08)

    for bar in range(bars):
        for i in range(16):
            at = (bar * 16 + i) * step
            if drums and drums.get("K", "")[i % 16] == "x":
                tone(buf, at, 0.14, 150, 45, kind="sine", vol=0.55, decay=0.07, attack=0.001)
            if drums and drums.get("S", "")[i % 16] == "x":
                noise(buf, at, 0.14, vol=0.22, decay=0.05, hold=2)
                tone(buf, at, 0.06, 190, 160, kind="triangle", vol=0.2, decay=0.03)
            if drums and drums.get("H", "")[i % 16] == "x":
                noise(buf, at, 0.04, vol=0.1, decay=0.012, highpass=True)
    return buf


def parse(text):
    """\"E5 4, G5 4, - 8\" -> [(\"E5\", 4), (\"G5\", 4), (\"-\", 8)]."""
    out = []
    for item in text.replace("\n", ",").split(","):
        item = item.strip()
        if item:
            note, steps = item.split()
            out.append((note, int(steps)))
    return out


MUSIC = {
    # Title screen: cheerful, C major.
    "menu": dict(bpm=112, bass="quarter",
                 chords=["C", "Am", "F", "G", "C", "Am", "Dm G", "C", "F", "G", "Em", "Am", "F", "G", "C", "G7"],
                 melody=parse("""E5 4, G5 4, C6 6, B5 2 | A5 4, E5 4, C5 4, E5 4 | F5 4, A5 4, C6 4, A5 4 |
                     G5 8, F5 4, D5 4 | E5 4, G5 4, C6 4, E6 4 | D6 4, C6 4, A5 8 | F5 4, A5 4, B5 4, D6 4 |
                     C6 12, - 4 | A5 4, C6 4, A5 4, F5 4 | G5 4, B5 4, D6 8 | E5 4, G5 4, B5 4, G5 4 |
                     A5 8, C6 4, B5 4 | A5 4, G5 4, F5 4, A5 4 | G5 4, B5 4, D6 4, B5 4 | C6 6, B5 2, C6 4, E6 4 |
                     D6 4, B5 4, G5 4, F5 4""".replace("|", ",")),
                 drums={"K": "x.......x.......", "S": "....x.......x...", "H": "x.x.x.x.x.x.x.x."}),
    # World map: light and bouncy, F major.
    "map": dict(bpm=100, bass="quarter", gate=0.7,
                chords=["F", "C", "Dm", "Bb", "F", "C", "Bb C", "F", "Bb", "F", "Gm", "C", "Dm", "Bb", "C", "C7"],
                melody=parse("""C5 2, - 2, F5 2, - 2, A5 4, G5 4 | G5 4, E5 4, C5 8 | D5 2, - 2, F5 2, - 2, A5 4, D6 4 |
                    C6 4, Bb5 4, F5 8 | A5 2, - 2, A5 2, - 2, C6 4, A5 4 | G5 4, C6 4, E5 8 | D5 4, F5 4, E5 4, G5 4 |
                    F5 12, - 4 | D5 4, F5 4, Bb5 8 | A5 4, C6 4, F5 8 | G5 4, Bb5 4, D6 4, Bb5 4 | C6 4, G5 4, E5 8 |
                    F5 4, A5 4, D6 8 | D6 4, C6 4, Bb5 4, F5 4 | E5 4, G5 4, C6 4, Bb5 4 | G5 8, E5 4, - 4""".replace("|", ",")),
                drums={"K": "x.......x.......", "S": "....x.......x...", "H": "..x...x...x...x."}),
    # Battle: energetic, A minor.
    "battle": dict(bpm=144, bass="eighth",
                   chords=["Am", "Am", "F", "G", "Am", "Am", "F G", "E", "Dm", "Dm", "Am", "Am", "F", "G", "E", "E"],
                   melody=parse("""A4 2, C5 2, E5 2, A5 2, G5 2, E5 2, C5 2, E5 2 | A5 4, - 2, A5 2, B5 2, C6 2, B5 2, G5 2 |
                       F5 2, A5 2, C6 2, A5 2, F5 2, A5 2, C6 2, F6 2 | D6 4, B5 4, G5 4, B5 4 |
                       A5 2, E5 2, A5 2, C6 2, B5 2, A5 2, G5 2, E5 2 | A5 6, E5 2, A5 4, C6 4 | C6 4, A5 4, B5 4, D6 4 |
                       E6 8, D6 2, C6 2, B5 2, G#5 2 | D5 2, F5 2, A5 2, D6 2, C6 2, A5 2, F5 2, A5 2 |
                       D6 6, C6 2, A5 4, F5 4 | E5 2, A5 2, C6 2, E6 2, D6 2, C6 2, B5 2, A5 2 | C6 6, B5 2, A5 8 |
                       A5 2, C6 2, F6 2, C6 2, A5 2, C6 2, F6 2, A6 2 | G6 4, D6 4, B5 4, G5 4 | G#5 4, B5 4, E6 4, D6 4 |
                       B5 4, G#5 4, E5 4, - 4""".replace("|", ",")),
                   drums={"K": "x.....x.x.......", "S": "....x.......x...", "H": "xxxxxxxxxxxxxxxx"}),
    # Boss: tense, D minor.
    "boss": dict(bpm=152, bass="pump", lead_duty=0.5,
                 chords=["Dm", "Dm", "Bb", "A", "Dm", "Dm", "Gm", "A", "Bb", "C", "Dm", "Dm", "Bb", "Gm", "A", "A7"],
                 melody=parse("""D5 4, D5 2, F5 2, A5 4, G#5 4 | A5 2, G5 2, F5 2, E5 2, D5 8 | F5 4, Bb5 4, D6 4, Bb5 4 |
                     A5 4, C#6 4, E6 4, C#6 4 | D6 4, D6 2, C6 2, A5 4, F5 4 | A5 2, Bb5 2, A5 2, G5 2, F5 4, E5 4 |
                     G5 4, Bb5 4, D6 4, G6 4 | E6 8, C#6 4, A5 4 | D6 2, F6 2, D6 2, Bb5 2, F5 4, Bb5 4 |
                     E6 2, G6 2, E6 2, C6 2, G5 4, C6 4 | F6 4, E6 4, D6 4, A5 4 | D6 12, - 4 | Bb5 4, D6 4, F6 4, D6 4 |
                     G5 4, Bb5 4, D6 4, Bb5 4 | A5 2, C#6 2, E6 2, A6 2, G6 2, E6 2, C#6 2, A5 2 | G5 4, E5 4, C#5 4, A4 4""".replace("|", ",")),
                 drums={"K": "x...x...x...x...", "S": "....x.......x..x", "H": "x.xxx.xxx.xxx.xx"}),
    # Graduation: a slow, proud anthem, C major.
    "graduation": dict(bpm=92, bass="half", arp=False, pad=True,
                       chords=["C", "G", "Am", "F", "C", "F", "G", "C", "F", "C", "Dm", "G", "C", "Am", "F G", "C"],
                       melody=parse("""G4 4, C5 4, E5 4, G5 4 | G5 8, F5 4, D5 4 | E5 4, A5 4, C6 4, B5 4 | A5 12, - 4 |
                           G5 4, E5 4, C5 4, E5 4 | F5 4, A5 4, C6 8 | B5 4, D6 4, G5 4, B5 4 | C6 12, - 4 |
                           A5 4, C6 4, F6 8 | E6 4, D6 4, C6 8 | D6 4, F6 4, A5 4, D6 4 | B5 8, G5 8 | C6 4, E6 4, G6 8 |
                           E6 4, C6 4, A5 8 | F6 4, E6 4, D6 4, B5 4 | C6 16""".replace("|", ",")),
                       drums={"K": "x.......x.......", "S": "............x...", "H": "..x...x...x...x."}),
}


def main():
    for name, make in SFX.items():
        seconds = save(f"{OUT}/SFX/sfx_{name}.wav", make())
        print(f"sfx_{name}: {seconds:.2f} s")
    for name, spec in MUSIC.items():
        seconds = save(f"{OUT}/Music/music_{name}.wav", song(**spec), peak=0.8)
        print(f"music_{name}: {seconds:.1f} s")


if __name__ == "__main__":
    main()
