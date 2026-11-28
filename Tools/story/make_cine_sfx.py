"""
Cinematic sound effects for the story scenes, made from scratch (owner, 29 Nov 2026: "SFX lgskte hain koi..to lgaado").
Nothing downloaded, so no licence to track. Writes Assets/Resources/Audio/cine/*.ogg (48 kHz, mono) with ffmpeg.

  python Tools/story/make_cine_sfx.py

  whoosh   rising filtered noise into a hit (just before the crash)
  boom     a sub-bass impact with a short noise crack (the crash, the blast)
  ring     ear ringing after the crash: a 3.9 kHz tone with a slow wobble, fading over 7 s
  heart    one slow heartbeat (lub-dub), loops at 0.95 s (QTE, the sirens)
  monitor  a hospital monitor beep, loops at 1 s
  drone    a dark low pad, loops seamlessly (sad moments)
  keys     a small bunch of keys handed over (metal clinks)
  riser    a soft rising tone (the scene title cards)
"""
import os, subprocess, tempfile, wave
import numpy as np

SR = 48000
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Resources", "Audio", "cine")
rng = np.random.default_rng(29)


def t_(sec):
    return np.arange(int(SR * sec)) / SR


def lowpass(x, cut):
    # one-pole, run twice
    a = np.exp(-2 * np.pi * cut / SR)
    for _ in range(2):
        y = np.empty_like(x); acc = 0.0
        for i, v in enumerate(x):
            acc = (1 - a) * v + a * acc; y[i] = acc
        x = y
    return x


def lowpass_var(x, cuts):
    y = np.empty_like(x); acc = 0.0
    for i, v in enumerate(x):
        a = np.exp(-2 * np.pi * cuts[i] / SR)
        acc = (1 - a) * v + a * acc; y[i] = acc
    return y


def norm(x, peak=0.9):
    m = np.max(np.abs(x)) or 1.0
    return x / m * peak


def fade(x, fin=0.005, fout=0.02):
    n_in, n_out = int(SR * fin), int(SR * fout)
    if n_in: x[:n_in] *= np.linspace(0, 1, n_in)
    if n_out: x[-n_out:] *= np.linspace(1, 0, n_out)
    return x


def whoosh():
    t = t_(1.3)
    n = rng.standard_normal(len(t))
    env = (t / 1.3) ** 2.2
    cuts = 300 + 5000 * (t / 1.3) ** 2
    x = lowpass_var(n, cuts) * env
    return fade(norm(x, 0.8), 0.01, 0.03)


def boom():
    t = t_(3.0)
    f = 55 * np.exp(-t * 1.6) + 28
    ph = 2 * np.pi * np.cumsum(f) / SR
    sub = np.sin(ph) * np.exp(-t * 1.5)
    crack = lowpass(rng.standard_normal(len(t)), 2500) * np.exp(-t * 18)
    rumble = lowpass(rng.standard_normal(len(t)), 120) * np.exp(-t * 1.2) * 3
    return fade(norm(sub * 1.0 + crack * 0.6 + rumble * 0.5, 0.95), 0.002, 0.3)


def ring():
    t = t_(7.0)
    wob = 1 + 0.004 * np.sin(2 * np.pi * 0.7 * t)
    x = np.sin(2 * np.pi * 3900 * t * wob) * 0.7 + np.sin(2 * np.pi * 7800 * t) * 0.08
    env = np.minimum(1, t / 0.08) * np.exp(-t * 0.42)
    return fade(norm(x * env, 0.5), 0.01, 0.5)


def heart():
    t = t_(0.95)
    def thump(at, f, amp):
        tt = np.clip(t - at, 0, None)
        return np.sin(2 * np.pi * f * tt * (1 - 0.3 * tt)) * np.exp(-tt * 22) * (t >= at) * amp
    x = thump(0.0, 52, 1.0) + thump(0.21, 46, 0.7)
    x = lowpass(x, 180)
    return norm(x, 0.95)


def monitor():
    t = t_(1.0)
    on = (t < 0.13)
    x = np.sin(2 * np.pi * 1000 * t) * on * np.minimum(1, (0.13 - t) / 0.01).clip(0, 1) * np.minimum(1, t / 0.004)
    return norm(x, 0.45)


def drone():
    dur = 12.0
    t = t_(dur)
    x = np.zeros_like(t)
    # notes that repeat a whole number of times in 12 s (a seamless loop)
    for f, a in ((55.0, 1.0), (82.5, 0.55), (110.0, 0.35), (164.75, 0.18), (65.5, 0.4)):
        f = round(f * dur) / dur
        x += a * np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28))
    lfo = 0.75 + 0.25 * np.sin(2 * np.pi * t / dur)
    air = lowpass(rng.standard_normal(len(t)), 400) * 0.6
    air = air * (0.5 + 0.5 * np.sin(np.pi * t / dur) ** 2)
    x = x * lfo + air
    # loop seam: crossfade the last 0.5 s into the start
    n = int(SR * 0.5)
    x[:n] = x[:n] * np.linspace(0, 1, n) + x[-n:] * np.linspace(1, 0, n)
    x = x[:-n]
    return norm(x, 0.55)


def keys():
    t = t_(1.2)
    x = np.zeros_like(t)
    for at, amp in ((0.0, 1.0), (0.07, 0.7), (0.16, 0.5), (0.31, 0.45), (0.43, 0.3), (0.62, 0.2)):
        tt = np.clip(t - at, 0, None); on = t >= at
        for f in rng.uniform(2800, 7200, 5):
            x += np.sin(2 * np.pi * f * tt) * np.exp(-tt * rng.uniform(25, 45)) * on * amp * rng.uniform(0.4, 1)
        x += lowpass(rng.standard_normal(len(t)), 6000) * np.exp(-tt * 200) * on * amp * 0.5
    return fade(norm(x, 0.7), 0.001, 0.1)


def riser():
    t = t_(2.2)
    f = 180 * 2 ** (t / 2.2 * 1.5)
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) * 0.5 + np.sin(ph * 2.01) * 0.25 + lowpass(rng.standard_normal(len(t)), 900) * 0.3
    env = (t / 2.2) ** 1.6
    return fade(norm(x * env, 0.5), 0.05, 0.15)


def write(name, x):
    os.makedirs(OUT, exist_ok=True)
    pcm = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    tmp = os.path.join(tempfile.gettempdir(), f"cine_{name}.wav")
    with wave.open(tmp, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    out = os.path.join(OUT, name + ".ogg")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", tmp, "-c:a", "libvorbis", "-q:a", "6", out], check=True)
    os.remove(tmp)
    print(f"{name}: {len(x) / SR:.2f} s -> {os.path.relpath(out, ROOT)}")


if __name__ == "__main__":
    for fn in (whoosh, boom, ring, heart, monitor, drone, keys, riser):
        write(fn.__name__, fn())
