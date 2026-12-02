"""Re-encode narration MP3s at a lower bitrate without changing content refs.

Keeps the original clips in a backup folder outside Assets, so the change is
reversible. Default target is 32 kbps mono / 24 kHz, matching the existing
speech format but roughly a third smaller.
"""

import argparse
import json
import re
import shutil
import subprocess
import sys
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CONTENT = ROOT / "src" / "ChineseLearningApp" / "Assets" / "Content" / "content.json"
AUDIO = ROOT / "src" / "ChineseLearningApp" / "Assets" / "Audio"
TMP = ROOT / "tools" / ".audio-optimize-tmp"
NAME_RE = re.compile(r"^[A-Za-z0-9_-]+\.mp3$")


def ffmpeg_path() -> str:
    try:
        import imageio_ffmpeg
        return imageio_ffmpeg.get_ffmpeg_exe()
    except Exception:
        found = shutil.which("ffmpeg")
        if found:
            return found
    raise SystemExit("ffmpeg not found: install imageio-ffmpeg or put ffmpeg on PATH")


def collect_refs() -> list[str]:
    data = json.loads(CONTENT.read_text(encoding="utf-8"))
    names: list[str] = []
    for level in data["levels"]:
        for unit in level["units"]:
            for lesson in unit["lessons"]:
                names.extend(block["audio"] for block in lesson["lecture"])
                names.extend(item["audio"] for item in lesson["vocabulary"] + lesson["sentences"])
    for name in names:
        if not isinstance(name, str) or not NAME_RE.fullmatch(name):
            raise SystemExit(f"Invalid audio reference: {name!r}")
    if len(set(names)) != len(names):
        raise SystemExit("Duplicate audio references in content.json")
    return names


def encode(src: Path, dst: Path, ffmpeg: str, bitrate: int) -> None:
    temp = dst.with_name(f"{dst.name}.{uuid.uuid4().hex}.tmp.mp3")
    cmd = [
        ffmpeg, "-hide_banner", "-loglevel", "error", "-y",
        "-i", str(src), "-c:a", "libmp3lame", "-b:a", f"{bitrate}k",
        "-ar", "24000", "-ac", "1", str(temp),
    ]
    proc = subprocess.run(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
    if proc.returncode != 0 or not temp.exists() or temp.stat().st_size == 0:
        temp.unlink(missing_ok=True)
        raise RuntimeError(f"encode failed for {src.name}: {proc.stderr.decode('utf-8', 'replace')[:300]}")
    temp.replace(dst)


def verify_bitrate(path: Path, expected: int) -> None:
    try:
        from mutagen.mp3 import MP3
        actual = int(MP3(path).info.bitrate / 1000)
        if abs(actual - expected) > 1:
            raise RuntimeError(f"unexpected bitrate {actual} kbps in {path.name}")
    except ImportError:
        pass


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--bitrate", type=int, default=32)
    ap.add_argument("--backup-dir", default=str(ROOT / "tools" / "audio-backup-48k"))
    ap.add_argument("--dry-run", action="store_true")
    args = ap.parse_args()

    ffmpeg = ffmpeg_path()
    names = collect_refs()
    sources = [AUDIO / name for name in names]
    missing = [str(p) for p in sources if not p.is_file() or p.stat().st_size == 0]
    if missing:
        raise SystemExit(f"Missing or empty source clips: {missing[:10]}")

    before = sum(p.stat().st_size for p in sources)
    if TMP.exists():
        shutil.rmtree(TMP)
    TMP.mkdir(parents=True)
    done = 0
    try:
        for src in sources:
            encode(src, TMP / src.name, ffmpeg, args.bitrate)
            done += 1
            if done % 500 == 0:
                print(f"encoded {done}/{len(sources)}", flush=True)
        outputs = list(TMP.glob("*.mp3"))
        if len(outputs) != len(sources):
            raise RuntimeError(f"expected {len(sources)} outputs, found {len(outputs)}")
        verify_bitrate(outputs[0], args.bitrate)
        verify_bitrate(outputs[-1], args.bitrate)
        after = sum(p.stat().st_size for p in outputs)
    except Exception:
        shutil.rmtree(TMP, ignore_errors=True)
        raise

    print(f"clips={len(sources)} before_MB={before / 1048576:.1f} after_MB={after / 1048576:.1f} saved={100 * (1 - after / before):.1f}%")
    if args.dry_run:
        shutil.rmtree(TMP, ignore_errors=True)
        print("dry run: source audio untouched")
        return

    backup = Path(args.backup_dir)
    if backup.exists():
        raise SystemExit(f"Backup folder already exists; choose another --backup-dir: {backup}")
    backup.parent.mkdir(parents=True, exist_ok=True)
    try:
        AUDIO.rename(backup)
        TMP.rename(AUDIO)
    except Exception:
        if backup.exists() and not AUDIO.exists():
            backup.rename(AUDIO)
        raise
    print(f"applied: original clips backup at {backup}")


if __name__ == "__main__":
    main()
