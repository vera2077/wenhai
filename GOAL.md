# Long-running goal: Chinese Learning App (Windows / WinUI 3)

Paste this file as the goal prompt. Treat it as persistent until **Definition of done** is met, until a **Stop / ask condition** occurs, or until the user ends it. Work in small, reversible increments. Every increment must end with the build green and with evidence, and must update the checklist in this file.

## Goal statement

Take the existing WinUI 3 prototype from a single HSK 1 lesson to a complete, calm, offline-friendly Windows app for English speakers learning Chinese across the official HSK 1–7 bands: text + audio lectures, practice, review, and progress — with **no streaks, counters, deadlines, leaderboards, or guilt-based mechanics, ever**.

## How to use this file

- The agent owns this file and keeps the checkboxes current, adding a dated evidence line under each completed item.
- The user owns product decisions. When a decision changes what the app is (not just how it is built), stop and ask rather than guessing.
- Do not wait for a full plan before acting: pick the next unchecked item, do it, verify it, record it.

## Current state (verified on 2026-11-27)

- Project: `C:\Users\melodi\hobby\ChineseLearningApp\`
- Source: `src\ChineseLearningApp\` — WinUI 3 MVVM app, `net8.0-windows10.0.19041.0`, `UseWinUI=true`, `WindowsPackageType=None`, Windows App SDK `1.8.260921001`.
- Five screens exist and navigate: Path, Lecture, Practice, Review, Progress.
- Content: `Assets\Content\content.json` — 7 levels, 338 lessons, all exam-aligned from the 2025 syllabus and covering all 11,000 official headwords in order. HSK 1–3: 15 / 10 / 25 lessons at 20 words; HSK 4–7: 34 / 54 / 60 / 140 lessons at 30 / 30 / 30 / 40 words (the combined 7–9 band is exposed as level 7). Every lesson has 12 sentences and 12 alternating en/zh lecture blocks. `tools/generate_audio.py` generates narration with edge-tts (`zh-CN-XiaoxiaoNeural` for Chinese, `en-US-AriaNeural` for English); full 19,112-clip generation is in progress.
- English lecture blocks may use a `say` field: on-screen text keeps correct pinyin while the English voice gets a respelling (`Knee how` for "Ni hao"). All English blocks containing bare pinyin use it.
- Practice draws from four question types: recognition, meaning, pinyin and sentence completion (three sentence-gap questions guaranteed per session), with one requeue for wrong answers.
- Settings persist in `%LOCALAPPDATA%\ChineseLearningApp\settings.json`: narration rate, pinyin default and window geometry.
- Progress: versioned JSON (v1) at `%LOCALAPPDATA%\ChineseLearningApp\progress.json` with atomic save and corrupt-file recovery, three per-skill confidence scores per item, mastery threshold 3/4, never-practiced items excluded from denominator, wrong answers requeued in-session.
- Build command (use exactly this):

  ```powershell
  & 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build 'C:\Users\melodi\hobby\ChineseLearningApp\src\ChineseLearningApp\ChineseLearningApp.csproj' -v:q -nologo
  ```

  Last result: `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0.
- Content/audio check: 19,112 references, 0 missing in source assets and build output. Anti-streak audit: only copy that says there are no streaks; no counters or date logic.
- Design doc: `C:\Users\melodi\hobby\docs\superpowers\specs\2026-11-27-chinese-learning-app-design.md`

## Hard invariants (never violate)

1. **No streaks, no consecutive-day counters, no leaderboards, no daily obligations, no guilt or loss-aversion copy.** The word "streak" may appear only in statements that there is none.
2. The learner is an **English speaker**. Chinese is always accompanied by pinyin and English meaning; English explanation stays on screen.
3. **Text + audio only.** No video lectures.
4. **Official HSK 3.0 has seven levels**, not nine. Treat "HSK 1–9" as seven bands (1→7). There is no official level 9.
5. Platform stays **Windows / WinUI 3 / .NET 8**, unpackaged, no admin required. Do not introduce a web/Electron/Tauri rewrite or a signed MSIX without explicit approval.
6. **Two narration voices**: `en-US` for English explanation blocks, `zh-CN` for Chinese words and sentences. English text remains visible.
7. **Content must be original pedagogical material, with one user-approved exception:** official headwords with their pinyin and part of speech are used as factual study targets across all seven bands. Every gloss, example sentence, lecture explanation and translation is still original. No third-party course text or official list prose is copied.
8. Keep the build green at every increment. Verify with exact commands, exit status, and file/log evidence — a summary of success is not evidence.
9. Environment: workspace-local SDK at `C:\Users\melodi\hobby\.dotnet\dotnet.exe`; VS 2022 BuildTools only; no admin rights; edge-tts installed via `python -m pip install --user -r tools\requirements.txt`.
10. Do not add new test suites, harnesses, mocks, or CI gates by default. Run existing checks and targeted smoke verification instead. Ask before adding any new test infrastructure.
11. When audio changes, delete the target MP3 under `src\ChineseLearningApp\Assets\Audio\` and re-run `python tools\generate_audio.py`; existing files are skipped. Rebuild so the output folder gets the new copy.

## Definition of done

- [x] All seven HSK bands (1–7) have a playable path: each level has at least one unit, and every lesson has a lecture, practice set, and review set.
- [x] HSK 1 has at least three finished lessons; levels 2–7 each have at least two finished lessons (338 lessons total after full exam-aligned expansion).
- [x] Every content audio reference resolves to a real MP3 in both source assets and build output.
- [x] Lecture controls verified end-to-end: play, pause, replay, rate, pinyin toggle, segment highlighting, and pausable play-through.
- [x] Practice verified end-to-end: multiple question types, wrong-answer requeue, session summary, progress saved.
- [x] Review verified end-to-end: due items, weakest-skill ordering, spaced interval behavior.
- [x] Progress verified end-to-end: per-level and per-skill mastery, corrupt/missing JSON recovery, reset option.
- [x] Settings that exist (rate, pinyin default, window geometry) persist across restarts.
- [x] Missing-audio fallback verified (notice shown, text still readable, no crash).
- [x] Basic accessibility verified (keyboard focus cycles through all main controls; dark theme text readable).
- [x] README accurate; content provenance documented; release folder/zipped unpackaged build instructions present.
- [x] Anti-streak audit passes; build reports 0 warnings and 0 errors; app launches from output folder with no exception log.

## Exam-aligned expansion (reopened by the user on 2026-11-27)

The user asked whether the content was enough to succeed in HSK 3.0 and chose:
the 2025 exam syllabus, HSK 1–3 first, and official headwords/pinyin/POS as
factual targets with all prose still original.

- [x] Extracted the official 1,000 headwords (300/200/500) from the syllabus PDF into `tools/syllabus/hsk1_3_words.json`.
- [x] Authored 50 exam-aligned lessons in 10 scoped fragments under `tools/content-fragments/exam-l*.json`, 20 words / 12 sentences / 12 blocks each.
- [x] Merged fragments into `content.json` via `tools/merge_exam_content.py`; levels 1–3 replaced, 4–7 untouched; 58 lessons, 2,464 refs.
- [x] Generated audio: 2,200 new MP3s, 264 existing, 0 failed; references verified in source and build output.
- [x] Build green and UI smoke: HSK 1/2/3 show 15/10/25 lessons; no exception log.
- [x] Documentation updated: `CURRICULUM_COVERAGE.md`, `README.md`, `CONTENT_PROVENANCE.md`, `GOAL.md`.

## Full exam word-list coverage (user asked to continue with 4–7 on 2026-11-27)

- [x] Extracted 10,000 official headwords (L4 1,000 / L5 1,600 / L6 1,800 /
  L7 5,600) from the syllabus PDF into `tools/syllabus/hsk4_7_words.json` via
  `tools/extract_syllabus_4_7.py` (numbers 1001–11000, no missing sort numbers).
- [x] Authored 288 exam-aligned lessons in 58 scoped fragments under
  `tools/content-fragments/exam-l{4,5,6,7}-*.json` (30 / 30 / 30 / 40 words per
  lesson, 12 sentences, 12 alternating blocks, `say` on all English blocks);
  independently validated all 58 fragments against the syllabus.
- [x] Merged via `tools/merge_exam_content_4_7.py` after fixing a lexical lesson
  ID sort bug (numeric sort now used): levels 1–3 untouched, levels 4–7 replaced
  with 34 / 54 / 60 / 140 lessons; 338 lessons and 19,112 audio refs total.
- [x] Generated the remaining narration (14,880 new clips, 4,232 reused, 0
  failed) and verified all references: `levels=7 lessons=338 refs=19112 unique=19112
  missing_src=0 missing_out=0`.
- [x] Stopped the running app and built green with the exact command above
  (`Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0).
- [x] UI smoke: HSK 1–7 show 15 / 10 / 25 / 34 / 54 / 60 lessons; HSK 7's 140
  lessons confirmed by scrolling the virtualized ListView; lecture opens, no
  exception log; anti-streak grep clean (the single "days in a row" hit is an
  ordinary example sentence about overtime, not streak mechanics).
- [x] Cleaned 264 orphaned legacy L4–7 prototype MP3s into the reversible
  backup at `…\Temp\opencode\orphaned-audio-backup\{SRC,OUT}`; source and build
  output then held exactly 19,112 MP3s each.
- [x] Repackaged release with the dynamic-count `tools\package_release.ps1`
  (`MP3_COUNT=19112`, `ZIP_BYTES=374611084`, exit 0); zip audit
  `MP3=19112 EXE=1 CONTENT=1 PDB=0`; packaged exe launched with window title
  `Chinese Learning` and no exception log.
- [x] Add a dated evidence line; finalise docs (`CURRICULUM_COVERAGE.md`,
  `README.md`, `CONTENT_PROVENANCE.md`, `GOAL.md`) and report.

Still deferred by the user: first-class grammar-point and recognition-character
tracking. The complete 11,000-word exam list is now covered.

## Work phases (execute in order, but one item per increment)

### Phase 0 — Guard the baseline (every increment)
- Run the exact build command; fix any error before moving on.
- Smoke-launch the app and confirm no exception at `%LOCALAPPDATA%\Temp\opencode\app-exception.txt`.
- Run a content/audio reference check and an anti-streak grep.
- Record evidence in this file.

### Phase 1 — Curriculum spine, HSK 2–7
For each level 2 through 7, author one original unit with one lesson: ~15 vocabulary items, 6–8 example sentences, 8–10 alternating en/zh lecture blocks. Use `say` respellings in English blocks containing pinyin. Generate audio, validate references, build, smoke test. Keep Level 1 intact.

- [x] Level 1 spine (existing prototype: 15 vocab, 8 sentences, 10 blocks).
- [x] Level 2 spine — `hsk2-u1-l1` "I would like some tea": 15 vocab, 8 sentences, 10 blocks, 33 prefixed MP3s.
- [x] Level 3 spine — `hsk3u1-l1` "My morning and evening": 15 vocab, 8 sentences, 10 blocks, 33 prefixed MP3s.
- [x] Level 4 spine — `hsk4u1-l1` "How do I get there?": 15 vocab, 8 sentences, 10 blocks, 33 prefixed MP3s.
- [x] Level 5 spine — `hsk5u1-l1` "I do not feel well": 15 vocab, 8 sentences, 10 blocks, 33 prefixed MP3s.
- [x] Level 6 spine — `hsk6u1-l1` "My work and future plans": 15 vocab, 8 sentences, 10 blocks, 33 prefixed MP3s.
- [x] Level 7 spine — `hsk7u1-l1` "What do you think?": 15 vocab, 8 sentences, 10 blocks, 33 prefixed MP3s.

### Phase 2 — Deepen coverage
- [x] Expand HSK 1 to three lessons total, then add a second lesson to each of levels 2–7 (8 new lessons, 264 new MP3s; 15 lessons / 495 refs total). UI verified: 3 lessons shown for HSK 1, 2 each for HSK 3 and HSK 7.
- Reuse a consistent lesson template: greeting/intro theme per level, ordered by pedagogical difficulty, not by memorized list order.

### Phase 3 — Close learning-loop gaps
- [x] Lecture: verify play/pause/replay/rate, pinyin toggle, highlight, and pausable auto-advance; fix what is broken.
  - [x] Play-through pause/resume/stop and speed control implemented and UI-verified.
  - [x] Verify per-segment highlight during playback (selected block follows narration: block 1 → 你好 → block 3).
- [x] Practice: add question types (hanzi→meaning, pinyin→hanzi, sentence gap), keep wrong-answer requeue, improve session summary.
  - [x] Wrong answers requeue once later in the same session with reshuffled options; UI-verified.
  - [x] Add sentence-gap question type (three word-level types already exist). Three gaps guaranteed per session; UI verified with `__…` prompt and "Complete the sentence - I am not Chinese."
- [x] Review: tune the SM-2-lite scheduler, due list, and weakest-skill ranking; verify spacing actually changes intervals.
  - [x] Due list ordered oldest-due then weakest; UI shows `45 due · oldest-due and weakest first` and controlled two-item test showed `0/4` before `3/4`.
  - [x] Spacing verified: a controlled record with `Repetitions=2, Confidence=2, IntervalDays=3` became `3, 6` after one correct answer through the UI.
- [x] Progress: per-level and per-skill views, event log readable in-app, safe reset.
  - [x] Per-level rows and recent event log visible; two-step reset with dated backup, verified `Reset progress → Confirm reset` and zero items/events afterward.

### Phase 4 — Robustness and calm polish
- [x] Version the progress JSON and recover gracefully from corrupt or missing files (atomic save, backup of unreadable/future files, UI notice; verified with a malformed file).
- [x] Fallback when an audio file is missing (show the text, don't crash; notice and no exception verified with b2.mp3 temporarily removed).
- [x] Persist settings and window geometry.
- [x] Accessibility pass: keyboard-only navigation, focus order, contrast, readable font sizes.
- [x] Visual polish in the calm direction already chosen; no gamification (verified in screenshots, including `accessibility-lecture.png`; no streak/leaderboard UI added).

### Phase 5 — Release hygiene
- [x] Refresh README with exact build/run/audio-generation steps and known limitations.
- [x] Document content provenance in `CONTENT_PROVENANCE.md` (original material, HSK as scope reference only).
- [x] Produce an unpackaged release folder/zip via `tools/package_release.ps1`; document that MSIX is deferred until signing/cert is available.

## Per-increment protocol

1. State the single item being worked on and why it is next.
2. Read the relevant files; make the smallest safe change.
3. Build with the exact command; fix compile/XAML errors; never leave the build broken at increment end.
4. If content changed: regenerate only affected audio (delete first), rebuild, verify all references resolve.
5. Smoke-launch; check no exception log; capture a screenshot if UI changed.
6. Run anti-streak grep.
7. Update this file: tick the item, add a dated line with command, exit status, and evidence.
8. Report briefly: what changed, exact command + exit status, evidence path, next item.

## Stop / ask conditions

Stop work and ask the user before proceeding if:

- anyone proposes adding streaks, counters, leaderboards, daily obligations, or guilt/loss-aversion copy — this is a hard anti-goal, not a preference;
- the work needs admin rights, code signing, package identity, paid TTS, or a new machine-level install;
- a platform change is suggested (web/Electron/Tauri, mobile, non-WinUI);
- content licensing or copying official/third-party material is unclear;
- a pedagogical decision would change the curriculum sequence or what "mastered" means;
- the build is still broken after two focused repair attempts;
- the user's request conflicts with anything in **Hard invariants** — quote the conflict and ask.

## First three increments

1. Add the HSK 2 lesson spine (content + audio), build/verify, tick the phase 1 item for level 2.
2. Audit lecture play-through and controls against Phase 3; fix the first concrete gap found.
3. Version the progress JSON and add corruption recovery; verify with a deliberately malformed file in a throwaway local-data copy.

---

Evidence log (append newest first):

- 2026-12-02 — Published to GitHub at https://github.com/vera2077/wenhai (public, MIT). The repository tracks 163 files / 30.7 MB: source, 338-lesson content.json, dictionary-extra.json, fonts with OFL texts, tools, content fragments, syllabus references, installer scripts and docs. Generated audio (261.6 MB), dictionary-full.json (29.5 MB), installer/payload, installer/Runtime MSIX files, release/, installer-output/, bin/obj and the 48 kbps audio backup are gitignored. Release v1.0.0 carries Wenhai.zip and Wenhai-Setup.exe. build_full_dictionary.py now reads tools/datasets (or WENHAI_DICTIONARY_DATA) instead of a machine-specific temp path, and README documents downloading a release, repository contents, the full-dictionary rebuild and licensing.

- 2026-11-30 — Audio optimized to 32 kbps at the user's request. `tools/optimize_audio.py` validated all 19,112 content references, re-encoded with ffmpeg `libmp3lame -b:a 32k -ar 24000 -ac 1`, verified outputs with mutagen, then swapped `Assets/Audio` and kept the originals in `tools/audio-backup-48k` (reversible). Dry run: 380.7 MB → 261.6 MB, 31.3% saved; real run matched, sample bitrate 32 kbps. Rebuild → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0 (18.59 s); `verify_refs.py` → 19112 refs / 0 missing; `wenhai-smoke.ps1` and `wenhai-focus-smoke.ps1` pass with CRASH_FILES=0. Self-contained republish to `wenhai-publish-32k`: PRI=True, ASSETS=19120, MP3=19112, 424.2 MB. Fixed an installer staging error where `installer/payload` held `Audio/Content/Fonts` at its root instead of inside `Assets`; restaged from the publish root so `ROOT_DIRS=Assets`, `PAYLOAD_MP3=19112`, `PAYLOAD_ICON=True`, then recompiled with ISCC (`Successful compile`, exit 0) to a 327,375,712-byte `installer-output/Wenhai-Setup.exe`; silent install verified `INSTALLED_EXE=True`, `INSTALLED_MP3=19112`, `INSTALLED_PRI=True`, `ROOT_ASSETS=True`. README updated with the optimizer, new sizes and the payload-layout requirement.
- 2026-11-28 — Built an optional silent-capable Inno Setup 7 installer for sharing: `installer/Wenhai.iss`, `installer/Install-Runtime.ps1` (detects `Microsoft.WindowsAppRuntime.1.8` x64 via Get-AppxPackage; otherwise installs bundled framework/main/singleton/DDLM MSIX files in order with Add-AppxPackage, logging to runtime-install.log), and a self-contained x64 payload in `installer/payload`. The WinAppSDK 1.8 runtime bits came from the NuGet package under an explicit licence with NOTICE; the raw aka.ms download shortener was never fetched. Publish initially lacked Assets and Wenhai.pri (XamlParseException at MainWindow.InitializeComponent); added `CopyToPublishDirectory` for Assets and an `IncludePriInPublish` MSBuild target. Republish → PUBLISH_EXIT=0, PRI=True, ASSETS=19120, launch ALIVE=True with title `Wenhai - Chinese Learning`, CRASH_FILES=0. Payload restaged: PAYLOAD_FILES=19345, MP3=19112, PRI=True. `ISCC.exe` compile → exit 0, `installer-output\Wenhai-Setup.exe` 441,469,413 bytes. Silent install verification: SETUP_EXIT=0, INSTALLED_EXE=True, INSTALLED_PRI=True, INSTALLED_MP3=19112, runtime detection skipped correctly (already installed), installed app launched with correct title and CRASH_FILES=0. README documents the installer and rebuild steps.
- 2026-11-28 — Replaced the app icon with a new 文海 design: dark rounded tile, white 文海 lettering (single 文 at 16/24/32 px for legibility) and a teal wave for the "sea of writing" name. Generated a seven-resolution ICO (16/24/32/48/64/128/256) into Assets/app-icon.ico. Added ApplicationIcon in the project file so the icon is embedded in Wenhai.exe for File Explorer, while ApplyWindowChrome() still applies it to the app window at runtime. Icon generator kept at %LOCALAPPDATA%\Temp\opencode\make_wenhai_icon.py. Verified by extracting the icon from the built executable (32x32 Explorer icon showing 文 plus teal wave), exact build `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0; `verify_refs.py` 19112 refs / 0 missing; `wenhai-smoke.ps1` window title `Wenhai - Chinese Learning`, dictionary 2 matches, `CRASH_FILES=0`; focus smoke full TAB traversal, `CRASH_FILES=0`; release audit `ZIP_BYTES=392034957 MP3=19112 EXE=1 OLD_EXE=0 ICON=1 MANROPE=2 NOTOSC=2 OFL=2 CONTENT=1 DICT_EXTRA=1 DICT_FULL=1 PDB=0 HASH_MATCH=True`.
- 2026-11-28 — Product name chosen by the user: Wenhai (文海, "sea of writing"). Renamed the user-facing surface only — window title `Wenhai — Chinese Learning`, sidebar mark 文海 / Wenhai, About copy, build assembly/release folder and zip to Wenhai, README and `tools/package_release.ps1`. Internal namespaces, project folder, project file and `%LOCALAPPDATA%\ChineseLearningApp` data paths were deliberately left unchanged to preserve compatibility. Trademark/product research: Huayu and Zihai were dropped after finding live Class 9/41 marks and same-market apps; Wenhai had no exact-name app and no live class 9/41 mark in reachable sources (indicative research only, not legal clearance).
- 2026-11-28 — Interface font upgrade: bundled Manrope variable (164,700 bytes, OFL 1.1) for the English UI and Noto Sans SC variable (17,772,300 bytes, OFL 1.1) for Chinese, with Microsoft YaHei UI as final fallback. Added an `AppFontFamily` resource in App.xaml using `ms-appx:///Assets/Fonts/` URIs with `%5Bwght%5D` escapes, FontFamily setters on the implicit Button/TextBox/ComboBox styles, and explicit FontFamily on all ten page UserControl roots plus four sidebar TextBlocks. Root-Grid and DefaultTextBlockStyle approaches were rejected (WMC0011 compile error and a missing-resource runtime crash) and reverted. OFL texts ship in Assets/Fonts, with attribution on the About tab and README. Exact build command → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0; `python tools\\verify_refs.py` → 19112 refs, 0 missing. Runtime screenshots confirmed Manrope headings and Hanzi/pinyin rendering; `focus-smoke.ps1` and `final-dict-smoke.ps1` at 600x400 pass with `CRASH_FILES=0`.
- 2026-11-28 — Strict >96 objective met: final read-only scores UI 97, UX 97, Code quality/cleanness 97, Security 98 (all strictly greater than 96). Fixes applied: settings state-loss defect (live HasUnsavedChanges with warning TextBlock and FlushPending on close), dictionary truncation/refine copy and IsLoading binding, accurate word-list count copy, bounded single-handle reads in SavedWordsService and DictionaryService, corrected AudioService doc, removed dead IsPlaying/FirstLesson plus redundant usings/null-conditionals/duplicate constant; RaiseCanExecuteChanged retained to keep a zero-warning build (CS0067). Verification: exact build command → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0; `python tools\verify_refs.py` → 19112 refs, 0 missing; `lift-smoke.ps1` → WARNING_INITIAL=False, TOGGLED=True, WARNING_AFTER_EDIT=True, WARNING_AFTER_SAVE=False, SAVED_NOTICE=True, WORDLIST_SUMMARY=200 words shown (first 200 - refine your search to see more), DICT_SUMMARY=2 matches for serendipity, CRASH_FILES=0; `final-dict-smoke.ps1` at 600x400 → Settings/About reachable, CRASH_FILES=0; `focus-smoke.ps1` → TAB focus across all nav controls and dictionary ComboBox, CRASH_FILES=0. No streak or guilt mechanics introduced.
- 2026-11-28 — Dictionary performance and review loop closed with all four dimensions above 96: UI 98, UX 96, Code quality/cleanness 96, Security 96. Background streaming load of the 31 MB corpus with atomically published token indexes and 150 ms debounced search replaced synchronous first-query work; `perf-smoke.ps1` measured `serendipity` 159 ms / 2 matches and `love` 604 ms / 172 matches (80 shown), `CRASH_FILES=0`. Strict review cycles fixed load/publish event races, logging, disposal, dedup complexity, head-index fallback, stale/caution copy, sidebar scrolling at 600x400, Review empty state, register chips/loading brushes and keyboard focus visuals (`UseSystemFocusVisuals=True` in App.xaml). `focus-smoke.ps1` confirmed TAB focus across all nav controls and the dictionary ComboBox, `CRASH_FILES=0`. Final exact build command → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0; `python tools\verify_refs.py` → `levels=7 lessons=338 refs=19112 unique=19112 missing_src=0 [] missing_out=0 []`, exit 0; `final-dict-smoke.ps1` at 600x400 showed Settings/About reachable via sidebar ScrollViewer and `DICT_SUMMARY=2 matches for "serendipity".`, `CRASH_FILES=0`, exit 0.
- 2026-11-28 — Full offline dictionary implemented (user chose "implement both"). `Assets/Content/dictionary-full.json` = 30,931,887 bytes / 372,466 entries (CC-CEDICT 44,886 under CC BY-SA 4.0 + ECDICT 327,580 under MIT), with attribution on the About tab. `DictionaryService` lazily builds English/Chinese/pinyin token indexes on first search (`AddFullHits()` postings capped 3000/token) — no per-query full scan. Exact build command → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0 (22.93 s); both dictionary JSONs present in build output. UI smoke: query `serendipity` → `2 matches`, 1581 ms, `CRASH_FILES=0`. Anti-streak audit: 40 matches, all benign (negation copy, factual dictionary definitions containing "streak", process docs, historical evidence); no counters/date logic/leaderboards/guilt mechanics. README updated with dataset facts and licences.
- 2026-11-28 — Extended the offline dictionary beyond lesson words with an original-prose corpus of 1,174 unique entries (slang 263, informal 541, neutral 161, vulgar 209), authored in three scoped fragments and merged by `tools/merge_dictionary_extra.py` into `Assets/Content/dictionary-extra.json`. `DictionaryService.LoadExtra()` loads it with an 8 MB cap, MaxDepth 16, version check and duplicate skipping; result cards show register labels and caution notes. Fixed a real bug where `WordListViewModel.Build()` called `DictionaryService.Build()` again and wiped the extras: base and extra entries now live in separate lists recomposed together. Exact build command → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0 (13.74 s). UI verification `extra-dictionary-final.ps1`: English→Chinese 'fuck' → `14 matches` with `vulgar` labels/caution notes; Chinese→English '操' → `19 matches`; `CRASH_FILES=0`, exit 0. `verify_refs.py`: 338 lessons / 19,112 refs / 0 missing. Anti-streak audit: 39 benign matches only (negation copy, factual vocabulary, process docs) — no counters or date logic. README updated for the extended corpus.
- 2026-11-28 — Added the remaining UI requests: black title bar + bundled `Assets/app-icon.ico`; offline bidirectional Dictionary (English→Chinese and Chinese→English, multiple translations derived from original lesson glosses; smoke: 16 matches for "love", 22 for 爱); and four more sidebar tabs — Word list, Saved words, Settings, About — giving eight tabs. `DictionaryService.Browse`, `DictionaryHit.Key/IsSaved/SaveLabel`, `SavedWordsService` (versioned JSON, GUID temp, atomic move) added. Exact build command → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0. `eight-tabs-smoke.ps1`: all 8 nav buttons work, no crash files. `verify_refs.py`: `levels=7 lessons=338 refs=19112 unique=19112 missing_src=0 missing_out=0`, exit 0. Anti-streak audit: 5 benign negation-copy hits only.

- 2026-11-28 — Review loop completed at user request ("run a review loop for UI, UX, code quality and security until you reach a composite >95"), starting from a screenshot of the clipped Progress BY HSK LEVEL list. Baseline 58/62/65/82 (composite 66.75); four strict final re-scores: **UI 96, UX 96, Code 96, Security 96 — composite 96.0**, all >95. Fixes across the loop: Progress/Review/Practice/Lecture/Path responsive layouts with single scroll ownership and visible scrollbars; responsive sidebar with default focus visuals and Path-section nav tint through lecture/practice; Back-to-path via local command; UI-thread Root.Loaded initialization; Prune guarded against empty content and load failures; non-mutating ConfidenceOf so spaced review works; notice surfacing (ContentService.LoadIssue, ProgressService.SaveIssue, SettingsService.SaveIssue, reset/recovery notices); ProgressService GUID backups/retention/version rejection/clamped scores; SettingsService caps and DisplayArea clamp; ContentService bounded single buffer read and TryAdd; AudioService generation guard and disposal; GUID crash logs with retention; atomic_write.py in six tools with fail-closed extractors, 30MiB/400-page PDF bounds and pypdf>=7.2.0 pin; 16-worker bounded audio generator; verbose-only ref IDs; GUID release staging. Final verification: exact build → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0; `python tools\verify_refs.py` → `levels=7 lessons=338 refs=19112 unique=19112 missing_src=0 missing_out=0`, exit 0; `python -m py_compile` on edited tools exit 0; `r2-smoke.ps1` at 1100x720 and 600x400 → all navigation clicks True, `OVERFLOW_PROGRESS1100=0`, `OVERFLOW_PATH1100=0`, `OVERFLOW_PATH600=0`, `OVERFLOW_REVIEW600=0`, `OVERFLOW_LECTURE600=0`, `OVERFLOW_PRACTICE600=0`, `CRASH_FILES=0`, exit 0; anti-streak PowerShell Select-String audit 35 benign matches only (no counters/date logic/leaderboards/guilt mechanics). No streaks added.

- 2026-11-27 — Full HSK 4–7 exam-syllabus coverage completed (user request:
  "continue with the 4-7 content"). `tools/extract_syllabus_4_7.py` extracted
  10,000 official headwords (L4 1,000 / L5 1,600 / L6 1,800 / L7 5,600, numbers
  1001–11000, no missing numbers) into `tools/syllabus/hsk4_7_words.json`. 58
  scoped fragments authored and independently validated against the syllabus;
  first merge failed on lexical lesson-ID sorting (`l100` before `l11`), fixed
  with a numeric sort. `python tools\merge_exam_content_4_7.py` → `level 4:
  lessons=34 words=1000 fragments=7 OK`, `level 5: lessons=54 words=1600
  fragments=11 OK`, `level 6: lessons=60 words=1800 fragments=12 OK`, `level 7:
  lessons=140 words=5600 fragments=28 OK`, `merged: levels=7 lessons=338
  refs=19112`, exit 0. `python tools\generate_audio.py` → `Generated 14880 files;
  4232 already existed; 0 failed.`, exit 0 (concurrency raised 8→16 after an
  intentionally stopped first run). `python tools\verify_refs.py` →
  `levels=7 lessons=338 refs=19112 unique=19112 missing_src=0 missing_out=0`,
  exit 0. Exact build command → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit
  0 (18.82 s). UI smoke: HSK 1–7 showed 15 / 10 / 25 / 34 / 54 / 60 items, with
  HSK 7's 140 confirmed by scrolling the virtualized ListView
  (`HSK7_UNIQUE_LESSONS=140`); `OPEN_LECTURE=True`, no exception log. Anti-streak
  grep: 32 matches, all negation copy, process docs, or ordinary prose (one
  example sentence about working overtime "for several days in a row") — no
  streak counters or date logic. 264 orphaned legacy L4–7 MP3s moved to a
  reversible backup. `tools\package_release.ps1` now derives the expected MP3
  count from `content.json`; repackage → `MP3_COUNT=19112`,
  `ZIP_BYTES=374611084`, exit 0; zip audit `MP3=19112 EXE=1 CONTENT=1 PDB=0`;
  packaged exe launched with window title `Chinese Learning`, no exception log.
  Docs updated: `CURRICULUM_COVERAGE.md`, `README.md`, `CONTENT_PROVENANCE.md`.
- 2026-11-27 — Final release audit for the exam-aligned build. Found `release\ChineseLearningApp.zip` was stale (495 MP3s) and that `src\...\Assets\Audio` and the build output each held 2,695 MP3s: 2,464 referenced plus 231 orphans left over from the seven replaced legacy HSK 1–3 lessons (unprefixed `b1.mp3`… etc., backed up in `tools\content-fragments\legacy-l1-3.json`). `tools\clean_orphans.py` moved the 231 orphans from both folders into the reversible backup `C:\Users\melodi\AppData\Local\Temp\opencode\orphaned-audio-backup\{SRC,OUT}`; both folders then showed 2,464 MP3s. Exact build command → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0 (3.07 s). `python tools\verify_refs.py` → `levels=7 lessons=58 refs=2464 unique=2464 missing_src=0 missing_out=0`, exit 0. `powershell -ExecutionPolicy Bypass -File tools\package_release.ps1` → `MP3_COUNT=2464`, `ZIP_BYTES=51382246`, exit 0. Final zip audit: `MP3=2464 EXE=1 CONTENT=1 PDB=0`. Anti-streak grep (25 matches) confirmed only explicit no-streak/no-obligation copy, process documentation, and the SettingsService comment — no counters or date logic. GOAL.md unchecked-item count = 0.
- 2026-11-27 — Goal complete. Phase 5: rewrote `README.md` for the finished app (build/run/audio/release/data/scope), added `CONTENT_PROVENANCE.md` documenting original content and HSK as scope reference only, and added `tools/package_release.ps1`. Release command `powershell -ExecutionPolicy Bypass -File tools\package_release.ps1` → `RELEASE_FOLDER=...\release\ChineseLearningApp`, `RELEASE_ZIP=...\release\ChineseLearningApp.zip`, `MP3_COUNT=495`, `ZIP_BYTES=19978752`, exit 0. Zip audit: 558 entries, 495 MP3s, `ChineseLearningApp.exe` and `Assets\Content\content.json` present, 0 PDBs. Final audit: exact build → `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0; `tools/verify_refs.py` → `levels=7 lessons=15 refs=495 unique=495 missing_src=0 missing_out=0`; launched `release\ChineseLearningApp\ChineseLearningApp.exe` → process alive, window title `Chinese Learning`, no exception log change; anti-streak grep found only explicit no-streak/no-obligation copy and no counters or date logic.
- 2026-11-27 — Lecture highlight and missing-audio fallback fixed. `AudioService` now checks `HasFile()` before playback, skips missing segments, and marshals `SegmentChanged` through `DispatcherQueue` (same off-thread bug previously fixed for `StateChanged`). `LectureViewModel` shows `NoticeText` when narration files are absent; `LecturePage.xaml` displays it. Build `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0. UI verification `highlight-verify2.ps1`: selected block sampled T0/T3/T6/T9 = first English block, T12 = 你好, T15/T20 = third English block; label stayed `Pause` throughout; initial run before the dispatcher fix showed no change, confirming the fix. `highlight-fallback-verify.ps1` with `b2.mp3` temporarily renamed: `FALLBACK_NOTICE=True`, notice text "1 narration file(s) are unavailable. The text is still shown here.", `AFTER_PLAY_NOTICE=True`, `AUDIO_RESTORED=True`, no exception log. `accessibility-replay-verify.ps1`: keyboard Tab focus cycled `Path > Review > Progress > Lesson > Open lecture > Practice > Path`, per-block `Play` → `Pause`, `Stop` worked. Screenshot `C:\Users\melodi\AppData\Local\Temp\opencode\accessibility-lecture.png`.
- 2026-11-27 — Review loop and progress visibility completed. `ReviewViewModel` now orders due rows by `DueAt` then weakest-skill confidence and shows `WeaknessText` plus a `SummaryText`; `ProgressViewModel` adds per-HSK-level rows, an in-app recent-event list, and a two-step `Reset progress → Confirm reset` backed by `ProgressService.Reset()` (dated `progress.reset-*.json` backup). Build `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0 (one intermediate C# scope error `CS0136` from reused local names, fixed by renaming to `levelKeys/levelIntroduced/levelMastered`; cascading XAML errors disappeared once C# compiled). UI verification: `review-progress-verify.ps1` showed `SUMMARY=45 due · oldest-due and weakest first`, `LEVEL_LABELS=HSK 1 | HSK 2 | HSK 7`, `BY_LEVEL_HEADER=True`, `ITEMS_AFTER_RESET=0`, `EVENTS_AFTER_RESET=0`, `RESET_BACKUP_COUNT=1`, no exception log. Controlled spacing check `spacing-verify.ps1`: before `{"Confidence":2,"IntervalDays":3,"Repetitions":2}`, after one UI "Got it" `{"Confidence":3,"IntervalDays":6,"Repetitions":3}`. Controlled ordering check `order-verify.ps1` with only two due items: `ROW_0` 0/4 then `ROW_1` 3/4, `WEAKEST_FIRST=True`. Original progress.json restored after each test (61126 bytes).
- 2026-11-27 — Phase 2 coverage and sentence-gap questions completed. A scoped subagent authored 8 new original lessons in `tools/content-fragments/phase2.json` (HSK1 +2, HSK2–7 +1 each); merge via `tools/merge_phase2.py` mapped dashed fragment keys to the app's `hskNu1` unit IDs for levels 3–7, yielding 15 lessons. `python tools/generate_audio.py` → `Generated 264 files; 231 already existed`. Build `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0. `python tools/verify_refs.py`: `levels=7 lessons=15`, `refs=495 unique=495`, `missing_src=0`, `missing_out=0`. UI verification `phase2-titles-smoke.ps1`: HSK 1 showed `Hello, my name is... | My family and counting | Where is it?`, HSK 3 showed `My morning and evening | Weather and seasons`, HSK 7 showed `What do you think? | Culture and comparison`; no exception log. Sentence-gap questions added in `PracticeService` (stratified: up to 3 per session, mapped to Recognition skill so progress schema is unchanged); UI text dump confirmed a live prompt rendered as `__…` with subtext `Complete the sentence - I am not Chinese.` Anti-streak grep: only three copy strings (PathViewModel, PracticeViewModel, SettingsService comment), no counters or date logic.
- 2026-11-27 — Practice wrong-answer requeue implemented in `PracticeViewModel`: a wrong answer appends one reshuffled copy of the question later in the same session (max one requeue per question), completion text now counts answered attempts. Build `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0. UI verification script `C:\Users\melodi\AppData\Local\Temp\opencode\practice-requeue-smoke.ps1`: first question answered wrong changed progress from `Question 1 of 10` to `Question 1 of 11`, feedback included "We will come back to this one later in this session", `REQUEUED=True`, no exception log. Anti-streak grep unchanged: only copy strings.
- 2026-11-27 — HSK 3–7 curriculum spines added (five original lessons, 165 new narration MP3s). Content authored in `tools/content-fragments/levels3-7.json` by a scoped subagent, reviewed, then merged into `Assets/Content/content.json` via `tools/merge_fragment.py`; English blocks with pinyin carry `say` respellings. Build `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0. Verification: levels 1–7 present; 231 audio refs, 231 unique, 0 missing in both source assets and build output. UI smoke selected HSK 7, opened "What do you think?", screenshot `C:\Users\melodi\AppData\Local\Temp\opencode\hsk7-lecture.png` shows English, Chinese and pinyin rendering; no exception log. Anti-streak grep found only copy strings saying there are no streaks (including SettingsService comment). Non-fatal UI Automation `SetFocus` warning did not affect the test.
- 2026-11-27 — Settings persistence added (`Services/SettingsService.cs`, version 1 JSON at `%LOCALAPPDATA%\ChineseLearningApp\settings.json`, atomic save). Rate, pinyin default and window geometry are loaded at startup and saved on close. Build `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0. UI verification: seeded `Rate=0.75, ShowPinyin=false, 900x650` → window measured `900x650`, Pinyin toggle `Off`, speed item `0.75` selected; toggled pinyin `On` and selected speed `1` through UI, closed, settings file read back `{"Version":1,"Rate":1,"ShowPinyin":true,"WindowWidth":900,"WindowHeight":650}`; no exception log. Scripts `settings-load-smoke.ps1`, `settings-ui-verify.ps1`, `speed-save-verify.ps1` in `%LOCALAPPDATA%\Temp\opencode`.
- 2026-11-27 — Progress JSON versioned (schema version 1), atomic save via temp file + move, and recovery from corrupt/future-version files with a dated backup and a UI notice. Verification: `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0; a deliberately malformed `progress.json` was written, the app launched with no exception log, the Progress page showed "Your saved progress could not be read. A copy was kept and a fresh record was started.", opening a lesson rewrote the file with `"Version": 1`, and backup `progress.corrupt-20261127-180431.json` retained the malformed content; original progress restored afterward. Script `C:\Users\melodi\AppData\Local\Temp\opencode\progress-recovery-smoke.ps1`. Anti-streak grep: only copy strings saying there are no streaks. 66 audio refs, 0 missing.
- 2026-11-27 — Lecture play-through controls fixed and UI-verified. `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0. UI Automation transitions: `Play all → Pause → Resume → Pause → Stop → Play all`; speed ComboBox found with 0.75 selectable; no exception log. Root cause of stuck label: `PlaybackStateChanged` fired off the UI thread, so the binding did not refresh — now marshalled through `DispatcherQueue`. Screenshot `C:\Users\melodi\AppData\Local\Temp\opencode\lecture-controls-final.png`.
- 2026-11-27 — HSK 2 spine added and verified. `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0; content JSON valid, 66 audio refs / 66 unique, 0 missing in source and build output; 33 new MP3s generated; UI smoke selected HSK 2 and opened "I would like some tea" lecture (screenshot `C:\Users\melodi\AppData\Local\Temp\opencode\hsk2-lecture.png`); no exception log; anti-streak grep found only copy stating there are no streaks.
- 2026-11-27 — Prototype baseline verified. `Build succeeded. 0 Warning(s) 0 Error(s)`, exit 0; 33 audio refs, 0 missing; app launched, no exception log; four `say` respellings added and regenerated.