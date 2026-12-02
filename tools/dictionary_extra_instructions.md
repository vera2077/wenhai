# Extended offline dictionary — authoring spec

Write ONLY your assigned fragment file under `tools/content-fragments/`.

## Shape

```json
{
  "version": 1,
  "entries": [
    {
      "hanzi": "汉字",
      "pinyin": "hàn zì",
      "english": "first sense; second sense, third sense",
      "register": "neutral",
      "note": "optional short usage note"
    }
  ]
}
```

- `register` must be one of `neutral`, `informal`, `slang`, `vulgar`, `archaic`.
- Use `;`, `,` and `or` inside `english` to separate multiple senses — the app splits on those.
- All glosses, notes and senses are ORIGINAL prose. Do not copy dictionary text.
- Prefer entries NOT already in the HSK syllabus where possible.
- For `vulgar` entries, include a short factual `note` such as "Offensive in most settings; understand for comprehension, avoid in speech."
- Keep pinyin tone-marked. No Simplified/Traditional mixing in one entry.
- UTF-8, 2-space indent, trailing newline, valid JSON via `json.load`.

## Validation to run and report

- `json.load` succeeds; entry count matches assignment.
- Every entry has non-empty hanzi/pinyin/english and a valid register.
- No duplicate `hanzi|pinyin` pair inside the file.
- No streak/counter/leaderboard/guilt language except an explicit note in a `vulgar` entry explaining social risk.
