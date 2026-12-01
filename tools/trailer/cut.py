#!/usr/bin/env python3
"""Cuts the trailer from media/trailer-v2 (docs/MEDIA_HARNESS.md): the shot list, the effects and the mix.
  python cut.py out.mp4            the whole cut          (needs numpy, scipy, opencv-python-headless)
  python cut.py out.mp4 --stills   a frame a shot as one sheet, no video"""
import sys, os, glob, math, subprocess
import numpy as np, cv2
from scipy.signal import butter, sosfilt
from scipy.ndimage import minimum_filter1d, uniform_filter1d

cv2.setNumThreads(2)
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../..'))
W, H, FPS, SR = 1920, 1080, 60, 48000
SRC = {os.path.basename(f)[:-4]: f for f in glob.glob(f'{ROOT}/media/trailer-v2/*/*.mp4') if '/raw/' not in f}
import re
_src = open(f'{ROOT}/PixelFont.cs').read()
GLYPHS = dict(zip(re.search(r'Chars = "([^"]+)"', _src).group(1)[:45], re.findall(r'"([0-9A-F]{14})"', _src)))

# ---------- the clock ----------
B = 60 / 122            # a beat of battle_crimson
HOOK = 6.9              # the charge ends in black
T2 = 16.2               # the battle music
BREAK = T2 + 12 * 4 * B # it falls away for the beasts
BACK = T2 + 14 * 4 * B  # and comes back with everything
T3 = T2 + 18 * 4 * B    # it stops dead
T4 = T3 + 4.4           # the blade cuts the black
END = T4 + 6.2

# ---------- the shots: start, length, clip, in, speed, options ----------
# sfx: (sound, seconds into the shot, gain, rate[, pan]), its loudest moment laid on that second; bed: (bed, gain)
shots = []
t = 0.0
def shot(length, clip, at, speed=1.0, **o):
    global t
    shots.append(dict(t=t, n=length, clip=clip, at=at, speed=speed, **o)); t += length
def at(x): global t; t = x
def beats(n, *a, **o): shot(n * B, *a, **o)

# the charge
shot(1.35, 'o-ready', 2.3, push=.06, crop=(.55, .42, 1.3), fadein=.35, bed=('March', .5))
shot(.95, 'film', 29.2, push=.06, crop=(.3, .62, 1.5), gain=1.2, bed=('March', .5))
shot(1.30, 'p-ranks', 1.5, push=.10, crop=(.5, .55, 1.12), bed=('March', .8))
shot(.70, 'o-face', 1.3, push=.14, crop=(.54, .38, 1.75), bed=('Gallop', .6))
shot(.60, 'film', 43.2, push=.10, crop=(.42, .5, 1.25), gain=1.15, bed=('Gallop', .9))
shot(.50, 'o-side', 3.6, push=.08, crop=(.5, .45, 1.1), bed=('Gallop', .8))
shot(.40, 'film', 44.0, push=.10, crop=(.42, .5, 1.35), gain=1.15, bed=('Gallop', 1.1))
shot(HOOK - t, 'film', 44.45, .9, hit=1, push=.10, crop=(.5, .55, 1.25), gain=1.15, bed=('Din', .6),
     sfx=[('Clash', .12, .8, 1, -.4), ('ShieldSplinter', .25, .8, .9, .3), ('Death', .5, .6, 1, -.2), ('ParrySteel', .62, .6, 1, .5), ('LanceShatter', .4, .7, .9, .2)])
# what it cost
at(9.15)
shot(3.35, 'film', 66.4, push=.06, fadein=.5, gain=.95, bed=('Wind', .9))
at(12.7)
shot(T2 - .45 - 12.7, 'film', 90.6, push=.08, crop=(.5, .42, 1.18), fadein=.45, gain=.72, bed=('Crickets', .5), sfx=[('EquipBlade', 1.0, .5, .7)])
# what you do with it
at(T2)
beats(4, 't-map-pullout', 1.0, 1.7, hit=.9, push=.03)
beats(2, 'town-south-dusk', .5, crop=(.55, .62, 1.22), push=.07, whip=1, text=('HIRE THEM', 'low'), sfx=[('RecruitCheer', .5, .45, 1), ('Coin', .12, .7, 1)], bed=('Town', .3))
beats(2, 'sys-upgrade', 2.2, 1.3, gain=1.25, crop=(.42, .40, 1.3), push=.04, text=('TRAIN THEM', 'low'), sfx=[('AnvilRing', .02, .6, .8), ('AnvilRing', .5, .45, .8)])
beats(2, 'sys-kit', 1.2, 1.2, gain=1.25, crop=(.28, .34, 1.4), push=.04, text=('ARM THEM', 'low'), sfx=[('EquipArmor', .06, .8, 1), ('EquipBlade', .5, .7, .9)])
beats(2, 'o-man', .3, gain=1.2, crop=(.30, .34, 1.75), push=.05, text=('KNOW THEM', 'low'), sfx=[('Page', .1, .7, 1)])
beats(2, 't-map-company', 1.9, push=.05, whip=-1)
beats(2, 'enc-lord', .5, crop=(.5, .62, 1.3), push=.06, sfx=[('EquipBlade', .7, .5, .8)])
beats(4, 'command-deploy', 3.45, push=.06, hit=.4, text=('LEAD THEM', 'low'), bed=('March', .5), sfx=[('HornCharge', 1.3, .5, 1)])
beats(1, 'archery-line', 2.6, push=.06, sfx=[('LongbowLoose', .05, .6, .8, -.4), ('Volley', .12, .8, .8, .3)])
beats(1, 'wide-advance', 1.4, gain=1.25, push=.05, bed=('March', .7))
beats(2, 't-horse-wide', 1.4, 1.15, push=.08, bed=('Gallop', .9))
# fight
beats(3, 't-horse-impact', .1, hit=1, push=.06, crop=(.5, .5, 1.28), bed=('Din', .4), sfx=[('LanceShatter', .06, .9, .9, -.3), ('LanceImpact', .3, .8, .9, .4), ('Crash', .5, .5, .8)])
beats(1, 'ride-charge', 8.3, hit=.6, crop=(.5, .5, 1.2), sfx=[('SlashHeavy', .1, .8, .9)])
beats(2, 'duel-1v3', 4.55, hit=.5, crop=(.5, .52, 1.4), sfx=[('SlashHeavy', .12, .8, .85, -.2), ('ParrySteel', .42, .8, .9, .2), ('SlashLight', .75, .7, .9)])
beats(1, 'melee-foot', 10.4, hit=.4, crop=(.5, .5, 1.3), gain=1.15, sfx=[('KillCleave', .1, .7, .9)])
beats(1, 't-impact', .5, 1.2, hit=.5, sfx=[('ParrySteel', .06, .8, .9, .4), ('SlashHeavy', .25, .6, .9)])
beats(2, 'wide-clash-low', 1.6, hit=.7, push=.06, gain=1.1, bed=('Din', .7))
beats(2, 'snow-clash', 1.6, hit=.5, push=.06, bed=('Blizzard', .5), sfx=[('KillCleave', .2, .7, .85, -.3), ('ShieldSplinter', .6, .6, .9, .3)])
beats(2, 'desert-clash', 1.4, hit=.5, push=.06, gain=1.15, bed=('Din', .6), sfx=[('Clash', .1, .7, 1, .3)])
beats(2, 'storm-river', 5.2, hit=.5, crop=(.4, .45, 1.5), push=.06, gain=1.15, bed=('Rain', .7), sfx=[('Thunder', .05, .9, 1.1), ('Splash', .4, .5, .9)])
beats(1, 'castle-engines', 4.8, hit=.5, crop=(.5, .45, 1.6), push=.05, sfx=[('EngineRelease', .06, 1, .8)])
beats(3, 'siege-wall', 4.2, hit=.6, crop=(.45, .5, 1.3), push=.08, bed=('Roar', .5), sfx=[('WallFall', .02, .9, .7), ('LadderHook', .6, .6, 1, -.4), ('Shout', 1.0, .5, 1, .3)])
beats(2, 'castle-assault', 2.2, hit=.5, crop=(.5, .5, 1.25), push=.05, bed=('Din', .6))
beats(2, 'siege-breach', 1.2, hit=.6, crop=(.5, .42, 1.35), push=.08, gain=1.15, bed=('Roar', .7), sfx=[('Ram', .03, 1, .6), ('WallFall', .25, .8, .7)])
# the ground goes quiet
beats(4, 't-wyvern', .4, crop=(.5, .35, 1.2), push=.08, text=('FACE WORSE THAN MEN', 'low'), bed=('Wind', .5), sfx=[('WyvernScreech', .12, .9, .7), ('WyvernFlap', .7, .8, .6, -.4), ('WyvernFlap', 1.3, .8, .6, .4)])
beats(4, 't-troll-slow', 2.9, dy=122, push=.03, sfx=[('TrollRoar', .35, 1, .55), ('BearRoar', .45, .7, .5), ('TrollSweep', 1.2, .7, .6)])
# and everything comes back
beats(2, 'undead-clash', 3.0, hit=1, push=.08, gain=1.35, sfx=[('BoneCollapse', .1, .7, .8, .3), ('BoneHit', .6, .7, .9, -.3)])
beats(2, 'magic-field', 1.3, 1.3, hit=.5, crop=(.6, .5, 1.3), push=.08, gain=1.3, sfx=[('FirePotShatter', .08, .9, .7), ('Flame', .5, .7, .7)])
beats(2, 'magic-aura', 2.6, hit=.6, crop=(.5, .5, 1.35), gain=1.2, push=.05, sfx=[('AuraBreakthrough', .1, .8, 1)])
beats(1, 'undead-captain', 8.9, hit=.5, crop=(.5, .52, 1.4), gain=1.2, sfx=[('SlashHeavy', .08, .9, .85, .3)])
beats(1, 'duel-1v3', 5.3, hit=.5, crop=(.5, .52, 1.4), sfx=[('KillCleave', .1, .8, .85, -.3)])
for c, a, k, g, x in [('ride-charge', 14.9, 1.25, 1, 'SlashHeavy'), ('castle-assault', 5.6, 1.35, 1, 'Clash'), ('film', 45.3, 1.4, 1.15, 'ShieldSplinter'), ('t-troll-slow', 5.0, 1.0, 1, 'TrollSweep'),
                      ('t-horse-impact', 4.4, 1.3, 1, 'LanceImpact'), ('desert-clash', 2.0, 1.15, 1.15, 'ParrySteel'), ('magic-aura', 4.8, 1.4, 1.2, 'KillCleave'), ('undead-clash', 5.0, 1.15, 1.35, 'BoneHit')]:
    beats(.5, c, a, hit=.35, crop=(.5, .5, k), gain=g, sfx=[(x, .04, .9, .9)])
beats(1, 't-impact', .75, hit=.5, crop=(.5, .5, 1.2), sfx=[('ParrySteel', .05, .9, .8)])
shot(T3 - t, 't-impact', 4.6, .7, hit=.8, push=.2, sfx=[('SlashHeavy', .3, .8, .7), ('Death', .9, .6, .9)], bed=('Din', .8))
# why
at(T3 + 1.0)
shot(T4 - .35 - t, 'film', 82.0, push=.06, fadein=.6, gain=.78, crop=(.5, .55, 1.25), bed=('Crickets', .6), sfx=[('Flame', .6, .25, .6)])
# the name
at(T4)
shot(END - T4, 't-title', .55, push=.035, freeze=1)

# ---------- small things ----------
def ease(x): x = min(1, max(0, x)); return 1 - (1 - x) ** 3
def smooth(x): x = min(1, max(0, x)); return x * x * (3 - 2 * x)

def lettering(s, size):
    px = size // 9; ends = []; x = 30                                                    # the game's own 5x7 letters (PixelFont.cs), as the logo is cut
    h = int(size * 1.6); m = np.zeros((h, 60 + len(s) * 7 * px), np.uint8); y0 = int(h * .2)
    for c in s:
        rows = [int(GLYPHS[c][i:i + 2], 16) for i in range(0, 14, 2)]
        for j, row in enumerate(rows):
            for k in range(5):
                if row >> (4 - k) & 1: m[y0 + j * px:y0 + (j + 1) * px, x + k * px:x + (k + 1) * px] = 255
        x += (4 if c == ' ' else 6) * px + px // 3; ends.append(x)
    w = x + 30; m = m[:, :w]
    a = np.asarray(m).astype(np.float32) / 255
    ramp = np.clip((np.arange(h) / h - .22) / .6, 0, 1)[:, None, None]
    top, low = np.array([170, 232, 255.]), np.array([52, 150, 222.])  # gold, BGR
    col = (top * (1 - ramp) + low * ramp).astype(np.float32) * np.ones((1, w, 1), np.float32)
    k = max(3, size // 16)
    halo = cv2.GaussianBlur(cv2.dilate(a, np.ones((k * 2 + 1,) * 2)), (0, 0), k * 2.2) * .85
    hard = np.roll(a, (k, k), (0, 1))
    return a, col, np.maximum(halo, hard), ends

texts = []
for s in shots:
    if 'text' in s:
        x = s['text']; n = x[2] * B if len(x) > 2 else s['n']
        texts.append(dict(t=s['t'] + .12, n=n - .2, s=x[0], where=x[1], art=lettering(x[0], 104 if x[1] == 'mid' else 88)))

for when, n, line, where in [(HOOK + .55, 1.55, 'SIXTY OF US WENT OUT', 'mid'), (9.55, 2.8, 'WE BURIED FORTY-FIVE', 'low'), (13.1, T2 - .55 - 13.1, 'THE COMPANY IS YOURS', 'low'), (T3 + 1.5, T4 - T3 - 1.95, 'BRING THEM HOME', 'low')]:
    texts.append(dict(t=when, n=n, s=line, where=where, art=lettering(line, 80)))

def draw_text(img, tx, now):
    u = now - tx['t']
    if u < 0 or u > tx['n']: return
    a, col, shade, ends = tx['art']; h, w = a.shape
    # letter by letter, as the title writes itself
    k = min(len(ends), int(u / .028) + 1)
    out = ease((tx['n'] - u) / .18)
    x0 = (W - w) // 2; y0 = int((H - h) * .5) if tx['where'] == 'mid' else 812
    x1 = ends[k - 1] if k < len(ends) else w
    reg = img[y0:y0 + h, max(0, x0):max(0, x0) + x1]
    sh = shade[:, :x1, None] * out; al = a[:, :x1, None] * out
    glow = 1 + .9 * max(0, 1 - u / .5)
    reg[:] = np.clip(reg * (1 - sh * .88), 0, 255)
    reg[:] = np.clip(reg * (1 - al) + np.minimum(255, col[:, :x1] * glow) * al, 0, 255)

yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
r2 = ((xx - W / 2) / (W / 2)) ** 2 * .55 + ((yy - H / 2) / (H / 2)) ** 2 * .6
vig = np.clip(1.04 - .34 * r2, 0, 1)[..., None].astype(np.float32)
lowdark = np.clip((yy - 700) / 220, 0, 1)[..., None] * .6

def lut(gain):
    x = np.arange(256) / 255
    y = np.clip(x * gain * 1.12, 0, 1.4); y = y / (1 + np.maximum(0, y - .75) * .35)        # lift, with a soft shoulder
    y = y + .055 * np.sin((np.clip(y, 0, 1) - .5) * math.pi * 2) * -.35      # a little contrast
    b, g, r = y * 1.0 + .012 * (1 - y), y, y * 1.015 + .012 * y                        # cool shadows, warm lights
    return np.clip(np.stack([b, g, r], 1) * 255, 0, 255).astype(np.uint8).reshape(256, 1, 3)
luts = {}

def frames(s):
    """The source frames a shot needs, by output frame."""
    n = max(1, round(s['n'] * FPS))
    raw = W * H * 3
    need = int((n - 1) * s['speed']) + 2
    if s.get('freeze'): need = int(3.5 * FPS)
    p = subprocess.Popen(['ffmpeg', '-v', 'quiet', '-threads', '2', '-ss', f"{s['at']:.4f}", '-i', SRC[s['clip']], '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-'], stdout=subprocess.PIPE, bufsize=raw)
    cur, idx, prev = None, -1, None
    for i in range(n):
        want = int(i * s['speed'])
        while idx < want and idx < need:
            b = p.stdout.read(raw)
            if len(b) < raw: 
                idx = 10 ** 7; break
            prev, cur = cur, np.frombuffer(b, np.uint8).reshape(H, W, 3); idx += 1
        if s.get('freeze') and idx <= int(3.12 * FPS): still = cur
        # the menu slides in under the tagline: the picture below it is held, the words above go on
        yield np.vstack([cur[:350], still[350:]]) if s.get('freeze') else cur
    p.stdout.close(); p.kill(); p.wait()

rng = np.random.default_rng(7)
def compose(s, src, now):
    u = now - s['t']; p = u / s['n']
    cx, cy, z = s.get('crop', (.5, .5, 1.0))
    z *= 1 + s.get('push', 0) * p
    hit = s.get('hit', 0); dx = dy = 0
    if hit:
        e = math.exp(-u * 9)
        z *= 1 + .07 * hit * e
        a = 15 * hit * math.exp(-u * 7)
        dx, dy = a * math.sin(u * 71), a * math.cos(u * 93); z *= 1 + a / 500
    wp = s.get('whip', 0); blur = 0
    if wp and u < .2:
        q = (1 - u / .2) ** 3; dx += wp * 620 * q; blur = int(260 * q)
    nx = next((o for o in shots if abs(o['t'] - s['t'] - s['n']) < .01), None)
    if nx and nx.get('whip') and s['n'] - u < .1:
        q = (1 - (s['n'] - u) / .1) ** 2; dx -= nx['whip'] * 420 * q; blur = int(240 * q)
    vw, vh = W / z, H / z
    x = min(max(cx * W - vw / 2, 0), W - vw); y = min(max(cy * H - vh / 2, 0), H - vh)
    dy += s.get('dy', 0)                                                               # down, out from under the bar (which hides the gap)
    M = np.array([[z, 0, -x * z + dx], [0, z, -y * z + dy]], np.float32)
    img = cv2.warpAffine(src, M, (W, H), flags=cv2.INTER_CUBIC if z < 1.6 else cv2.INTER_LANCZOS4, borderMode=cv2.BORDER_REFLECT_101)
    if blur > 3: img = cv2.blur(img, (blur | 1, 1))
    if hit and u < .25:                                                                # the colours come apart
        d = int(round(6 * hit * (1 - u / .25)))
        if d: img = np.dstack([np.roll(img[..., 0], d, 1), img[..., 1], np.roll(img[..., 2], -d, 1)])
    g = s.get('gain', 1.0)
    if s['clip'] != 't-title':
        img = cv2.LUT(img, luts.setdefault(g, lut(g)))
    f = img.astype(np.float32)
    if s['clip'] != 't-title': f *= vig
    if hit >= .9 and u < .16: f = f + (255 - f) * (.5 * hit * (1 - u / .16) ** 2)
    if 'fadein' in s: f *= smooth(u / s['fadein'])
    return f

def frame(now, f):
    for tx in texts:
        if tx['where'] == 'low' and tx['t'] <= now <= tx['t'] + tx['n']:
            f *= 1 - lowdark * ease((now - tx['t']) / .25) * ease((tx['t'] + tx['n'] - now) / .2)
    # black bars through the theme; the battle throws them open
    k = 0
    if now < T2: k = 1
    elif now < T2 + .35: k = 1 - ease((now - T2) / .35)
    elif BREAK <= now < BACK: k = ease((now - BREAK) / .5)
    elif BACK <= now < BACK + .3: k = 1 - ease((now - BACK) / .3)
    elif T3 - 2 * B < now < T3: k = ease((now - T3 + 2 * B) / (2 * B))
    elif T3 <= now < T4: k = 1
    bar = int(128 * k)
    if bar: f[:bar] = 0; f[H - bar:] = 0
    for tx in texts: draw_text(f, tx, now)
    if now > END - .9: f *= smooth((END - now) / .8)
    return np.clip(f, 0, 255).astype(np.uint8)

# ---------- the sound ----------
def load(path, ss=0, dur=None):
    a = ['ffmpeg', '-v', 'error', '-ss', f'{ss:.4f}'] + (['-t', f'{dur:.4f}'] if dur else []) + ['-i', path, '-vn', '-ac', '2', '-ar', str(SR), '-f', 'f32le', '-']
    return np.frombuffer(subprocess.run(a, capture_output=True).stdout, np.float32).reshape(-1, 2).copy()

def mixdown():
    """Every sound is one of the game's own recordings, layered, slowed and put in a hall; only the sub under the great hits is made."""
    N = int(END * SR) + SR * 4
    music, game, fx, wet = (np.zeros((N, 2), np.float32) for _ in range(4))
    r = np.random.default_rng(3); cache = {}; turn = {}
    X, M, D = f'{ROOT}/Data/audio/sfx/', f'{ROOT}/Data/audio/music/', f'{ROOT}/Data/audio/beds/'
    def put(bus, a, when, g=1.0, fi=.003, fo=.02):
        i = int(round(when * SR))
        if i < 0: a = a[-i:]; i = 0
        a = a[:max(0, N - i)]; n = len(a)
        if n == 0: return
        e = np.ones(n, np.float32); k = min(n, int(fi * SR)); e[:k] *= np.linspace(0, 1, k); k = min(n, int(fo * SR)); e[n - k:] *= np.linspace(1, 0, k)
        bus[i:i + n] += a * e[:, None] * g
    def sample(name, rate=1.0):
        """The next of a cue's recordings, so no two blows in a row are the same."""
        files = cache.setdefault(name, [load(f) for f in sorted(glob.glob(f'{X}{name}_[0-9]*.ogg'))])
        k = turn[name] = turn.get(name, -1) + 1
        a = files[k % len(files)]
        if rate != 1: x = np.arange(0, len(a) - 1, rate); i = x.astype(int); w = (x - i)[:, None].astype(np.float32); a = a[i] * (1 - w) + a[np.minimum(i + 1, len(a) - 1)] * w
        return a
    def hit(name, when, g, rate=1.0, pan=0.0, send=.25, lo=0):
        a = sample(name, rate); a = a / max(.2, np.abs(a).max())
        if lo: a = sosfilt(butter(2, lo, 'low', fs=SR, output='sos'), a, axis=0).astype(np.float32)
        a = a * np.array([min(1, 1 - pan), min(1, 1 + pan)], np.float32)
        peak = int(np.abs(a[:int(1.5 * SR)]).max(1).argmax())
        put(fx, a, when - peak / SR, g); put(wet, a, when - peak / SR, g * send)
    def sub(when, g, n=1.8, f0=70, f1=36):
        x = np.arange(int(n * SR)) / SR; f = f1 + (f0 - f1) * np.exp(-x * 14); y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-x * 3)
        put(fx, np.dstack([y, y])[0].astype(np.float32), when, g)
    def great(when, g=1.0, thunder=True):                                               # the few hits that matter
        sub(when, .55 * g, 2.6)
        parts = [('RiteDrum', .62, .6, .7), ('Ram', .5, .6, .6), ('TrollSweep', .6, .45, .5), ('LanceImpact', .7, .5, .4), ('Crash', .62, .4, .7)]
        if thunder: parts.append(('Thunder', .8, .45, .5))
        for name, rate, k, send in parts: hit(name, when, k * g, rate, 0, send)
    def drum(when, g=1.0):                                                              # a war drum: skin, wood and a little room
        hit('RiteDrum', when, .62 * g, .85 + .06 * r.random(), 0, .5); hit('Ram', when, .34 * g, .55, 0, .4, 1800); sub(when, .3 * g, .7, 75, 45)
    def braam(when, g=1.0, n=3.0):                                                      # horns an octave down, a fifth apart
        for rate, k, p in [(.5, .7, -.3), (.375, .6, .3), (.75, .25, 0)]:
            a = sample('Horn', rate); a = a / max(.2, np.abs(a).max()); a = np.tanh(a * 2.2)[:int(n * SR)]
            a = a * np.array([min(1, 1 - p), min(1, 1 + p)], np.float32); put(fx, a, when, .34 * k * g, .03, .8); put(wet, a, when, .22 * k * g, .03, .8)
    def swell(until, n, g=1.0):                                                         # a crash and a drum run backwards into the cut
        for name, rate in [('Crash', .34), ('RiteDrum', .7), ('WyvernFlap', .3)]:
            a = sample(name, rate); a = a[:int(n * SR)][::-1]; a = a / max(.2, np.abs(a).max()) * (np.linspace(0, 1, len(a)) ** 2)[:, None].astype(np.float32)
            put(fx, a, until - len(a) / SR, .5 * g, .02, .006); put(wet, a, until - len(a) / SR, .1 * g, .02, .006)
    def whoosh(when, g, pan):
        hit('SwingTwo', when, .5 * g, .5, pan, .2); hit('WyvernFlap', when, .3 * g, .8, -pan, .2)
    def warcry(when, g, n=5):
        for i in range(n): hit(['Shout', 'Cheer', 'Shout'][i % 3], when + r.uniform(-.25, .3), g * .45, r.uniform(.8, 1.05), r.uniform(-.8, .8), .3)
    def bed(name, when, n, g, fi=.05, fo=.08):
        a = cache.setdefault('bed ' + name, load(f'{D}{name}.ogg')); a = np.tile(a, (int(n * SR) // len(a) + 1, 1))[:int(n * SR)]; put(game, a, when, g, fi, fo)

    # the charge: the drum closes up, the men find their voice, and it all runs into one blow
    crash = next(s['t'] for s in shots if s.get('hit') == 1)
    x, step = .15, .95
    while x < crash - .12: drum(x, .45 + .5 * x / crash); x += step; step = max(.2, step * .84)
    hit('HornCharge', 1.5, .4, .9, -.2, .5); warcry(2.5, .5); warcry(crash - 1.5, .7, 8); bed('Roar', crash - 2.6, 2.6, .5, 2.4, .02); swell(crash, 2.4, .9)
    great(crash, 1.25); braam(crash, .6, 1.2)
    # what it cost: almost nothing
    sub(HOOK + .55, .28, 2, 50, 38); bed('Wind', HOOK + .2, 2.3, .5, 1.2, .4); bed('OmenDrone', 8.6, T2 - .5 - 8.6, .14, 1.5, .5)
    hit('RiteDrum', 9.3, .5, .55, 0, .9); hit('RiteDrum', 12.75, .4, .6, 0, .9)
    put(music, load(M + 'title_ironfield.ogg', 16.5, 7.0), 9.4, 1.3, 2.0, .25)
    swell(T2 - .12, 1.6, .9); hit('HornCharge', T2 - 1.5, .35, 1, 0, .6)
    # the music: crimson, its layers brought in, pulled out for the beasts, and given back whole
    def span(t0, t1, gains, at):
        for i, g in enumerate(gains):
            if g: put(music, stems[i][int(at * SR):int((at + t1 - t0) * SR)], t0, g, .006, .03)
    stems = [load(M + f'battle_crimson_s{i}.ogg') for i in range(4)]; bar = 4 * B
    span(T2, T2 + 6 * bar, (2.4, 1.9, 1.5, 0), 0)
    span(T2 + 6 * bar, BREAK, (2.2, 1.8, 1.5, 1.45), 6 * bar)
    span(BACK, T3, (2.5, 2.0, 1.75, 1.9), 8 * bar)
    great(T2, 1.0); braam(T2, .5)
    swell(T2 + 4 * bar, 1.2, .5); swell(T2 + 6 * bar - .06, 1.9, .8); great(T2 + 6 * bar, 1.0); warcry(T2 + 6 * bar - .5, .5)
    for k in (8, 10): drum(T2 + k * bar, 1.0); hit('Crash', T2 + k * bar, .25, .8, 0, .4)
    for k in (11.5, 11.625, 11.75, 11.8125, 11.875, 11.9375): drum(T2 + k * bar, .5 + (k - 11.5))                # a fill, and the floor goes
    braam(BREAK, .9, 3.6); sub(BREAK, .5, 3)
    for k in range(4): drum(BREAK + (k * .5) * bar, .5 + .06 * k)                                                # a heart
    for k in (0, .5, .75, 1, 1.25, 1.5, 1.625, 1.75, 1.8125, 1.875): 
        if k >= 1: drum(BREAK + k * bar, .35 + .4 * (k - 1))
    swell(BACK - .1, 2.2, 1.0); great(BACK, 1.15); braam(BACK, .6); warcry(BACK, .5)
    for k in range(16): drum(BACK + (2 + k / 8) * bar, .45 + .03 * k)
    great(T3 - bar * .75, .7); bed('Roar', T3 - 2 * bar, 2 * bar, .35, 2.5, .01)
    great(T3, 1.2)                                                                                                # one blow into the dark
    for s in shots:                                                                                               # the rest by the cut
        h = s.get('hit', 0)
        if T2 < s['t'] < T3 and h and s['n'] > B * .6: drum(s['t'], .35 + .45 * h)
        if s.get('whip'): whoosh(s['t'] - .02, .6, .5 * s['whip'])
        if 'bed' in s: bed(s['bed'][0], s['t'], s['n'], s['bed'][1] * .5)
        for e in s.get('sfx', ()): hit(e[0], s['t'] + e[1], e[2] * .7, e[3], e[4] if len(e) > 4 else 0, .22)
        a = load(SRC[s['clip']], s['at'], min(s['n'], 4.2 if s.get('freeze') else 99) * s['speed'] + .1)
        if s['speed'] != 1: 
            k = np.arange(0, len(a) - 1, s['speed']); i = k.astype(int); w = (k - i)[:, None]; a = a[i] * (1 - w) + a[np.minimum(i + 1, len(a) - 1)] * w
        if s['clip'] == 't-title':
            # cut before the title screen's own music starts (3.75s in source) and send to hall so it sits in the same space
            tt = a[:int(3.05 * SR)].astype(np.float32)
            put(game, tt, s['t'], .75, .02, .25); put(wet, tt, s['t'], .28, .02, .25)
        else:
            put(game, a[:int(s['n'] * SR)].astype(np.float32), s['t'], .25 if s['t'] < T2 or s['t'] > T3 else .3, .02, .06)
    def balance(a, width=.5):                                                             # tame right-heavy orchestral stereo while keeping width
        m = (a[:, 0] + a[:, 1]) * .5; d = (a[:, 0] - a[:, 1]) * .5 * width
        b = np.stack([m + d, m - d], 1).astype(np.float32)
        lr = np.sqrt((b ** 2).mean(0)) + 1e-6; b *= (lr.mean() / lr)[None, :]
        return b
    bed('Wind', T3 + .5, T4 + 3.2 - (T3 + .5), .35, .8, 1.4)
    put(music, balance(load(M + 'title_ironfield.ogg', 16.5, 4.2)), T3 + .8, 2.0, 1.0, .4)
    swell(T4 + .1, .9, .5); great(T4 + 2.75, .8, thunder=False)
    put(music, balance(load(M + 'title_ironfield.ogg', 56.0, 9)), T4 + 2.75, .85, .03, 2.0)
    # the hall: what was sent to it comes back a little later, darker, and all round
    from scipy.signal import fftconvolve
    n = int(2.6 * SR); x = np.arange(n) / SR; ir = r.standard_normal((n, 2)) * np.exp(-x * 2.6)[:, None]; ir[:int(.018 * SR)] = 0
    ir = sosfilt(butter(1, 3600, 'low', fs=SR, output='sos'), ir, axis=0); ir = sosfilt(butter(2, 90, 'high', fs=SR, output='sos'), ir, axis=0); ir /= np.sqrt((ir ** 2).sum(0))
    room = np.stack([fftconvolve(wet[:, c], ir[:, c])[:N] for c in (0, 1)], 1).astype(np.float32)
    # the music and the field give way under the blows
    env = np.abs(fx).max(1); k = int(.03 * SR); env = np.convolve(env, np.ones(k) / k, 'same'); duck = 1 - .45 * np.clip(env * 1.6, 0, 1)
    k = int(.12 * SR); duck = uniform_filter1d(duck, k)[:, None]
    music *= duck; game *= duck
    cut = int(T3 * SR); game[cut:cut + int(.5 * SR)] = 0
    for k in (T2, BACK): fx[int((k - .09) * SR):int((k - .012) * SR)] *= .1; game[int((k - .09) * SR):int((k - .012) * SR)] *= .1     # a breath before the blow
    if '--stems' in sys.argv:
        for nm, q in (('music', music), ('game', game), ('fx', fx), ('room', room)): print(nm, ' '.join(f'{20 * np.log10(np.sqrt((q[i * SR:(i + 1) * SR] ** 2).mean()) + 1e-6):.0f}' for i in range(int(END))))
    mix = music + game + fx + room * .8
    n = int(END * SR); mix = mix[:n]; k = int(2.1 * SR); pad = int(.18 * SR)
    ramp = ((np.cos(np.linspace(0, np.pi, k - pad)) * .5 + .5) ** 1.5).astype(np.float32)
    mix[-k:-pad] *= ramp[:, None]; mix[-pad:] = 0
    mix *= LEVEL
    peak = np.abs(mix).max(1); k = int(.006 * SR)                                       # a limiter that sees 6 ms ahead
    need = np.minimum(1, .84 / np.maximum(peak, 1e-6)); low = minimum_filter1d(need, 2 * k + 1); red = np.minimum(uniform_filter1d(low, 2 * k + 1), low * 1.02)
    print('limited', ' '.join(f'{20 * np.log10(red[i * SR:(i + 1) * SR].min()):.0f}' for i in range(int(END))))
    mix = np.clip(mix * red[:, None], -.87, .87)
    mix.astype('<f4').tofile(OUT + '.f32')
LEVEL = .62

# ---------- out ----------
if '--at' in sys.argv:
    now = float(sys.argv[-1]); s = [q for q in shots if q['t'] <= now][-1]
    for i, src in enumerate(frames(s)):
        if s['t'] + i / FPS >= now: break
    cv2.imwrite(sys.argv[1], frame(now, compose(s, src, now))); sys.exit()
OUT = os.path.abspath(sys.argv[1])
if '--stills' in sys.argv:
    cells = []
    for s in shots:
        it = frames(s); n = round(s['n'] * FPS); k = int(n * .5); im = None
        for i, src in enumerate(it):
            if i == k: im = frame(s['t'] + i / FPS, compose(s, src, s['t'] + i / FPS)); break
        im = cv2.resize(im, (384, 216), interpolation=cv2.INTER_AREA)
        cv2.putText(im, f"{s['t']:.1f} {s['clip']} {s['n']:.2f}", (4, 14), 0, .45, (0, 255, 255), 1); cells.append(im)
    while len(cells) % 5: cells.append(np.zeros_like(cells[0]))
    cv2.imwrite(OUT, np.vstack([np.hstack(cells[i:i + 5]) for i in range(0, len(cells), 5)])); sys.exit()

mixdown()
if '--sound' in sys.argv: sys.exit()
enc = subprocess.Popen(['ffmpeg', '-y', '-v', 'error', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-video_size', f'{W}x{H}', '-framerate', str(FPS), '-i', '-',
    '-vf', 'scale=out_color_matrix=bt709:out_range=tv,format=yuv420p', '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '17', '-maxrate', '40M', '-bufsize', '60M', '-threads', '3',
    '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', OUT + '.video.mp4'], stdin=subprocess.PIPE)
i, total = 0, int(END * FPS); k = 0; it = None; black = np.zeros((H, W, 3), np.float32)
live = None
for i in range(total):
    now = i / FPS
    while k < len(shots) and now >= shots[k]['t'] - 1e-6:
        if it: it.close()
        live = shots[k]; it = frames(live); k += 1
    src = next(it, None) if live and now < live['t'] + live['n'] - 1e-6 else None
    enc.stdin.write(frame(now, compose(live, src, now) if src is not None else black.copy()).tobytes())
enc.stdin.close(); enc.wait()
subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', OUT + '.video.mp4', '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-i', OUT + '.f32', '-c:v', 'copy',
    '-c:a', 'aac', '-b:a', '320k', '-movflags', '+faststart', '-shortest', OUT], check=True)
os.remove(OUT + '.video.mp4'); os.remove(OUT + '.f32')
