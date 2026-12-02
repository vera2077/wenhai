# Content provenance

All pedagogical prose in this app was written originally for this project. The
user explicitly approved one exception: official HSK headwords, pinyin and part
of speech are used as **factual study targets** across all seven bands
(HSK 1–7).

## Curriculum text

- `src/ChineseLearningApp/Assets/Content/content.json` contains original
  English glosses, example sentences, lecture explanations, translations and
  pinyin transcriptions for those sentences and lecture lines.
- Vocabulary items in every band use the official 2025 exam-syllabus headword,
  pinyin and part of speech as target metadata. These are factual word-list
  entries, not copied explanations or course prose. The exact sequence was
  extracted from the official HSK 考试大纲 PDF by `tools/extract_syllabus.py`
  and `tools/extract_syllabus_4_7.py` into `tools/syllabus/hsk1_3_words.json`
  (1,000 entries: 300 / 200 / 500) and `tools/syllabus/hsk4_7_words.json`
  (10,000 entries: 1,000 / 1,600 / 1,800 / 5,600 for levels 4 / 5 / 6 / 7).
- The combined HSK 7–9 band is exposed in the app as level 7.
- No sample papers, textbooks, dictionary definitions or third-party course
  material were copied, translated or paraphrased verbatim. All glosses,
  example sentences, lecture text and translations were authored originally.
- Lesson titles, themes and ordering are original pedagogical choices layered
  on the syllabus word order.

## Narration

- MP3 narration is generated at authoring time by `tools/generate_audio.py`
  using edge-tts with the voices `zh-CN-XiaoxiaoNeural` (Chinese words,
  sentences and lecture blocks) and `en-US-AriaNeural` (English explanation
  blocks).
- English blocks containing romanized pinyin carry a `say` field with an
  English-friendly respelling. These are pronunciation aids for the English
  voice, not part of the displayed curriculum text.
- The generated audio files are outputs of a speech service; they are bundled
  with the app and the app makes no network calls at runtime.

## Authoring fragments

- `tools/content-fragments/exam-l{1,2,3}-*.json` are the ten scoped authoring
  fragments for the 50 HSK 1–3 lessons; `tools/merge_exam_content.py` validated
  each against the syllabus word list and merged them into `content.json`.
- `tools/content-fragments/exam-l{4,5,6,7}-*.json` are the 58 scoped fragments
  for the 288 HSK 4–7 lessons; `tools/merge_exam_content_4_7.py` validated each
  against `hsk4_7_words.json` and replaced the prototype lessons for those
  levels. Authoring formats are documented in `tools/exam_content_instructions.md`
  and `tools/exam_content_instructions_4_7.md`.
- `tools/content-fragments/levels3-7.json`, `phase2.json` and
  `legacy-l1-3.json` are earlier authoring/backup fragments for the prototype
  content; they were similarly authored originally or derived from this app's
  own content.

## Deliberate non-goals

- No copied or licensed third-party course content.
- No streak counters, daily obligations, leaderboards or guilt-based copy.
- No video; lectures are text and audio only.

Verified 2026-11-27.
