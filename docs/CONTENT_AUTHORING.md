# Content authoring guide

## Source of truth

From Expansion Pass 1 the pack uses **content schema 2**: `content/curriculum.json` is a small manifest (title, `schemaVersion: 2`, ordered CEFR levels, unit summaries with safe relative `sourceFile` paths, `version: "1.1.0"`, `minimumAppVersion: "1.1.0"`). The full units live in `content/units/<unit-id>.json`. The app loads the manifest, validates each path (relative, under `units/`, no hidden/system/reparse component, 5 MiB per-file cap, strict UTF-8 without BOM), hydrates the units, and computes a deterministic SHA-256 content version over every file under `content`. Audio paths are relative to that root. There is no v1 runtime loader; this is a hard cutover.

Do not rename or reuse an existing content ID. Learner progress, saved vocabulary, notes, bookmarks, review items, and backups refer to these IDs. A renamed ID is a migration, not an editorial change. `a1-u1-l1` is frozen: its sections, blocks 01–11, 12 exercises, vocabulary, grammar, speaking tasks and audio paths must never be edited or reordered. Expansion Pass 2 appends `a1-u1-l2`…`a1-u1-l6` after it and updates the A1 `canDo` strings identically in the manifest and the unit file.

## ID pattern

Use stable lowercase slugs:

```text
<level>-u<unit>-l<lesson>-<kind>-<short-name>
```

Examples:

```text
a1-u1-l1-block-01
a1-u1-l1-vocab-bonjour
a1-u1-l1-ex-mc-01
a1-u1-l1-spk-shadow-01
```

IDs must be globally unique across units, lessons, section IDs (`<lesson-id>-section-01`), grammar points, vocabulary, lecture blocks, exercises, and speaking tasks. Section and block IDs stay lesson-prefixed, never section-prefixed, so the flattened block order still drives resume.

## Adding a lesson

For the six-lesson A1 template, new lessons L2–L6 follow a fixed eight-block pattern in four sections: Orientation (block 01 Objective, block 02 WarmUp, both non-spoken), Presentation (03 Explanation, 04 Example, spoken), Communication (05 Listening for L2–L4 or Reading for L5–L6, plus 06 GuidedPractice, both spoken), Consolidation (07 Checkpoint with a same-lesson ordered exercise subset covering all five skills, and 08 Recap, both non-spoken). L2–L5 use seven vocabulary items and seven exercises; L6 uses eight of each. Each new lesson has two grammar points, two speaking tasks, 2–4 objectives and positive estimated minutes; prerequisites are informational only (L2→L1, L3→L2, L4→L3, L5→L4, L6→L1–L5). Shadowing copies a same-lesson spoken block's French verbatim and names it in `modelItemId`; the second task follows the approved map L2 SpeakingPrompt, L3 MinimalPair, L4 RhythmGuidance, L5 SpeakingPrompt, L6 RhythmGuidance; MinimalPair and RhythmGuidance are text-only.

1. Add the unit and lesson under the correct CEFR level in order A1, A2, B1, B2, C1.
2. Write original English support and natural French. Keep `canDo` outcomes learner-centred and level-appropriate.
3. Group the lecture into 4-5 ordered sections with `id`, `kind` (Orientation, Presentation, Communication, GuidedPractice, Consolidation), `title`, `objective`, `estimatedMinutes` and `blocks`. Lessons also carry 2-4 `objectives`, a positive integer `estimatedMinutes`, and `prerequisiteLessonIds`; schema-2 lessons serialize `sections` only, never `lecture`.
4. Spoken block kinds (Explanation, Example, Dialogue, PracticePrompt, Listening, Reading, GuidedPractice) need French model text and an `audioFile`. Non-spoken kinds (Objective, WarmUp, Notice, Checkpoint, Recap, Culture) must set `audioFile` to null and do not require French. A Checkpoint sets `exerciseIds` naming same-lesson exercises in lesson order; its answers come from the existing Practice engine and do not complete the lesson. Text-only new kinds add no media.
5. Author exercises with stable IDs, a primary answer, useful feedback, and type-appropriate fields:
   - MultipleChoice: at least two options; answer must be one option.
   - FillBlank: French source sentence required.
   - WordOrder: at least two tokens that assemble to the answer.
   - Translation: may be French-to-English or English-to-French; the prompt states direction and the answer uses the target language.
   - Dictation: `skill` is Listening, `french` stays null so the transcript is hidden until feedback, `audioFile` is unique, and the prompt is exactly "Replay the audio and type exactly what you hear. The French transcript stays hidden until feedback." Do not claim that nothing is scored: Practice does auto-compare the typed answer with accepted orthographic variants. `answer` is the spoken French; `acceptableAnswers` holds variants that normalize to the same answer key.
   - ReadingComprehension: `french` holds an original passage, options are distinct after app-style normalization, and the answer is one option.
   - Writing: `skill` is Production, `french`/`options`/`tokens`/`audioFile` are all null, `acceptableAnswers` is null, `answer` is a model French response, and the required `checklist` array carries 3-4 English self-check statements. The prompt states that this is self-assessment with no automatic scoring.
   - DialogueCompletion: `french` is an original dialogue containing a `___` blank; use either options plus answer, or typed `acceptableAnswers`; the explanation states the register and context. No new dialogue audio is generated.
6. Add one or two speaking tasks with stable `-spk-shadow-01`, `-spk-prompt-01`, `-spk-pair-01` and `-spk-rhythm-01` IDs; every unit must collectively cover all four kinds. Each has `id`, `kind`, `title`, `french`, `englishGuidance`, `checklist` (3-4 English self-checks) and `guidance`. Shadowing sets `modelItemId` to an existing lecture block in the SAME lesson and copies that block's French as its model French so the existing MP3 can be played. SpeakingPrompt, MinimalPair and RhythmGuidance leave `modelItemId` null and add no audio fields. Minimal pairs and rhythm guidance are text-only.
7. Keep Objective/WarmUp/Recap text lesson-specific; the recap must state what the learner can now do. Writing models should approximate the requested length. Text-only MinimalPair guidance uses “notice”, not “listen/hear”, and choice prompts must not promise audio when `audioFile` is null.
8. Update `content/media/audio/manifest.json` by running the generator. Speaking tasks must add no media.
9. Run both validators and the application smoke diagnostic.

## Audio

Authoring command:

```powershell
python tools/generate_audio.py
```

The generator reads the manifest's unit summaries, loads each `units/*.json`, and scans lesson sections/blocks plus vocabulary and exercises. It uses `edge_tts` and needs network access only while creating missing or changed MP3s; the shipped app never calls it. Existing files with a matching manifest hash are skipped, so reruns are idempotent. Retries are bounded. The generator speaks `french` when present and falls back to `answer` otherwise; dictation keeps `french` null, so the MP3 speaks the exact answer string. Non-spoken blocks and text-only speaking tasks add no media.

For the Expansion Pass 4 template, every new L2–L5 lesson must carry exactly 12 MP3 references: four spoken blocks, all seven vocabulary items, and one dictation. L6 carries exactly 13: four spoken blocks, all eight vocabulary items, and one dictation. Each five-lesson append therefore adds 61 unique MP3s. Lane reports must assert these counts before integration; missing-media validator errors are expected until the integrator runs the single generator pass.

The Python validator reads the manifest and every `units/*.json` file. It requires schema 3 with version and minimumAppVersion 1.3.0, ordered levels, safe unit paths, 4-5 ordered sections per lesson, parent-prefixed section/block IDs, spoken/non-spoken audio rules, same-lesson checkpoint exercise IDs in lesson order, and matching media hashes. Per-lesson minimums are four exercises and three exercise types, with at least one speaking task; at **unit** level the pack must cover all eight exercise types (MultipleChoice, FillBlank, WordOrder, Translation, Dictation, ReadingComprehension, Writing, DialogueCompletion), all five skills and all four speaking kinds — except the scoped `a2-u2` unit, which is validated against the seven permitted non-DialogueCompletion types while Dialogue blocks and DialogueCompletion exercises are explicitly rejected there. The Python validator enforces five exercise skills in every lesson except the exact legacy lesson ID `a1-u1-l1`, which is grandfathered by ID because its original listening work was lecture-based; new A1 lessons follow the five-skill rule. The Core validator applies a separate contract: unit-level coverage of all eight exercise types, all five skills and all four speaking kinds, together with per-lesson minimums (at least four exercises, three exercise types and one speaking task). These two contracts are intentionally different; do not confuse them when authoring. Both `--full-course` and default mode now pass because every level has a complete unit. When authoring, keep existing block order: the first eight A1 blocks remain the legacy positions, and the Pass-1 thin-slice blocks append after them.

## Version and backup impact

Any curriculum or media byte change changes `ContentVersion`. A backup made for another content version is rejected on restore. This is deliberate: it prevents stale learner references from silently attaching to changed content. The eight-type exercise increment changes both the curriculum bytes and the manifest (five new dictation MP3s), so **backups created against the previous content version are rejected**; learners must export a fresh backup after updating, and no old backup should be expected to import.

Expansion Pass 2 appends five A1 lessons and 61 new MP3s, so backups made against earlier packs are rejected; this is expected. The Pass-5 speaking increment and Expansion Pass 1 already changed bytes and hard-cut schema 2/version 1.1.0. Learner recordings live under the data root and are deliberately excluded from content hashes and JSON backups. For a curriculum update, either keep learner-facing IDs stable and accept that backups require the matching content pack, or implement an explicit migration before changing the compatibility policy. Never bypass the content-version gate just to make an old backup import.

## Mastery slice authoring (schema 3, a2-u2)

The `a2-u2` pilot adds optional unit fields `canDoGraph`, `canDoEdges`, `inputLibrary`, `taskPacks`, `spiralLinks` and `cumulativeCheck`, plus optional lesson fields `spiralFromLessonIds` and `recycledItemIds`. Can-do endpoints must be same-unit lesson, descriptor, exercise, input-check or task IDs; cross-unit reuse belongs in `spiralLinks`, not in `canDoEdges`. Only Reception, Production and Mediation modes are authored; Interaction/OnlineInteraction are reserved and rejected. Input items carry a same-unit `lessonId`, 1–4 checks with distinct normalized options, and safe manifested audio only for Listening/ListeningAndReading. Text task packs carry a 3–4 criterion rubric and model text. Cumulative checks use 10–12 ordered same-unit auto-graded IDs. `a2-u2` has no Dialogue blocks and no DialogueCompletion exercises: its L6 covers the seven permitted non-dialogue types, with a second Writing exercise for the revision flow. Other units retain all eight exercise types. Local can-do wording is practice evidence, never CEFR calibration or certification.

## Acceptance evidence

Record exact commands and exit codes in the lane report to the orchestrator. The content lane does not edit `goal.md` or progress state. A content change is not complete until:

- the Core project builds with zero errors;
- the Python validator reports zero missing media;
- the real curriculum passes Core validation through the app smoke path;
- the changed lesson plays, exercises evaluate, review state persists, and backup/restore still works;
- `docs/CURRICULUM_COVERAGE.md` and `docs/CONTENT_PROVENANCE.md` describe the shipped pack accurately.
