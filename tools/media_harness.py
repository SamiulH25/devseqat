#!/usr/bin/env python3
"""
Ironfield Media Harness — headless press shots, frame-locked trailer B-roll,
and website asset-pack exporter (with manifest.json for external site repos).
"""
import argparse
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PRESETS_PATH = ROOT / "tools" / "media_presets.json"


def load_presets():
    with open(PRESETS_PATH, "r", encoding="utf-8") as f:
        return json.load(f)


def parse_res(res_str: str):
    parts = res_str.lower().split("x")
    if len(parts) != 2:
        raise ValueError(f"Invalid resolution '{res_str}', expected WxH (e.g. 1920x1080)")
    w, h = int(parts[0]), int(parts[1])
    return w, h


def ensure_built():
    dll = ROOT / "bin" / "Release" / "net10.0" / "Ironfield.dll"
    if not dll.exists():
        print("==> Building Ironfield (Release)...")
        subprocess.run(["dotnet", "build", "-c", "Release"], cwd=ROOT, check=True)


def run_game(env_extra: dict, w: int, h: int, label: str):
    env = os.environ.copy()
    env.update({k: str(v) for k, v in env_extra.items()})
    env["IRONFIELD_RES"] = f"{w}x{h}"
    env.setdefault("IRONFIELD_SAVES", "/tmp/ironfield-media-saves")
    cmd = [
        "xvfb-run", "-a", "-s", f"-screen 0 {w}x{h}x24",
        "dotnet", "run", "-c", "Release", "--no-build"
    ]
    t0 = time.time()
    print(f"==> [{label}] Rendering at {w}x{h}...")
    res = subprocess.run(cmd, cwd=ROOT, env=env, capture_output=True, text=True)
    dt = time.time() - t0
    if res.returncode != 0:
        print(res.stdout[-1200:])
        print(res.stderr[-1200:], file=sys.stderr)
        raise RuntimeError(f"Ironfield exited with code {res.returncode} during '{label}'")
    print(f"    done in {dt:.1f}s")


def ffmpeg_webp_and_thumb(png_path: Path, out_dir: Path, slug: str):
    webp = out_dir / f"{slug}.webp"
    thumb = out_dir / f"{slug}-thumb.webp"
    subprocess.run(
        ["ffmpeg", "-y", "-loglevel", "error", "-i", str(png_path), "-quality", "86", str(webp)],
        check=True
    )
    subprocess.run(
        ["ffmpeg", "-y", "-loglevel", "error", "-i", str(png_path), "-vf", "scale=640:-1", "-quality", "82", str(thumb)],
        check=True
    )
    return webp, thumb


def probe_image(path: Path):
    out = subprocess.check_output([
        "ffprobe", "-v", "error", "-select_streams", "v:0",
        "-show_entries", "stream=width,height", "-of", "json", str(path)
    ], text=True)
    s = json.loads(out)["streams"][0]
    return int(s["width"]), int(s["height"])


def load_manifest(out_dir: Path):
    mp = out_dir / "manifest.json"
    if mp.exists():
        return json.loads(mp.read_text(encoding="utf-8"))
    return {"game": "Ironfield", "generated_at": "", "images": [], "videos": []}


def save_manifest(out_dir: Path, manifest: dict):
    manifest["generated_at"] = time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime())
    (out_dir / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")


def upsert_item(items: list, item: dict):
    items[:] = [x for x in items if x.get("id") != item["id"]]
    items.append(item)


def capture_press_scene(name: str, cfg: dict, out_dir: Path, w: int, h: int, filter_override: str | None, manifest: dict):
    stills_dir = out_dir / "stills"
    stills_dir.mkdir(parents=True, exist_ok=True)
    kind = cfg.get("kind", "battle")
    with tempfile.TemporaryDirectory(prefix=f"ironfield-press-{name}-") as tmp:
        tmp_path = Path(tmp)
        env = dict(cfg.get("env", {}))
        if kind == "battle":
            env["IRONFIELD_SHOTS"] = str(tmp_path)
            if filter_override:
                env["IRONFIELD_PRESS_FILTER"] = filter_override
        elif kind == "campaign":
            env["IRONFIELD_CAMPAIGN_SHOTS"] = str(tmp_path)
        elif kind == "title":
            env["IRONFIELD_TITLE_SHOTS"] = str(tmp_path)
        run_game(env, w, h, f"press:{name}")

        keep = set(cfg.get("keep_files", []))
        pngs = sorted(tmp_path.glob("*.png"))
        if keep:
            pngs = [p for p in pngs if p.name in keep]

        count = 0
        for p in pngs:
            slug = f"{name}-{p.stem}"
            dst_png = stills_dir / f"{slug}.png"
            shutil.copy2(p, dst_png)
            webp, thumb = ffmpeg_webp_and_thumb(dst_png, stills_dir, slug)
            iw, ih = probe_image(dst_png)
            upsert_item(manifest["images"], {
                "id": slug,
                "scene": name,
                "title": f"{cfg.get('title', name)} ({p.stem})",
                "alt": cfg.get("alt", ""),
                "tags": cfg.get("tags", []),
                "width": iw,
                "height": ih,
                "png": f"stills/{dst_png.name}",
                "webp": f"stills/{webp.name}",
                "thumb": f"stills/{thumb.name}",
            })
            count += 1
        print(f"    saved {count} still(s) -> {stills_dir}")


def capture_broll_clip(clip_id: str, preset: str, seconds: float, fps: int, seed: int, env_extra: dict,
                       out_dir: Path, w: int, h: int, keep_raw: bool, meta_info: dict, manifest: dict):
    video_dir = out_dir / "video"
    video_dir.mkdir(parents=True, exist_ok=True)
    raw_dir = Path(tempfile.mkdtemp(prefix=f"ironfield-broll-{clip_id}-"))
    try:
        env = dict(env_extra)
        env["IRONFIELD_BROLL"] = f"{preset}:{seconds}:{fps}:{seed}"
        env["IRONFIELD_BROLL_DIR"] = str(raw_dir)
        run_game(env, w, h, f"broll:{clip_id} ({preset}, {seconds}s @ {fps}fps)")

        meta = json.loads((raw_dir / "meta.json").read_text(encoding="utf-8"))
        rw, rh, rfps = meta["width"], meta["height"], meta["fps"]
        rgba = raw_dir / "frames.rgba"
        if not rgba.exists() or rgba.stat().st_size == 0:
            raise RuntimeError(f"No frames recorded for {clip_id}")

        mp4 = video_dir / f"{clip_id}.mp4"
        webm = video_dir / f"{clip_id}.webm"
        poster_webp = video_dir / f"{clip_id}-poster.webp"
        poster_jpg = video_dir / f"{clip_id}-poster.jpg"

        print(f"    encoding {mp4.name} (H.264 master) & {webm.name} (VP9 web)...")
        raw_in = ["-f", "rawvideo", "-pixel_format", "rgba", "-video_size", f"{rw}x{rh}", "-framerate", str(rfps), "-i", str(rgba)]
        subprocess.run([
            "ffmpeg", "-y", "-loglevel", "error", *raw_in,
            "-c:v", "libx264", "-preset", "medium", "-crf", "17", "-pix_fmt", "yuv420p",
            "-movflags", "+faststart", "-an", str(mp4)
        ], check=True)
        subprocess.run([
            "ffmpeg", "-y", "-loglevel", "error", *raw_in,
            "-c:v", "libvpx-vp9", "-b:v", "0", "-crf", "31", "-deadline", "good", "-cpu-used", "4",
            "-pix_fmt", "yuv420p", "-an", str(webm)
        ], check=True)

        # Grab a poster frame from 45% into the clip
        mid = max(0.0, seconds * 0.45)
        poster_png = raw_dir / "poster.png"
        subprocess.run([
            "ffmpeg", "-y", "-loglevel", "error", "-ss", f"{mid:.2f}", "-i", str(mp4),
            "-vframes", "1", str(poster_png)
        ], check=True)
        subprocess.run([
            "ffmpeg", "-y", "-loglevel", "error", "-i", str(poster_png),
            "-strict", "unofficial", "-q:v", "3", str(poster_jpg)
        ], check=True)
        subprocess.run([
            "ffmpeg", "-y", "-loglevel", "error", "-i", str(poster_png),
            "-c:v", "libwebp", "-quality", "86", str(poster_webp)
        ], check=True)

        upsert_item(manifest["videos"], {
            "id": clip_id,
            "preset": preset,
            "title": meta_info.get("title", clip_id),
            "alt": meta_info.get("alt", ""),
            "tags": meta_info.get("tags", []),
            "width": rw,
            "height": rh,
            "fps": rfps,
            "seconds": seconds,
            "mp4": f"video/{mp4.name}",
            "webm": f"video/{webm.name}",
            "poster_webp": f"video/{poster_webp.name}",
            "poster_jpg": f"video/{poster_jpg.name}",
        })
        print(f"    saved {mp4.name} ({mp4.stat().st_size // 1024} KB), {webm.name} ({webm.stat().st_size // 1024} KB)")
    finally:
        if keep_raw:
            print(f"    kept raw frames at {raw_dir}")
        else:
            shutil.rmtree(raw_dir, ignore_errors=True)


def make_og_card(source_png: Path, out_dir: Path, manifest: dict):
    og = out_dir / "og-card.jpg"
    subprocess.run([
        "ffmpeg", "-y", "-loglevel", "error", "-i", str(source_png),
        "-vf", "scale=1200:630:force_original_aspect_ratio=increase,crop=1200:630",
        "-strict", "unofficial", "-q:v", "3", str(og)
    ], check=True)
    manifest["og_card"] = "og-card.jpg"
    print(f"    wrote OpenGraph card -> {og}")


def cmd_presets(_args):
    data = load_presets()
    print("Press Scenes:")
    for k, v in data["press_scenes"].items():
        print(f"  {k:18s} [{v.get('kind','battle'):8s}]  {v.get('title','')}")
    print("\nB-Roll Clips:")
    for k, v in data["broll_clips"].items():
        print(f"  {k:18s} [{v['preset']:14s}]  {v['seconds']}s @ {v['fps']}fps — {v.get('title','')}")


def cmd_press(args):
    ensure_built()
    data = load_presets()
    w, h = parse_res(args.res or data["default_resolution"])
    out_dir = Path(args.out).resolve()
    out_dir.mkdir(parents=True, exist_ok=True)
    manifest = load_manifest(out_dir)

    scenes = data["press_scenes"]
    targets = list(scenes.keys()) if args.scene == "all" else [s.strip() for s in args.scene.split(",")]
    for name in targets:
        if name not in scenes:
            raise SystemExit(f"Unknown press scene '{name}'. Run 'presets' to list available scenes.")
        capture_press_scene(name, scenes[name], out_dir, w, h, args.filter, manifest)

    save_manifest(out_dir, manifest)
    print(f"==> Manifest updated: {out_dir / 'manifest.json'}")


def cmd_broll(args):
    ensure_built()
    data = load_presets()
    w, h = parse_res(args.res or data["default_resolution"])
    out_dir = Path(args.out).resolve()
    out_dir.mkdir(parents=True, exist_ok=True)
    manifest = load_manifest(out_dir)

    clips = data["broll_clips"]
    if args.preset:
        clip_id = args.name or args.preset
        capture_broll_clip(
            clip_id, args.preset, args.seconds or 5.0, args.fps or 30, args.seed or 7,
            {}, out_dir, w, h, args.keep_raw, {"title": clip_id, "tags": ["custom", "broll"]}, manifest
        )
    else:
        targets = list(clips.keys()) if args.clip == "all" else [c.strip() for c in args.clip.split(",")]
        for name in targets:
            if name not in clips:
                raise SystemExit(f"Unknown b-roll clip '{name}'. Run 'presets' to list available clips.")
            c = clips[name]
            capture_broll_clip(
                name, c["preset"], args.seconds or c["seconds"], args.fps or c["fps"], args.seed or c["seed"],
                c.get("env", {}), out_dir, w, h, args.keep_raw, c, manifest
            )

    save_manifest(out_dir, manifest)
    print(f"==> Manifest updated: {out_dir / 'manifest.json'}")


def cmd_web_kit(args):
    ensure_built()
    data = load_presets()
    w, h = parse_res(args.res or data["default_resolution"])
    out_dir = Path(args.out).resolve()
    out_dir.mkdir(parents=True, exist_ok=True)
    manifest = load_manifest(out_dir)

    # 1. Website hero background video loop
    hero = data["broll_clips"]["hero-loop"]
    capture_broll_clip(
        "hero-loop", hero["preset"], args.seconds or hero["seconds"], args.fps or hero["fps"], hero["seed"],
        hero.get("env", {}), out_dir, w, h, False, hero, manifest
    )
    # 2. Core gallery stills (battle + campaign + title)
    for scene_name in ["golden-hills", "campaign-world", "title-screen"]:
        if scene_name in data["press_scenes"]:
            capture_press_scene(scene_name, data["press_scenes"][scene_name], out_dir, w, h, None, manifest)

    # 3. OpenGraph 1200x630 social card from the first hero battle still
    stills = sorted((out_dir / "stills").glob("golden-hills-*.png"))
    if stills:
        make_og_card(stills[0], out_dir, manifest)

    save_manifest(out_dir, manifest)
    print(f"==> Website kit ready in {out_dir}")
    if args.sync_to:
        sync_dir(out_dir, Path(args.sync_to).resolve(), clean=False)


def sync_dir(src: Path, dst: Path, clean: bool):
    if not src.exists():
        raise SystemExit(f"Source directory does not exist: {src}")
    if clean and dst.exists():
        shutil.rmtree(dst)
    dst.mkdir(parents=True, exist_ok=True)
    copied = 0
    for root, _, files in os.walk(src):
        rel = Path(root).relative_to(src)
        (dst / rel).mkdir(parents=True, exist_ok=True)
        for fn in files:
            # Skip huge lossless PNGs when syncing to web unless user wants all
            shutil.copy2(Path(root) / fn, dst / rel / fn)
            copied += 1
    print(f"==> Synced {copied} file(s) from {src} -> {dst}")


def cmd_sync(args):
    sync_dir(Path(args.src).resolve(), Path(args.to).resolve(), clean=args.clean)


def main():
    p = argparse.ArgumentParser(description="Ironfield Press Shot, B-Roll & Website Media Harness")
    sub = p.add_subparsers(dest="cmd", required=True)

    sub.add_parser("presets", help="List available press scenes and B-roll presets").set_defaults(func=cmd_presets)

    pp = sub.add_parser("press", help="Capture curated press screenshots (PNG + WebP + thumbs)")
    pp.add_argument("--scene", default="golden-hills", help="Scene name, comma-list, or 'all'")
    pp.add_argument("--res", default=None, help="Resolution WxH (default 1920x1080)")
    pp.add_argument("--out", default=str(ROOT / "media" / "press"), help="Output directory")
    pp.add_argument("--filter", default=None, help="Override IRONFIELD_PRESS_FILTER (comma list)")
    pp.set_defaults(func=cmd_press)

    pb = sub.add_parser("broll", help="Record frame-locked cinematic B-roll video (MP4 + WebM + poster)")
    pb.add_argument("--clip", default="clash-orbit", help="Clip name from media_presets.json, comma-list, or 'all'")
    pb.add_argument("--preset", default=None, help="Ad-hoc camera preset (march-dolly, charge-pan, clash-orbit, captain-follow, overlook-crane, hero-loop)")
    pb.add_argument("--name", default=None, help="Output filename stem when using --preset")
    pb.add_argument("--seconds", type=float, default=None, help="Clip duration in seconds")
    pb.add_argument("--fps", type=int, default=None, help="Target framerate (15..60, default 30)")
    pb.add_argument("--seed", type=int, default=None, help="Battle seed")
    pb.add_argument("--res", default=None, help="Resolution WxH (default 1920x1080)")
    pb.add_argument("--out", default=str(ROOT / "media" / "broll"), help="Output directory")
    pb.add_argument("--keep-raw", action="store_true", help="Keep raw RGBA frames directory")
    pb.set_defaults(func=cmd_broll)

    pw = sub.add_parser("web-kit", help="Build full website media bundle (hero loop, gallery, OG card, manifest.json)")
    pw.add_argument("--res", default="1920x1080", help="Resolution WxH")
    pw.add_argument("--seconds", type=float, default=None, help="Override hero-loop duration")
    pw.add_argument("--fps", type=int, default=None, help="Override hero-loop fps")
    pw.add_argument("--out", default=str(ROOT / "media" / "web-kit"), help="Output directory")
    pw.add_argument("--sync-to", default=None, help="Optional external website folder to sync into right after build")
    pw.set_defaults(func=cmd_web_kit)

    ps = sub.add_parser("sync", help="Sync a generated media bundle into an external website folder")
    ps.add_argument("--from", dest="src", default=str(ROOT / "media" / "web-kit"), help="Source media bundle")
    ps.add_argument("--to", required=True, help="Destination path in your website repo (e.g. ../site/public/media)")
    ps.add_argument("--clean", action="store_true", help="Wipe destination folder before copying")
    ps.set_defaults(func=cmd_sync)

    args = p.parse_args()
    args.func(args)


if __name__ == "__main__":
    main()
