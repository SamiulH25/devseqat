#!/usr/bin/env python3
"""
Reproducible open-source (CC0) SFX & ambient bed builder for Ironfield (Phase A overhaul).

Reads raw CC0 recordings from ~/.cache/ironfield-audio/sfx-raw/ (plus cc0_phase_a/ and CC0 VSCO 2 CE
orchestral samples), extracts individual hits from multi-hit recordings, composites realistic multi-layer
foley & seamless crossfaded ambient beds, and encodes to compact 44.1 kHz mono OGG Vorbis in:
  - Data/audio/sfx/<Cue>_<idx>.ogg
  - Data/audio/beds/<Bed>.ogg
Also writes Data/audio/CREDITS_AUDIO.md documenting all CC0 sources.
"""
from __future__ import annotations

import glob
import os
import subprocess
import sys
import tempfile

import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sfz_engine import NoteEvent, SfzInstrument, TrackSpec, render_piece

SR = 44100
RAW_DIR = os.path.expanduser("~/.cache/ironfield-audio/sfx-raw")
PA_DIR = os.path.join(RAW_DIR, "cc0_phase_a")
VSCO_DIR = os.path.expanduser("~/.cache/ironfield-audio/VSCO-2-CE")
REPO_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SFX_OUT = os.path.join(REPO_ROOT, "Data", "audio", "sfx")
BED_OUT = os.path.join(REPO_ROOT, "Data", "audio", "beds")
CREDITS_OUT = os.path.join(REPO_ROOT, "Data", "audio", "CREDITS_AUDIO.md")

_DECODE_CACHE: dict[str, np.ndarray] = {}


def load_mono(path: str, max_read_sec: float | None = None) -> np.ndarray:
    """Decode any audio file (wav/ogg/flac/mp3) to 44.1 kHz mono float32 via ffmpeg."""
    key = f"{path}|{max_read_sec}"
    if key in _DECODE_CACHE:
        return _DECODE_CACHE[key].copy()
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tf:
        wav_path = tf.name
    try:
        cmd = ["ffmpeg", "-y", "-loglevel", "error", "-i", path]
        if max_read_sec is not None:
            cmd += ["-t", str(max_read_sec)]
        cmd += ["-ac", "1", "-ar", str(SR), "-sample_fmt", "s16", wav_path]
        subprocess.run(cmd, check=True)
        data, _ = sf.read(wav_path, dtype="float32")
        _DECODE_CACHE[key] = data
        return data.copy()
    finally:
        if os.path.exists(wav_path):
            os.remove(wav_path)


def lowpass(x: np.ndarray, cutoff: float, order: int = 2) -> np.ndarray:
    sos = butter(order, min(cutoff, SR * 0.45) / (SR * 0.5), btype="low", output="sos")
    return sosfilt(sos, x).astype(np.float32)


def highpass(x: np.ndarray, cutoff: float, order: int = 2) -> np.ndarray:
    sos = butter(order, max(20.0, cutoff) / (SR * 0.5), btype="high", output="sos")
    return sosfilt(sos, x).astype(np.float32)


def pitch_shift_simple(x: np.ndarray, ratio: float) -> np.ndarray:
    """Simple linear-resample speed/pitch shift (ratio > 1 = higher/faster, < 1 = lower/heavier)."""
    if len(x) < 4 or abs(ratio - 1.0) < 1e-3:
        return x.copy()
    n_out = max(4, int(round(len(x) / ratio)))
    idx = np.linspace(0, len(x) - 1, n_out, dtype=np.float64)
    return np.interp(idx, np.arange(len(x)), x).astype(np.float32)


def trim_and_norm(x: np.ndarray, peak: float = 0.84, max_sec: float = 2.5, trim_db: float = -40.0) -> np.ndarray:
    if len(x) == 0:
        return x
    x = highpass(x, 32.0, order=2)  # remove DC/sub-rumble
    mx = float(np.max(np.abs(x)))
    if mx < 1e-6:
        return x
    thresh = mx * (10.0 ** (trim_db / 20.0))
    idx = np.flatnonzero(np.abs(x) >= thresh)
    if len(idx) > 0:
        i0 = max(0, int(idx[0]) - int(0.006 * SR))
        i1 = min(len(x), int(idx[-1]) + int(0.045 * SR))
        x = x[i0:i1]
    max_n = int(round(max_sec * SR))
    if len(x) > max_n:
        x = x[:max_n].copy()
        fade = min(len(x) // 4, int(0.08 * SR))
        x[-fade:] *= np.linspace(1.0, 0.0, fade, dtype=np.float32)
    edge = min(len(x) // 8, int(0.004 * SR))
    if edge > 1:
        x[:edge] *= np.linspace(0.0, 1.0, edge, dtype=np.float32)
        x[-edge:] *= np.linspace(1.0, 0.0, edge, dtype=np.float32)
    mx = float(np.max(np.abs(x)))
    if mx > 1e-6:
        x = x * (peak / mx)
    return np.clip(x, -0.92, 0.92).astype(np.float32)


def split_segments(
    x: np.ndarray,
    min_sil: float = 0.16,
    min_dur: float = 0.10,
    max_dur: float = 1.9,
    thresh_db: float = -32.0,
) -> list[np.ndarray]:
    """Extract individual clean hits/vocals from a multi-take recording separated by silence."""
    hop = int(0.01 * SR)
    n_hops = max(1, (len(x) - hop) // hop)
    rms = np.array([np.sqrt(np.mean(x[i * hop : (i + 1) * hop] ** 2)) for i in range(n_hops)])
    mx = float(np.max(rms)) + 1e-9
    active = rms > mx * (10.0 ** (thresh_db / 20.0))
    segs: list[np.ndarray] = []
    in_seg = False
    start = 0
    sil = 0
    min_sil_hops = int(min_sil / 0.01)
    for i, a in enumerate(active):
        if a:
            if not in_seg:
                in_seg = True
                start = max(0, i - 1)
            sil = 0
        elif in_seg:
            sil += 1
            if sil >= min_sil_hops:
                end = i - sil + 2
                dur = (end - start) * 0.01
                if min_dur <= dur <= max_dur:
                    segs.append(x[start * hop : min(len(x), end * hop)].copy())
                in_seg = False
    return segs


def slice_window(x: np.ndarray, start_sec: float, dur_sec: float, fade_in: float = 0.04, fade_out: float = 0.12) -> np.ndarray:
    i0 = min(max(0, int(start_sec * SR)), max(0, len(x) - 10))
    i1 = min(len(x), i0 + int(dur_sec * SR))
    seg = x[i0:i1].copy()
    fi = min(len(seg) // 3, int(fade_in * SR))
    fo = min(len(seg) // 3, int(fade_out * SR))
    if fi > 1:
        seg[:fi] *= np.linspace(0.0, 1.0, fi, dtype=np.float32)
    if fo > 1:
        seg[-fo:] *= np.linspace(1.0, 0.0, fo, dtype=np.float32)
    return seg


def layer(parts: list[tuple[np.ndarray, float, float]], peak: float = 0.84, max_sec: float = 2.0) -> np.ndarray:
    """Composite [(pcm, delay_sec, gain), ...] into a single trimmed, normalized mono buffer."""
    total = 1
    for p, delay, _ in parts:
        total = max(total, int(round(delay * SR)) + len(p))
    out = np.zeros(total, dtype=np.float32)
    for p, delay, gain in parts:
        if len(p) == 0:
            continue
        p_norm = p / (float(np.max(np.abs(p))) + 1e-6)
        s = max(0, int(round(delay * SR)))
        out[s : s + len(p_norm)] += p_norm * gain
    return trim_and_norm(out, peak=peak, max_sec=max_sec)


def make_seamless_loop(x: np.ndarray, target_sec: float = 12.0, xfade_sec: float = 1.2, rms_target: float = 0.13) -> np.ndarray:
    """Create a click-free crossfaded mono loop of roughly target_sec."""
    x = highpass(x, 30.0, order=2)
    xf = int(round(xfade_sec * SR))
    want = int(round(target_sec * SR))
    if len(x) < xf * 3:
        reps = max(2, (want + xf) // max(1, len(x)) + 1)
        x = np.tile(x, reps)
    if len(x) > want + xf:
        x = x[: want + xf]
    body = x[:-xf].copy()
    tail = x[-xf:]
    alpha = np.linspace(0.0, 1.0, xf, dtype=np.float32)
    body[:xf] = body[:xf] * alpha + tail * (1.0 - alpha)
    rms = float(np.sqrt(np.mean(body ** 2))) + 1e-9
    body *= min(4.5, rms_target / rms)
    mx = float(np.max(np.abs(body)))
    if mx > 0.85:
        body *= 0.85 / mx
    return body.astype(np.float32)


def save_ogg_mono(x: np.ndarray, out_path: str, quality: float = 4.5) -> None:
    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tf:
        wav_path = tf.name
    try:
        sf.write(wav_path, np.clip(x, -0.95, 0.95), SR, subtype="PCM_16")
        subprocess.run(
            ["ffmpeg", "-y", "-loglevel", "error", "-i", wav_path, "-c:a", "libvorbis", "-q:a", str(quality), out_path],
            check=True,
        )
    finally:
        if os.path.exists(wav_path):
            os.remove(wav_path)


def write_cue_variants(cue: str, clips: list[np.ndarray], peak: float = 0.84, max_sec: float = 2.0, quality: float = 4.5) -> int:
    """Remove stale variants for `cue` and write clean `cue_0.ogg .. cue_N.ogg`."""
    for old in glob.glob(os.path.join(SFX_OUT, f"{cue}_*.ogg")):
        os.remove(old)
    written = 0
    for clip in clips:
        if len(clip) < 64:
            continue
        out = trim_and_norm(clip, peak=peak, max_sec=max_sec)
        if float(np.max(np.abs(out))) < 0.02:
            continue
        save_ogg_mono(out, os.path.join(SFX_OUT, f"{cue}_{written}.ogg"), quality=quality)
        written += 1
    return written


def raw(rel: str) -> str:
    return os.path.join(RAW_DIR, rel)


def pa(rel: str) -> str:
    return os.path.join(PA_DIR, rel)


def load_if(path: str, max_read_sec: float | None = None) -> np.ndarray | None:
    if not os.path.isfile(path):
        print(f"  [skip missing] {path}")
        return None
    return load_mono(path, max_read_sec=max_read_sec)


# ---------- Direct 1-to-1 CC0 Cue Map (cleaned up: no metalPot/doorClose/ogre/retro-chime) ----------
DIRECT_CUE_MAP: dict[str, tuple[float, float, list[str]]] = {
    # Slashes & weapon swings (real blades + swishes)
    "SlashLight": (0.82, 0.85, [
        raw("swords/sword - StarNinjas/sword.1.ogg"),
        raw("swords/sword - StarNinjas/sword.2.ogg"),
        raw("swords/sword - StarNinjas/sword.3.ogg"),
        pa("rubberduck_rpg80/blade_01.ogg"),
        raw("kenney_rpg/OGG/knifeSlice.ogg"),
    ]),
    "SlashHeavy": (0.86, 1.0, [
        raw("swords/sword - StarNinjas/sword.4.ogg"),
        raw("swords/sword - StarNinjas/sword.5.ogg"),
        raw("swords/sword - StarNinjas/sword.6.ogg"),
        pa("rubberduck_rpg80/blade_02.ogg"),
        pa("rubberduck_rpg80/blade_03.ogg"),
    ]),
    "PierceHit": (0.84, 0.85, [
        raw("swords/sword - StarNinjas/sword.7.ogg"),
        raw("swords/sword - StarNinjas/sword.8.ogg"),
        raw("kenney_rpg/OGG/knifeSlice2.ogg"),
        pa("rubberduck_rpg80/blade_01.ogg"),
    ]),
    "SwingOne": (0.74, 0.6, [
        pa("swishes/swishes/swish-1.wav"),
        pa("swishes/swishes/swish-2.wav"),
        pa("swishes/swishes/swish-3.wav"),
        pa("swishes/swishes/swish-4.wav"),
        raw("rpg_sound_pack/RPG Sound Pack/battle/swing.wav"),
    ]),
    "SwingTwo": (0.78, 0.75, [
        pa("swishes/swishes/swish-9.wav"),
        pa("swishes/swishes/swish-10.wav"),
        pa("swishes/swishes/swish-11.wav"),
        pa("battle_sfx/battle_sound_effects/swish_2.wav"),
        pa("battle_sfx/battle_sound_effects/swish_3.wav"),
    ]),
    "WeaponSwap": (0.78, 0.85, [
        raw("rpg_sound_pack/RPG Sound Pack/battle/sword-unsheathe.wav"),
        raw("rpg_sound_pack/RPG Sound Pack/battle/sword-unsheathe2.wav"),
        raw("rpg_sound_pack/RPG Sound Pack/battle/sword-unsheathe3.wav"),
        raw("kenney_rpg/OGG/drawKnife1.ogg"),
    ]),

    # Flesh / blunt / impact hits (de-duplicated from hits_punches with rubberduck_break75 & metal_wood)
    "Hit": (0.84, 0.75, [
        raw("hits_punches/hits/hit01.mp3.flac"),
        raw("hits_punches/hits/hit02.mp3.flac"),
        raw("hits_punches/hits/hit03.mp3.flac"),
        pa("rubberduck_break75/bfh1_hit_01.ogg"),
        pa("rubberduck_break75/bfh1_hit_02.ogg"),
    ]),
    "BluntFlesh": (0.86, 0.75, [
        raw("hits_punches/hits/hit05.mp3.flac"),
        raw("hits_punches/hits/hit06.mp3.flac"),
        raw("hits_punches/hits/hit07.mp3.flac"),
        pa("rubberduck_break75/bfh1_hit_05.ogg"),
    ]),
    "Block": (0.82, 0.75, [
        pa("rubberduck_metal_wood/wood_hit_01.ogg"),
        pa("rubberduck_metal_wood/wood_hit_02.ogg"),
        pa("rubberduck_metal_wood/wood_hit_03.ogg"),
        pa("rubberduck_metal_wood/wood_hit_04.ogg"),
    ]),
    "BashThud": (0.88, 0.85, [
        pa("rubberduck_metal_wood/wood_slam_01.ogg"),
        pa("rubberduck_metal_wood/wood_slam_02.ogg"),
        raw("hits_punches/hits/hit25.mp3.flac"),
        raw("hits_punches/hits/hit26.mp3.flac"),
    ]),
    "Impact": (0.88, 0.95, [
        pa("rubberduck_break75/bfh1_hit_09.ogg"),
        pa("rubberduck_break75/bfh1_hit_10.ogg"),
        raw("hits_punches/hits/hit30.mp3.flac"),
        raw("hits_punches/hits/hit31.mp3.flac"),
    ]),
    "LanceImpact": (0.88, 1.0, [
        pa("rubberduck_metal_wood/wood_slam_03.ogg"),
        pa("rubberduck_metal_wood/wood_slam_04.ogg"),
        raw("hits_punches/hits/hit33.mp3.flac"),
        raw("hits_punches/hits/hit34.mp3.flac"),
    ]),
    "ShieldSplinter": (0.86, 1.0, [
        pa("rubberduck_metal_wood/wood_breaking_01.ogg"),
        pa("rubberduck_metal_wood/wood_breaking_02.ogg"),
        pa("rubberduck_metal_wood/wood_cracking_01.ogg"),
        pa("rubberduck_metal_wood/wood_cracking_02.ogg"),
    ]),
    "Ram": (0.90, 1.25, [
        pa("rubberduck_metal_wood/wood_slam_01.ogg"),
        pa("rubberduck_metal_wood/wood_slam_02.ogg"),
        pa("rubberduck_metal_wood/wood_slam_03.ogg"),
        pa("rubberduck_metal_wood/wood_slam_04.ogg"),
    ]),
    "Crash": (0.88, 1.4, [
        pa("rubberduck_break75/bfh1_breaking_01.ogg"),
        pa("rubberduck_break75/bfh1_breaking_02.ogg"),
        pa("rubberduck_break75/bfh1_breaking_03.ogg"),
        pa("rubberduck_break75/bfh1_wood_breaking_01.ogg"),
    ]),
    "WallFall": (0.90, 1.8, [
        pa("rubberduck_break75/bfh1_rock_breaking_01.ogg"),
        pa("rubberduck_break75/bfh1_rock_breaking_02.ogg"),
        pa("rubberduck_break75/bfh1_rock_breaking_03.ogg"),
        pa("rubberduck_break75/bfh1_rock_falling_01.ogg"),
    ]),
    "ArrowFlesh": (0.80, 0.55, [
        raw("hits_punches/hits/hit12.mp3.flac"),
        raw("hits_punches/hits/hit13.mp3.flac"),
        raw("hits_punches/hits/hit14.mp3.flac"),
    ]),
    "ArrowShield": (0.82, 0.65, [
        pa("rubberduck_metal_wood/wood_hit_05.ogg"),
        pa("rubberduck_metal_wood/wood_hit_06.ogg"),
        pa("rubberduck_metal_wood/wood_hit_07.ogg"),
        raw("rpg_sound_pack/RPG Sound Pack/inventory/wood-small.wav"),
    ]),
    "ArrowPlate": (0.82, 0.65, [
        pa("rubberduck_metal_wood/metal_hit_01.ogg"),
        pa("rubberduck_metal_wood/metal_hit_02.ogg"),
        pa("rubberduck_break75/bfh1_metal_hit_01.ogg"),
        raw("rpg_sound_pack/RPG Sound Pack/inventory/metal-small1.wav"),
    ]),
    "ArrowHit": (0.80, 0.6, [
        pa("rubberduck_metal_wood/wood_hit_08.ogg"),
        pa("rubberduck_metal_wood/wood_hit_09.ogg"),
        pa("rubberduck_100_2/sfx100v2_wood_hit_01.ogg"),
        pa("rubberduck_100_2/sfx100v2_wood_hit_02.ogg"),
    ]),

    # Ranged releases
    "SlingCrack": (0.80, 0.5, [
        pa("swishes/swishes/swish-5.wav"),
        pa("swishes/swishes/swish-6.wav"),
        pa("swishes/swishes/swish-7.wav"),
    ]),
    "JavelinCast": (0.78, 0.65, [
        pa("swishes/swishes/swish-8.wav"),
        pa("swishes/swishes/swish-12.wav"),
        pa("swishes/swishes/swish-13.wav"),
        pa("battle_sfx/battle_sound_effects/swish_4.wav"),
    ]),
    "Throw": (0.76, 0.6, [
        pa("swishes/swishes/swish-4.wav"),
        pa("swishes/swishes/swish-6.wav"),
        pa("battle_sfx/battle_sound_effects/swish_2.wav"),
    ]),
    "CrossbowSpan": (0.76, 0.85, [
        pa("rubberduck_metal_wood/wood_squeak_01.ogg"),
        pa("rubberduck_metal_wood/wood_squeak_02.ogg"),
        pa("rubberduck_rpg80/lock_01.ogg"),
    ]),
    "RamSwing": (0.78, 1.0, [
        pa("rubberduck_rpg80/chain_01.ogg"),
        pa("rubberduck_rpg80/chain_02.ogg"),
        pa("rubberduck_rpg80/chain_03.ogg"),
    ]),
    "LadderHook": (0.82, 0.8, [
        pa("rubberduck_metal_wood/metal_hit_03.ogg"),
        pa("rubberduck_metal_wood/metal_hit_04.ogg"),
        pa("rubberduck_100_2/sfx100v2_metal_hit_01.ogg"),
    ]),
    "EngineWinch": (0.80, 1.1, [
        raw("kenney_rpg/OGG/creak1.ogg"),
        raw("kenney_rpg/OGG/creak2.ogg"),
        raw("kenney_rpg/OGG/creak3.ogg"),
    ]),
    "EngineRelease": (0.86, 1.0, [
        pa("rubberduck_metal_wood/wood_slam_02.ogg"),
        pa("rubberduck_metal_wood/wood_breaking_01.ogg"),
        pa("rubberduck_100_2/sfx100v2_wood_01.ogg"),
    ]),

    # Ground, Water, World, UI, Armoury
    "Splash": (0.80, 0.9, [
        pa("rubberduck_water40/splash_01.ogg"),
        pa("rubberduck_water40/splash_02.ogg"),
        pa("rubberduck_water40/splash_03.ogg"),
        pa("rubberduck_water40/splash_04.ogg"),
    ]),
    "Squelch": (0.76, 0.65, [
        pa("rubberduck_water40/slime_01.ogg"),
        pa("rubberduck_water40/slime_02.ogg"),
        pa("rubberduck_water40/slime_03.ogg"),
        pa("rubberduck_water40/slime_04.ogg"),
    ]),
    "Hollow": (0.76, 0.6, [
        pa("rubberduck_metal_wood/wood_hit_07.ogg"),
        pa("rubberduck_metal_wood/wood_hit_08.ogg"),
        pa("rubberduck_metal_wood/wood_hit_09.ogg"),
    ]),
    "Click": (0.58, 0.16, [
        raw("kenney_rpg/OGG/metalClick.ogg"),
        raw("rpg_sound_pack/RPG Sound Pack/interface/interface1.wav"),
    ]),
    "Hover": (0.28, 0.10, [
        raw("kenney_rpg/OGG/cloth1.ogg"),
        raw("kenney_rpg/OGG/cloth2.ogg"),
    ]),
    "Page": (0.58, 0.38, [
        raw("kenney_rpg/OGG/bookFlip1.ogg"),
        raw("kenney_rpg/OGG/bookFlip2.ogg"),
        raw("kenney_rpg/OGG/bookFlip3.ogg"),
    ]),
    "ScrollUnroll": (0.62, 0.48, [
        raw("kenney_rpg/OGG/bookOpen.ogg"),
        raw("kenney_rpg/OGG/bookFlip2.ogg"),
        raw("kenney_rpg/OGG/cloth3.ogg"),
    ]),
    "Coin": (0.78, 0.75, [
        raw("rpg_sound_pack/RPG Sound Pack/inventory/coin.wav"),
        raw("rpg_sound_pack/RPG Sound Pack/inventory/coin2.wav"),
        pa("rubberduck_rpg80/item_coins_01.ogg"),
        pa("rubberduck_rpg80/item_coins_02.ogg"),
    ]),
    "EquipBlade": (0.82, 0.85, [
        raw("rpg_sound_pack/RPG Sound Pack/battle/sword-unsheathe4.wav"),
        raw("rpg_sound_pack/RPG Sound Pack/battle/sword-unsheathe5.wav"),
        raw("kenney_rpg/OGG/drawKnife2.ogg"),
        raw("kenney_rpg/OGG/drawKnife3.ogg"),
    ]),
    "EquipArmor": (0.82, 0.95, [
        raw("rpg_sound_pack/RPG Sound Pack/inventory/chainmail1.wav"),
        raw("rpg_sound_pack/RPG Sound Pack/inventory/chainmail2.wav"),
        pa("rubberduck_rpg80/chain_01.ogg"),
        raw("rpg_sound_pack/RPG Sound Pack/inventory/armor-light.wav"),
    ]),
    "HorseTack": (0.78, 0.85, [
        raw("kenney_rpg/OGG/beltHandle1.ogg"),
        raw("kenney_rpg/OGG/beltHandle2.ogg"),
        raw("kenney_rpg/OGG/handleSmallLeather.ogg"),
        raw("kenney_rpg/OGG/dropLeather.ogg"),
    ]),
    "AnvilRing": (0.84, 1.35, [
        pa("rubberduck_metal_wood/hammer_01.ogg"),
        pa("rubberduck_metal_wood/hammer_02.ogg"),
        pa("rubberduck_metal_wood/hammer_03.ogg"),
        raw("rpg_sound_pack/RPG Sound Pack/inventory/metal-ringing.wav"),
    ]),
    "WaxSeal": (0.68, 0.45, [
        raw("kenney_rpg/OGG/bookPlace1.ogg"),
        raw("kenney_rpg/OGG/bookPlace2.ogg"),
        raw("kenney_rpg/OGG/dropLeather.ogg"),
    ]),
    "GravelStep": (0.66, 0.42, [
        raw("kenney_rpg/OGG/footstep00.ogg"),
        raw("kenney_rpg/OGG/footstep01.ogg"),
        raw("kenney_rpg/OGG/footstep02.ogg"),
        raw("kenney_rpg/OGG/footstep03.ogg"),
    ]),
    "SnowCrunch": (0.64, 0.42, [
        raw("kenney_rpg/OGG/footstep05.ogg"),
        raw("kenney_rpg/OGG/footstep06.ogg"),
        raw("kenney_rpg/OGG/footstep07.ogg"),
        raw("kenney_rpg/OGG/footstep08.ogg"),
    ]),
    "Rustle": (0.64, 0.65, [
        raw("kenney_rpg/OGG/cloth3.ogg"),
        raw("kenney_rpg/OGG/cloth4.ogg"),
        raw("rpg_sound_pack/RPG Sound Pack/inventory/cloth-heavy.wav"),
    ]),

    # Creatures, Beasts, Undead & Magic
    "TrollRoar": (0.88, 1.7, [
        pa("rubberduck_creature80/troll_01.ogg"),
        pa("rubberduck_creature80/troll_02.ogg"),
        pa("rubberduck_creature80/troll_03.ogg"),
        raw("rpg_sound_pack/RPG Sound Pack/NPC/giant/giant1.wav"),
    ]),
    "BearRoar": (0.88, 1.5, [
        pa("rubberduck_creature80/roar_01.ogg"),
        pa("rubberduck_creature80/roar_02.ogg"),
        pa("rubberduck_creature80/roar_03.ogg"),
        pa("rubberduck_rpg80/creature_roar_01.ogg"),
    ]),
    "WolfSnarl": (0.84, 1.1, [
        pa("wolf_snarl/dog/dog-snarl.flac"),
        pa("wolf_snarl/dog/dog-growl.flac"),
        pa("wolf_snarl/dog/dog-grumble.flac"),
        pa("rubberduck_creature80/barking_01.ogg"),
    ]),
    "WolfHowl": (0.84, 2.0, [
        pa("rubberduck_creature80/howl.ogg"),
    ]),
    "SpiderChitter": (0.80, 0.85, [
        pa("rubberduck_creature80/bug_01.ogg"),
        pa("rubberduck_creature80/bug_02.ogg"),
        pa("rubberduck_creature80/bug_03.ogg"),
        raw("rpg_sound_pack/RPG Sound Pack/NPC/beetle/bite-small.wav"),
    ]),
    "WebSpit": (0.80, 0.7, [
        pa("rubberduck_creature80/spit_01.ogg"),
        pa("rubberduck_creature80/spit_02.ogg"),
        pa("rubberduck_creature80/spit_03.ogg"),
    ]),
    "GoblinShriek": (0.80, 0.95, [
        pa("rubberduck_rpg80/creature_hurt_01.ogg"),
        pa("rubberduck_rpg80/creature_hurt_02.ogg"),
        pa("rubberduck_creature80/hurt_01.ogg"),
        pa("rubberduck_creature80/hurt_02.ogg"),
    ]),
    "WyvernScreech": (0.86, 1.4, [
        pa("rubberduck_creature80/scream_01.ogg"),
        pa("rubberduck_creature80/scream_02.ogg"),
        pa("rubberduck_rpg80/creature_roar_02.ogg"),
    ]),
    "WyvernFlap": (0.80, 0.85, [
        pa("rubberduck_100_2/sfx100v2_air_01.ogg"),
        pa("rubberduck_100_2/sfx100v2_air_02.ogg"),
        pa("rubberduck_100_2/sfx100v2_air_03.ogg"),
    ]),
    "BoneHit": (0.84, 0.75, [
        pa("bone_crack/Deep Break 1.wav"),
        pa("bone_crack/Deep Break 2.wav"),
        pa("bone_crack/Deep Break 3.wav"),
        pa("bone_crack/Deep Break 4.wav"),
    ]),
    "BoneCollapse": (0.84, 1.6, [
        pa("skeleton/skeleton1sfx_0.wav"),
        pa("skeleton/skeleton2sfx_0.wav"),
        pa("bone_crack/Deep Break 9.wav"),
    ]),
    "Spell": (0.82, 1.4, [
        pa("rubberduck_rpg80/spell_01.ogg"),
        pa("rubberduck_rpg80/spell_02.ogg"),
        pa("rubberduck_rpg80/spell_fire_01.ogg"),
    ]),
    "Flame": (0.84, 1.5, [
        pa("rubberduck_rpg80/spell_fire_01.ogg"),
        pa("rubberduck_rpg80/spell_fire_02.ogg"),
        pa("rubberduck_rpg80/spell_fire_03.ogg"),
        pa("rubberduck_rpg80/spell_fire_04.ogg"),
    ]),
    "CastHex": (0.82, 1.4, [
        pa("rubberduck_creature80/weird_01.ogg"),
        pa("rubberduck_creature80/weird_02.ogg"),
        pa("rubberduck_creature80/weird_03.ogg"),
    ]),
    "CastNecro": (0.84, 1.6, [
        pa("rubberduck_creature80/monster_01.ogg"),
        pa("rubberduck_creature80/monster_02.ogg"),
        pa("rubberduck_creature80/monster_03.ogg"),
    ]),
    "WardShatter": (0.84, 1.1, [
        pa("rubberduck_break75/bfh1_glass_breaking_01.ogg"),
        pa("rubberduck_break75/bfh1_glass_breaking_02.ogg"),
        pa("rubberduck_break75/bfh1_glass_breaking_03.ogg"),
    ]),
}


def build_medieval_steel_and_wood() -> None:
    """Slice real 192 kHz medieval steel-on-steel, mace-on-blade, and blade-on-haft hits."""
    # Clash: Axe/Sword Blade on Blade + Sabre Blade on Blade
    clash_clips: list[np.ndarray] = []
    for rel in [
        "medieval_impacts/Axe Norse Sword Blade on Blade.wav",
        "medieval_impacts/Sabre Norse Sword Blade on Blade.wav",
        "medieval_impacts/Norse Sword Katana Blade on Blade.wav",
    ]:
        x = load_if(pa(rel))
        if x is not None:
            clash_clips.extend(split_segments(x, min_sil=0.14, min_dur=0.08, max_dur=0.9)[:2])
    if clash_clips:
        write_cue_variants("Clash", clash_clips[:6], peak=0.84, max_sec=1.0)
        print(f"  Clash: {min(6, len(clash_clips))} real 192kHz steel hits")

    # ParrySteel: crisp dagger/sword/hilt rings
    parry_clips: list[np.ndarray] = []
    for rel in [
        "medieval_impacts/Dagger Norse Sword Blade on Blade.wav",
        "medieval_impacts/Axe Sabre Blade on Hilt.wav",
        "medieval_impacts/Sabre Katana Hilt on Blade.wav",
    ]:
        x = load_if(pa(rel))
        if x is not None:
            parry_clips.extend(split_segments(x, min_sil=0.14, min_dur=0.08, max_dur=1.1)[:2])
    if parry_clips:
        write_cue_variants("ParrySteel", parry_clips[:6], peak=0.86, max_sec=1.1)
        print(f"  ParrySteel: {min(6, len(parry_clips))} real steel parry rings")

    # BlockMetal: heavy blade-on-blade + metal hit
    bm_clips: list[np.ndarray] = []
    x = load_if(pa("medieval_impacts/Axe Katana Blade on Blade.wav"))
    if x is not None:
        bm_clips.extend(split_segments(x, min_sil=0.14, min_dur=0.08, max_dur=0.9)[:3])
    for rel in ["rubberduck_metal_wood/metal_hit_01.ogg", "rubberduck_metal_wood/metal_hit_05.ogg"]:
        c = load_if(pa(rel))
        if c is not None:
            bm_clips.append(c)
    if bm_clips:
        write_cue_variants("BlockMetal", bm_clips[:5], peak=0.85, max_sec=0.95)
        print(f"  BlockMetal: {min(5, len(bm_clips))} real metal blocks")

    # BluntPlate: real Mace on Blade layered with heavy damped impact (replaces metalPot1/2!)
    bp_clips: list[np.ndarray] = []
    mace = load_if(pa("medieval_impacts/Mace Norse Sword Blade.wav"))
    thuds = [load_if(raw(f"hits_punches/hits/hit{n}.mp3.flac")) for n in (10, 11, 25, 26)]
    thuds = [t for t in thuds if t is not None]
    if mace is not None and thuds:
        hits = split_segments(mace, min_sil=0.14, min_dur=0.08, max_dur=0.9)[:4]
        for idx, h in enumerate(hits):
            th = lowpass(thuds[idx % len(thuds)], 420.0)
            bp_clips.append(layer([(h, 0.0, 0.78), (th, 0.0, 0.85)], peak=0.88, max_sec=0.9))
    if bp_clips:
        write_cue_variants("BluntPlate", bp_clips, peak=0.88, max_sec=0.9)
        print(f"  BluntPlate: {len(bp_clips)} layered mace-on-steel blows")

    # BlockWood: real blade-on-haft + wood_hit (replaces doorClose_1!)
    bw_clips: list[np.ndarray] = []
    for rel in ["medieval_impacts/Axe Spear Blade on haft.wav", "medieval_impacts/Mace Spear Haft.wav"]:
        x = load_if(pa(rel))
        if x is not None:
            bw_clips.extend(split_segments(x, min_sil=0.14, min_dur=0.08, max_dur=0.8)[:2])
    for rel in ["rubberduck_metal_wood/wood_hit_01.ogg", "rubberduck_metal_wood/wood_hit_02.ogg"]:
        c = load_if(pa(rel))
        if c is not None:
            bw_clips.append(c)
    if bw_clips:
        write_cue_variants("BlockWood", bw_clips[:6], peak=0.84, max_sec=0.8)
        print(f"  BlockWood: {min(6, len(bw_clips))} real wood/haft blocks")


def build_human_vocals_and_crowds() -> None:
    """Replace robotic Synth.Voices cues (Death, Shout, Cheer, RecruitCheer) with real human recordings."""
    # Death: real male death/pain grunts + hurt_01..06
    death_clips: list[np.ndarray] = []
    grunts = load_if(pa("male_grunts/death pain grunts.wav"))
    if grunts is not None:
        segs = split_segments(grunts, min_sil=0.18, min_dur=0.15, max_dur=1.4, thresh_db=-30.0)
        # Pick 4 varied segments across the recording
        for i in (0, 2, 5, 8):
            if i < len(segs):
                death_clips.append(segs[i])
    for n in (1, 3, 5):
        h = load_if(pa(f"hurt_sfx/hurt_0{n}.mp3"))
        if h is not None:
            death_clips.append(h)
    if death_clips:
        write_cue_variants("Death", death_clips[:7], peak=0.82, max_sec=1.3)
        print(f"  Death: {min(7, len(death_clips))} real human grunts/cries")

    # Shout: bursts of real crowd shouting + battle grunt
    crowd = load_if(pa("crowd_amb/crowd_shouting.ogg"))
    shout_clips: list[np.ndarray] = []
    if crowd is not None:
        for st in (1.0, 7.5, 14.0, 20.5):
            if st + 1.2 < len(crowd) / SR:
                shout_clips.append(slice_window(crowd, st, 1.15, fade_in=0.06, fade_out=0.22))
    if shout_clips:
        write_cue_variants("Shout", shout_clips, peak=0.84, max_sec=1.25)
        print(f"  Shout: {len(shout_clips)} real crowd shout bursts")

    # Cheer & RecruitCheer: crowd cheer + applause swells
    appl = load_if(pa("applause_cheer/applause-clapping-church-crowd-immersive.wav"))
    cheer_clips: list[np.ndarray] = []
    if crowd is not None and appl is not None:
        for i, st in enumerate((2.0, 9.0, 16.0)):
            c_seg = slice_window(crowd, st, 2.2, fade_in=0.15, fade_out=0.45)
            a_seg = slice_window(appl, 3.0 + i * 6.0, 2.2, fade_in=0.15, fade_out=0.45)
            cheer_clips.append(layer([(c_seg, 0.0, 0.82), (a_seg, 0.0, 0.48)], peak=0.84, max_sec=2.3))
    if cheer_clips:
        write_cue_variants("Cheer", cheer_clips, peak=0.84, max_sec=2.3)
        print(f"  Cheer: {len(cheer_clips)} real crowd cheers")

    # RecruitCheer: grounded troop muster (kit/chainmail + leather + crisp boot step, no stadium crowd)
    chains = [load_if(raw(f"rpg_sound_pack/RPG Sound Pack/inventory/chainmail{i}.wav")) for i in (1, 2)]
    leathers = [load_if(raw(f"kenney_rpg/OGG/{fn}")) for fn in ("beltHandle1.ogg", "handleSmallLeather.ogg", "dropLeather.ogg")]
    steps = [load_if(raw(f"kenney_rpg/OGG/footstep0{i}.ogg")) for i in (0, 1, 2)]
    chains = [c for c in chains if c is not None]
    leathers = [l for l in leathers if l is not None]
    steps = [s for s in steps if s is not None]
    if chains and leathers and steps:
        rec_clips = [
            layer([(leathers[i % len(leathers)], 0.0, 0.75), (chains[i % len(chains)], 0.04, 0.62), (steps[i % len(steps)], 0.14, 0.68)], peak=0.72, max_sec=0.65)
            for i in range(3)
        ]
        write_cue_variants("RecruitCheer", rec_clips, peak=0.72, max_sec=0.65)
        print(f"  RecruitCheer: {len(rec_clips)} grounded kit+muster cues")


def build_layered_combat_and_fx() -> None:
    """Build multi-layered CC0 cues for bows, crossbows, volleys, kills, firepots, thunder, troll sweep, feast."""
    # Bow & LongbowLoose: real Bow.wav layered with crisp arrow swishes
    bow = load_if(pa("battle_sfx/battle_sound_effects/Bow.wav"))
    swishes = [load_if(pa(f"swishes/swishes/swish-{i}.wav")) for i in range(1, 14)]
    swishes = [s for s in swishes if s is not None]
    if bow is not None and swishes:
        bow_clips = []
        for idx, ratio in enumerate((0.95, 1.0, 1.06, 0.90)):
            b = pitch_shift_simple(bow, ratio)
            sw = swishes[idx % len(swishes)]
            bow_clips.append(layer([(b, 0.0, 0.92), (sw, 0.02, 0.45)], peak=0.82, max_sec=0.75))
        write_cue_variants("Bow", bow_clips, peak=0.82, max_sec=0.75)
        write_cue_variants("LongbowLoose", bow_clips, peak=0.84, max_sec=0.75)
        print(f"  Bow & LongbowLoose: {len(bow_clips)} real bow+swish layers")

    # CrossbowSnap: mechanical latch + sharp wood knock + fast bolt swish
    latch = load_if(pa("rubberduck_metal_wood/lock_open_01.ogg"))
    wh = load_if(pa("rubberduck_metal_wood/wood_hit_01.ogg"))
    if latch is not None and wh is not None and swishes:
        xb_clips = []
        for idx, ratio in enumerate((0.96, 1.0, 1.05, 1.10)):
            xb_clips.append(layer([
                (pitch_shift_simple(latch, ratio), 0.0, 0.85),
                (pitch_shift_simple(wh, ratio * 1.1), 0.005, 0.72),
                (swishes[(idx + 4) % len(swishes)], 0.015, 0.45),
            ], peak=0.84, max_sec=0.55))
        write_cue_variants("CrossbowSnap", xb_clips, peak=0.84, max_sec=0.55)
        print(f"  CrossbowSnap: {len(xb_clips)} mechanical bolt snaps")

    # Volley: staggered cluster of 9 real arrow swishes passing overhead
    if len(swishes) >= 6:
        rng = np.random.default_rng(101)
        vol_clips = []
        for _ in range(3):
            parts = []
            for k in range(9):
                sw = pitch_shift_simple(swishes[int(rng.integers(0, len(swishes)))], float(rng.uniform(0.85, 1.25)))
                parts.append((sw, float(rng.uniform(0.0, 0.65)), float(rng.uniform(0.35, 0.85))))
            vol_clips.append(layer(parts, peak=0.80, max_sec=1.6))
        write_cue_variants("Volley", vol_clips, peak=0.80, max_sec=1.6)
        print(f"  Volley: {len(vol_clips)} real arrow volley clusters")

    # KillCleave: visceral real bone break + heavy blade slash + deep thud (replaces synth KillCleave!)
    bones = [load_if(pa(f"bone_crack/Deep Break {i}.wav")) for i in range(1, 5)]
    bones = [b for b in bones if b is not None]
    slashes = [load_if(raw(f"swords/sword - StarNinjas/sword.{i}.ogg")) for i in (4, 5, 6)]
    slashes = [s for s in slashes if s is not None]
    thuds = [load_if(raw(f"hits_punches/hits/hit{i}.mp3.flac")) for i in (25, 26, 30, 31)]
    thuds = [t for t in thuds if t is not None]
    if bones and slashes and thuds:
        kc_clips = []
        for i in range(4):
            kc_clips.append(layer([
                (slashes[i % len(slashes)], 0.0, 0.72),
                (bones[i % len(bones)], 0.015, 0.95),
                (lowpass(thuds[i % len(thuds)], 320.0), 0.0, 0.82),
            ], peak=0.88, max_sec=0.85))
        write_cue_variants("KillCleave", kc_clips, peak=0.88, max_sec=0.85)
        print(f"  KillCleave: {len(kc_clips)} layered bone+steel+thud cleaves")

    # LanceShatter: heavy lance impact + splintering wood break
    wbreaks = [load_if(pa(f"rubberduck_break75/bfh1_wood_breaking_0{i}.ogg")) for i in range(1, 5)]
    wbreaks = [w for w in wbreaks if w is not None]
    if wbreaks and thuds:
        ls_clips = []
        for i, wb in enumerate(wbreaks):
            ls_clips.append(layer([(thuds[i % len(thuds)], 0.0, 0.85), (wb, 0.02, 0.92)], peak=0.88, max_sec=1.1))
        write_cue_variants("LanceShatter", ls_clips, peak=0.88, max_sec=1.1)
        print(f"  LanceShatter: {len(ls_clips)} layered impact+splinter")

    # FirePotShatter: glass shatter + fire burst
    glasses = [load_if(pa(f"rubberduck_break75/bfh1_glass_breaking_0{i}.ogg")) for i in range(4, 7)]
    fires = [load_if(pa(f"rubberduck_rpg80/spell_fire_0{i}.ogg")) for i in range(5, 8)]
    glasses = [g for g in glasses if g is not None]
    fires = [f for f in fires if f is not None]
    if glasses and fires:
        fp_clips = [layer([(glasses[i % len(glasses)], 0.0, 0.85), (fires[i % len(fires)], 0.03, 0.88)], peak=0.86, max_sec=1.3) for i in range(3)]
        write_cue_variants("FirePotShatter", fp_clips, peak=0.86, max_sec=1.3)
        print(f"  FirePotShatter: {len(fp_clips)} glass+fire bursts")

    # Thunder: real thunder claps
    th_clips: list[np.ndarray] = []
    t1 = load_if(pa("rubberduck_100_2/sfx100v2_thunder_01.ogg"))
    if t1 is not None:
        th_clips.append(t1)
    t_long = load_if(pa("thunder/rain-thunder.ogg"))
    if t_long is not None:
        for st in (2.0, 18.0):
            if st + 2.6 < len(t_long) / SR:
                th_clips.append(slice_window(t_long, st, 2.5, fade_in=0.05, fade_out=0.5))
    if th_clips:
        write_cue_variants("Thunder", th_clips, peak=0.88, max_sec=2.6)
        print(f"  Thunder: {len(th_clips)} real thunder claps")

    # TrollSweep: pitched-down heavy swish + troll grunt
    trolls = [load_if(pa(f"rubberduck_creature80/troll_0{i}.ogg")) for i in range(1, 4)]
    trolls = [t for t in trolls if t is not None]
    if trolls and swishes:
        ts_clips = [
            layer([(pitch_shift_simple(swishes[-(i + 1)], 0.65), 0.0, 0.85), (trolls[i], 0.04, 0.65)], peak=0.86, max_sec=1.1)
            for i in range(len(trolls))
        ]
        write_cue_variants("TrollSweep", ts_clips, peak=0.86, max_sec=1.1)
        print(f"  TrollSweep: {len(ts_clips)} heavy sweeps")

    # RaiseDead: skeleton rattle + eerie monster groan
    sk1 = load_if(pa("skeleton/skeleton1sfx_0.wav"))
    m4 = load_if(pa("rubberduck_creature80/monster_04.ogg"))
    m5 = load_if(pa("rubberduck_creature80/monster_05.ogg"))
    if sk1 is not None and m4 is not None and m5 is not None:
        rd = [
            layer([(m4, 0.0, 0.85), (sk1, 0.15, 0.72)], peak=0.84, max_sec=1.8),
            layer([(m5, 0.0, 0.85), (slice_window(sk1, 0.4, 1.2), 0.12, 0.72)], peak=0.84, max_sec=1.8),
        ]
        write_cue_variants("RaiseDead", rd, peak=0.84, max_sec=1.8)
        print(f"  RaiseDead: {len(rd)} undead rise layers")

    # FeastToast: glass clink + warm crowd burst
    gl = [load_if(pa(f"rubberduck_100_2/sfx100v2_glass_0{i}.ogg")) for i in range(1, 4)]
    gl = [g for g in gl if g is not None]
    crowd = load_if(pa("crowd_amb/crowd_shouting.ogg"))
    if gl and crowd is not None:
        ft = [layer([(g, 0.0, 0.85), (slice_window(crowd, 2.0 + i * 4.0, 1.0, fade_in=0.08, fade_out=0.25), 0.08, 0.55)], peak=0.82, max_sec=1.3) for i, g in enumerate(gl)]
        write_cue_variants("FeastToast", ft, peak=0.82, max_sec=1.3)
        print(f"  FeastToast: {len(ft)} glass+cheer toasts")


def build_sfz_orchestral_cues() -> None:
    """Render authentic CC0 VSCO 2 CE war horns, rite drums, aura/magic swells, and boss/champion stings."""
    if not os.path.isdir(VSCO_DIR):
        return
    cache: dict[str, SfzInstrument] = {}
    fhorn = os.path.join(VSCO_DIR, "FHornSus.sfz")
    tuba = os.path.join(VSCO_DIR, "TubaSus.sfz")
    timp = os.path.join(VSCO_DIR, "Timpani.sfz")
    harp = os.path.join(VSCO_DIR, "Harp.sfz")
    cello = os.path.join(VSCO_DIR, "CelloEnsSusVib.sfz")
    cbass = os.path.join(VSCO_DIR, "ContrabassSusNV.sfz")

    def render_mono(tracks: list[TrackSpec], beats: float, bpm: float = 90.0, decay: float = 1.6, seed: int = 301) -> np.ndarray:
        stems = render_piece(tracks, total_beats=beats, base_bpm=bpm, loop=False, reverb_decay=decay, instrument_cache=cache, seed=seed)
        return 0.5 * (stems[0][:, 0] + stems[0][:, 1])

    # War horns + Rout horn
    calls = {
        "Horn": ([NoteEvent(0.0, 50, 1.4, 0.88), NoteEvent(0.0, 38, 1.4, 0.72)], 2.2),
        "HornCharge": ([NoteEvent(0.0, 50, 0.45, 0.86), NoteEvent(0.5, 57, 0.45, 0.90), NoteEvent(1.0, 62, 1.1, 0.95)], 2.6),
        "HornHold": ([NoteEvent(0.0, 57, 0.7, 0.86), NoteEvent(0.75, 50, 1.2, 0.88)], 2.4),
        "HornRetreat": ([NoteEvent(0.0, 62, 0.5, 0.86), NoteEvent(0.55, 57, 0.5, 0.82), NoteEvent(1.1, 50, 1.0, 0.80)], 2.6),
        "Rout": ([NoteEvent(0.0, 53, 0.7, 0.85), NoteEvent(0.75, 50, 0.7, 0.82), NoteEvent(1.45, 45, 1.2, 0.78)], 3.0),
    }
    for cue, (notes, beats) in calls.items():
        tracks = [
            TrackSpec("Horn", fhorn, pan=0.0, gain=0.85, reverb_send=0.35, humanize_ms=0, notes=[n for n in notes if n.midi >= 45]),
            TrackSpec("Low", tuba, pan=0.0, gain=0.60, reverb_send=0.38, humanize_ms=0, notes=[n for n in notes if n.midi < 45] or [NoteEvent(0.0, 38, beats * 0.6, 0.55)]),
        ]
        write_cue_variants(cue, [render_mono(tracks, beats, bpm=90.0, decay=1.6, seed=301)], peak=0.86, max_sec=2.8, quality=5.0)
        print(f"  horn {cue}_0.ogg")

    # RiteDrum
    drum_tracks = [TrackSpec("Timp", timp, pan=0.0, gain=0.95, reverb_send=0.35, humanize_ms=0,
                             notes=[NoteEvent(0.0, 38, 1.2, 0.92), NoteEvent(0.6, 38, 1.2, 0.78)])]
    write_cue_variants("RiteDrum", [render_mono(drum_tracks, 2.0, bpm=100.0, decay=1.5, seed=302)], peak=0.86, max_sec=2.0, quality=5.0)

    # Organic orchestral magic/aura cues (Holy, Aura, AuraIgnite, AuraBreakthrough, CastGaldr, Gather)
    if os.path.isfile(harp) and os.path.isfile(cello):
        holy = render_mono([
            TrackSpec("Cello", cello, pan=0.0, gain=0.75, reverb_send=0.45, humanize_ms=0, notes=[NoteEvent(0.0, 50, 1.6, 0.80), NoteEvent(0.0, 57, 1.6, 0.75)]),
            TrackSpec("Harp", harp, pan=0.0, gain=0.85, reverb_send=0.50, humanize_ms=0, notes=[NoteEvent(0.0, 62, 1.4, 0.75), NoteEvent(0.12, 69, 1.4, 0.80), NoteEvent(0.24, 74, 1.4, 0.82)]),
        ], 2.2, bpm=90.0, decay=2.0, seed=303)
        write_cue_variants("Holy", [holy], peak=0.84, max_sec=2.2)

        galdr = render_mono([
            TrackSpec("Harp", harp, pan=0.0, gain=0.85, reverb_send=0.50, humanize_ms=0, notes=[NoteEvent(0.0, 57, 1.0, 0.75), NoteEvent(0.15, 64, 1.0, 0.78), NoteEvent(0.30, 69, 1.2, 0.80)]),
            TrackSpec("Horn", fhorn, pan=0.0, gain=0.55, reverb_send=0.45, humanize_ms=0, notes=[NoteEvent(0.0, 50, 1.5, 0.65)]),
        ], 2.0, bpm=100.0, decay=1.8, seed=304)
        write_cue_variants("CastGaldr", [galdr], peak=0.84, max_sec=2.0)

        aura_ig = render_mono([
            TrackSpec("Horn", fhorn, pan=0.0, gain=0.85, reverb_send=0.40, humanize_ms=0, notes=[NoteEvent(0.0, 50, 1.2, 0.85), NoteEvent(0.0, 57, 1.2, 0.80)]),
            TrackSpec("Timp", timp, pan=0.0, gain=0.90, reverb_send=0.35, humanize_ms=0, notes=[NoteEvent(0.0, 38, 1.0, 0.90)]),
        ], 1.8, bpm=100.0, decay=1.6, seed=305)
        write_cue_variants("AuraIgnite", [aura_ig], peak=0.86, max_sec=1.8)
        write_cue_variants("Aura", [aura_ig], peak=0.82, max_sec=1.6)

        aura_bt = render_mono([
            TrackSpec("Horn", fhorn, pan=0.0, gain=0.90, reverb_send=0.45, humanize_ms=0, notes=[NoteEvent(0.0, 50, 0.5, 0.85), NoteEvent(0.45, 57, 0.5, 0.90), NoteEvent(0.9, 62, 1.4, 0.95)]),
            TrackSpec("Timp", timp, pan=0.0, gain=0.95, reverb_send=0.40, humanize_ms=0, notes=[NoteEvent(0.0, 38, 0.8, 0.88), NoteEvent(0.9, 45, 1.4, 0.95)]),
        ], 2.6, bpm=95.0, decay=2.0, seed=306)
        write_cue_variants("AuraBreakthrough", [aura_bt], peak=0.88, max_sec=2.6)

        gather = render_mono([
            TrackSpec("CB", cbass, pan=0.0, gain=0.85, reverb_send=0.45, humanize_ms=0, notes=[NoteEvent(0.0, 38, 2.2, 0.85)]),
            TrackSpec("Cello", cello, pan=0.0, gain=0.75, reverb_send=0.45, humanize_ms=0, notes=[NoteEvent(0.3, 45, 1.9, 0.82)]),
        ], 2.4, bpm=75.0, decay=1.8, seed=307)
        write_cue_variants("Gather", [gather], peak=0.84, max_sec=2.4)

    # KillBoss & ChampionClash: real medieval metal/bone hit + VSCO timpani/tuba sting
    boss_sting = render_mono([
        TrackSpec("Timp", timp, pan=0.0, gain=0.95, reverb_send=0.40, humanize_ms=0, notes=[NoteEvent(0.0, 38, 1.4, 0.95)]),
        TrackSpec("Tuba", tuba, pan=0.0, gain=0.80, reverb_send=0.42, humanize_ms=0, notes=[NoteEvent(0.0, 38, 1.2, 0.88)]),
    ], 1.8, bpm=90.0, decay=1.8, seed=308)
    b5 = load_if(pa("bone_crack/Deep Break 5.wav"))
    mace = load_if(pa("medieval_impacts/Mace Norse Sword Blade.wav"))
    if b5 is not None and mace is not None:
        m_hits = split_segments(mace, min_sil=0.14, min_dur=0.08, max_dur=0.8)
        if m_hits:
            kb = layer([(m_hits[0], 0.0, 0.78), (b5, 0.02, 0.85), (boss_sting, 0.0, 0.82)], peak=0.88, max_sec=1.6)
            write_cue_variants("KillBoss", [kb], peak=0.88, max_sec=1.6)
            cc = layer([(m_hits[-1], 0.0, 0.90), (boss_sting, 0.0, 0.75)], peak=0.88, max_sec=1.5)
            write_cue_variants("ChampionClash", [cc], peak=0.88, max_sec=1.5)
            print("  KillBoss & ChampionClash: real steel+bone+VSCO brass/timpani")

    # OmenDrone bed from real VSCO Contrabass + Tuba
    if os.path.isfile(cbass):
        drone = render_mono([
            TrackSpec("CB", cbass, pan=0.0, gain=0.80, reverb_send=0.50, humanize_ms=0, notes=[NoteEvent(0.0, 36, 12.0, 0.72), NoteEvent(0.0, 43, 12.0, 0.55)]),
            TrackSpec("Tuba", tuba, pan=0.0, gain=0.50, reverb_send=0.50, humanize_ms=0, notes=[NoteEvent(0.0, 36, 12.0, 0.52)]),
        ], 12.0, bpm=60.0, decay=2.2, seed=309)
        loop = make_seamless_loop(drone[int(1.2 * SR) : int(11.5 * SR)], target_sec=9.0, xfade_sec=1.5, rms_target=0.12)
        save_ogg_mono(loop, os.path.join(BED_OUT, "OmenDrone.ogg"), quality=4.5)
        print(f"  bed OmenDrone.ogg ({len(loop) / SR:.1f}s)")


def build_all_beds() -> None:
    """Build ALL 16 ambient beds from real CC0 field recordings & foley (zero synth beds!)."""
    # 1. Existing 3 real beds (Rain, Wind, Gallop)
    amb_dir = raw("ambience")
    if os.path.isdir(amb_dir):
        files = os.listdir(amb_dir)
        for bed, (prefix, sec, rms) in {
            "Rain": ("amb-rain-loop-1", 12.0, 0.13),
            "Wind": ("mild-wind-background-noise", 14.0, 0.13),
            "Gallop": ("horse-trotting", 8.0, 0.17),
        }.items():
            match = next((f for f in files if f.startswith(prefix)), None)
            if match:
                loop = make_seamless_loop(load_mono(os.path.join(amb_dir, match)), target_sec=sec, xfade_sec=1.0, rms_target=rms)
                save_ogg_mono(loop, os.path.join(BED_OUT, f"{bed}.ogg"), quality=4.5)
                print(f"  bed {bed}.ogg ({len(loop) / SR:.1f}s)")

    # 2. Birds (48 kHz real woodland birds)
    birds = load_if(pa("birds/birds-isaiah658.ogg"))
    if birds is not None:
        loop = make_seamless_loop(birds, target_sec=14.0, xfade_sec=1.2, rms_target=0.11)
        save_ogg_mono(loop, os.path.join(BED_OUT, "Birds.ogg"), quality=4.5)
        print(f"  bed Birds.ogg ({len(loop) / SR:.1f}s)")

    # 3. Crickets (44.1 kHz real crickets)
    crickets = load_if(pa("crickets/crickets-oneloop.mp3"))
    if crickets is not None:
        loop = make_seamless_loop(crickets, target_sec=12.0, xfade_sec=1.0, rms_target=0.10)
        save_ogg_mono(loop, os.path.join(BED_OUT, "Crickets.ogg"), quality=4.5)
        print(f"  bed Crickets.ogg ({len(loop) / SR:.1f}s)")

    # 4. River & Surf (real Vistula river + water loops)
    river = load_if(pa("sea_river/Vistula.mp3"), max_read_sec=20.0)
    if river is not None:
        r_loop = make_seamless_loop(lowpass(river, 3800.0), target_sec=12.0, xfade_sec=1.2, rms_target=0.11)
        save_ogg_mono(r_loop, os.path.join(BED_OUT, "River.ogg"), quality=4.5)
        print(f"  bed River.ogg ({len(r_loop) / SR:.1f}s)")
        # Surf: slower wave-modulated deeper water
        w2 = load_if(pa("rubberduck_water40/loop_water_02.ogg"))
        base_surf = lowpass(river[: int(14 * SR)], 1800.0)
        t = np.arange(len(base_surf), dtype=np.float32) / SR
        swell = 0.55 + 0.45 * np.sin(2.0 * np.pi * t / 6.0)
        surf_mix = base_surf * swell
        if w2 is not None:
            reps = (len(surf_mix) // len(w2)) + 2
            surf_mix = surf_mix + lowpass(np.tile(w2, reps)[: len(surf_mix)], 2200.0) * 0.35
        s_loop = make_seamless_loop(surf_mix, target_sec=12.0, xfade_sec=1.2, rms_target=0.12)
        save_ogg_mono(s_loop, os.path.join(BED_OUT, "Surf.ogg"), quality=4.5)
        print(f"  bed Surf.ogg ({len(s_loop) / SR:.1f}s)")

    # 5. Forest (real wind + gentle birds)
    wind_path = os.path.join(amb_dir, "mild-wind-background-noise.wav")
    wind = load_if(wind_path, max_read_sec=18.0)
    if wind is not None and birds is not None:
        n = min(len(wind), len(birds), int(16 * SR))
        w_f = lowpass(wind[:n], 1600.0)
        w_f /= float(np.sqrt(np.mean(w_f ** 2))) + 1e-6
        b_f = birds[:n] / (float(np.sqrt(np.mean(birds[:n] ** 2))) + 1e-6)
        f_loop = make_seamless_loop(w_f * 0.72 + b_f * 0.42, target_sec=14.0, xfade_sec=1.2, rms_target=0.11)
        save_ogg_mono(f_loop, os.path.join(BED_OUT, "Forest.ogg"), quality=4.5)
        print(f"  bed Forest.ogg ({len(f_loop) / SR:.1f}s)")

    # 6. Blizzard (real wind + higher pitched howling wind layer)
    if wind is not None:
        w1 = wind[: int(15 * SR)]
        w2 = pitch_shift_simple(w1, 1.45)
        n = min(len(w1), len(w2))
        bliz = w1[:n] * 0.75 + highpass(w2[:n], 380.0) * 0.55
        b_loop = make_seamless_loop(bliz, target_sec=12.0, xfade_sec=1.2, rms_target=0.14)
        save_ogg_mono(b_loop, os.path.join(BED_OUT, "Blizzard.ogg"), quality=4.5)
        print(f"  bed Blizzard.ogg ({len(b_loop) / SR:.1f}s)")

    # 7. Tavern (cozy hearth fireplace + very soft, deeply warm low-passed room murmur — no shouting)
    fire = load_if(pa("fireplace/fire.wav"), max_read_sec=18.0)
    crowd = load_if(pa("crowd_amb/crowd_shouting.ogg"), max_read_sec=18.0)
    if fire is not None:
        n = min(len(fire), int(15 * SR))
        f_n = fire[:n] / (float(np.sqrt(np.mean(fire[:n] ** 2))) + 1e-6)
        tav_mix = f_n * 0.88
        if crowd is not None:
            m = min(n, len(crowd))
            c_warm = lowpass(crowd[:m], 620.0, order=3)
            c_warm /= float(np.sqrt(np.mean(c_warm ** 2))) + 1e-6
            tav_mix[:m] += c_warm * 0.18
        tav = make_seamless_loop(tav_mix, target_sec=12.0, xfade_sec=1.2, rms_target=0.11)
        save_ogg_mono(tav, os.path.join(BED_OUT, "Tavern.ogg"), quality=4.5)
        print(f"  bed Tavern.ogg ({len(tav) / SR:.1f}s)")

    # 8. Forge (real roaring fire + periodic real hammer/anvil strikes)
    if fire is not None:
        n = min(len(fire), int(14 * SR))
        forge = lowpass(fire[:n], 2400.0)
        forge /= float(np.sqrt(np.mean(forge ** 2))) + 1e-6
        forge *= 0.22
        hammers = [load_if(pa(f"rubberduck_metal_wood/hammer_0{i}.ogg")) for i in range(1, 5)]
        hammers = [h for h in hammers if h is not None]
        if hammers:
            for idx, at in enumerate((1.2, 2.5, 4.8, 6.1, 8.7, 10.1)):
                h = hammers[idx % len(hammers)]
                h = h / (float(np.max(np.abs(h))) + 1e-6) * 0.42
                s = int(at * SR)
                e = min(len(forge), s + len(h))
                forge[s:e] += h[: e - s]
        fg_loop = make_seamless_loop(forge, target_sec=11.0, xfade_sec=1.0, rms_target=0.13)
        save_ogg_mono(fg_loop, os.path.join(BED_OUT, "Forge.ogg"), quality=4.5)
        print(f"  bed Forge.ogg ({len(fg_loop) / SR:.1f}s)")

    # 9. Town (calm daytime town: soft breeze + woodland birds + subtle distant wood creak, no shouting)
    if wind is not None and birds is not None:
        n = min(len(wind), len(birds), int(15 * SR))
        w_t = lowpass(wind[:n], 1200.0)
        w_t /= float(np.sqrt(np.mean(w_t ** 2))) + 1e-6
        b_d = birds[:n] / (float(np.sqrt(np.mean(birds[:n] ** 2))) + 1e-6)
        town_mix = w_t * 0.62 + b_d * 0.48
        if crowd is not None:
            m = min(n, len(crowd))
            c_d = lowpass(crowd[:m], 650.0, order=3)
            c_d /= float(np.sqrt(np.mean(c_d ** 2))) + 1e-6
            town_mix[:m] += c_d * 0.14
        tw_loop = make_seamless_loop(town_mix, target_sec=12.0, xfade_sec=1.2, rms_target=0.10)
        save_ogg_mono(tw_loop, os.path.join(BED_OUT, "Town.ogg"), quality=4.5)
        print(f"  bed Town.ogg ({len(tw_loop) / SR:.1f}s)")

    # 10. Din & Roar (real crowd shouting + scattered real medieval steel/wood clashes — NO Synth.Voices!)
    if crowd is not None:
        n = min(len(crowd), int(14 * SR))
        base_c = crowd[:n] / (float(np.sqrt(np.mean(crowd[:n] ** 2))) + 1e-6)
        # Din: mid-close melee crowd + scattered real steel & wood strikes
        din = lowpass(base_c, 3200.0) * 0.22
        m_blade = load_if(pa("medieval_impacts/Axe Norse Sword Blade on Blade.wav"))
        m_hits = split_segments(m_blade, min_sil=0.14, min_dur=0.08, max_dur=0.7) if m_blade is not None else []
        w_hit = load_if(pa("rubberduck_metal_wood/wood_hit_01.ogg"))
        rng = np.random.default_rng(404)
        for k in range(28):
            src = m_hits[k % len(m_hits)] if (m_hits and k % 3 != 0) else w_hit
            if src is None:
                continue
            src_n = lowpass(src / (float(np.max(np.abs(src))) + 1e-6), float(rng.uniform(1800, 3600)))
            s = int(rng.uniform(0.1, 12.2) * SR)
            e = min(len(din), s + len(src_n))
            din[s:e] += src_n[: e - s] * float(rng.uniform(0.14, 0.34))
        din_loop = make_seamless_loop(din, target_sec=11.0, xfade_sec=1.2, rms_target=0.15)
        save_ogg_mono(din_loop, os.path.join(BED_OUT, "Din.ogg"), quality=4.5)
        print(f"  bed Din.ogg ({len(din_loop) / SR:.1f}s)")

        # Roar: deep distant battle roar (low-passed crowd + muffled rumble)
        roar = lowpass(base_c, 1100.0) * 0.28
        roar_loop = make_seamless_loop(roar, target_sec=11.0, xfade_sec=1.2, rms_target=0.14)
        save_ogg_mono(roar_loop, os.path.join(BED_OUT, "Roar.ogg"), quality=4.5)
        print(f"  bed Roar.ogg ({len(roar_loop) / SR:.1f}s)")

    # 11. March (staggered real footsteps + subtle chainmail kit jingle)
    steps = [load_if(raw(f"kenney_rpg/OGG/footstep0{i}.ogg")) for i in range(0, 6)]
    steps += [load_if(pa(f"rubberduck_100_2/sfx100v2_footstep_0{i}.ogg")) for i in (1, 2)]
    steps = [s for s in steps if s is not None]
    chains = [load_if(pa(f"rubberduck_rpg80/chain_0{i}.ogg")) for i in (1, 2, 3)]
    chains = [c for c in chains if c is not None]
    if steps:
        rng = np.random.default_rng(505)
        march_len = int(9.6 * SR)
        march = np.zeros(march_len, dtype=np.float32)
        for soldier in range(10):
            pace = 0.56 + float(rng.uniform(-0.025, 0.025))
            t = float(rng.uniform(0.0, pace))
            while t < 9.2:
                st = steps[int(rng.integers(0, len(steps)))]
                st_n = st / (float(np.max(np.abs(st))) + 1e-6)
                s = int(t * SR)
                e = min(march_len, s + len(st_n))
                march[s:e] += st_n[: e - s] * float(rng.uniform(0.18, 0.36))
                if chains and rng.random() < 0.22:
                    ch = chains[int(rng.integers(0, len(chains)))]
                    ch_n = lowpass(ch / (float(np.max(np.abs(ch))) + 1e-6), 3200.0)
                    ec = min(march_len, s + len(ch_n))
                    march[s:ec] += ch_n[: ec - s] * 0.08
                t += pace
        m_loop = make_seamless_loop(march, target_sec=8.0, xfade_sec=0.8, rms_target=0.14)
        save_ogg_mono(m_loop, os.path.join(BED_OUT, "March.ogg"), quality=4.5)
        print(f"  bed March.ogg ({len(m_loop) / SR:.1f}s)")


def write_credits() -> None:
    os.makedirs(os.path.dirname(CREDITS_OUT), exist_ok=True)
    with open(CREDITS_OUT, "w", encoding="utf-8") as f:
        f.write("""# Open-Source Audio Credits (All CC0 1.0 Public Domain)

All external audio assets used in Ironfield's SFX, ambient beds, and offline orchestral sample rendering are **CC0 1.0 Universal (Public Domain)**:

- **VSCO 2 Community Edition** and **Versilian Community Sample Library (VCSL)** — Versilian Studios, CC0. Single-note recordings packed into `instruments.bank` as the speech voices (`say_*`) by `tools/build_bank.py`.
- **VSCO 2 Community Edition (SFZ)** — Versilian Studios (`sgossner/VSCO-2-CE`), CC0. Used offline by `tools/sfz_engine.py` to render orchestral & folk music, war horns, rite drums, omen drones, and aura swells.
- **Medieval Sound Effects - Weapon Impacts** — OpenGameArt, CC0. 192 kHz real steel-on-steel, mace-on-blade, and blade-on-haft impacts.
- **80 CC0 RPG SFX / 100 CC0 Metal & Wood SFX / 75 CC0 Breaking-Falling-Hit SFX / 40 CC0 Water-Splash-Slime SFX / 80 CC0 Creature SFX / 100 CC0 SFX #2** — rubberduck (OpenGameArt), CC0. Metal/wood hits, breaking timber/stone/glass, hammers, chains, water/slime, creatures, fire/spells, thunder.
- **Grunts of Male Death and Pain** & **Hurt Sound Effects** — OpenGameArt, CC0. Real human vocal combat pain & death grunts.
- **Crowd Shouting/Speaking Ambience** & **Applause in a Large Hall** — OpenGameArt, CC0. Battle din, distant roar, shouts, cheers, town & tavern crowd layers.
- **Battle Sound Effects** — ArtisticDude (OpenGameArt), CC0. Bow release and weapon swishes.
- **Swishes Sound Pack** — OpenGameArt, CC0. Arrow volleys, javelins, slings, and weapon swings.
- **Deep Bone Crack/Break SFX** & **SkeletonSFXShortPack** — OpenGameArt, CC0. Bone impacts, skeleton collapse, and cleave crunch layers.
- **Dog Snarl Grunt Grumble** — OpenGameArt, CC0. Canine/wolf snarls and growls.
- **Fireplace Sound Loop / Ambient Bird Sounds / Crickets Ambient Noise / Sea and River Wave Sounds (Vistula) / Rain + Long Thunder** — OpenGameArt, CC0. Hearth fire, woodland birds, crickets, river/surf, and thunder.
- **RPG Sound Pack** — ArtisticDude (OpenGameArt), CC0. Sword unsheathe, chainmail/armour, coins, metal ringing, UI.
- **50 RPG Sound Effects** — Kenney.nl (OpenGameArt), CC0. Parchment/book flips, footsteps, leather/cloth, knife slices, coins, creaks.
- **20 Sword Sound Effects (Attacks and Clashes)** — StarNinjas (OpenGameArt), CC0. Sword slashes and blade cuts.
- **37 Hits/Punches** — Independent.nu (OpenGameArt), CC0. Low-end impact thud layers.
- **Rain, Wind, and Horse Trotting Ambience** — OpenGameArt, CC0 (`amb-rain-loop-1`, `mild-wind-background-noise`, `horse-trotting`).
""")


def main() -> None:
    os.makedirs(SFX_OUT, exist_ok=True)
    os.makedirs(BED_OUT, exist_ok=True)

    built = 0
    for cue, (peak, max_sec, paths) in DIRECT_CUE_MAP.items():
        clips = [c for p in paths if (c := load_if(p)) is not None]
        if clips and write_cue_variants(cue, clips, peak=peak, max_sec=max_sec) > 0:
            built += 1
    print(f"Built {built} direct CC0 SFX cues into {SFX_OUT}")

    build_medieval_steel_and_wood()
    build_human_vocals_and_crowds()
    build_layered_combat_and_fx()
    build_sfz_orchestral_cues()
    build_all_beds()
    write_credits()
    print("Done.")


if __name__ == "__main__":
    main()
