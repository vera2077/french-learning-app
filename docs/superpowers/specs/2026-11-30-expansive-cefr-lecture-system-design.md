# Expansive CEFR Lecture System — Design

Status: Approved for implementation  
Date: 2026-11-30  
Scope: Course architecture, richer lecture experience, modular content pack, and one complete A1 template unit

## Intent

Turn the existing technically complete but minimal course spine into a scalable, standalone French course. A learner should be able to move from A1 to C1 through coherent units, substantial lectures, guided practice, cumulative review, and integrated skills without needing another textbook.

The first implementation increment proves the model on one complete A1 unit. It is a template for later A1–C1 authoring, not a claim that the whole course has already been written.

## Current state

The app currently has:

- five CEFR levels;
- one unit and one lesson per level;
- eight flat lecture blocks, eight vocabulary items, and twelve exercises per lesson;
- audio plus transcript playback, separate practice/review routes, notes, bookmarks, speaking self-assessment, and local progress;
- a single `content/curriculum.json` file containing the whole course.

This is enough to validate the software, but not enough to teach the whole language. The lecture model has no sections, objectives, staged explanation, guided discovery, checkpoints, recap, or modular authoring structure.

## Goals

1. Build a hybrid spiral course: focused lessons grouped into coherent units, with deeper explanation and integrated workshops.
2. Give every lesson a clear instructional sequence rather than a flat transcript.
3. Support many lessons without making the content pack or authoring workflow unmanageable.
4. Reuse the existing exercise, review, mastery, audio, notes, bookmark, search, and backup systems.
5. Preserve offline use, original content, stable IDs, keyboard access, and the no-streak product philosophy.
6. Produce one complete A1 unit that demonstrates the final quality bar.

## Non-goals

- Writing the entire A1–C1 course in the first increment.
- Video, cloud AI tutoring, accounts, subscriptions, telemetry, or internet-dependent lessons.
- Automatic speech scoring or official DELF/DALF certification claims.
- Mobile clients or installer-only distribution.
- New test projects, mocks, or CI infrastructure; existing smoke and external UIA evidence will be extended.

## Approaches considered

### 1. Deepen only the existing five lessons

Fastest, but still leaves the learner with five isolated lessons. It does not create a course path or a scalable authoring model.

### 2. Create many short, thin lessons

Broad coverage, but explanations and practice become fragmented. Learners would see many titles without enough depth to retain the language.

### 3. Hybrid spiral modular course — recommended

Each unit contains focused core lessons, an integrated communication workshop, and cumulative review. Each lesson has structured sections and checkpoints. Content is stored as a small manifest plus per-unit JSON files.

This balances breadth and depth, matches the existing WPF architecture, and gives later A1–C1 authoring a repeatable quality bar.

## Course architecture

### Level → unit → lesson → section → block

- **Level:** A1, A2, B1, B2, or C1.
- **Unit:** a coherent communicative theme with learner-centred `canDo` outcomes.
- **Lesson:** one manageable teaching objective, usually 15–25 minutes.
- **Section:** a stage in the lesson, such as orientation, presentation, communication, guided practice, or consolidation.
- **Block:** the actual explanation, example, dialogue, notice, activity, checkpoint, or recap.

A unit should normally contain:

- four to six core lessons;
- one integrated communication workshop;
- one review/consolidation lesson;
- cumulative exposure to earlier vocabulary and grammar.

The exact count can vary by level. C1 units may use longer texts and fewer, denser lessons; A1 units use more repetition and smaller steps.

### Spiral review

Later units deliberately reuse earlier language in new contexts. Review is driven by actual exercise answers and the existing first-attempt/retry scheduler, not by daily obligation.

## Content model changes

### Modular content pack

Replace the single monolithic curriculum file with:

```text
content/
  curriculum.json                 // course manifest and unit references
  units/
    a1-u1.json
    a2-u1.json
    ...
  media/
    audio/
      ...
      manifest.json
```

`curriculum.json` stores course metadata, CEFR levels, and unit summaries with safe relative `sourceFile` references. Each unit file stores the full unit and its lessons.

`ContentService` loads the manifest, validates each unit path, hydrates the runtime curriculum, and keeps the existing deterministic content hash over every file under `content`. Existing size and reparse-point protections remain in force.

This avoids the current 1 MiB curriculum-file ceiling becoming a barrier to course growth. Unit files remain under the existing 5 MiB per-file cap, and the pack remains under the 64 MiB total cap.

### Lecture sections

Add:

```csharp
LectureSection(
    string Id,
    LectureSectionKind Kind,
    string Title,
    string Objective,
    int EstimatedMinutes,
    IReadOnlyList<LectureBlock> Blocks)
```

Section kinds:

- `Orientation`
- `Presentation`
- `Communication`
- `GuidedPractice`
- `Consolidation`

### Richer lesson metadata

Add optional/current fields:

- `objectives`: 2–4 learner-facing outcomes;
- `estimatedMinutes`;
- `prerequisiteLessonIds`;
- `sections`.

Schema 2 is a hard cutover: lessons use `sections` and never carry both `lecture` and `sections`. A one-time migration converts existing flat lectures into real sections while preserving every block ID and relative order. Existing A1 blocks remain the first eight flattened positions; new A1 blocks are appended after them. The existing A1 lesson may therefore exceed the new-lesson target. No runtime v1 loader is retained.

### Richer lecture blocks

Extend `LectureBlock` additively:

- `title`;
- existing `kind`, `english`, `french`, `ipa`, `audioFile`;
- optional `exerciseIds` for guided practice/checkpoints;
- optional `vocabularyIds` and `grammarIds` links.

New block kinds:

- `Objective`
- `WarmUp`
- `Notice`
- `Listening`
- `Reading`
- `GuidedPractice`
- `Checkpoint`
- `Recap`
- `Culture`

Existing kinds remain valid. `Explanation`, `Example`, `Dialogue`, `PracticePrompt`, `Listening`, `Reading`, and `GuidedPractice` are spoken blocks and require both French model text and `audioFile`. `Objective`, `WarmUp`, `Notice`, `Checkpoint`, `Recap`, and `Culture` are non-spoken and must not set `audioFile`; checkpoint audio comes from its linked exercises.

### Validation changes

- Content schema moves to version 2 because the pack structure and lecture structure change.
- App version moves to 1.1.0 and the manifest requires 1.1.0.
- Backup format and learner database schema do not change.
- Existing IDs and media paths remain stable.
- Existing A1 block order remains intact; new material is appended so `LastBlockIndex` keeps its meaning.
- Existing A2–C1 lessons are migrated into unit files without changing their IDs, text, order, or audio.
- Per-lesson exercise requirements become pedagogically realistic:
  - every lesson has at least four exercises and at least three exercise types;
  - every unit collectively covers all eight exercise types and all five skills;
  - every lesson has one or two speaking tasks;
  - every unit collectively covers all four speaking kinds.
- Every checkpoint exercise ID must exist in the same lesson.
- Section and block IDs remain lesson-prefixed (`a1-u1-l1-section-01`, `a1-u1-l1-block-01`), not section-prefixed.
- `prerequisiteLessonIds` is informational only; it never locks lessons or changes Path availability.
- All media references must resolve and match the manifest.

Any content byte change creates a new `ContentVersion`. Older backups will be rejected by the existing clear different-lesson-pack message. This is expected and must be documented.

## Lecture experience

### Layout

The Lecture route becomes a structured workspace:

- **Header:** unit, lesson title, estimated time, objectives, and progress.
- **Section outline:** current section and all lesson sections, with completion state.
- **Main panel:** the current section and its blocks.
- **Sidebar:** playback, vocabulary, grammar, notes, and bookmarks.
- **Bottom navigation:** previous/next block, previous/next section, and checkpoint action.

At the minimum 900×650 window size, the outline becomes a compact horizontal or collapsible strip rather than squeezing the main text.

### Block rendering

Different block kinds receive different presentation:

- objectives and warm-ups: short instructional cards;
- explanations: English guidance with French examples;
- examples/notices: side-by-side French and English;
- dialogue/listening/reading: model text, transcript controls, and comprehension prompts;
- guided practice/checkpoints: a clear action that opens the relevant exercises;
- recap: key language and “what you can do now”.

The existing audio player remains the single playback engine. Every spoken block retains replay, speed, transcript, IPA, and English-display controls.

### Checkpoints reuse Practice

A checkpoint block stores `exerciseIds`. The Lecture route opens Practice with a `PracticeTarget` containing:

- lesson ID;
- the checkpoint exercise subset;
- the lecture block to return to;
- `isCheckpoint = true`.

Checkpoint answers still update item progress and review scheduling, but they do **not** mark the whole lesson completed. Checkpoint exercises remain part of full-lesson practice; each attempt uses the normal first-attempt/retry scheduler, and full practice may present them again as ordinary practice. Returning from a checkpoint moves to the next lecture block when one exists, otherwise it stays on the checkpoint. `LastBlockIndex` follows that position. Full lesson practice keeps the current completion behavior.

### Progress and resume

The existing `LessonProgressRecord.LastBlockIndex` remains the durable resume point. The UI derives the current section from the flattened block order. No new learner table is required for this increment.

Path progress remains lesson-based. Unit completion is derived from completed lessons.

## Path and navigation

With multiple lessons per unit, Path becomes unit-aware:

- unit cards show title, description, can-do outcomes, lesson count, and completion;
- lesson rows show title, summary, estimated time, objectives, and status;
- the existing resume card chooses the latest in-progress lesson, then the first not-started lesson;
- existing Open lecture, Practice, Placement, and accessibility behavior remains.

Search, phrase lookup, notes, bookmarks, and review automatically include the new sections and blocks through the existing curriculum index.

## First A1 template unit

Preserve unit ID `a1-u1` and lesson ID `a1-u1-l1`. Expand the unit to six lessons:

1. **Greetings and politeness** — bonjour, salut, goodbye, time-of-day greetings.
2. **Saying your name** — je m'appelle, moi c'est, short replies.
3. **Asking someone's name** — tu/vous, question words, intonation.
4. **Numbers and age** — 0–20, age questions, polite personal details.
5. **Introducing someone else** — c'est, il/elle, basic third-person introductions.
6. **First conversation lab** — integrated dialogue, listening, reading, writing, speaking, and unit review.

Each new lesson targets:

- 4 sections;
- 6–8 lecture blocks;
- 6–8 vocabulary items;
- 1–2 grammar points;
- 6–8 exercises in a natural mix;
- 1–2 speaking tasks.

The existing `a1-u1-l1` preserves its original eight blocks and may exceed these targets. The unit as a whole covers all eight exercise types, all five skills, and all four speaking kinds. Later lessons revisit earlier language.

### Quality bar

A lesson is accepted only when:

- the learner can see what they will learn and why it matters;
- explanation precedes production;
- examples are natural, original, and level-appropriate;
- guided practice gives useful feedback;
- a checkpoint proves the core skill;
- the recap states what the learner can now do;
- vocabulary and grammar recur later in the unit;
- audio is clear and every media reference resolves;
- the lesson works by keyboard and with text scaling;
- no copy implies a streak, ranking, guilt, certification, or automatic speech score.

The template unit can be technically complete while human French/audio review is documented as pending. The course must not be described as comprehensive until that review is complete.

## Accessibility and platform behavior

- Preserve visible focus, logical tab order, route focus handoff, and the focus-only skip link.
- Every section, block, checkpoint, and unit control receives a meaningful AutomationProperties name.
- Status changes use the existing polite live region.
- Text scale, dark mode, black dark title bar, nested wheel scrolling, and the embedded icon remain intact.
- Non-spoken blocks must not expose dead audio controls.
- Long lessons use bounded lists and the existing wheel-bubbling behavior.

## Authoring workflow

- `tools/validate_content.py` reads the manifest and unit files and enforces the new structure.
- `tools/generate_audio.py` scans unit files, preserves existing matching MP3s, and updates the manifest.
- `docs/CONTENT_AUTHORING.md` documents the section/block/checkpoint rules.
- `docs/CURRICULUM_COVERAGE.md` reports units, lessons, sections, blocks, vocabulary, exercises, speaking tasks, media, and deliberate omissions.
- `docs/CONTENT_PROVENANCE.md` records original authorship, synthesized voices, and review limitations.

## Migration and compatibility

- Preserve all existing 180 content IDs and 99 MP3s.
- Migrate existing units into `content/units/` without changing leaf content.
- Preserve the original A1 block order and append new blocks.
- Keep learner database migration at version 2.
- Keep backup envelope/snapshot schema at version 1.
- Hard cutover to content schema 2 and app version 1.1.0; no runtime v1 compatibility loader.
- Migrate legacy flat lectures into schema-2 sections before shipping.
- Rebuild and reverify the portable package after the increment.
- Document that backups from the previous content version are intentionally rejected.

## Verification

Extend existing evidence rather than adding a test project:

1. Release solution build with zero warnings/errors.
2. Python default and full-course validators with zero missing media.
3. Existing isolated `--smoke` extended for modular loading, section/block validation, checkpoint subset semantics, return-to-lecture behavior, and unchanged full-lesson completion.
4. Focused UIA:
   - Path unit grouping and six-lesson navigation;
   - section outline and previous/next navigation;
   - each new block kind renders correctly;
   - checkpoint opens only its exercise subset and returns to the lecture;
   - checkpoint does not complete the lesson; full practice does;
   - notes/bookmarks/audio/search still work;
   - keyboard flow and restart resume work;
   - clean close and zero diagnostic exceptions.
5. Representative audio-rate checks for new spoken blocks.
6. Content baseline comparison proving existing IDs/media remain intact.
7. Static offline/anti-streak/security audit.
8. Oracle design/gate review before the final portable rebuild.

## Risks

- **Content volume:** six rich lessons plus audio is substantially more work than the current spine. The first unit must prove the authoring rhythm before scaling.
- **Language quality:** synthesized audio and AI-authored text need human review before the course is described as comprehensive.
- **Content size:** modular unit files and existing caps must be validated as the course grows.
- **Resume stability:** inserting or reordering existing blocks could invalidate `LastBlockIndex`; existing order must be preserved.
- **Backup compatibility:** content changes intentionally reject old backups.
- **UI complexity:** the richer lecture must remain calm and usable at 900×650, not become a dense editor.

## Calls made in this design

- Use a hybrid spiral course rather than either thin micro-lessons or only five deep lessons.
- Use modular per-unit content files.
- Reuse Practice for lecture checkpoints instead of building a second answer engine.
- Keep learner database and backup formats unchanged.
- Prove the system with one six-lesson A1 unit before scaling.
- Treat prerequisites as informational, keep IDs lesson-prefixed, and keep checkpoint exercises in full practice.

## What is left to the builder

Detailed file-level implementation, exact XAML templates, content prose, audio generation, and focused verification. The first implementation should not expand beyond the A1 template unit until the lecture format and authoring workflow are accepted.
