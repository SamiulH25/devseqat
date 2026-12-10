#!/usr/bin/env python3
"""
Combat cues and nature beds from the Sonniss GDC 2024 Game Audio Bundle (numpy + ffmpeg, nothing else).

The bundle is royalty-free for games with no credit required, but it may not be passed on as a sound library, so
its raw files are not in the repository: download the nine zips from https://gdc.sonniss.com (2024) and run
  python3 tools/build_sonniss_audio.py --extract ~/Downloads
once (it unpacks only the packs listed in PACKS into ~/.cache/ironfield-audio/sonniss-2024/), then
  python3 tools/build_sonniss_audio.py
which writes (every random draw seeded, so the files come out the same):
  sfx: SlashHeavy, SlashLight, KillCleave, BluntFlesh, BluntPlate, MailHit, BlockMetal, ParrySteel, Squelch,
       BoneHit, BashThud (layered hits, a pitch each)
  beds: Birds, Forest, Crickets, Rain, River (40-60 s loops of real field recordings, replacing 12-14 s ones)
"""
from __future__ import annotations

import glob
import os
import subprocess
import sys
import zipfile

import numpy as np

SR = 44100
RAW = os.path.expanduser("~/.cache/ironfield-audio/sonniss-2024")
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BEDS = os.path.join(ROOT, "Data", "audio", "beds")
SFX = os.path.join(ROOT, "Data", "audio", "sfx")

# (zip number, pack folder)
PACKS = [
    (2, "Justsoundeffects - Melee Weapons"), (2, "Justsoundeffects - Gore Mini Pack"),
    (2, "Mechanical Wave - Torturing Metal"), (2, "InMotionAudio - Wood"),
    (6, "Pole Position - The Metal Hit Sweeteners Library"), (1, "BluezoneCorp - Stone Impact"),
    (6, "Pole Position - Wind In Trees"), (2, "Justsoundeffects - Forest Ambiences"),
    (2, "Justsoundeffects - Forests of Norway"),
    (8, "Systematic Sound - General Ambience Series - Rural Countryside 01"),
    (8, "Systematic Sound - General Ambience Series - Nightscapes 01"), (6, "Pole Position - Winter Forest Stream"),
]


def extract(folder: str) -> None:
    os.makedirs(RAW, exist_ok=True)
    for n, pack in PACKS:
        z = os.path.join(folder, f"Sonniss.com-GDC2024-GameAudioBundle{n}of9.zip")
        with zipfile.ZipFile(z) as zf:
            for name in zf.namelist():
                if name.startswith(pack + "/") and not name.endswith("/"):
                    zf.extract(name, RAW)
        print("unpacked", pack)


def load(path: str) -> np.ndarray:
    """Any file to 44.1 kHz mono float32."""
    out = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(out, dtype=np.float32).copy()


def part(path: str, start: float, secs: float) -> np.ndarray:
    """A stretch of a long recording, decoded alone (the beds' sources run to hundreds of MB)."""
    out = subprocess.run(["ffmpeg", "-v", "error", "-ss", str(start), "-t", str(secs), "-i", path, "-ac", "1",
                          "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(out, dtype=np.float32).copy()


def src(pattern: str) -> str:
    hits = sorted(glob.glob(os.path.join(RAW, pattern)))
    if not hits:
        sys.exit(f"missing source {pattern}: run with --extract <folder with the Sonniss zips> first")
    return hits[0]


def save(x: np.ndarray, path: str, q: float = 5.0) -> None:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = np.clip(x, -0.97, 0.97).astype(np.float32)
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", str(q), path], input=x.tobytes(), check=True)


def band(x: np.ndarray, lo: float = 0.0, hi: float = SR / 2) -> np.ndarray:
    """Band-pass by FFT with soft (one octave) skirts."""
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


def hits(x: np.ndarray, gap: float = 0.12, floor_db: float = -40, min_db: float = -12) -> list[np.ndarray]:
    """The separate takes in a file of hits recorded one after another, loud ones only, each with its whole tail."""
    hop = 256
    n = len(x) // hop
    env = np.sqrt(np.mean(x[:n * hop].reshape(n, hop) ** 2, axis=1)) + 1e-9
    on = 20 * np.log10(env / env.max()) > floor_db
    peak = float(np.max(np.abs(x)))
    out, i = [], 0
    while i < n:
        if not on[i]:
            i += 1
            continue
        j, quiet = i, 0
        while j < n and quiet < gap * SR / hop:
            quiet = quiet + 1 if not on[j] else 0
            j += 1
        c = x[max(0, i * hop - 64):(j - quiet) * hop + int(0.05 * SR)].copy()
        if np.max(np.abs(c)) > peak * 10 ** (min_db / 20) and len(c) > 0.05 * SR:
            out.append(c)
        i = j
    return out


def pitch(x: np.ndarray, ratio: float) -> np.ndarray:
    """Played faster (ratio > 1, higher and shorter) or slower, as a sampler does."""
    n = int(len(x) / ratio)
    return np.interp(np.arange(n) * ratio, np.arange(len(x)), x).astype(np.float32)


def trim(x: np.ndarray, secs: float, fade: float = 0.3) -> np.ndarray:
    x = x[: int(secs * SR)].copy()
    f = min(len(x) // 2, int(fade * SR))
    x[-f:] *= np.linspace(1, 0, f, dtype=np.float32) ** 2
    return x


def mix(*layers: tuple[np.ndarray, float, float]) -> np.ndarray:
    """Layers as (clip, gain relative to its own peak, delay in seconds)."""
    n = max(len(c) + int(d * SR) for c, _, d in layers)
    out = np.zeros(n, np.float32)
    for c, g, d in layers:
        i = int(d * SR)
        out[i:i + len(c)] += c / max(1e-6, float(np.max(np.abs(c)))) * g
    return out


def finish(x: np.ndarray, lo: float = 60, peak: float = 0.89, dense: float = 0) -> np.ndarray:
    """High-pass, trim the silent end, set the peak; `dense` > 0 squeezes the peaks (tanh) so a spiky crack has body."""
    x = band(x, lo)
    if dense > 0:
        x = np.tanh(x / np.max(np.abs(x)) * dense) / np.tanh(dense)
    nz = np.nonzero(np.abs(x) > 0.002 * np.max(np.abs(x)))[0]
    x = x[: nz[-1] + 1] if len(nz) else x
    return (x * peak / max(1e-6, float(np.max(np.abs(x))))).astype(np.float32)


def write_cue(name: str, made: list[np.ndarray]) -> None:
    for old in glob.glob(os.path.join(SFX, f"{name}_*.ogg")):
        os.remove(old)
    for i, c in enumerate(made):
        save(c, os.path.join(SFX, f"{name}_{i}.ogg"))
    print(f"{name}: {len(made)}")


def loop(x: np.ndarray, target_db: float, xfade: float = 2.0) -> np.ndarray:
    """Crossfade the tail into the head (equal power), then set the level."""
    xf = int(xfade * SR)
    body = x[:-xf].copy()
    a = np.linspace(0, np.pi / 2, xf, dtype=np.float32)
    body[:xf] = body[:xf] * np.sin(a) + x[-xf:] * np.cos(a)
    body *= 10 ** (target_db / 20) / rms(body)
    if float(np.max(np.abs(body))) > 0.9:
        body = np.tanh(body / 0.9) * 0.9
    return body.astype(np.float32)


def cues(rng: np.random.Generator) -> None:
    pick = lambda xs: xs[int(rng.integers(len(xs)))]
    r = lambda a, b: float(rng.uniform(a, b))
    axe = hits(load(src("Justsoundeffects - Melee Weapons/WEAPAxe_Long Two-Handed*")))
    drops = hits(load(src("Justsoundeffects - Melee Weapons/WEAPAxe_One-Handed*")))
    shield = hits(load(src("Justsoundeffects - Melee Weapons/WEAPArmr_Metal Shield*")))
    scrape = hits(load(src("Justsoundeffects - Melee Weapons/WEAPSwrd_*")))
    bone = hits(load(src("Justsoundeffects - Gore Mini Pack/GOREBone_*")))
    splat = hits(load(src("Justsoundeffects - Gore Mini Pack/GORESplt_*")))
    flesh = hits(load(src("Justsoundeffects - Gore Mini Pack/GOREFlsh_*")), min_db=-8)
    barrel = hits(load(src("Pole Position - The Metal Hit Sweeteners Library/Oil Barrel*")))
    iron = hits(load(src("Pole Position - The Metal Hit Sweeteners Library/Iron - Thick*")), min_db=-9)
    toolbox = hits(load(src("Pole Position - The Metal Hit Sweeteners Library/Toolbox*")))
    spade = hits(load(src("Pole Position - The Metal Hit Sweeteners Library/Spade*")))
    print(f"axe {len(axe)} drops {len(drops)} shield {len(shield)} scrape {len(scrape)} bone {len(bone)} "
          f"splat {len(splat)} flesh {len(flesh)} barrel {len(barrel)} iron {len(iron)} toolbox {len(toolbox)} spade {len(spade)}")

    # A two-handed cut: the axe biting flesh, a wet tail under it.
    write_cue("SlashHeavy", [finish(mix((pitch(axe[i % len(axe)], r(0.9, 1.04)), 1.0, 0),
                                        (trim(band(pick(splat), 200, 6000), 0.5), r(0.25, 0.4), r(0.01, 0.03))))
                             for i in range(8)])
    # A sword cut: the same bite, shorter and brighter.
    write_cue("SlashLight", [finish(mix((trim(pitch(axe[i % len(axe)], r(1.1, 1.25)), 0.4, 0.2), 1.0, 0),
                                        (trim(band(pick(splat), 400, 8000), 0.25, 0.15), r(0.15, 0.3), 0.01)), lo=150)
                             for i in range(8)])
    # A man cut down: bite, bone giving, the spill.
    write_cue("KillCleave", [finish(mix((pitch(axe[i % len(axe)], r(0.88, 1.0)), 1.0, 0),
                                        (trim(pick(bone), 0.6), r(0.5, 0.7), r(0.0, 0.02)),
                                        (trim(pick(splat), 0.8), r(0.35, 0.5), r(0.04, 0.08))))
                             for i in range(6)])
    # Mace and hammer into a man: the wet slap of the body, a crack under it.
    write_cue("BluntFlesh", [finish(mix((trim(pitch(flesh[i % len(flesh)], r(0.75, 0.9)), 0.5), 1.0, 0),
                                        (trim(pick(bone), 0.4), r(0.35, 0.55), r(0.0, 0.015)),
                                        (band(trim(pick(barrel), 0.2), 0, 500), r(0.3, 0.5), 0)), dense=2.2)
                             for i in range(6)])
    # Blunt on plate: a hammer on a hollow drum of iron, the ring of thick iron over it.
    write_cue("BluntPlate", [finish(mix((trim(pitch(barrel[i % len(barrel)], r(0.85, 1.05)), 0.35), 1.0, 0),
                                        (pitch(pick(iron), r(0.85, 1.0)), r(0.35, 0.55), 0)))
                             for i in range(8)])
    # A blow turned by mail: rattling rings and a dull iron knock.
    write_cue("MailHit", [finish(mix((trim(pitch(toolbox[i % len(toolbox)], r(1.0, 1.2)), 0.35, 0.2), 1.0, 0),
                                     (band(pitch(pick(iron), r(0.7, 0.85)), 0, 3000), r(0.4, 0.6), 0)), lo=120)
                          for i in range(6)])
    # Steel on a metal-faced shield.
    write_cue("BlockMetal", [finish(pitch(shield[i % len(shield)], r(0.92, 1.08))) for i in range(6)])
    # A blade caught on a blade: the ring of the meeting, the scrape as they slide apart.
    write_cue("ParrySteel", [finish(mix((pitch(spade[i % len(spade)], r(1.0, 1.25)), 1.0, 0),
                                        (trim(pitch(pick(scrape), r(1.0, 1.15)), 0.5, 0.3), r(0.45, 0.65), r(0.02, 0.05))),
                                    lo=250) for i in range(8)])
    write_cue("Squelch", [finish(trim(pitch(splat[i % len(splat)], r(0.9, 1.1)), 0.7), peak=0.5) for i in range(5)])
    write_cue("BoneHit", [finish(trim(pitch(bone[i % len(bone)], r(0.9, 1.15)), 0.6), dense=3.5) for i in range(5)])
    # A shield boss driven into a man: a deep drum knock, the axe-drop clatter of the rim.
    write_cue("BashThud", [finish(mix((band(trim(pitch(barrel[i % len(barrel)], r(0.6, 0.72)), 0.4), 0, 1800), 1.0, 0),
                                      (trim(pick(drops), 0.3), r(0.25, 0.4), 0.005)))
                           for i in range(5)])


def beds() -> None:
    forest = "Justsoundeffects - Forest Ambiences/"
    # Birds: open ground at the wood's edge on a spring afternoon.
    x = part(src(forest + "AMBForst_Spring Afternoon Edge*"), 10, 62)
    save(loop(band(x, 80), -24), os.path.join(BEDS, "Birds.ogg"))
    # Forest: deciduous wood at noon, leaves in the wind, a blackbird, ravens far off.
    x = part(src(forest + "AMBForst_Spring Noon Deciduous*"), 20, 62)
    w = part(src("Pole Position - Wind In Trees/Wind - Oak*"), 40, 62)
    save(loop(band(x / rms(x) + w / rms(w) * 0.5, 60), -22.5), os.path.join(BEDS, "Forest.ogg"))
    # Crickets (the night bed): woodland at night, wind in the trees, owls now and then, a field's insects.
    x = part(src("Systematic Sound - General Ambience Series - Nightscapes 01/AMBForst_*"), 30, 62)
    owls = part(src(forest + "BIRDPrey_Spring Night*"), 0, 52)
    owls = np.concatenate([owls, np.zeros(62 * SR - len(owls), np.float32)]) if len(owls) < 62 * SR else owls[:62 * SR]
    bugs = part(src("Systematic Sound - General Ambience Series - Rural Countryside 01/AMBRurl_Field Wheat*"), 20, 62)
    n = min(len(x), len(owls), len(bugs))
    night = x[:n] / rms(x) + owls[:n] / rms(owls) * 0.35 + band(bugs[:n], 2500) / rms(band(bugs[:n], 2500)) * 0.4
    save(loop(band(night, 60), -24), os.path.join(BEDS, "Crickets.ogg"))
    # Rain on leaves and a gravel path in a mixed wood.
    x = part(src("Justsoundeffects - Forests of Norway/RAINVege_*"), 15, 52)
    save(loop(band(x, 80), -22.5), os.path.join(BEDS, "Rain.ogg"))
    # River: a fast winter stream with a slower one under it.
    a = part(src("Pole Position - Winter Forest Stream/Stream - STRONG*"), 2, 36)
    b = part(src("Pole Position - Winter Forest Stream/Stream - LIGHT*"), 0, 32)
    b = np.tile(b, 2)[: len(a)]
    save(loop(band(a / rms(a) + b / rms(b) * 0.5, 50), -20), os.path.join(BEDS, "River.ogg"))
    print("beds done")


def main() -> None:
    if len(sys.argv) > 2 and sys.argv[1] == "--extract":
        extract(os.path.expanduser(sys.argv[2]))
        return
    cues(np.random.default_rng(2024))
    beds()


if __name__ == "__main__":
    main()
