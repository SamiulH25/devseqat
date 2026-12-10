#!/usr/bin/env python3
"""
Battle ambience and clash builder (CC0 sources only; numpy + ffmpeg, nothing else).

Downloads its sources into ~/.cache/ironfield-audio/battle-raw/ (once), then writes:
  Data/audio/beds/Host.ogg       the army standing to: murmur, harness, buckles, quivers, boots (40 s loop)
  Data/audio/beds/FarBattle.ogg  a fight too far to hear blow by blow: roar, far steel, rumble (40 s loop)
  Data/audio/beds/Din.ogg        the melee close by: dense steel, shouts (30 s loop)
  Data/audio/beds/Wind.ogg       open country wind (40 s loop)
  Data/audio/sfx/Clash_<n>.ogg   sword on sword with its ring (12 variants)

Run: python3 tools/build_battle_audio.py   (re-running gives the same files: every random draw is seeded)
Sources are listed in SOURCES and in Data/audio/CREDITS_AUDIO.md.
"""
from __future__ import annotations

import glob
import os
import subprocess
import sys
import urllib.request
import zipfile

import numpy as np

SR = 44100
RAW = os.path.expanduser("~/.cache/ironfield-audio/battle-raw")
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BEDS = os.path.join(ROOT, "Data", "audio", "beds")
SFX = os.path.join(ROOT, "Data", "audio", "sfx")

# (file name in RAW, url, page) - all CC0 on OpenGameArt.
SOURCES = [
    ("weapons-apparel.zip", "https://opengameart.org/sites/default/files/weapons-apparel.zip",
     "https://opengameart.org/content/fantasy-weapons-and-apparel-sfx-library"),
    ("crowd_shouting_0.ogg", "https://opengameart.org/sites/default/files/crowd_shouting_0.ogg",
     "https://opengameart.org/content/crowd-shoutingspeaking-ambience"),
    ("amb_outdoor1_loop.wav", "https://opengameart.org/sites/default/files/amb_outdoor1_loop.wav",
     "https://opengameart.org/content/amb-outside-1"),
    ("windy_ambiance_0.ogg", "https://opengameart.org/sites/default/files/windy_ambiance_0.ogg",
     "https://opengameart.org/content/windy-ambient-noise"),
]


def fetch() -> None:
    os.makedirs(RAW, exist_ok=True)
    for name, url, _ in SOURCES:
        path = os.path.join(RAW, name)
        if not os.path.exists(path):
            print("download", url)
            req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
            with urllib.request.urlopen(req) as r, open(path, "wb") as f:
                f.write(r.read())
    wa = os.path.join(RAW, "wa")
    if not os.path.isdir(wa):
        with zipfile.ZipFile(os.path.join(RAW, "weapons-apparel.zip")) as z:
            z.extractall(wa)


def load(path: str) -> np.ndarray:
    """Any file to 44.1 kHz mono float32."""
    out = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(out, dtype=np.float32).copy()


def save(x: np.ndarray, path: str, q: float = 5.0) -> None:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = np.clip(x, -0.97, 0.97).astype(np.float32)
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", str(q), path], input=x.tobytes(), check=True)


def band(x: np.ndarray, lo: float = 0.0, hi: float = SR / 2) -> np.ndarray:
    """Band-pass by FFT with soft (one octave) skirts; offline, so exactness beats speed."""
    n = len(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones_like(f)
    if lo > 0:
        g *= np.clip(np.log2(np.maximum(f, 1) / lo) + 1, 0, 1)
    if hi < SR / 2:
        g *= np.clip(1 - np.log2(np.maximum(f, 1) / hi), 0, 1)
    return np.fft.irfft(np.fft.rfft(x) * g, n).astype(np.float32)


def rms(x: np.ndarray) -> float:
    return float(np.sqrt(np.mean(x ** 2)) + 1e-9)


def fit(x: np.ndarray, n: int, rng: np.random.Generator) -> np.ndarray:
    """A stretch of n samples from x (tiled if short), from a random start."""
    if len(x) < n:
        x = np.tile(x, n // len(x) + 2)
    s = int(rng.integers(0, len(x) - n + 1))
    return x[s:s + n].copy()


def scatter(dst: np.ndarray, clips: list[np.ndarray], rate: float, gain: tuple[float, float],
            rng: np.random.Generator, hi: tuple[float, float] | None = None) -> None:
    """Lay clips at random (Poisson) times; wraps round the end so the loop has no seam in its events."""
    t, n = 0.0, len(dst)
    while True:
        t += rng.exponential(1 / rate)
        if t * SR >= n:
            break
        c = clips[int(rng.integers(len(clips)))]
        if hi is not None:
            c = band(c, hi=float(rng.uniform(*hi)))
        c = c * float(rng.uniform(*gain)) / max(1e-6, float(np.max(np.abs(c))))
        i = int(t * SR)
        idx = (np.arange(len(c)) + i) % n
        np.add.at(dst, idx, c)


def loop(x: np.ndarray, target_rms: float, xfade: float = 1.5) -> np.ndarray:
    """Crossfade the tail into the head (equal power), then set the level."""
    xf = int(xfade * SR)
    body = x[:-xf].copy()
    a = np.linspace(0, np.pi / 2, xf, dtype=np.float32)
    body[:xf] = body[:xf] * np.sin(a) + x[-xf:] * np.cos(a)
    body *= target_rms / rms(body)
    peak = float(np.max(np.abs(body)))
    if peak > 0.9:  # soft knee rather than a hard cut
        body = np.tanh(body / 0.9) * 0.9
    return body.astype(np.float32)


def clips(pattern: str) -> list[np.ndarray]:
    out = []
    for p in sorted(glob.glob(os.path.join(RAW, "wa", "sfx", pattern))):
        c = load(p)
        nz = np.nonzero(np.abs(c) > 0.01 * np.max(np.abs(c)))[0]
        if len(nz):
            c = c[max(0, nz[0] - 64): nz[-1] + 1]
        out.append(c)
    return out


def main() -> None:
    fetch()
    rng = np.random.default_rng(1207)
    crowd = load(os.path.join(RAW, "crowd_shouting_0.ogg"))
    outdoor = load(os.path.join(RAW, "amb_outdoor1_loop.wav"))
    windy = load(os.path.join(RAW, "windy_ambiance_0.ogg"))
    clash = clips("sword-knife-clash-*.wav")
    gear = clips("belt-buckle-*.wav") + clips("quiver-leather-squeeze-*.wav") + clips("sheath-squeeze-*.wav") \
        + clips("arrow-grab-from-quiver-*.wav") + clips("arrow-return-to-quiver-*.wav") + clips("sheath-unbuckle-*.wav")
    steps = clips("boots-leather-step-*.wav")
    print(f"{len(clash)} clashes, {len(gear)} gear, {len(steps)} steps")

    sec = lambda s: int(s * SR) + int(1.5 * SR)

    # Host: a field of men waiting. The crowd recording far off and dull is the murmur; harness and kit close by.
    n = sec(40)
    host = band(fit(crowd, n, rng), 120, 700) * 0.35 / rms(band(fit(crowd, n, rng), 120, 700))
    host += band(fit(outdoor, n, rng), 60, 6000) * 0.25 / rms(outdoor)
    kit = np.zeros(n, np.float32)
    scatter(kit, gear, 2.2, (0.15, 0.55), rng, hi=(2500, 9000))
    scatter(kit, steps, 1.2, (0.1, 0.35), rng, hi=(1500, 5000))
    host += kit * 0.6
    save(loop(host, 0.12), os.path.join(BEDS, "Host.ogg"))

    # FarBattle: the roar of thousands far off, steel as a dull hiss of hits, a rumble underneath.
    n = sec(40)
    far = band(fit(crowd, n, rng), 150, 900)
    far = far / rms(far) * 0.5
    steel = np.zeros(n, np.float32)
    scatter(steel, clash, 9.0, (0.1, 0.4), rng, hi=(900, 2200))
    far += steel * 0.7
    rumble = band(rng.standard_normal(n).astype(np.float32), 25, 140)
    far += rumble / rms(rumble) * 0.18
    save(loop(far, 0.14), os.path.join(BEDS, "FarBattle.ogg"))

    # Din: the melee near the ear. Steel on steel, lots of it, shouts over.
    n = sec(30)
    din = np.zeros(n, np.float32)
    scatter(din, clash, 7.0, (0.2, 0.8), rng, hi=(3500, 14000))
    scatter(din, steps, 3.0, (0.1, 0.3), rng)
    shouts = band(fit(crowd, n, rng), 180, 5000)
    din += shouts / rms(shouts) * 0.12
    save(loop(din, 0.15), os.path.join(BEDS, "Din.ogg"))

    # Wind: open ground, long enough not to be heard turning over.
    n = sec(40)
    w = band(fit(windy, n, rng), 40, 9000)
    w = w / rms(w) + band(fit(outdoor, n, rng), 40, 9000) / rms(outdoor) * 0.35
    save(loop(w, 0.11), os.path.join(BEDS, "Wind.ogg"))

    # Clash: twelve of the longest-ringing sword hits, trimmed to 1.4 s with a faded tail.
    ranked = sorted(clash, key=lambda c: -len(c))[:24]
    pick = [ranked[i] for i in rng.choice(len(ranked), 12, replace=False)]
    for old in glob.glob(os.path.join(SFX, "Clash_*.ogg")):
        os.remove(old)
    for i, c in enumerate(pick):
        c = c[: int(1.4 * SR)].copy()
        fade = min(len(c) // 3, int(0.35 * SR))
        c[-fade:] *= np.linspace(1, 0, fade, dtype=np.float32) ** 2
        c = band(c, 120) * 0.85 / max(1e-6, float(np.max(np.abs(c))))
        save(c, os.path.join(SFX, f"Clash_{i}.ogg"))
    print("done")


if __name__ == "__main__":
    sys.exit(main())
