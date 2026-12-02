"""Extract HSK 4-7 headwords from the official HSK exam syllabus PDF.

Usage:
  python tools/extract_syllabus_4_7.py <syllabus.pdf> <output.json> [reference.json]

Only factual target metadata is kept: sort number, level, headword, pinyin,
part of speech. All explanations and example sentences are authored separately.
Level 7 covers the combined HSK 7-9 band in the 2025 exam syllabus.

Extraction is fail-closed: counts, numbering, headword/pinyin shape and an exact
comparison against the checked-in reference list must all pass before anything
is written. On failure nothing is written and the exit code is 1.
"""

import json
import re
import sys
from pathlib import Path

import pypdf

try:
    from atomic_write import atomic_write_text
except ModuleNotFoundError:  # package-style invocation
    from tools.atomic_write import atomic_write_text

LEVEL_FIELD = r"(?:\d+(?:[-—]\d+)?(?:（[\d\-—]+）)*|\d+（\d+[-—]\d+）)"
LINE = re.compile(rf"^(\d+)\s+({LEVEL_FIELD})\s+(\S+)\s+(.+)$")
WRAP = re.compile(rf"(?<=）)(?=\d+\s+{LEVEL_FIELD}\s)")
CJK = re.compile(r"[\u3400-\u9fff]")
LEVELS = (4, 5, 6, 7)
EXPECTED = {4: 1000, 5: 1600, 6: 1800, 7: 5600}
MAX_PDF_BYTES = 30 * 1024 * 1024  # 30 MiB cap
MAX_PAGES = 400

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_REFERENCE = ROOT / "tools" / "syllabus" / "hsk4_7_words.json"
EXPECTED_TOTAL = 10000
NUMBER_RANGE = range(1001, EXPECTED_TOTAL + 1001)
BANDS = ((1001, 2000, 4), (2001, 3600, 5), (3601, 5400, 6), (5401, 11000, 7))


def is_pos(token: str) -> bool:
    return bool(CJK.search(token))


def parse_line(line: str):
    m = LINE.match(line.strip())
    if not m:
        return None
    number, level_field, word, rest = m.groups()
    level = int(level_field[0])
    if level not in LEVELS:
        return None
    tokens = rest.split()
    pinyin_tokens = []
    for token in tokens:
        if is_pos(token):
            break
        pinyin_tokens.append(token)
    pinyin = " ".join(pinyin_tokens)
    pos = " ".join(tokens[len(pinyin_tokens) :])
    word = re.sub(r"\d+$", "", word)
    return {
        "number": int(number),
        "level": level,
        "word": word,
        "pinyin": pinyin,
        "pos": pos,
    }


def fail(message: str) -> None:
    """Report a validation failure without writing and exit with status 1."""
    print(f"ERROR: {message}", file=sys.stderr, flush=True)
    sys.exit(1)


def load_reference(path: Path) -> dict[int, dict]:
    """Load the trusted headword/pinyin list used to validate the extraction."""
    if not path.is_file():
        fail(f"reference word list not found: {path}")
    try:
        rows = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, ValueError) as exc:
        fail(f"cannot read reference word list {path}: {exc}")
    if not isinstance(rows, list):
        fail(f"reference word list is not a JSON list: {path}")
    by_number: dict[int, dict] = {}
    for row in rows:
        if not isinstance(row, dict) or not isinstance(row.get("number"), int):
            fail(f"invalid reference row in {path}: {row!r}")
        by_number[row["number"]] = row
    return by_number


def expected_level(number: int) -> int | None:
    for start, end, level in BANDS:
        if start <= number <= end:
            return level
    return None


def validate(rows: list[dict], reference: dict[int, dict]) -> dict[int, int]:
    """Fail closed unless the extraction exactly matches the expected syllabus."""
    counts = {level: sum(r["level"] == level for r in rows) for level in LEVELS}
    if len(rows) != EXPECTED_TOTAL:
        fail(f"expected {EXPECTED_TOTAL} headwords, extracted {len(rows)}")
    for level, expected in EXPECTED.items():
        if counts[level] != expected:
            fail(f"level {level}: expected {expected} headwords, extracted {counts[level]}")

    numbers = [r["number"] for r in rows]
    unique_numbers = set(numbers)
    if len(unique_numbers) != len(numbers):
        fail("duplicate sort numbers in extracted rows")
    missing = [n for n in NUMBER_RANGE if n not in unique_numbers]
    if missing:
        fail(f"missing {len(missing)} sort numbers: {missing[:20]}")
    out_of_range = sorted(n for n in unique_numbers if n not in NUMBER_RANGE)
    if out_of_range:
        fail(f"{len(out_of_range)} sort numbers outside 1001-{EXPECTED_TOTAL + 1000}: {out_of_range[:20]}")

    mismatches = []
    for row in rows:
        number = row["number"]
        level = expected_level(number)
        if level is None or row["level"] != level:
            fail(f"number {number}: level {row['level']} does not match its syllabus band")
        word, pinyin = row["word"], row["pinyin"]
        if not isinstance(word, str) or not CJK.search(word) or any(c.isspace() for c in word):
            fail(f"number {number}: invalid headword {word!r}")
        if not isinstance(pinyin, str) or not pinyin.strip() or CJK.search(pinyin):
            fail(f"number {number}: invalid pinyin {pinyin!r} for headword {word!r}")
        want = reference.get(number)
        if want is None:
            fail(f"number {number}: absent from reference word list")
        if (word, pinyin) != (want.get("word"), want.get("pinyin")):
            mismatches.append((number, word, pinyin, want.get("word"), want.get("pinyin")))
    if mismatches:
        preview = "; ".join(
            f"#{n}: {word}/{pinyin} != {want_word}/{want_pinyin}"
            for n, word, pinyin, want_word, want_pinyin in mismatches[:10]
        )
        fail(f"{len(mismatches)} headword/pinyin mismatches vs reference: {preview}")
    return counts


def main() -> None:
    if len(sys.argv) not in (3, 4):
        fail("usage: python tools/extract_syllabus_4_7.py <syllabus.pdf> <output.json> [reference.json]")
    pdf_path = Path(sys.argv[1])
    out_path = Path(sys.argv[2])
    reference_path = Path(sys.argv[3]) if len(sys.argv) == 4 else DEFAULT_REFERENCE
    if not pdf_path.is_file():
        fail(f"Not a regular file: {pdf_path}")
    if pdf_path.stat().st_size > MAX_PDF_BYTES:
        fail(f"PDF too large: {pdf_path} exceeds {MAX_PDF_BYTES} bytes")
    reference = load_reference(reference_path)
    try:
        reader = pypdf.PdfReader(str(pdf_path))
        if len(reader.pages) > MAX_PAGES:
            fail(f"PDF has too many pages: {len(reader.pages)} > {MAX_PAGES}")
        seen = set()
        rows = []
        for page in reader.pages:
            text = page.extract_text() or ""
            for raw in text.splitlines():
                for piece in WRAP.split(raw):
                    row = parse_line(piece)
                    if not row or row["number"] in seen:
                        continue
                    seen.add(row["number"])
                    rows.append(row)
    except SystemExit:
        raise
    except Exception as exc:
        fail(f"Failed to parse PDF {pdf_path}: {exc}")
    rows.sort(key=lambda r: r["number"])
    if not rows:
        fail(f"No headwords extracted from {pdf_path}; check the PDF format")
    counts = validate(rows, reference)

    atomic_write_text(out_path, json.dumps(rows, ensure_ascii=False, indent=2))
    print("extracted", len(rows), "counts", counts)
    print("first", rows[0])
    print("last", rows[-1])
    for level in LEVELS:
        print(f"level {level}: expected {EXPECTED[level]} got {counts[level]} OK")
    print("headword/pinyin: OK (matches reference)")


if __name__ == "__main__":
    main()
