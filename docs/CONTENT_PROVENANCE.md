# Content provenance — offline modular schema-2 A1–C1 spine

Status: A1 authored 2026-11-27; A2-C1 spines and exercise/speaking increments authored 2026-11-28; Expansion Passes 1-4 settled 2026-11-30; the mastery slice authored 2026-11-30; the full 30-unit CEFR expansion authored 2026-12-01. Owner: content lane. The pack is content schema 3 / version 1.3.0 with 180 lessons in 30 units, all structurally validated and fully voiced. It is a broad original core, not a claim of native-level lexical coverage, mastery or certification.

## What is in the pack

| Asset | Location | Count |
|---|---|---|
| Curriculum manifest (schema 3, version 1.3.0) | `content/curriculum.json` | 1 file |
| Full unit files | `content/units/<unit-id>.json` | 30 files |
| Lessons | six per unit | 180 total |
| Lecture sections | ordered per lesson | 721 total |
| Lecture blocks | spoken and non-spoken | 1,780 total |
| Vocabulary | 16 per new lesson; legacy units vary | 2,567 total |
| Grammar points | two per lesson | 360 total |
| Exercises | eight types across the course | 1,377 total |
| Speaking tasks | four kinds across the course | 441 total |
| Mastery units | a2-u2 plus 24 new units | 25 total |
| Can-do descriptors | local outcomes, not CEFR-calibrated | 154 total |
| Can-do edges | Teaches/Practises/Evidences/Reviews | 449 total |
| Input-library items | text and narrated | 152 total |
| Task packs / rubric criteria | four criteria per pack | 25 / 100 |
| Cumulative checks | 10-12 ordered IDs each | 25 total |
| Bundled audio | `content/media/audio/*.mp3` | 4,009 files |
| Deterministic audio manifest | `content/media/audio/manifest.json` | 1 file, 4,009 entries |
| Audio generator | `tools/generate_audio.py` | 1 file |
| Content validator | `tools/validate_content.py` | 1 file |
| Authoring guide | `docs/CONTENT_AUTHORING.md` | 1 file |

Current 1.3.0 totals: **4,009 MP3 files, 81,671,040 bytes**; manifest has 4,009 entries. SHA-256 of content/curriculum.json: 942945AEA25D8F94E9C29C040E9FD0034D94B547FC91DC57C07728F7F8FB4DDA; SHA-256 of content/media/audio/manifest.json: 9A9F9EF7941213EE98B4D518D90F4D2C33DCDEE0FCF0A0BFBDC49DC0DF2A0D89. Legacy unit hashes are unchanged: A1 95DFD5D4...E04F9DF; A2-u1 B7D5E02D...8B17918FDB7CC; A2-u2 9E294089...A3E3A8B0; B1 38973336...FA37693; B2 66CEF329...A03AFA561D; C1 C9B10863...EAD3656.

### Pre-Pass-4 preservation evidence (historical)

The following baseline comparisons describe earlier passes only and are retained for provenance; the settled Expansion Pass 4 state is recorded at the end of this document.

The authoritative snapshot at `C:\Users\melodi\AppData\Local\Temp\opencode\fla-expansion-pass2-baseline-20261130` (pre-Pass-2 manifest, unit files, 100 MP3s and manifest) was the comparison oracle:

- Existing content IDs: **204/204 present with zero leaf differences**. `a1-u1-l1` is byte-identical; A2–C1 unit files are byte-identical. The only intentional changes are the A1 `canDo` strings (identical in the manifest and unit file) and the appended lessons L2–L6.
- New IDs: 157 (five lesson IDs plus 152 child IDs), for 361 validated IDs total.
- Baseline MP3 hashes: **100/100 identical**, zero differences.
- Baseline manifest entries: **100/100 identical**, zero differences; 61 new entries were appended.
- Manifest/version fields unchanged from Pass 1: `schemaVersion=2`, `version="1.1.0"`, `minimumAppVersion="1.1.0"`, same title.

No legacy ID, MP3, or manifest entry was renamed, rewritten, or regenerated. The ContentVersion intentionally changes because curriculum bytes changed.

## Authoring method

All pedagogical prose was written from scratch for this app by the content lane. The four new exercise types added to each of the five lessons are original and level-appropriate:

- **Dictation** (`-ex-dict-01`): skill Listening, `french` null so the transcript stays hidden until feedback, prompt is exactly "Replay the audio and type exactly what you hear. The French transcript stays hidden until feedback." A unique audio file speaks the exact answer, and `acceptableAnswers` are orthographic variants that normalize to the same answer key. Practice does auto-compare against those variants, so the prompt makes no "nothing is scored" claim.
- **ReadingComprehension** (`-ex-read-01`): an original French passage with a comprehension prompt and distinct options; the answer is one option.
- **Writing** (`-ex-writ-01`): skill Production, a model French answer, 3-4 English self-checks stored in the required `checklist` array (`acceptableAnswers` is null), and no options, tokens, French prompt text or audio. The prompt states self-assessment and no automatic scoring; this is a self-check only.
- **DialogueCompletion** (`-ex-dlg-01`): an original French dialogue with a `___` blank, either options plus answer or typed acceptable answers, and an explanation that states the register and context. Text only; no new dialogue audio.

Expansion Pass 2 appends five original A1 lessons after the frozen L1: L2 saying your name, L3 asking names and tu/vous, L4 numbers and age, L5 introducing someone else, and L6 a first conversation lab with cumulative review. Each follows the four-section, eight-block template with a same-lesson ordered checkpoint subset covering all five skills, seven exercises (eight in L6), two grammar points, and two speaking tasks whose Shadowing line copies a same-lesson spoken block verbatim. All 61 new audio files use the same voice and rate.

Expansion Pass 1 converted the monolithic pack to a schema-2 manifest plus five full unit files. Every legacy flat lecture was split into 4-5 ordered sections with lesson-prefixed section IDs, unchanged block order and unchanged leaf records. Three original A1 blocks were appended: `block-09` GuidedPractice (spoken, with a new MP3 that speaks an original full introduction), `block-10` Checkpoint (non-spoken, linking all 12 existing A1 exercises in lesson order), and `block-11` Recap (non-spoken). Checkpoint/Recap set `audioFile` to null; no new audio is implied by the exercise links.

The Pass-5 speaking increment adds four original tasks per lesson, one per kind: Shadowing copies an existing block's French as its model and names that block in `modelItemId` so the app can play its existing MP3; SpeakingPrompt gives an original model response with self-checks; MinimalPair gives a text-only level-appropriate contrast; RhythmGuidance gives a sentence with stress and linking guidance. All carry `title`, `french`, `englishGuidance`, `guidance` and a 3–4 item English `checklist`. No speaking task adds an audio field, a new exercise type, scheduler state, or a mastery row. Self-assessment is a local event only; there is no automatic speech scoring, and human review of spoken performance remains pending.

Choice options are checked both literally and after app-style normalization (NFKD accent removal, apostrophe folding, case and whitespace), so ambiguous near-duplicates cannot be accepted. No textbook, commercially published course, official exam paper, third-party word list, or copied course audio was used. Only the project's own docs and existing content were read for scope. The lessons make no certification claim, and IPA remains a rough aid rather than a score.

## Voices and audio generation

- Voice: `fr-FR-DeniseNeural` (French, female) at rate `-10%` for every MP3, including the five new dictation files.
- English voice: not used. `en-US-AriaNeural` was not needed because every audio asset carries French text.
- Runtime/tool versions: Python 3.15.2, `edge-tts` 7.3.1. No ffmpeg was available or required.
- The generator speaks `french` when present and falls back to `answer` otherwise; dictation items have `french: null`, so the spoken text is the exact answer string. Retries are bounded to three attempts with capped backoff; files whose manifest hash matches are skipped.

Generation commands, run from the repository root:

```powershell
python tools/generate_audio.py   # first increment run: generated 5, regenerated 0, skipped 94
python tools/generate_audio.py   # second run: generated 0, regenerated 0, skipped 99
python tools/generate_audio.py   # Pass-5 speaking: generated 0, regenerated 0, skipped 99
python tools/generate_audio.py   # Expansion Pass 1: generated 1, regenerated 0, skipped 99
python tools/generate_audio.py   # rerun: generated 0, regenerated 0, skipped 100
python tools/generate_audio.py   # Expansion Pass 2: generated 61, regenerated 0, skipped 100
python tools/generate_audio.py   # rerun: generated 0, regenerated 0, skipped 161
```

Every run exited 0 with zero missing media and zero unreferenced MP3s. The Pass-2 rerun was idempotent; for the later gate-blocker fix the stale `a1-u1-l6-block-05.mp3` was deleted first, so that run reported `generated 1, regenerated 0, skipped 160` and updated the manifest SHA-256 to `C311C6F9…CE4FA`. The generator now reads the manifest's unit summaries, loads each `units/*.json`, and scans section blocks plus vocabulary and exercises. (An earlier authoring attempt that piped a Unicode script through stdin mangled accented text; it was rolled back before the final UTF-8 authoring pass.)

## License, version and usage notes

- The lesson and exercise text is original material authored for this project, not a reproduction of any third-party course.
- MP3s are machine-synthesized through the `edge-tts` Python package and the Microsoft Edge speech service. A network connection was used only at authoring time. Review the applicable Microsoft Edge TTS terms before redistributing audio in a public release; that review has not been performed by the content lane.
- No third-party recordings, music, or sound effects are bundled. No certification, exam success, or automated-scoring claim is made. Speaking tasks provide model audio only where a Shadowing task points at an existing block; they never score a learner's speech. Human review of pronunciation and speaking quality remains pending.
- Learner recordings are local files under the data root and are deliberately excluded from content hashes and JSON backups, as required by `docs/UI_CONTRACT.md`.
- **Old backups are rejected:** the six-lesson expansion changes curriculum bytes and the manifest, so the app's SHA-256 `ContentVersion` changes. Backups exported against previous content packs fail the restore version gate by design. Export a fresh backup after updating; do not bypass the gate.
- **Pass-5 verification (2026-11-29):** Release build exited 0 with 0 warnings/errors; both content validators and isolated smoke exited 0 with zero stderr; representative A1–C1 block-01 audio-rate checks exited 0; full WPF UIA passed real microphone capture, index/list refresh, replay, checklist/self-assessment, second capture and retained deletion, accessibility save/reflow/restart, Delete Notes, Reset safety backup plus retained recordings, corruption quarantine/banner/fresh Path, clean close, and zero diagnostic exceptions. A 67-file source audit found zero network APIs, remote XAML, secret patterns, hardcoded font consumers, or anti-streak mechanics.
- **Remaining quality limitations:** no native-speaker/IPA review or learner testing; audible pitch and manual listening remain unmeasured; physical networking was not disabled; real WAV playback passed in UIA, but separate WAV rate diagnostics rejected only because both retained recordings (00:01.024 and 00:01.536) were below the diagnostic's two-second minimum.

## Offline guarantee

At runtime the application requires no network access. All 405 MP3s, the manifest, and the five unit files are bundled locally under `content`; playback is from disk only. If media is missing or unreadable, the UI is expected to show a non-fatal status message (see `docs/UI_CONTRACT.md`).

## Verification record

```powershell
python tools/validate_content.py
python tools/validate_content.py --full-course
```

Both commands exit 0 in the settled 30-unit pack with `RESULT: PASS — zero missing media`: 5 levels, 30 units, **180 lessons**, **721 sections**, **1,780 blocks**, **2,567 vocabulary items**, **1,377 exercises**, **360 grammar points**, **441 speaking tasks**, **4,009 audio files**, **81,671,040 media bytes**, **8,703 unique IDs**, zero duplicate IDs, zero missing or unreferenced media. The Python validator's five-skill grandfathering remains keyed to `a1-u1-l1`. Counts in earlier sections describe pre-expansion states and are historical.

A bounded field-level correction after integrator review replaced `a1-u1-l6-ex-fb-02` with `a1-u1-l6-ex-writ-01` (Writing, Production, model answer plus four English self-checks, no audio) and `a1-u1-l6-spk-pair-01` with `a1-u1-l6-spk-rhythm-01` (RhythmGuidance, text-only, no model ID). L6 now covers all eight exercise types and the Shadowing+RhythmGuidance map. The generator skipped all 161 assets, so the manifest hash was `6F3A90E9…4124ED` at that point; the manifest does not embed unit bytes, so `content/curriculum.json` keeps hash `DFF597D1…46703A620` while `content/units/a1-u1.json` hashed `75913DB9…7A126A7AE` then.

A later bounded gate-blocker fix corrected the agreement mismatch in L6: block-05, its reading-exercise passage and the regenerated MP3 now all say `Enchantée !` for Léa, and L2 `prerequisiteLessonIds` is `["a1-u1-l1"]`. The stale MP3 was deleted before generation so the hash-skip could not preserve the old speech. Current `content/units/a1-u1.json` SHA-256 is `95DFD5D448C64933031C6742FF244DE11B62BD6FD35CFF90FD8837FD7E04F9DF`; the regenerated MP3 SHA-256 is `208AF502BC99C243F61EB2C22F65FBC91619FCC174EFD526ABFECCA4F48889C3` (57,312 bytes). All 100 legacy MP3s and manifest entries remain unchanged.

Against the authoritative Pass-2 baseline: 204/204 legacy IDs present with zero leaf differences, `a1-u1-l1` byte-identical, A2–C1 units byte-identical, 100/100 legacy audio hashes and manifest entries unchanged, and only the five appended lessons plus 61 MP3/manifest entries added. Core builds, smoke, new audio-rate checks and six-lesson UIA are owned by the integrator and are not claimed here; no new test project was added. Human French/audio review and learner testing remain pending.

## Expansion Pass 4 — final settled state (2026-11-30)

The course now has five levels, five units and **30 lessons (six per level)** with **121 sections, 243 blocks, 220 vocabulary items, 240 exercises, 60 grammar points and 70 speaking tasks**. The audio pack contains **405 MP3s / 12,241,728 bytes** with 405 manifest entries. Exercise-type counts are MultipleChoice 35, FillBlank 35, WordOrder 35, Translation 25, Dictation 30, ReadingComprehension 30, Writing 20 and DialogueCompletion 30. Speaking-kind counts are Shadowing 30, SpeakingPrompt 15, MinimalPair 10 and RhythmGuidance 15. All 989 IDs are unique.

Generation and validation evidence: `python tools/generate_audio.py` first ran with `generated 244, regenerated 0, skipped 161`; the rerun reported `generated 0, regenerated 0, skipped 405`, with zero missing and zero unreferenced media. Both `python tools/validate_content.py` and `python tools/validate_content.py --full-course` exited 0. Baseline comparison against the pre-Pass-4 snapshot proved **361 legacy IDs all present**, **10 legacy lessons unchanged**, and **161 legacy MP3 hashes and manifest entries unchanged**, while 628 IDs and 244 MP3s were added.

Selected editorial quality corrections accompany this expansion: A2 conditional forms, distance expressions and IPA notes were tightened; B1 non-spoken block text, register notes and model lengths were made specific; B2 model-text lengths and objectivity were improved; C1 reading prompts, anaphora and glosses were clarified. These are original authored revisions, not copied course text.

The curriculum hash is `BEC2AD6A7332DFB026E4B43D64A31DDDDD267A26728F707FFE17D5029FD06681`, the manifest hash is `D791CE856F44D1225DAAC88D09428A57171026A2990FCF71D156B21116F8A551`, and the content-version prefix is `fbcd52b41690` after the final text-only corrections. **Old backups are intentionally rejected** by the existing content-version gate after this large content change; learners must export a fresh backup. Settled integrator evidence includes Release build exit 0 with 0 warnings/errors, isolated smoke exit 0, ten representative audio-rate checks, full source and packaged all-level WPF UIA `P4_UI_WORKFLOW_PASS`, package content/checksum audit, and zero diagnostic exceptions. Human French/audio review and learner testing remain pending.

## Mastery slice — schema 3 and a2-u2 (2026-11-30)

The manifest is schema 3 with `version` and `minimumAppVersion` both `1.3.0` and adds `units/a2-u2.json`. `a2-u2` "Around town: services and practical errands" has six lessons using the accepted four-section/eight-block template: opening hours, shopping, transport, problems, errands integration, and a review/mediation lab. It contains 10 local can-do descriptors (Reception, Production, Mediation), 17 same-unit typed edges, five spiral links to A1/a2-u1 (the cross-unit Reviews edge was replaced by a spiral link), eight input-library items (five text-only, three narrated) with 18 multiple-choice checks, one text task pack with a four-criterion rubric and model, an 11-item ordered cumulative check, and an L6 Writing revision exercise. No Dialogue blocks or DialogueCompletion exercises appear in a2-u2; no authentic dialogues were added. The Python validator checks `a2-u2` against the seven permitted non-DialogueCompletion exercise types, while other units retain all eight; L6 uses a second Writing exercise for the revision flow.

The narrated input items are `a2-u2-in-03`, `a2-u2-in-06` and `a2-u2-in-08`. The fixed six-lesson template additionally requires 73 lesson MP3s (spoken blocks, vocabulary and dictation), so 76 MP3 entries were added in total. This is an explicit interpretation of the "three new MP3s for narrated input items" requirement as applying to the input library, not to the whole pack.

Generator and validator commands exited 0: the final generator run reported `generated 0, regenerated 0, skipped 481` with an unchanged manifest; both `python tools/validate_content.py` and `python tools/validate_content.py --full-course` reported `RESULT: PASS — zero missing media`. Against `fla-mastery-baseline-20261130`: 989/989 legacy IDs present, 30/30 legacy lessons unchanged, five legacy unit files byte-identical, 405/405 legacy MP3 hashes and manifest entries unchanged; 253 content IDs and 76 MP3/manifest entries were added.

All can-do wording is local practice evidence, not CEFR calibration, certification, a mastery score, or guaranteed achievement. Interaction and online-interaction modes remain reserved and rejected. Human French/IPA/audio review, pedagogical and rubric review, learner testing, and all Core/WPF builds, smoke, UIA and audio-rate checks are owned by the integrator and are not claimed here. Old backups remain intentionally rejected because the content version changed.
