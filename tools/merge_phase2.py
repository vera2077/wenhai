"""One-off merge of tools/content-fragments/phase2.json into content.json."""

import json
import re
from collections import Counter
from pathlib import Path

try:
    from atomic_write import atomic_write_text
except ModuleNotFoundError:  # package-style invocation
    from tools.atomic_write import atomic_write_text

ROOT = Path(__file__).resolve().parents[1]
CONTENT = ROOT / "src" / "ChineseLearningApp" / "Assets" / "Content" / "content.json"
FRAGMENT = ROOT / "tools" / "content-fragments" / "phase2.json"

MAX_JSON_BYTES = 64 * 1024 * 1024  # 64 MiB input cap
MAX_DEPTH = 32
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


def check_size(path: Path) -> None:
    """Refuse inputs larger than MAX_JSON_BYTES."""
    if path.stat().st_size > MAX_JSON_BYTES:
        raise SystemExit(f"Input too large: {path} exceeds {MAX_JSON_BYTES} bytes")


def check_depth(value, depth: int = 0) -> None:
    """Refuse JSON nested deeper than MAX_DEPTH."""
    if depth > MAX_DEPTH:
        raise SystemExit(f"JSON nesting depth exceeds {MAX_DEPTH}")
    if isinstance(value, dict):
        for item in value.values():
            check_depth(item, depth + 1)
    elif isinstance(value, list):
        for item in value:
            check_depth(item, depth + 1)


check_size(CONTENT)
check_size(FRAGMENT)
content = json.loads(CONTENT.read_text(encoding="utf-8"))
fragment = json.loads(FRAGMENT.read_text(encoding="utf-8"))
check_depth(content)
check_depth(fragment)

units = {
    unit["id"]: unit
    for level in content["levels"]
    for unit in level["units"]
}

appended = []
for key, lessons in fragment.items():
    target_id = key if key in units else key.replace("-", "")
    if target_id not in units:
        raise SystemExit(f"No unit found for fragment key {key!r} (tried {target_id!r})")
    unit = units[target_id]
    existing = {lesson["id"] for lesson in unit["lessons"]}
    for lesson in lessons:
        if lesson["id"] in existing:
            continue
        unit["lessons"].append(lesson)
        appended.append((target_id, lesson["id"]))

audio = []
for level in content["levels"]:
    for unit in level["units"]:
        for lesson in unit["lessons"]:
            for block in lesson["lecture"]:
                audio.append(validate_audio_name(block["audio"]))
            for item in lesson["vocabulary"] + lesson["sentences"]:
                audio.append(validate_audio_name(item["audio"]))

counts = Counter(audio)
if len(counts) != len(audio):
    dupes = sorted(a for a, count in counts.items() if count > 1)
    raise SystemExit(f"Duplicate audio refs: {dupes[:10]}")

atomic_write_text(
    CONTENT, json.dumps(content, ensure_ascii=False, indent=2) + "\n"
)
print(f"Appended {len(appended)} lessons: {appended}")
print(f"Levels: {[level['number'] for level in content['levels']]}")
print(f"Lessons total: {sum(len(u['lessons']) for l in content['levels'] for u in l['units'])}")
print(f"Audio refs: {len(audio)}, unique: {len(set(audio))}")
