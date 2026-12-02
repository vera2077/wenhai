"""Merge scoped dictionary-extra fragments into the bundled offline corpus."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
FRAGS = ROOT / "tools" / "content-fragments"
OUT = ROOT / "src" / "ChineseLearningApp" / "Assets" / "Content" / "dictionary-extra.json"
VALID_REGISTERS = {"neutral", "informal", "slang", "vulgar", "archaic"}


def main() -> None:
    paths = sorted(FRAGS.glob("dictionary-extra-*.json"))
    if len(paths) < 3:
        raise SystemExit(f"expected 3 dictionary fragments, found {len(paths)}")
    entries = []
    for path in paths:
        data = json.loads(path.read_text(encoding="utf-8"))
        if data.get("version") != 1:
            raise SystemExit(f"{path.name}: bad version")
        for item in data["entries"]:
            for field in ("hanzi", "pinyin", "english", "register"):
                if not item.get(field):
                    raise SystemExit(f"{path.name}: missing {field}")
            if item["register"] not in VALID_REGISTERS:
                raise SystemExit(f"{path.name}: bad register {item['register']}")
            if item["register"] == "vulgar" and not item.get("note"):
                raise SystemExit(f"{path.name}: vulgar entry without note")
        print(f"{path.name}: entries={len(data['entries'])}")
        entries.extend(data["entries"])

    seen = set()
    unique = []
    for item in entries:
        key = (item["hanzi"], item["pinyin"])
        if key in seen:
            continue
        seen.add(key)
        unique.append(item)

    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(
        json.dumps({"version": 1, "entries": unique}, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    registers = {}
    for item in unique:
        registers[item["register"]] = registers.get(item["register"], 0) + 1
    print(f"merged entries={len(unique)} duplicates={len(entries) - len(unique)} registers={registers}")


if __name__ == "__main__":
    main()
