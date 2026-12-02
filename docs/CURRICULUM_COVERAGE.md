# Curriculum coverage — modular schema-2 A1–C1 spine

Status: schema 3 / version 1.3.0 30-unit expansion settled 2026-12-01. Thirty units, 180 lessons, 721 sections, 1,780 blocks and 4,009 MP3s. **This is a broad original A1–C1 course core, not a claim of native-level lexical coverage, external mastery or certification.** Owner: content lane. See `docs/CONTENT_PROVENANCE.md` for authorship and media records.

## Summary

| CEFR level | Status | Units | Lessons | Sections | Exercises | Speaking | Notes |
|---|---|---|---|---|---|---|---|
| A1 | Six-lesson template | 1 | 6 | 25 | 48 | 14 | `a1-u1-l1` frozen; L2 names, L3 questions, L4 numbers/age, L5 introductions, L6 conversation lab. |
| A2 | Two six-lesson units | 2 | 12 | 48 | 96 | 28 | `a2-u1` routines plus new `a2-u2` around-town mastery pilot. |
| B1 | Six-lesson template | 1 | 6 | 24 | 48 | 14 | Narratives, opinions, connected speech and work/study situations. |
| B2 | Six-lesson template | 1 | 6 | 24 | 48 | 14 | Abstract topics, registers, longer texts and presentations. |
| C1 | Six-lesson template | 1 | 6 | 24 | 48 | 14 | Implicit meaning, persuasion, complex grammar and professional discussion. |

The manifest hard-cuts to `schemaVersion: 2`, `version: "1.1.0"` and `minimumAppVersion: "1.1.0"`, with unit summaries pointing at `units/<unit-id>.json`. Both validator modes exit 0; legacy IDs/media are intact.

## Per-lesson exercise matrix

The frozen `a1-u1-l1` has 12 exercises (the original eight plus four new types). L2–L5 have seven exercises each (L2/L4: MC, FillBlank, WordOrder, Translation, Dictation, Reading, DialogueCompletion; L3/L5 replace Translation with Writing); L6 has all eight. A2–C1 lessons were expanded to six per level in Expansion Pass 4; their current exercise mix is included in the settled totals below. This pre-Pass-4 statement records that all 204 then-existing content IDs and their fields were unchanged, with only the A1 `canDo` strings changed intentionally, identically in the manifest and unit file.

## Six-lesson template (Pass 2 A1 origin, extended to all levels in Pass 4)

The A1 lessons below are the original proven template; Expansion Pass 4 applies the same six-lesson, four-section shape to A2–C1 with level-appropriate prose, so every level now has six lessons.

| A1 lesson | Focus | Sections/blocks | Vocab/grammar | Exercises | Speaking |
|---|---|---|---|---|---|
| `a1-u1-l1` | Greetings and introductions (frozen) | 5 / 11 | 8 / 2 | 12 | 4 |
| `a1-u1-l2` | Saying your name: je m'appelle, moi c'est | 4 / 8 | 7 / 2 | 7 | 2 |
| `a1-u1-l3` | Asking names, tu/vous, intonation | 4 / 8 | 7 / 2 | 7 | 2 |
| `a1-u1-l4` | Numbers 0–20 and age | 4 / 8 | 7 / 2 | 7 | 2 |
| `a1-u1-l5` | Introducing someone else: c'est, il/elle | 4 / 8 | 7 / 2 | 7 | 2 |
| `a1-u1-l6` | First conversation lab with cumulative review | 4 / 8 | 8 / 2 | 8 | 2 |

Each new lesson uses the fixed block pattern Objective/WarmUp (non-spoken), Explanation/Example (spoken), Listening for L2–L4 or Reading for L5–L6 plus GuidedPractice (spoken), Checkpoint/Recap (non-spoken). Checkpoints link a same-lesson ordered exercise subset covering all five skills. Shadowing copies a same-lesson spoken block verbatim; the second speaking task follows the map L2 prompt, L3 pair, L4 rhythm, L5 prompt, L6 rhythm. Prerequisites are informational: L2→L1, L3→L2, L4→L3, L5→L4, L6→L1–L5.

## Schema-2 structure and A1 thin slice

`content/curriculum.json` is now a manifest; each unit's full lessons live in `content/units/<unit-id>.json`. Every legacy flat lecture became 4-5 ordered sections with lesson-prefixed section IDs, named objectives and estimated minutes. The frozen `a1-u1-l1` has five sections: Orientation (blocks 1-2), Presentation (3-4), Communication (5-6), GuidedPractice (7-9) and Consolidation (10-11); each new A1 lesson L2–L6 uses four sections. The original eight A1 blocks remain the first eight in flattened order, so resume indices keep their meaning.

| Appended block | Kind | Spoken? | Media | Purpose |
|---|---|---|---|---|
| `a1-u1-l1-block-09` | GuidedPractice | yes | new `media/audio/a1-u1-l1-block-09.mp3` | Model full introduction; replay and repeat at the learner's pace |
| `a1-u1-l1-block-10` | Checkpoint | no | none; `exerciseIds` links all 12 existing A1 exercises in lesson order | Check core skills through the existing Practice engine; does not complete the lesson |
| `a1-u1-l1-block-11` | Recap | no | none | State what the learner can now do and invite replay |

Non-spoken blocks set `audioFile: null`; the generator added exactly one MP3 and one manifest entry. Speaking tasks, exercises, vocabulary and grammar are unchanged.

| New ID suffix | Type | Skill | Media | Shape |
|---|---|---|---|---|
| `-ex-dict-01` | Dictation | Listening | one unique MP3 per lesson | `french` null; transcript hidden until feedback; answer is the spoken French; acceptable answers are normalized orthographic variants |
| `-ex-read-01` | ReadingComprehension | Meaning | none | original French passage, distinct options, one correct option |
| `-ex-writ-01` | Writing | Production | none | model French answer plus 3–4 English self-checks in the required `checklist`; `acceptableAnswers` null; explicit self-assessment, no automatic scoring |
| `-ex-dlg-01` | DialogueCompletion | Production or Meaning | none | original French dialogue with `___` blank; options+answer or typed variants; explanation states register and context |

Across the new exercises, lessons A1–C1 use level-appropriate French: greetings and names, daily routines, weekend stories, a car-free-centre debate, and a professional discussion of flexibility versus control. Writing lengths scale from three sentences (A1) to about 150 words (C1). All skills remain covered in every lesson, including A1 now that dictation is tagged Listening.

## Speaking task matrix

The frozen A1 lesson `a1-u1-l1` and the five legacy A2–C1 lessons each have four speaking tasks, one per kind. The five new A1 lessons L2–L6 each have two: a Shadowing task that copies a same-lesson spoken block verbatim, plus one task from the approved rotation (L2 SpeakingPrompt, L3 MinimalPair, L4 RhythmGuidance, L5 SpeakingPrompt, L6 RhythmGuidance). The A1 unit collectively covers all four kinds. Every task uses stable parent-prefixed IDs and a 3-4 item English self-check `checklist`. Self-assessment records an event only; there is no automatic speech scoring, no scheduler state and no mastery row.

| ID suffix | Kind | Model audio | Same-lesson `modelItemId` | Level-appropriate content |
|---|---|---|---|---|
| `-spk-shadow-01` | Shadowing | existing block MP3 | yes, names a lecture block whose French is copied as the model | short greeting (A1), morning questions (A2), weekend sentence (B1), debate question (B2), hedged stance (C1) |
| `-spk-prompt-01` | SpeakingPrompt | none | null | self-introduction, morning routine, weekend retell, balanced view, hedged professional position |
| `-spk-pair-01` | MinimalPair | none (text only) | null | `tu/vous`, silent final `-s`, `ai/est`, `-ée/-er`, hedge vs assert |
| `-spk-rhythm-01` | RhythmGuidance | none (text only) | null | linking, question rise, story pausing, conditional rise/fall, concession emphasis |

No speaking task adds an audio field or a duplicate media reference. Human review of learner speech remains pending; recordings are local files excluded from content hashes and JSON backups.

## Pre-Pass-4 lesson content (historical)

These one-lesson descriptions record the earlier spines before Expansion Pass 4 expanded every level to six lessons; the settled current state is in the Expansion Pass 4 section below.

- **A1** `a1-u1-l1` *Bonjour / introductions* (frozen Expansion Pass-1 shape): 2 grammar points, 5 sections, 11 blocks (01–11), 8 vocabulary items, 12 exercises, 4 speaking tasks, 20 MP3s / 401,184 bytes including `block-09`.
- **A2** `a2-u1-l1` *A day in Lyon*: 2 grammar points, 8 blocks, 8 vocabulary items, 20 MP3s / 485,136 bytes.
- **B1** `b1-u1-l1` *A weekend to remember*: 2 grammar points, 8 blocks, 8 vocabulary items, 20 MP3s / 601,200 bytes.
- **B2** `b2-u1-l1` *Should city centres be car-free?*: 2 grammar points, 8 blocks, 8 vocabulary items, 20 MP3s / 856,368 bytes.
- **C1** `c1-u1-l1` *The future of work: flexibility or control?*: 2 grammar points, 8 blocks, 8 vocabulary items, 20 MP3s / 912,384 bytes.

Historical totals: pre-Pass-4 = 10 lessons / 161 MP3s / 361 IDs; Expansion Pass 4 = 30 lessons / 405 MP3s / 989 IDs. The 1.2.0 mastery totals were **36 lessons, 72 grammar points, 145 sections, 291 blocks, 263 vocabulary items, 283 exercises, 82 speaking tasks, 481 MP3s / 13,816,224 bytes, 1,242 unique IDs**; the 1.3.0 expansion supersedes them.

## Breadth still pending (later passes)

This remains a spine, not full CEFR coverage. Later passes should add further units and topics at every level, dictation with more varied accents/speakers, longer reading and writing tasks, deeper pronunciation work, learner testing, human review of speaking tasks and their model lines, and additional registers and genres. No level here is certified or exam-ready.

## Version and backup impact

Expansion Pass 4 changes curriculum bytes and adds 244 MP3s, so the app's SHA-256 `ContentVersion` changed and **backups made against earlier content packs are rejected on restore**. This is intentional version-gate behaviour; export a fresh backup after updating. Learner recordings are local files excluded from content hashes and JSON backups. No `goal.md` or progress state was edited by the content lane.

## Evidence (pre-Pass-4, historical)

The entries below record validation and baseline comparisons from earlier passes. Settled Expansion Pass 4 evidence follows in the next section.

- `python tools/generate_audio.py` (first run): exit 0; `generated 5, regenerated 0, skipped 94`. Second run: exit 0; `generated 0, regenerated 0, skipped 99`; manifest SHA-256 unchanged (`AD93DA7B…7E62`). After the Writing-checklist and dictation-prompt corrections, a further run also exited 0 with `generated 0, regenerated 0, skipped 99` and no manifest or MP3 change. Expansion Pass 1 generator: exit 0, `generated 1, regenerated 0, skipped 99`; rerun: exit 0, `generated 0, regenerated 0, skipped 100` with an unchanged manifest. Expansion Pass 2 generator: exit 0, `generated 61, regenerated 0, skipped 100`; rerun: exit 0, `generated 0, regenerated 0, skipped 161` with an unchanged manifest. Gate-blocker fix: `a1-u1-l6-block-05.mp3` was deleted and regenerated after correcting L6 block-05 and its reading passage to `Enchantée !`; L2 prerequisites are now `["a1-u1-l1"]`. At that pre-Pass-4 point the hashes were curriculum `DFF597D1…46703A620`, unit `a1-u1.json` `95DFD5D4…F7E04F9DF`, manifest `C311C6F9…421ECACE4FA`; these are superseded by the settled Expansion Pass 4 section below.
- `python tools/validate_content.py` on 2026-11-30: exit 0, `RESULT: PASS — zero missing media`; 5 levels, 5 units, 10 lessons, 41 sections, 83 blocks, 76 vocabulary items, 96 exercises, 20 grammar points, 30 speaking tasks, 161 audio references, 4,281,840 media bytes, 361 unique IDs, zero duplicates, zero missing media. Exercise types: DialogueCompletion=10, Dictation=10, FillBlank=15, MultipleChoice=15, ReadingComprehension=10, Translation=13, WordOrder=15, Writing=8. Speaking kinds: MinimalPair=6, RhythmGuidance=7, Shadowing=10, SpeakingPrompt=7.
- `python tools/validate_content.py --full-course` on 2026-11-30: exit 0, `RESULT: PASS — zero missing media`.
- Pass-2 baseline comparison (`fla-expansion-pass2-baseline-20261130`): 204/204 legacy IDs present with zero leaf differences; `a1-u1-l1` byte-identical, A2–C1 unit files byte-identical; 100/100 legacy audio hashes and manifest entries unchanged. Only the A1 `canDo` strings (identical in both files), five appended lessons with 157 new IDs, and 61 new MP3/manifest entries differ. The validator exemption is now keyed to lesson ID `a1-u1-l1`, not the A1 level.
- Expansion Pass 1 baseline comparison (`fla-expansion-pass1-baseline-20261130-1\content`): 180/180 legacy IDs present and field-for-field identical; original A1 eight-block order unchanged; 99/99 legacy audio hashes and manifest entries unchanged; only `a1-u1-l1-block-09.mp3` and its manifest entry were new.
- Authoritative baseline comparison (`fla-pass4-c1-baseline`): 140/140 legacy content IDs present; **130/130 legacy lesson-owned records** (10 grammar points, 40 vocabulary items, 40 lecture blocks, 40 original exercises) field-for-field unchanged; 40/40 original exercises unchanged; 94/94 legacy audio hashes unchanged; 94/94 legacy manifest entries unchanged; top-level version fields unchanged. The only differences from the baseline are the five unit and five lesson containers whose `exercises` arrays gained four new IDs each, plus 20 new exercises and 5 new dictation MP3s/manifest entries.
- Pass-5 baseline comparison (`fla-pass5-pass4-baseline`): 160/160 legacy IDs present; 150/160 legacy records field-for-field identical — the ten differences are the five unit and five lesson containers with an additive `speaking` array, and no legacy field was removed or modified; 99/99 legacy audio hashes unchanged; 99/99 legacy manifest entries unchanged; top-level version fields unchanged. All 20 speaking IDs are new with 3–4 item checklists and no audio fields; non-Shadowing `modelItemId` values are null. An in-memory cross-lesson `modelItemId` produced exactly one `does not name an item in this lesson` error.
- Field corrections after review: all five Writing exercises now carry 3–4 English self-checks in `checklist` with `acceptableAnswers: null`, and all five Dictation prompts use exactly "Replay the audio and type exactly what you hear. The French transcript stays hidden until feedback." An in-memory negative case removing one Writing `checklist` produced `Writing checklist is required`.
- Speaking limitations: no automatic speech scoring, no scheduler or mastery rows, and human review of spoken performance remains pending; no new microphone or recording verification is claimed by the content lane.
- Historical settled build evidence on 2026-11-28 (before Expansion Pass 4): Release build exit 0 with 0 warnings/errors; fresh-binary isolated smoke exit 0 with empty stderr covering persistence, practice/retry/completion, backup/restore safety, version rejection, reset, all eight exercise types, and event-only neutral Writing feedback; five new dictation audio-rate checks exit 0 (A1 00:03.168, A2 00:03.576, B1 00:03.960, B2 00:04.752, C1 00:04.200; measured 0.75x/1.25x); live UIA passed optional placement, dictation, reading, neutral writing, dialogue, mastery, clean close, and zero diagnostic exceptions.
- **Historical integrator Pass-5 verification (2026-11-29):** Release build exited 0 with 0 warnings/errors; default/full-course validators and isolated smoke exited 0; representative A1–C1 block-01 audio-rate checks exited 0; real WAV replay passed. Full UIA passed `PASS5_UI_WORKFLOW_PASS`, including real microphone recording/index/list refresh/replay/checklist/self-assessment/retained deletion, accessibility save/reflow/restart, Delete Notes, Reset safety plus retained recordings, corruption banner/fresh Path, clean closes, and zero diagnostic exceptions. Static audit covered 67 source files with zero network APIs, remote XAML, secret patterns, hardcoded font consumers, or anti-streak mechanics.

## Expansion Pass 4 — final settled coverage (2026-11-30)

All five levels now contain six original lessons. Totals: **5 levels, 5 units, 30 lessons, 121 sections, 243 blocks, 220 vocabulary items, 240 exercises, 60 grammar points, 70 speaking tasks, 405 MP3s / 12,241,728 bytes and 989 unique IDs**. Exercise types: MultipleChoice=35, FillBlank=35, WordOrder=35, Translation=25, Dictation=30, ReadingComprehension=30, Writing=20, DialogueCompletion=30. Speaking kinds: Shadowing=30, SpeakingPrompt=15, MinimalPair=10, RhythmGuidance=15.

Generation: `python tools/generate_audio.py` first ran with `generated 244, regenerated 0, skipped 161`; the rerun reported `generated 0, regenerated 0, skipped 405`, with zero missing and zero unreferenced media. `python tools/validate_content.py` and `python tools/validate_content.py --full-course` both exited 0.

Baseline comparison: 361 legacy IDs all present, 10 legacy lessons unchanged, 161 legacy MP3 hashes and manifest entries unchanged; 628 IDs and 244 MP3s were added. Hashes: curriculum `BEC2AD6A7332DFB026E4B43D64A31DDDDD267A26728F707FFE17D5029FD06681`, manifest `D791CE856F44D1225DAAC88D09428A57171026A2990FCF71D156B21116F8A551`, and unit files A1 `95DFD5D4…E04F9DF`, A2 `B7D5E02D…8FDB7CC`, B1 `38973336…FA37693`, B2 `66CEF329…AFA561D`, C1 `C9B10863…BD3656`. Content-version prefix: `fbcd52b41690`.

Editorial quality corrections: A2 conditional forms, distance expressions and IPA notes; B1 specific non-spoken text, register notes and model lengths; B2 objectivity and model lengths; C1 reading prompts, anaphora and glosses. Settled integrator evidence includes Release build exit 0 with 0 warnings/errors, isolated and packaged smoke exit 0, ten representative source and packaged audio-rate checks, full source and packaged other-level WPF UIA `P4_UI_WORKFLOW_PASS` with zero diagnostic exceptions, and the final 883-file portable package audit. Human French/audio review and learner testing remain pending, and old backups are intentionally rejected because the content version changed.

## Mastery slice — schema 3 coverage (2026-11-30)

The 1.2.0 mastery pack was schema 3 / version 1.2.0 with six units and 36 lessons. New `a2-u2` "Around town: services and practical errands" adds six four-section/eight-block lessons, seven vocabulary items per lesson (eight in L6), two grammar points and two speaking tasks per lesson. It has 10 local can-do descriptors, 17 same-unit typed edges, five spiral links to A1/a2-u1, eight input-library items (five text-only, three narrated) with 18 multiple-choice checks, one text task pack with a four-criterion rubric, an 11-item cumulative check, and an L6 Writing revision exercise. The earlier cross-unit `edge-14` was replaced by `spiral-05`; can-do edges remain same-unit only.

`a2-u2` deliberately has no Dialogue blocks and no DialogueCompletion exercises. It is validated against the seven permitted non-dialogue exercise types; L6 covers those seven with a second Writing exercise for the revision flow. Other units retain all eight exercise types. Local can-do status is practice evidence, not CEFR calibration, certification or guaranteed mastery.

Hashes at the 1.2.0 mastery release (historical): curriculum `7684B967…D532C230E`, manifest `FBF9580E…6A1F761`, A2-u2 unit `9E294089…A3E3A8B0`; other unit hashes are unchanged from the Pass-4 record. Totals at that release: 145 sections, 291 blocks, 263 vocabulary items, 72 grammar points, 283 exercises, 82 speaking tasks, 481 MP3s / 13,816,224 bytes and 1,242 unique IDs. Both validators exit 0 with zero missing media. Baseline `fla-mastery-baseline-20261130`: 989 legacy IDs, 30 legacy lessons, five legacy unit files and 405 legacy MP3/manifest entries all preserved. Core/WPF builds, smoke, UIA and human French/audio review for the mastery slice remain unverified by the content lane.
