"""Merge exam-aligned HSK 4-7 lesson fragments into content.json.

Fragments are authored by separate agents; this script validates them against
the official syllabus word list before replacing the prototype lessons for
levels 4-7. Levels 1-3 are left untouched.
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
WORDS = ROOT / "tools" / "syllabus" / "hsk4_7_words.json"

EXPECTED = {4: (34, 1000), 5: (54, 1600), 6: (60, 1800), 7: (140, 5600)}
WORDS_PER_LESSON = {4: 30, 5: 30, 6: 30, 7: 40}


def norm_pinyin(value: str) -> str:
    return "".join(value.split())


def refs_of(lesson):
    refs = [b["audio"] for b in lesson["lecture"]] + [
        i["audio"] for i in lesson["vocabulary"] + lesson["sentences"]
    ]
    for ref in refs:
        validate_audio_name(ref)
    return refs


def expected_word_count(level: int, lesson_index: int) -> int:
    total = EXPECTED[level][0]
    regular = WORDS_PER_LESSON[level]
    if (lesson_index + 1) * regular <= EXPECTED[level][1]:
        return regular
    return EXPECTED[level][1] - lesson_index * regular


def main() -> None:
    data = json.loads(CONTENT.read_text(encoding="utf-8"))
    words = json.loads(WORDS.read_text(encoding="utf-8"))

    for level_number, (expected_lessons, expected_words) in EXPECTED.items():
        paths = sorted(FRAGS.glob(f"exam-l{level_number}-*.json"))
        if not paths:
            raise SystemExit(f"level {level_number}: no fragment files found")
        lessons = []
        for path in paths:
            frag = json.loads(path.read_text(encoding="utf-8"))
            if frag["level"] != level_number:
                raise SystemExit(f"{path.name}: wrong level {frag['level']}")
            lessons.extend(frag["lessons"])
        lessons.sort(key=lambda l: int(l["id"].rsplit("-l", 1)[1]))
        if len(lessons) != expected_lessons:
            raise SystemExit(f"level {level_number}: expected {expected_lessons} lessons, got {len(lessons)}")

        expected_ids = [f"exam-l{level_number}-l{n:02d}" for n in range(1, expected_lessons + 1)]
        actual_ids = [l["id"] for l in lessons]
        if actual_ids != expected_ids:
            for index, (a, e) in enumerate(zip(actual_ids, expected_ids)):
                if a != e:
                    raise SystemExit(f"level {level_number} lesson id {index+1}: got {a}, expected {e}")
            raise SystemExit(f"level {level_number}: lesson id count {len(actual_ids)} != {len(expected_ids)}")

        for lesson in lessons:
            index = int(lesson["id"].split("-l")[-1]) - 1
            want_words = expected_word_count(level_number, index)
            if len(lesson["vocabulary"]) != want_words:
                raise SystemExit(f"{lesson['id']}: expected {want_words} vocab, got {len(lesson['vocabulary'])}")
            if len(lesson["sentences"]) != 12:
                raise SystemExit(f"{lesson['id']}: expected 12 sentences, got {len(lesson['sentences'])}")
            if len(lesson["lecture"]) != 12:
                raise SystemExit(f"{lesson['id']}: expected 12 lecture blocks, got {len(lesson['lecture'])}")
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
        print(f"level {level_number}: lessons={len(lessons)} words={len(actual_words)} fragments={len(paths)} OK")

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
    total_lessons = sum(len(u["lessons"]) for l in data["levels"] for u in l["units"])
    print(f"merged: levels={len(data['levels'])} lessons={total_lessons} refs={len(all_refs)}")


if __name__ == "__main__":
    main()
