# Exam-aligned lesson authoring instructions (HSK 1–3)

Each assigned fragment file must contain exactly this shape:

```json
{
  "level": 1,
  "unitId": "hsk1-u1",
  "lessons": [ { ... 5 lesson objects ... } ]
}
```

`unitId` is `hsk1-u1`, `hsk2-u1` or `hsk3-u1` according to the assigned level.

## Lesson object (exact fields)

```json
{
  "id": "exam-l1-l01",
  "title": "Original lesson title",
  "lecture": [ 12 block objects ],
  "vocabulary": [ 20 vocab objects ],
  "sentences": [ 12 sentence objects ]
}
```

Lesson ids are zero-padded by level and lesson number: `exam-l1-l01` … `exam-l1-l15`,
`exam-l2-l01` … `exam-l2-l10`, `exam-l3-l01` … `exam-l3-l25`.

## Vocabulary

Use the assigned 20 consecutive syllabus entries **in order**. For each:

- `id`: `v1` … `v20`
- `hanzi`: the syllabus headword exactly
- `pinyin`: the syllabus pinyin exactly
- `english`: a short original English gloss (not copied from a dictionary)
- `audio`: `<lesson-id>-v1.mp3` … `<lesson-id>-v20.mp3`

If a headword repeats with a different reading in the syllabus, keep both entries
as given; do not merge them.

## Sentences

12 original example sentences per lesson. Each must use at least one of the
lesson's vocabulary items; aim to cover most of the 20 words across the 12
sentences. Fields:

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
original lines/dialogues using the lesson vocabulary.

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
