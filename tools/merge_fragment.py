"""One-off merge of the HSK 3-7 content fragment into content.json."""

import json
import re
from pathlib import Path

try:
    from atomic_write import atomic_write_text
except ModuleNotFoundError:  # package-style invocation
    from tools.atomic_write import atomic_write_text

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT / "src" / "ChineseLearningApp" / "Assets" / "Content" / "content.json"
FRAG = ROOT / "tools" / "content-fragments" / "levels3-7.json"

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


def validate_all_audio(data: dict) -> None:
    """Validate every audio reference in every lesson before writing."""
    for level in data["levels"]:
        for unit in level["units"]:
            for lesson in unit["lessons"]:
                for block in lesson["lecture"]:
                    validate_audio_name(block["audio"])
                for item in lesson["vocabulary"] + lesson["sentences"]:
                    validate_audio_name(item["audio"])


check_size(BASE)
check_size(FRAG)
base_text = BASE.read_text(encoding="utf-8")
frag_text = FRAG.read_text(encoding="utf-8")

start = frag_text.index('    {\n      "number": 3,')
end = frag_text.rindex("\n  ]\n}\n")
block = frag_text[start:end]

marker = "\n  ]\n}\n"
assert base_text.endswith(marker), "unexpected content.json ending"
merged = base_text[: -len(marker)] + ",\n" + block + marker

data = json.loads(merged)
check_depth(data)
validate_all_audio(data)
assert [lv["number"] for lv in data["levels"]] == [1, 2, 3, 4, 5, 6, 7]
atomic_write_text(BASE, merged)
print("levels:", [lv["number"] for lv in data["levels"]])
print("written bytes:", len(merged.encode("utf-8")))
