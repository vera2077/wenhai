"""Merge exam-aligned HSK 1-3 lesson fragments into content.json.

Fragments are authored by separate agents; this script validates them against
the official syllabus word list before replacing the prototype lessons for
levels 1-3. Levels 4-7 are left untouched.
"""

import json
import re
from collections import Counter
from pathlib import Path

try:
    from atomic_write import atomic_write_text
except ModuleNotFoundError:  # package-style invocation
    from tools.atomic_write import atomic_write_text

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


ROOT = Path(__file__).resolve().parents[1]
CONTENT = ROOT / "src" / "ChineseLearningApp" / "Assets" / "Content" / "content.json"
FRAGS = ROOT / "tools" / "content-fragments"
WORDS = ROOT / "tools" / "syllabus" / "hsk1_3_words.json"

FILES = {
    1: ["exam-l1-a.json", "exam-l1-b.json", "exam-l1-c.json"],
    2: ["exam-l2-a.json", "exam-l2-b.json"],
    3: ["exam-l3-a.json", "exam-l3-b.json", "exam-l3-c.json", "exam-l3-d.json", "exam-l3-e.json"],
}
EXPECTED = {1: (15, 300), 2: (10, 200), 3: (25, 500)}


def norm_pinyin(value: str) -> str:
    return "".join(value.split())


def refs_of(lesson):
    refs = [b["audio"] for b in lesson["lecture"]] + [
        i["audio"] for i in lesson["vocabulary"] + lesson["sentences"]
    ]
    for ref in refs:
        validate_audio_name(ref)
    return refs


def main() -> None:
    data = json.loads(CONTENT.read_text(encoding="utf-8"))
    words = json.loads(WORDS.read_text(encoding="utf-8"))

    for level_number, names in FILES.items():
        lessons = []
        for name in names:
            frag = json.loads((FRAGS / name).read_text(encoding="utf-8"))
            if frag["level"] != level_number:
                raise SystemExit(f"{name}: wrong level {frag['level']}")
            if len(frag["lessons"]) != 5:
                raise SystemExit(f"{name}: expected 5 lessons, got {len(frag['lessons'])}")
            lessons.extend(frag["lessons"])
        lessons.sort(key=lambda l: l["id"])
        expected_lessons, expected_words = EXPECTED[level_number]
        if len(lessons) != expected_lessons:
            raise SystemExit(f"level {level_number}: expected {expected_lessons} lessons, got {len(lessons)}")

        expected_ids = [f"exam-l{level_number}-l{n:02d}" for n in range(1, expected_lessons + 1)]
        actual_ids = [l["id"] for l in lessons]
        if actual_ids != expected_ids:
            raise SystemExit(f"level {level_number}: lesson id mismatch: {actual_ids[:3]} ...")

        for lesson in lessons:
            if len(lesson["vocabulary"]) != 20 or len(lesson["sentences"]) != 12:
                raise SystemExit(f"{lesson['id']}: wrong item counts")
            if len(lesson["lecture"]) != 12:
                raise SystemExit(f"{lesson['id']}: expected 12 lecture blocks")
            langs = [b["language"] for b in lesson["lecture"]]
            if langs != ["en", "zh"] * 6:
                raise SystemExit(f"{lesson['id']}: lecture languages do not alternate from en")
            for block in lesson["lecture"]:
                if block["language"] == "en" and not block.get("say"):
                    raise SystemExit(f"{lesson['id']}: English block {block['id']} missing say")
            refs = refs_of(lesson)
            if len(refs) != len(set(refs)):
                raise SystemExit(f"{lesson['id']}: duplicate audio refs within lesson")

        actual_words = [
            (v["hanzi"], norm_pinyin(v["pinyin"]))
            for lesson in lessons for v in lesson["vocabulary"]
        ]
        expected_word_list = [
            (w["word"], norm_pinyin(w["pinyin"]))
            for w in words if w["level"] == level_number
        ]
        if actual_words != expected_word_list:
            for index, (a, e) in enumerate(zip(actual_words, expected_word_list)):
                if a != e:
                    raise SystemExit(f"level {level_number} word {index + 1}: got {a}, expected {e}")
            raise SystemExit(f"level {level_number}: word count {len(actual_words)} != {len(expected_word_list)}")
        print(f"level {level_number}: lessons={len(lessons)} words={len(actual_words)} OK")

        level_obj = next(l for l in data["levels"] if l["number"] == level_number)
        unit = level_obj["units"][0]
        unit["title"] = f"Exam syllabus HSK {level_number}"
        unit["lessons"] = lessons

    all_refs = []
    for level in data["levels"]:
        for unit in level["units"]:
            for lesson in unit["lessons"]:
                all_refs.extend(refs_of(lesson))
    counts = Counter(all_refs)
    if len(counts) != len(all_refs):
        dupes = sorted(ref for ref, count in counts.items() if count > 1)
        raise SystemExit(f"duplicate audio refs after merge: {dupes[:10]}")
    atomic_write_text(CONTENT, json.dumps(data, ensure_ascii=False, indent=2) + "\n")
    print(f"merged: levels={len(data['levels'])} lessons={sum(len(u['lessons']) for l in data['levels'] for u in l['units'])} refs={len(all_refs)}")


if __name__ == "__main__":
    main()
