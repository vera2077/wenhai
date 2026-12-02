"""Build a compact offline full dictionary from CC-CEDICT and ECDICT."""
import csv, gzip, json, os, re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DATA = Path(os.environ.get("WENHAI_DICTIONARY_DATA", ROOT / "tools" / "datasets"))
OUT = ROOT / "src" / "ChineseLearningApp" / "Assets" / "Content" / "dictionary-full.json"

for name in ("cedict.gz", "ecdict.csv"):
    if not (DATA / name).is_file():
        sys.exit(f"missing {DATA / name}; see README section 'Full dictionary'")
CJK = re.compile(r"[\u3400-\u9fff]+")

def clean(s):
    return re.sub(r"\s+", " ", (s or "").replace("{", "").replace("}", "")).strip()

entries = []
seen = set()

def add(hanzi, pinyin, english, source):
    h, p, e = clean(hanzi), clean(pinyin), clean(english)
    if not h or not e:
        return
    key = (h, p)
    if key in seen:
        return
    seen.add(key)
    entries.append({"hanzi": h, "pinyin": p, "english": e[:240], "source": source})

# CC-CEDICT: trad simp /pinyin/definitions
with gzip.open(DATA / "cedict.gz", "rt", encoding="utf-8", errors="replace") as f:
    for line in f:
        if line.startswith("#") or "/" not in line:
            continue
        try:
            left, rest = line.split("/", 1)
            simp = left.split()[1]
            pinyin, defs = rest.split("/", 1)
        except (IndexError, ValueError):
            continue
        defs = defs.split("/")[0]
        add(simp, pinyin, defs, "cedict")

# ECDICT: invert English headword -> Chinese translations
with open(DATA / "ecdict.csv", "r", encoding="utf-8", errors="replace", newline="") as f:
    reader = csv.DictReader(f)
    for row in reader:
        word = clean(row.get("word"))
        trans = clean(row.get("translation"))
        if not word or not trans:
            continue
        pieces = [clean(p) for p in re.split(r"[;,，；]", trans) if CJK.search(p)]
        for piece in pieces[:2]:
            zh = CJK.findall(piece)
            if not zh:
                continue
            add(zh[0], "", word, "ecdict")

OUT.parent.mkdir(parents=True, exist_ok=True)
OUT.write_text(json.dumps({"version": 1, "entries": entries}, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
print("entries", len(entries), "bytes", OUT.stat().st_size)
for src in ("cedict", "ecdict"):
    print(src, sum(1 for e in entries if e["source"] == src))
