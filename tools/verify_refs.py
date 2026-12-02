"""Verify every content audio reference exists in assets and build output."""

import json
import re
import sys
from pathlib import Path

_AUDIO_NAME_RE = re.compile(r"^[A-Za-z0-9_-]+\.mp3$")


def validate_audio_name(name: str) -> str:
    """Return *name* if it is a bare, safe .mp3 filename, else exit."""
    if (
        not isinstance(name, str)
        or _AUDIO_NAME_RE.fullmatch(name) is None
        or ".." in name
        or "/" in name
        or "\\" in name
        or Path(name).is_absolute()
    ):
        raise SystemExit(f"Invalid audio filename: {name!r}")
    return name


ROOT = Path(__file__).resolve().parents[1] / "src" / "ChineseLearningApp"


def find_build_audio(explicit: str | None) -> Path:
    """Locate the built Audio directory (explicit arg, else Debug under bin)."""
    if explicit:
        candidate = Path(explicit)
        if candidate.name == "content.json":
            candidate = candidate.parent.parent / "Audio"
        elif candidate.name != "Audio":
            candidate = candidate / "Assets" / "Audio"
    else:
        bin_dir = ROOT / "bin"
        # Auto-discovery is Debug-only and sorted: a stale Release output must
        # never be verified by accident. Pass an explicit path for Release.
        found = sorted(
            p
            for p in bin_dir.glob("**/Assets/Content/content.json")
            if any(part.lower() == "debug" for part in p.parts)
        )
        if not found:
            raise SystemExit(
                f"No Debug build content.json found under {bin_dir}; "
                "build Debug or pass an explicit build output directory"
            )
        candidate = found[0].parent.parent / "Audio"
    if not candidate.is_dir():
        raise SystemExit(f"Build audio directory not found: {candidate}")
    return candidate


data = json.loads((ROOT / "Assets" / "Content" / "content.json").read_text(encoding="utf-8"))
refs = []
lessons = []
for level in data["levels"]:
    for unit in level["units"]:
        for lesson in unit["lessons"]:
            lessons.append(lesson["id"])
            refs.extend(block["audio"] for block in lesson["lecture"])
            refs.extend(item["audio"] for item in lesson["vocabulary"] + lesson["sentences"])

for name in refs:
    validate_audio_name(name)

src = ROOT / "Assets" / "Audio"
paths = [arg for arg in sys.argv[1:] if not arg.startswith("--")]
out = find_build_audio(paths[0] if paths else None)
missing_src = [name for name in refs if not (src / name).is_file()]
missing_out = [name for name in refs if not (out / name).is_file()]

print(f"levels={len(data['levels'])} lessons={len(lessons)}")
if "--verbose" in sys.argv:
    print(f"lesson ids: {lessons}")
print(f"refs={len(refs)} unique={len(set(refs))}")
print(f"missing_src={len(missing_src)} {missing_src[:5]}")
print(f"missing_out={len(missing_out)} {missing_out[:5]}")
if missing_src or missing_out:
    sys.exit(1)
