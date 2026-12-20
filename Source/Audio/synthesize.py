"""Rebuild Fractured's original mono weapon and surface sounds with Python 3."""
import math
import random
import struct
import wave
from pathlib import Path

OUT = Path(__file__).resolve().parents[2] / "Assets/Resources/Audio"
RATE = 44100
TAU = 2 * math.pi


def envelope(t, decay, attack):
    return min(1.0, t / attack) * math.exp(-t / decay)


def tone(data, start, gain, hz, decay, drop=0, slide=.02, attack=.0008):
    # Exponential pitch fall, integrating frequency for a continuous phase.
    first = round(start * RATE)
    for i in range(first, len(data)):
        t = (i - first) / RATE
        phase = hz * t + drop * slide * (1 - math.exp(-t / slide))
        data[i] += gain * math.sin(TAU * phase) * envelope(t, decay, attack)


def air(data, rng, start, gain, low, high, decay, attack=.00045):
    # Difference of one-pole filters for a band of textured noise.
    a = 1 - math.exp(-TAU * low / RATE)
    b = 1 - math.exp(-TAU * high / RATE)
    lo = hi = 0
    first = round(start * RATE)
    for i in range(first, len(data)):
        t = (i - first) / RATE
        x = rng.uniform(-1, 1)
        lo += a * (x - lo)
        hi += b * (x - hi)
        data[i] += gain * (hi - lo) * envelope(t, decay, attack)


def weapon(name, rng):
    # Each weapon has a distinct transient, descending body, slide and tail.
    length, bass, pressure, crack, ring, bolt = {
        "spark": (.38, 156, .046, 9800, 1740, .060),
        "rift": (.26, 192, .027, 6900, 1120, .039),
        "vesper": (.47, 94, .067, 7800, 630, .055),
    }[name]
    d = [0.] * round(length * RATE)
    tone(d, 0, .81, bass, pressure, 272, .009)
    tone(d, .002, .41, bass * .61, pressure * 1.18, 68, .017)
    air(d, rng, 0, 2.7, 850, crack, .009, .00018)
    air(d, rng, .001, 3.6, 100, 2350, pressure * .76)
    tone(d, .003, .30, ring, pressure * .64, ring * .94, .012)
    air(d, rng, bolt, .83, 1450, 8100, .006)
    tone(d, bolt, .14, ring * 1.47, .009)
    # Quay reflections, intentionally short for automatic weapons.
    for delay, gain in [(.031, .16), (.057, .12), (.095, .08)]:
        shift = round(delay * RATE)
        for i in range(shift, len(d)):
            d[i] += gain * d[i - shift]
    air(d, rng, .035, .68, 160, 1660, pressure * 1.55, .013)
    return d


def step(surface, rng):
    fundamental, click, resonance = {
        "tile": (115, 2080, .025),   # ceramic
        "lane": (91, 830, .019),     # painted traffic lane
        "metal": (142, 1285, .087),  # grating and steel stairs
        "power": (107, 520, .069),   # powered panel
    }[surface]
    d = [0.] * round((.39 if resonance > .05 else .27) * RATE)
    # Two contacts, then a short sole scuff.
    for start, gain in [(0, 1), (rng.uniform(.056, .092), .59)]:
        tone(d, start, gain * .58, fundamental, .029, 59, .018, .003)
        air(d, rng, start, gain * 2.95, 92, 750, .038, .001)
        air(d, rng, start, gain * .83, 770, 5400, .014)
        tone(d, start, gain * .11, click, resonance)
        if surface == "metal":
            for ratio in (.39, 1.43, 2.31):
                tone(d, start + .002, gain * .075, click * ratio, resonance * .72)
        if surface == "power":
            tone(d, start + .006, gain * .14, 297, resonance, -109, .032, .007)
    air(d, rng, .055, .38, 940, 4700, .048, .032)
    return d


def write(name, data, peak):
    # A gentle limiter and fade prevent clipping and end clicks.
    samples = [math.tanh(x) for x in data]
    scale = peak * 32767 / max(map(abs, samples))
    pcm = [round(x * scale * min(1, (len(samples) - i - 1) / 400))
           for i, x in enumerate(samples)]
    assert pcm[0] == pcm[-1] == 0 and max(map(abs, pcm)) < 32767
    path = OUT / (name + ".wav")
    with wave.open(str(path), "wb") as stream:
        stream.setparams((1, 2, RATE, 0, "NONE", "NONE"))
        stream.writeframes(struct.pack("<%dh" % len(pcm), *pcm))
    rms = math.sqrt(sum(x * x for x in pcm) / len(pcm)) / 32767
    print(f"{name:18s} {len(pcm) / RATE:.3f}s   RMS {20 * math.log10(rms):.1f} dBFS")


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True, parents=True)
    for prefix, names, synth, peak in [
        ("shot", ("spark", "rift", "vesper"), weapon, .77),
        ("step", ("tile", "lane", "metal", "power"), step, .65),
    ]:
        for label in names:
            for index in (1, 2):
                key = f"{prefix}_{label}_{index}"
                write(key, synth(label, random.Random(key)), peak)
