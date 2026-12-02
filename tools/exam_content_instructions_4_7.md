# Exam-aligned lesson authoring instructions (HSK 4–7)

These lessons complete the 2025 exam syllabus for the intermediate and advanced
bands. HSK 7 is the combined HSK 7–9 band (levels 7, 8 and 9 are one band in the
official syllabus; this app exposes it as level 7).

Each assigned fragment file must contain exactly this shape:

```json
{
  "level": 4,
  "unitId": "hsk4-u1",
  "lessons": [ { ... lesson objects ... } ]
}
```

`unitId` is `hsk4-u1`, `hsk5-u1`, `hsk6-u1` or `hsk7-u1` per the assigned level.

## Lesson object (exact fields)

```json
{
  "id": "exam-l4-l01",
  "title": "Original lesson title",
  "lecture": [ 12 block objects ],
  "vocabulary": [ N vocab objects ],
  "sentences": [ 12 sentence objects ]
}
```

## Level plan and word ranges

Word numbers refer to `tools/syllabus/hsk4_7_words.json` (global syllabus sort
numbers). Use the assigned entries **in order**, with no omissions or reordering.

| Level | Syllabus numbers | Total words | Lessons | Words per lesson |
| --- | --- | --- | --- | --- |
| 4 | 1001–2000 | 1,000 | 34 | 30 for lessons 01–33, 10 for lesson 34 |
| 5 | 2001–3600 | 1,600 | 54 | 30 for lessons 01–53, 10 for lesson 54 |
| 6 | 3601–5400 | 1,800 | 60 | 30 for all lessons |
| 7 | 5401–11000 | 5,600 | 140 | 40 for all lessons |

Lesson ids are zero-padded by level and lesson number, e.g. `exam-l4-l01` …
`exam-l4-l34`, `exam-l7-l140`. A fragment normally holds 5 consecutive lessons;
the final fragment of a level may hold fewer.

## Vocabulary

For each assigned word:

- `id`: `v1` … `vN` (N = word count for that lesson)
- `hanzi`: the syllabus headword exactly (strip any homograph subscript digit)
- `pinyin`: the syllabus pinyin exactly
- `english`: a short original English gloss (not copied from a dictionary)
- `audio`: `<lesson-id>-v1.mp3` … `<lesson-id>-vN.mp3`

If a headword repeats with a different reading in the syllabus, keep both
entries as given; do not merge them. Some advanced entries have an empty part of
speech in the syllabus — that is fine; the `pos` field is not stored in the app.

## Sentences

12 original example sentences per lesson. Each must use at least one of the
lesson's vocabulary items; aim to spread coverage across as many words as
possible. Fields:

- `id`: `s1` … `s12`
- `hanzi`: original Chinese sentence
- `pinyin`: tone-marked pinyin for that exact sentence
- `english`: natural English translation
- `audio`: `<lesson-id>-s1.mp3` … `<lesson-id>-s12.mp3`

## Lecture

12 blocks, alternating `en`, `zh`, `en`, `zh` … starting with `en` (6 English,
6 Chinese). Fields:

- `id`: `b1` … `b12`
- `language`: `"en"` or `"zh"`
- `text`: the displayed text
- `pinyin`: tone-marked pinyin for Chinese blocks, `""` for English
- `translation`: English translation for Chinese blocks, `""` for English
- `audio`: `<lesson-id>-b1.mp3` … `<lesson-id>-b12.mp3`

English blocks explain meaning and usage in English. Chinese blocks are short
original lines/dialogues using the lesson vocabulary. At these levels include
usage notes (register, collocation, common patterns) in the English blocks.

**`say` field:** every English block that contains romanized pinyin must also
have a `say` string sibling to `text`: the same narration with pinyin tokens
respelled for an en-US voice (e.g. `nǐ hǎo` → `knee how`, `wǒ` → `woh`,
`shì` → `shih`, `ma` → `mah`, `bù` → `boo`, `Zhōngguó` → `jong gwoh`).
This keeps the on-screen pinyin correct while preventing the English narrator
from reading pinyin as English letters. Add `say` to every English block that
mentions pinyin; it is harmless on blocks without pinyin.

## Hard rules

- Everything except the syllabus headword/pinyin/part-of-speech targets must be
  original prose written by you: glosses, example sentences, lecture text.
- No streaks, daily obligations, countdowns, leaderboards, guilt or
  loss-aversion language anywhere.
- All audio filenames must be unique across the whole app because the audio
  folder is flat. The lesson-id prefix guarantees this.
- Valid UTF-8 JSON, 2-space indentation, no trailing commas, no comments.
- Validate with Python `json.load` and print counts before finishing.
