# HSK 3.0 coverage reconsideration

Status: **Full 2025 exam-syllabus coverage implemented — 338 lessons, 11,000 official headwords (HSK 1–7, with the 7–9 band exposed as level 7)**

## Implemented 2026-11-27

User decisions: use the **2025 exam syllabus** word list; complete **HSK 1–3
first**; allow official headwords with pinyin and part of speech as factual
study targets while keeping every definition, example sentence and lecture
block original.

- [x] Extracted the official headword list from the HSK 3.0 考试大纲 PDF:
  `tools/extract_syllabus.py` → 1,000 entries, counts 300 / 200 / 500, no
  missing sort numbers. Stored at `tools/syllabus/hsk1_3_words.json`.
- [x] Authored 50 exam-aligned lessons in 10 scoped fragments under
  `tools/content-fragments/exam-l*.json` (20 words, 12 sentences, 12 lecture
  blocks per lesson; `say` respellings on English blocks).
- [x] Merged via `tools/merge_exam_content.py`: HSK 1–3 now have 15 / 10 / 25
  lessons covering all 1,000 words in syllabus order; HSK 4–7 unchanged.
- [x] Generated 2,200 new MP3s; corpus now 2,464 refs, 0 missing.
- [x] Build green (0 warnings, 0 errors); UI smoke counted 15 / 10 / 25
  lessons reachable for HSK 1 / 2 / 3; no exception log.

### HSK 4–7 implemented 2026-11-27 (second pass)

The same 2025-syllabus approach was extended to every remaining band. The
combined HSK 7–9 band is exposed in the app as level 7.

- [x] `tools/extract_syllabus_4_7.py` → `tools/syllabus/hsk4_7_words.json` with
  10,000 official headwords: L4 1,000 / L5 1,600 / L6 1,800 / L7 5,600, numbers
  1001–11000, no missing sort numbers.
- [x] Authored 238 exam-aligned lessons across 58 scoped fragments
  (`tools/content-fragments/exam-l{4,5,6,7}-*.json`): 30 words per lesson for
  L4–L6, 40 for L7; 12 original sentences and 12 alternating lecture blocks per
  lesson, with `say` respellings on English blocks.
- [x] Merged via `tools/merge_exam_content_4_7.py`: levels 1–3 untouched,
  levels 4–7 replaced (34 / 54 / 60 / 140 lessons), all 10,000 headwords in
  syllabus order. Total: **338 lessons, 19,112 audio references**.
- [x] Narration generated with the hardened, retrying generator (14,880 new
  clips, 4,232 reused, 0 failed). All 19,112 references resolve in source assets
  and build output; build is green and the UI smoke test passes.

Remaining gap to *complete* exam preparation: first-class grammar-point and
recognition-character tracking (the word list itself is fully covered). See the
phasing proposal below for the original sizing analysis.

## Finding

At the start of this work the app had 15 lessons × 15 vocabulary items = 225
slots (223 unique hanzi) — smaller than HSK 1 alone under either HSK 3.0 word
list, a prototype slice rather than exam preparation.

"HSK 3.0" refers to two different word inventories:

| Document | L1 | L2 | L3 | L4 | L5 | L6 | L7–9 | Total |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 2021 standard GF0025-2021 (cumulative) | 500 | 1,272 | 2,245 | 3,245 | 4,316 | 5,456 | 11,092 | 11,092 |
| 2025 exam syllabus (cumulative) | 300 | 500 | 1,000 | 2,000 | 3,600 | 5,400 | 11,000 | 11,000 |
| New words at each level, exam syllabus | 300 | 200 | 500 | 1,000 | 1,600 | 1,800 | 5,600 | — |

The 2025 syllabus (published November 2025, implemented for the new exam) is the
list the exam is written from; the 2021 standard is a teaching framework and is
not the exam list. Sources: the official HSK 考试大纲 PDF, chinesetest.cn's
syllabus vocabulary pages, and a 2023 comparative study in the Journal of
Linguistics and Communication Studies. Reporting on the exact exam switchover
date varies, so confirm the operative list at chinesetest.cn before committing.

The standard also specifies recognition characters (246/371/655/1,096/1,527/1,940/3,088
cumulative) and grammar points; the app currently tracks neither as first-class
data.

## What "enough" looks like

Assuming only new words are introduced per lesson, and a manageable load per
lesson (20 words at elementary levels, 30 at intermediate, 40 at advanced):

| Level | New words (exam) | Cumulative | Words / lesson | Lessons needed |
| --- | --- | --- | --- | --- |
| 1 | 300 | 300 | 20 | 15 |
| 2 | 200 | 500 | 20 | 10 |
| 3 | 500 | 1,000 | 20 | 25 |
| 4 | 1,000 | 2,000 | 30 | 34 |
| 5 | 1,600 | 3,600 | 30 | 54 |
| 6 | 1,800 | 5,400 | 30 | 60 |
| 7–9 | 5,600 | 11,000 | 40 | 140 |
| **Total** | **11,000** | | | **338** |

Targeting the 2021 standard instead yields **362 lessons** (25/39/49/34/36/38/141).
Keeping 15 words per lesson would require ~736 lessons, which is why the present
content density has to rise.

Per lesson, exam-oriented coverage should include:

- 12–16 lecture blocks (now 12), including grammar/usage explanation.
- 12–20 example sentences (now 12), so most new words appear in context.
- A question bank of at least 3× the new-word count across recognition,
  meaning, pinyin and sentence completion (currently 10 questions per session,
  including a sentence-gap type).
- Each word reused in review; current mastery threshold is 3/4 across three
  skills.

## Scale implications

- 338 lessons × roughly 45–50 audio clips per lesson ≈ 15,000–17,000 MP3s,
  versus 495 in the original prototype. Generation and packaging time grew from
  minutes to hours, and the audio bundle grew from ~10 MB to several hundred MB.
- The chosen strategy keeps one clip per word/sentence/block (simple, large) and
  accepts the larger bundle; the app works fully offline with no streaming.

## Phasing (all three phases now implemented)

1. **Elementary complete (exam list):** HSK 1–3, 50 lessons, 1,000 words. ✅
2. **Intermediate complete:** HSK 4–6, 148 lessons, +4,400 words. ✅
3. **Advanced band:** HSK 7–9, 140 lessons, +5,600 words (exposed as app level 7). ✅

## Content-licensing constraint

The app's hard invariant says HSK lists are a scope reference and content must
be original. True exam coverage requires the official headwords as study
targets. Proposal: use the official headword + pinyin + part of speech as
minimal factual target metadata, and author every definition, explanation,
sentence and lecture block originally. This needs explicit approval because it
relaxes the current invariant.
