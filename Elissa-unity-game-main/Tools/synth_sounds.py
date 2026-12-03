"""
Synthèse des sons de base (aucune source protégée, tout est généré).
Sortie : Assets/_Project/Resources/Audio/*.wav  (mono 16 bits 44,1 kHz)
Les boucles sont rendues "sans couture" par fondu enchaîné fin -> début.

Usage : python -I Tools/synth_sounds.py
"""
import os
import wave
import numpy as np

SR = 44100
OUT = os.path.join("Assets", "_Project", "Resources", "Audio")
rng = np.random.default_rng(1234)  # graine fixe : sons reproductibles


def lowpass(x, cutoff):
    """Filtre passe-bas 1 pôle (simple et stable)."""
    a = np.exp(-2.0 * np.pi * cutoff / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc = (1 - a) * v + a * acc
        y[i] = acc
    return y


def lowpass_fast(x, cutoff, passes=2):
    for _ in range(passes):
        x = lowpass(x, cutoff)
    return x


def bandpass(x, lo, hi):
    return lowpass_fast(x, hi) - lowpass_fast(x, lo)


def make_loop(x, fade_s=1.0):
    """Fondu enchaîné : la fin se superpose au début -> boucle sans clic."""
    n = int(fade_s * SR)
    head, body, tail = x[:n], x[n:-n] if n else x, x[-n:]
    t = np.linspace(0, 1, n)
    mixed = tail * np.cos(t * np.pi / 2) + head * np.sin(t * np.pi / 2)
    return np.concatenate([body, mixed])


def normalize(x, peak=0.8):
    m = np.max(np.abs(x)) or 1.0
    return x / m * peak


def write(name, x):
    os.makedirs(OUT, exist_ok=True)
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    print(f"{name}: {len(data)/SR:.2f} s")


def sea(dur=12.0):
    n = int((dur + 1.0) * SR)
    t = np.arange(n) / SR
    noise = rng.standard_normal(n)
    body = lowpass_fast(noise, 600)
    hiss = bandpass(noise, 1500, 5000) * 0.35
    # houle : 2 vagues qui se superposent (périodes incommensurables, fondu de boucle derrière)
    swell = 0.55 + 0.45 * np.clip(np.sin(2 * np.pi * t / 6.5), 0, 1) ** 2
    swell2 = 0.5 + 0.5 * np.clip(np.sin(2 * np.pi * t / 4.3 + 1.3), 0, 1) ** 3
    x = body * swell + hiss * swell2
    return normalize(make_loop(x), 0.7)


def wind(dur=10.0):
    n = int((dur + 1.0) * SR)
    t = np.arange(n) / SR
    noise = rng.standard_normal(n)
    gust = 0.35 + 0.65 * (0.5 + 0.5 * np.sin(2 * np.pi * t / 7.1)) * (0.6 + 0.4 * np.sin(2 * np.pi * t / 2.9))
    x = bandpass(noise, 250, 900) * gust + lowpass_fast(noise, 120) * 0.6
    return normalize(make_loop(x), 0.6)


def wood_creak(dur=6.0):
    n = int(dur * SR)
    x = np.zeros(n)
    t_all = np.arange(n) / SR
    for start in (0.4, 2.6, 4.3):
        length = rng.uniform(0.5, 0.9)
        i0, i1 = int(start * SR), int(min(dur, start + length) * SR)
        t = t_all[i0:i1] - start
        f = 90 + 40 * np.sin(np.pi * t / length)                 # glissando de friction
        phase = 2 * np.pi * np.cumsum(f) / SR
        # train d'impulsions (stick-slip) -> grain du bois
        pulses = (np.sin(phase) > 0.93).astype(float)
        env = np.sin(np.pi * t / length) ** 1.5
        grain = lowpass_fast(pulses + 0.15 * rng.standard_normal(len(t)), 1800)
        x[i0:i1] += grain * env
    return normalize(x, 0.6)  # pas besoin de fondu : silence aux extrémités


def heartbeat(dur=4.0, bpm=60):
    n = int(dur * SR)
    x = np.zeros(n)
    period = 60.0 / bpm
    def thump(at, gain, freq):
        i0 = int(at * SR)
        L = int(0.18 * SR)
        t = np.arange(L) / SR
        s = np.sin(2 * np.pi * freq * t * (1 - 0.4 * t / 0.18)) * np.exp(-t * 28) * gain
        end = min(n, i0 + L)
        x[i0:end] += s[: end - i0]
    b = 0.0
    while b < dur - 0.01:
        thump(b, 1.0, 55)
        thump(b + 0.28, 0.7, 48)
        b += period
    return normalize(lowpass_fast(x, 300), 0.9)


def flame_ignite(dur=1.6):
    n = int(dur * SR)
    t = np.arange(n) / SR
    noise = rng.standard_normal(n)
    whoosh = bandpass(noise, 200, 2500) * np.clip(t / 0.08, 0, 1) * np.exp(-t * 2.2)
    crack = np.zeros(n)
    for _ in range(25):  # petits craquements
        i = rng.integers(int(0.05 * SR), n - 400)
        crack[i:i + 400] += rng.standard_normal(400) * np.exp(-np.arange(400) / 60) * rng.uniform(0.2, 0.6)
    return normalize(whoosh + bandpass(crack, 1000, 6000), 0.8)


def flame_loop(dur=5.0):
    n = int((dur + 0.5) * SR)
    noise = rng.standard_normal(n)
    roar = lowpass_fast(noise, 350) * 0.8
    crack = np.zeros(n)
    for _ in range(int(dur * 9)):
        i = rng.integers(0, n - 300)
        crack[i:i + 300] += rng.standard_normal(300) * np.exp(-np.arange(300) / 40) * rng.uniform(0.1, 0.5)
    return normalize(make_loop(roar + bandpass(crack, 1500, 7000), 0.5), 0.5)


if __name__ == "__main__":
    write("sea_loop.wav", sea())
    write("wind_loop.wav", wind())
    write("wood_creak.wav", wood_creak())
    write("heartbeat.wav", heartbeat())
    write("flame_ignite.wav", flame_ignite())
    write("flame_loop.wav", flame_loop())
