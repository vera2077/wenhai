# Wenhai (文海) — Chinese Learning App for Windows

A Windows-native WinUI 3 app for English speakers learning Chinese across the
official HSK 1–7 bands. Lectures are text + audio (no video), and the app has
**no streaks, counters, deadlines, leaderboards, or guilt-based mechanics**.

## Download

Ready-to-run builds are on the [Releases](../../releases) page:

- `Wenhai-Setup.exe` — per-user installer with an optional Windows App SDK 1.8 runtime step.
- `Wenhai.zip` — portable build; unzip and run `Wenhai.exe` (install the Windows App SDK 1.8 runtime first if it is missing).

## Repository contents

The repository holds the application source, all 338 lessons, the 1,174-entry
extra dictionary, fonts, tools, installer scripts and documentation. These
generated assets are deliberately not committed:

| Asset | Size | Regenerate with |
| --- | --- | --- |
| `Assets\Audio\*.mp3` (19,112 clips) | 261.6 MB | `python tools\generate_audio.py` |
| `Assets\Content\dictionary-full.json` (372,466 entries) | ~30 MB | `python tools\build_full_dictionary.py` |
| `installer\payload`, `installer\Runtime\*.msix` | ~465 MB | self-contained publish; Windows App SDK redistributables |
| `release\`, `installer-output\` | build artifacts | `tools\package_release.ps1`; Inno Setup 7 |

Release archives include all of the above, so download a release if you just
want to run the app.

## What is included

- Eight sidebar tabs: Path, Review, Progress, Dictionary, Word list, Saved words, Settings and About. Lecture and Practice open from Path.
- The Dictionary works fully offline in both directions (English → Chinese and
  Chinese → English), with several possible translations per word. It combines
  all 11,000 lesson headwords, a bundled 1,174-entry original corpus of everyday
  speech, slang and labelled profanity (263 slang, 541 informal, 161 neutral,
  209 vulgar), and a full 372,466-entry corpus built from CC-CEDICT
  (CC BY-SA 4.0) and ECDICT (MIT) — generated locally, see Repository contents. Slang and vulgar results show a register label
  and, for profanity, a factual caution note. Dataset attribution is on the
  About tab; lookups use lazy token indexes so the full corpus stays fast.
- Word list browses all 11,000 headwords by HSK level; Saved words is a personal notebook stored locally.
- A dark title bar and a bundled 文海 icon (`Assets/app-icon.ico`) match the app theme; the same icon is embedded in `Wenhai.exe` so File Explorer shows it.
- Bundled fonts: Manrope for the English UI and Noto Sans SC for Chinese, both under the SIL Open Font License 1.1 (full texts in `Assets/Fonts/`). Microsoft YaHei UI is the final system fallback.
- 338 lessons covering the entire 2025 HSK exam syllabus word list in order:
  HSK 1–3 have 15 / 10 / 25 lessons at 20 words each (1,000 words); HSK 4–7 have
  34 / 54 / 60 / 140 lessons at 30 / 30 / 30 / 40 words each (10,000 words). The
  combined HSK 7–9 band is exposed as level 7.
- Every lesson has 20–40 vocabulary items, 12 example sentences and a 12-block
  lecture. Release builds bundle 19,112 narration MP3s.
- Two narration voices: `en-US` for English explanation blocks, `zh-CN` for
  Chinese words and sentences. English text stays on screen, with pinyin shown
  alongside Chinese text.
- Practice uses four question types (recognition, meaning, pinyin, sentence
  completion) with one requeue for a wrong answer later in the same session.
- Review orders due items by oldest-due then weakest skill and uses a spaced
  SM-2-lite scheduler.
- Progress is a versioned JSON file with atomic writes and corrupt-file
  recovery. Mastery needs confidence in all three skills for an item;
  never-practiced items are excluded. Progress can be reset in the UI, with a
  dated backup kept.
- Settings (narration rate, pinyin default, window geometry) persist across
  restarts. Missing narration files show a notice instead of crashing.

## Build and run

Requires the .NET 8 SDK and Windows 10 version 2004 or newer. From the
repository root:

```powershell
dotnet build src\ChineseLearningApp\ChineseLearningApp.csproj -v:q -nologo
```

Then run:

```powershell
src\ChineseLearningApp\bin\Debug\net8.0-windows10.0.19041.0\Wenhai.exe
```

The app is unpackaged (`WindowsPackageType=None`), targets
`net8.0-windows10.0.19041.0` with Windows App SDK 1.8, and needs no admin
rights. **A machine running the app must have the Windows App SDK 1.8 runtime
installed**; it is present on this machine. MSIX packaging is deferred until a
signing certificate is available.

Stop a running `Wenhai` process before rebuilding — Windows locks
the executable while it runs.

## Curriculum coverage

`CURRICULUM_COVERAGE.md` analyses how many lessons and words full HSK 3.0
coverage needs (338 lessons / 11,000 words on the 2025 exam syllabus) and
records what is implemented. All seven bands are exam-aligned at the word-list
level; grammar-point and recognition-character tracking remain future work.

## Narration generation

```powershell
python -m pip install --user -r tools\requirements.txt
python tools\generate_audio.py
python tools\verify_refs.py
```

Audio lands in `src/ChineseLearningApp/Assets/Audio/` and is copied to the
output folder on build. Existing files are skipped; delete a file to regenerate
it. The generator uses a bounded pool of 16 workers draining a queue (never one
coroutine per clip), with retries, and aborts if any file fails. Each request
writes to a unique GUID-suffixed `.tmp` file beside its target and removes it
on failure, so concurrent attempts never clobber one another.
`verify_refs.py` checks that every content audio reference resolves in both
the source assets and the build output; automatic discovery under `bin/` is
Debug-only and deterministic, so a stale Release output cannot be verified by
accident. To check Release (or any other output), pass its directory explicitly.

Audio references are strictly validated: every name must match
`^[A-Za-z0-9_-]+\.mp3$` as a bare filename. Rooted paths, path separators,
`..` segments and any other shape are rejected immediately with the offending
name before generation or verification proceeds. All merge scripts — the two
exam-content merges, `merge_fragment.py` and `merge_phase2.py` — validate
every audio reference in every lesson before writing `content.json`.

The bundled 19,112 clips are encoded at 32 kbps / 24 kHz mono (261.6 MB total).
To regenerate them from the original 48 kbps files, run
`python tools\optimize_audio.py`: it validates every reference, re-encodes
into a temporary folder, then swaps in the new `Assets\Audio` and keeps the
originals in `tools\audio-backup-48k`. Use `--dry-run` to see the size saving
first; `--bitrate` and `--backup-dir` are also available.

English lecture blocks may include a `say` field: it is used for narration only,
so the screen shows correct pinyin while the en-US voice gets an
English-friendly respelling (`Knee how` for "Ni hao"). Without it the English
voice reads romanized pinyin as English letters.

## Full dictionary

`Assets\Content\dictionary-full.json` is generated, not committed. Put the two
upstream datasets in `tools\datasets\`:

- `cedict.gz` — CC-CEDICT (`cedict_1_0_ts_utf-8_mdbg.txt.gz`), CC BY-SA 4.0.
- `ecdict.csv` — ECDICT, MIT.

Then run:

```powershell
python tools\build_full_dictionary.py
```

Set `WENHAI_DICTIONARY_DATA` to read the files from another directory. The
script prints the entry count and per-source totals when it finishes.

## Exam content pipeline

```powershell
python tools\extract_syllabus.py <hsk3.0_vocab.pdf> tools\syllabus\hsk1_3_words.json
python tools\merge_exam_content.py
python tools\extract_syllabus_4_7.py <hsk3.0_vocab.pdf> tools\syllabus\hsk4_7_words.json
python tools\merge_exam_content_4_7.py
```

`extract_syllabus.py` pulls the first 1,000 headwords and
`extract_syllabus_4_7.py` the remaining 10,000 from the official syllabus PDF.
Extraction is fail-closed: it verifies exact totals (1,000 for HSK 1–3;
10,000 with 1,000 / 1,600 / 1,800 / 5,600 per band for HSK 4–7), contiguous
sort numbers with no gaps or duplicates, sane headwords/pinyin, and an exact
headword/pinyin match against the checked-in reference lists in
`tools/syllabus/`. Any failure prints an error, writes nothing and exits 1;
success is never reported on a failed extraction. An optional third argument
selects a different reference list.
`merge_exam_content.py` validates the ten `exam-l{1,2,3}-*.json` fragments and
replaces levels 1–3; `merge_exam_content_4_7.py` validates the 58
`exam-l{4,5,6,7}-*.json` fragments and replaces levels 4–7. Both check exact
headword/pinyin order, lesson counts, alternation and `say` fields before
writing `content.json`. The extraction scripts refuse non-regular files,
PDFs over 30 MB or 400 pages, and report a clear error if parsing fails. The
merge scripts cap JSON inputs at 64 MB and a nesting depth of 32, rejecting
larger or deeper input. See `tools/exam_content_instructions.md` and
`tools/exam_content_instructions_4_7.md` for the authoring formats.

All authoring-tool writes are atomic: outputs (including `content.json` and
the extracted word lists) are written to a GUID-suffixed temp file in the same
directory, fsynced, backed up under a dated `.bak` name if a target already
existed, and moved into place with `os.replace`. A failed write leaves the
previous target intact and removes the temp file.

## Installer (recommended for sharing)

`installer-output\Wenhai-Setup.exe` (~312 MB) installs Wenhai per user — no
admin rights required. The **Install Windows App SDK runtime** task is checked
by default: it detects an existing 1.8 x64 runtime and skips installation, or
silently registers the four bundled signed MSIX packages (framework, main,
singleton and DDLM) when one is missing. An optional desktop shortcut task is
off by default. The installer uses a self-contained x64 publish, so friends do
not need a separate .NET desktop runtime. The `.iss` script expects the four Windows App SDK 1.8 x64 MSIX packages in
`installer/Runtime`; they are not committed (about 41 MB of Microsoft
redistributables). Download them from Microsoft and keep the checked-in
`WindowsAppSDK-license.txt` and `WindowsAppSDK-NOTICE.txt` beside them. The
installer writes `runtime-install.log` beside the installed app.

To rebuild the installer: publish self-contained with `-r win-x64
--self-contained true`, copy the publish output (minus PDBs) into
`installer/payload` (keep the `Assets` folder at the payload root — the app
loads `Assets\Audio`, `Assets\Content` and `Assets\Fonts` from its own
directory), then compile `installer/Wenhai.iss` with Inno Setup 7.
`<ApplicationIcon>` in the project file makes the 文海 icon visible on
`Wenhai.exe`; the `IncludePriInPublish` target copies `Wenhai.pri`, which
WinUI needs at runtime.

## Release folder / zip

```powershell
powershell -ExecutionPolicy Bypass -File tools\package_release.ps1
```

This copies the built output to `release\Wenhai\` (without PDBs),
counts the audio references in `content.json`, verifies that many MP3s and
`Assets\Content\content.json` are present, and writes
`release\Wenhai.zip`. Unzip anywhere and run `Wenhai.exe`
— no installer, no admin rights. The zip does not include the Windows App SDK
runtime; install it separately on machines that lack it.

## Where data lives

- Progress: `%LOCALAPPDATA%\ChineseLearningApp\progress.json`
- Settings: `%LOCALAPPDATA%\ChineseLearningApp\settings.json`
- Crash logs (if any): `%LOCALAPPDATA%\ChineseLearningApp\crashes\error-*.txt` (unique file per crash; no predictable log path)

## Scope and limitations

- HSK 3.0 has seven levels, not nine; "HSK 1–9" is treated as the official
  seven-level path. There is no HSK 9.
- All seven bands cover the complete 2025 exam word list (11,000 headwords).
  Grammar points and recognition characters are not yet first-class tracked
  data; the app tracks word mastery only.
- English respellings of pinyin approximate sounds and cannot carry tones;
  Chinese-language blocks use the `zh-CN` voice for accurate pronunciation.
- Narration is generated at authoring time; the app itself works offline and
  makes no network calls.
- All prose is original; see `CONTENT_PROVENANCE.md`.

## Licensing

- Application code: MIT — see `LICENSE`.
- Fonts: Manrope and Noto Sans SC under the SIL Open Font License 1.1; full
  texts are in `Assets/Fonts/`.
- `dictionary-full.json` (in release builds, generated from CC-CEDICT and
  ECDICT): CC-CEDICT is CC BY-SA 4.0 and ECDICT is MIT. Attribution is shown
  on the About tab.
- Lesson prose and the 1,174-entry extra dictionary are original; see
  `CONTENT_PROVENANCE.md`.

## Project references

- `GOAL.md` — decisions and the verification evidence log.
- `CURRICULUM_COVERAGE.md` — HSK 3.0 lesson and vocabulary analysis.
- `CONTENT_PROVENANCE.md` — how the lesson prose and datasets were produced.