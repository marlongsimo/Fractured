"""Verify the generated waveforms and prepare an offline stereo listening test.

No Unity attenuation or room simulation. Onsets in seconds:
0 tile, 1 lane, 2 metal, 3 power, 4 Spark, 5.4 Rift, 7 Vesper, 8.6 distant crossfire.
"""
import json
import math
import struct
import wave
from pathlib import Path

HERE = Path(__file__).resolve().parent
RESOURCES = HERE.parents[1] / "Assets/Resources"
RATE = 44100
SAMPLES = RATE * 11
channels = [[0.] * SAMPLES for _ in range(2)]


def read(key):
    with wave.open(str(RESOURCES / "Audio" / (key + ".wav")), "rb") as f:
        assert (f.getnchannels(), f.getframerate(), f.getsampwidth()) == (1, RATE, 2), key
        pcm = struct.unpack("<%dh" % f.getnframes(), f.readframes(f.getnframes()))
    assert pcm[0] == pcm[-1] == 0 and 16000 < max(map(abs, pcm)) < 32767, key
    return pcm


def sequence(key, start, count, interval, gain, pan):
    pair = [read(key + suffix) for suffix in ("_1", "_2")]
    assert pair[0] != pair[1], key
    for step in range(count):
        clip = pair[step % 2]
        offset = round((start + step * interval) * RATE)
        for channel in (0, 1):
            level = gain * math.sqrt((1 + pan * (channel * 2 - 1)) * .5)
            for i, sample in enumerate(clip):
                channels[channel][offset + i] += sample * level


for i, floor in enumerate(("tile", "lane", "metal", "power")):
    sequence("step_" + floor, i, 2, .4, .52, 0)
for i, (start, name, rounds) in enumerate(((4, "Spark", 3), (5.4, "Rift", 10), (7, "Vesper72", 8))):
    profile = json.loads((RESOURCES / "Weapons" / (name + ".json")).read_text())
    key = "shot_" + name.lower().rstrip("72")
    sequence(key, start, rounds, 60 / profile["rpm"], .73, 0)
    sequence(key, 8.6 + i * .48, min(5, rounds), 60 / profile["rpm"], .30, (-.8, .8, -.35)[i])

peak = max(max(map(abs, channel)) for channel in channels)
scale = min(1., 30000 / peak)
assert channels[0] != channels[1]
with wave.open(str(HERE / "NeoHarbor.wav"), "wb") as out:
    out.setparams((2, 2, RATE, 0, "NONE", "NONE"))
    out.writeframes(b"".join(struct.pack("<hh", round(l * scale), round(r * scale))
                             for l, r in zip(*channels)))
print("14 mono effects verified. Stereo audition peak %.1f dBFS." % (20 * math.log10(peak * scale / 32767)))
