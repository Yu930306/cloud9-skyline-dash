#!/usr/bin/env python3
"""Generate all SKYLINE DASH audio as synthesized 16-bit mono WAV files.

No licensed or third-party audio: every sound is a sine/noise formula.
Run: python3 tools/gen_audio.py  ->  writes assets/audio/*.wav
"""
import math
import os
import struct
import wave

import numpy as np

SR = 22050
OUT = os.path.join(os.path.dirname(__file__), "..", "assets", "audio")
os.makedirs(OUT, exist_ok=True)


def save(name, samples):
    samples = np.clip(samples, -1.0, 1.0)
    pcm = (samples * 32767).astype(np.int16)
    path = os.path.join(OUT, name)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print(f"{name}: {len(samples)/SR:.2f}s")


def tone(freq0, freq1, dur, vol=0.6, shape="sine", decay=6.0):
    n = int(SR * dur)
    t = np.linspace(0, dur, n, endpoint=False)
    freq = np.linspace(freq0, freq1, n)
    phase = 2 * np.pi * np.cumsum(freq) / SR
    if shape == "sine":
        s = np.sin(phase)
    else:  # square-ish
        s = np.sign(np.sin(phase)) * 0.6 + np.sin(phase) * 0.4
    env = np.exp(-decay * t / dur)
    return s * env * vol


def noise(dur, vol=0.5, sweep=(4000, 300)):
    n = int(SR * dur)
    rng = np.random.default_rng(7)
    s = rng.standard_normal(n)
    # one-pole lowpass whose cutoff sweeps down (cheap "whoosh")
    f0, f1 = sweep
    out = np.zeros(n)
    y = 0.0
    for i in range(n):
        f = f0 + (f1 - f0) * i / n
        a = 1 - math.exp(-2 * math.pi * f / SR)
        y += a * (s[i] - y)
        out[i] = y
    t = np.linspace(0, dur, n, endpoint=False)
    env = np.sin(np.pi * t / dur) ** 1.5
    return out * env * vol * 3.0


def notes(freqs, note_dur, vol=0.5):
    parts = [tone(f, f, note_dur, vol, decay=2.5) for f in freqs]
    return np.concatenate(parts)


# pickup: bright rising blip
save("pickup.wav", tone(880, 1568, 0.14, 0.55))
# dash: airy whoosh
save("dash.wav", noise(0.28, 0.5, (5200, 400)))
# hit: low thud + noise burst
hit = tone(160, 55, 0.32, 0.9, "square", decay=8.0) + noise(0.32, 0.35, (2500, 300)) * 0.6
save("hit.wav", hit)
# near-miss: short high tick
save("nearmiss.wav", tone(1568, 2093, 0.09, 0.4))
# countdown beep / go
save("count.wav", tone(660, 660, 0.10, 0.5, decay=3.0))
save("go.wav", tone(990, 1320, 0.28, 0.55, decay=3.0))
# game over: four descending notes
save("gameover.wav", notes([523, 392, 330, 262], 0.17, 0.5))
# UI click
save("click.wav", tone(1200, 900, 0.05, 0.4, decay=4.0))

# music: 8 s loop, 120 BPM, 16 beats, A-minor synthwave bass + kick + hats + arp
BPM = 120
BEAT = 60.0 / BPM
BARS = 4
DUR = BEAT * 4 * BARS  # 8.0 s exactly -> seamless loop
n = int(SR * DUR)
t = np.arange(n) / SR
music = np.zeros(n)

# bass line (A-minor roots, 8th notes, 32 slots = full 8 s loop)
bass_notes = [55.0, 55.0, 65.41, 55.0, 49.0, 49.0, 55.0, 82.41,
              55.0, 55.0, 65.41, 55.0, 49.0, 49.0, 55.0, 98.0] * 2
for i, f in enumerate(bass_notes):
    start = int(i * (BEAT / 2) * SR)
    end = min(n, start + int((BEAT / 2) * SR))
    m = end - start
    tt = np.arange(m) / SR
    phase = 2 * np.pi * f * tt
    env = np.exp(-3.0 * tt / (BEAT / 2))
    music[start:end] += (np.sign(np.sin(phase)) * 0.35 + np.sin(phase) * 0.65) * env * 0.34

# kick on every beat: sine drop 120 -> 45 Hz
for b in range(16):
    start = int(b * BEAT * SR)
    m = int(0.22 * SR)
    end = min(n, start + m)
    tt = np.arange(end - start) / SR
    freq = 120 - (120 - 45) * tt / 0.22
    phase = 2 * np.pi * np.cumsum(freq) / SR
    music[start:end] += np.sin(phase) * np.exp(-18 * tt) * 0.85

# hats: tiny noise ticks on off-beats
rng = np.random.default_rng(3)
for b in range(32):
    start = int(b * (BEAT / 2) * SR) + int((BEAT / 4) * SR)
    m = int(0.03 * SR)
    end = min(n, start + m)
    if end <= start:
        continue
    music[start:end] += rng.standard_normal(end - start) * 0.12

# lead arp (A C E A, 16ths, quiet, sine)
arp = [440.0, 523.25, 659.25, 880.0, 659.25, 523.25]
for i in range(64):
    f = arp[i % len(arp)]
    start = int(i * (BEAT / 4) * SR)
    m = int((BEAT / 4) * SR)
    end = min(n, start + m)
    tt = np.arange(end - start) / SR
    music[start:end] += np.sin(2 * np.pi * f * tt) * np.exp(-6 * tt / (BEAT / 4)) * 0.10

save("music.wav", music)
print("done.")
