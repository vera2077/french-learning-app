# Expansive CEFR Lecture System — Implementation Plan

Status: Expansion Pass 4 design approved-with-changes; per-level map and audio budget integrated; ready for lane dispatch
Date: 2026-11-30
Source design: docs/superpowers/specs/2026-11-30-expansive-cefr-lecture-system-design.md

## Cross-pass invariants

- Keep C#/.NET 8 WPF+MVVM, offline/personal use, original content, no accounts/cloud/telemetry/streaks, and the no-admin portable release.
- Preserve all existing 180 content IDs and 99 MP3s. Existing A1 blocks remain the first eight flattened positions; new A1 blocks append.
- Hard-cut to content schema 2 and app/content-pack version 1.1.0. Keep learner DB migration 2 and backup envelope/snapshot schema 1.
- Keep deterministic content hashing, path/reparse/size guards, AtomicFile, canonical backup JSON, and the existing different-lesson-pack rejection.
- Extend existing smoke and temporary external UIA only; no new test projects, mocks, harnesses, CI, cloud/AI, or automatic speech scoring.
- Every pass ends with a green Release build, focused runtime evidence, updated goal.md, and an oracle gate.

## Expansion Pass 1 — schema, modular pack, and thin end-to-end slice

Goal: load a schema-2 modular pack, show unit/section structure, and complete one lecture checkpoint through the existing Practice engine without changing learner storage.

### Lane A — Core contracts and loader

Scope: src/FrenchLearningApp.Core/** only.

- Add LectureSectionKind, LectureSection, new LectureBlockKind values, block links, lesson objectives/time/prerequisites/sections, and manifest/unit-source DTOs.
- Bump CoreVersions AppVersion to 1.1.0 and ContentSchemaVersion to 2; keep database/backup versions unchanged.
- Add `[JsonIgnore] public IReadOnlyList<LectureBlock> Lecture => Sections.SelectMany(section => section.Blocks).ToArray();` as a computed compatibility view. Serialized schema-2 lessons contain `sections` only, never both `lecture` and `sections`. Validator, backup semantics, search, index, speaking model references, and smoke continue to read the computed flattening; structural validation traverses `Sections` once.
- ContentService loads curriculum.json as a manifest, requires `version == "1.1.0"` and `minimumAppVersion == "1.1.0"`, validates safe relative unit `sourceFile` paths under `content/units`, and hydrates the runtime curriculum.
- Unit files use the same strict UTF-8/BOM policy as curriculum, are capped at 5 MiB, reject hidden/system/reparse files and reparse ancestors, and wrap failures in `ContentLoadException`. A hidden/system unit source is rejected rather than loaded outside the content hash.
- Preserve exact content-hash framing/order/caps/reparse behavior over manifest, unit files, and media.
- ContentValidator enforces schema-2 section/block rules, spoken/non-spoken audio rules, same-lesson checkpoint references, global IDs, and unit-level exercise/skill/speaking coverage. Non-spoken blocks do not require French; spoken blocks require French + audioFile.

Acceptance: Core Release build 0/0; migrated content loads; smoke proves modular loading, computed block flattening, unchanged learner/backup formats, and valid notes/bookmarks/events on section block IDs.

### Lane B — content/tool migration and thin A1 checkpoint

Scope: content/**, tools/validate_content.py, tools/generate_audio.py, content docs only.

- Split current curriculum into content/curriculum.json manifest plus content/units/<unit-id>.json files.
- Convert every legacy flat lecture into 4–5 ordered sections without changing leaf records or block order.
- Append A1 blocks `a1-u1-l1-block-09` (GuidedPractice, spoken), `block-10` (Checkpoint, non-spoken), and `block-11` (Recap, non-spoken). The checkpoint links existing same-lesson exercises in lesson order.
- Generate one new original MP3 at `content/media/audio/a1-u1-l1-block-09.mp3` and add its manifest entry. Checkpoint/Recap have no audio.
- Update Python validator/generator for manifest+unit files and schema-2 rules. All 99 legacy MP3s and manifest entries must remain byte-identical; new files are permitted.
- Update authoring/provenance/coverage docs for the new pack and intentional old-backup rejection.

Acceptance: default and --full-course validators exit 0; generator is idempotent; baseline comparison proves 180 legacy IDs and 99 legacy MP3s unchanged; new block-09 audio-rate check exits 0.

### Lane C — WPF logic and checkpoint flow

Scope: WPF ViewModels/**, Services/**, App/MainWindow code, existing SmokeDiagnostic; no XAML/Core/content/tools/docs.

Shared contract:

- `LectureSectionRow(LectureSection Section, int Index, string Title, string KindLabel, int BlockCount, int EstimatedMinutes, bool IsCurrent, bool IsComplete)`.
- `UnitPathRow(string UnitId, string Title, string Description, IReadOnlyList<string> CanDo, int LessonCount, int CompletedCount, IReadOnlyList<PathItem> Lessons)`.
- `PracticeTarget(string LessonId, IReadOnlyList<string> ExerciseIds, string? ReturnBlockId, bool IsCheckpoint)`; ReturnBlockId is the checkpoint block ID.
- Extend `LectureTarget(string LessonId, string? BlockId, bool AdvanceAfterReturn = false)`; checkpoint return sets AdvanceAfterReturn=true.

LectureViewModel:

- Expose `Sections`, `CurrentSection`, flattened `Blocks`, `CurrentBlock`, `CurrentBlockIndex`, `HasCurrentBlockAudio`, `PreviousSectionCommand`, `NextSectionCommand`, and `OpenCheckpointCommand`.
- Maintain an explicit block-index → playlist-index map (or -1). Use it for SetPlaylist, Previous/Next, and OnAudioTrackChanged so non-spoken appended blocks never clamp playback to an earlier spoken block.
- Checkpoint return loads ReturnBlockId, advances one block when available, and persists LastBlockIndex through a dedicated status-preserving save. It must not mark the lesson Completed or reopen a Completed lesson.
- OpenCheckpointCommand uses the current block's ExerciseIds and navigates to Practice with PracticeTarget.

PracticeViewModel:

- Reset `_lessonId`, `IsComplete`, and all target fields on every OnNavigatedToAsync before parsing string/LectureTarget/PracticeTarget input.
- Build checkpoint subsets in `lesson.Exercises` order, not ExerciseIds order.
- Checkpoint answers write item progress + event only; they do not write lesson progress or change lesson status. Full practice keeps current completion behavior.
- Expose `IsCheckpoint`, `CurrentTarget`, and `ReturnToLectureCommand`; the return command is available only for a valid checkpoint target and navigates to LectureTarget(AdvanceAfterReturn=true).

PathViewModel:

- Expose `Units` as the primary unit-aware collection. Retain flattened `Items` only as a compatibility alias if existing smoke needs it; resume selection remains unchanged.

Smoke:

- Assert modular loading, computed flattening, correct spoken-block playback after resuming beyond non-spoken blocks, checkpoint subset order, no lesson completion/status change after checkpoint answers or return, correct LastBlockIndex after return, full-practice completion unchanged, and backup/restore with notes/bookmarks on section block IDs.

Acceptance: WPF Release build 0/0; isolated smoke 0; checkpoint semantics proven without a new test project.

### Lane D — XAML sketch

Scope: WPF Views/**, Controls/**, Themes/**, MainWindow.xaml; no code-behind/ViewModels/Core/content.

- Bind Path to `Units` and `UnitPathRow.Lessons`; show unit title/description/can-do/lesson/completion counts and existing lesson actions.
- Bind Lecture to `Sections`/`CurrentSection`, section navigation commands, `OpenCheckpointCommand`, and `HasCurrentBlockAudio`. All audio/playback controls disable or collapse when HasCurrentBlockAudio=false.
- Show objectives/time/progress, current section/block, existing playback/transcript/vocab/grammar/notes/bookmarks, and checkpoint action. Non-spoken blocks expose no dead audio controls.
- Bind Practice checkpoint context and `ReturnToLectureCommand`; hide return for full practice.
- Freeze these exact names before implementation; preserve accessible names, focus-only skip link, dark title bar, wheel bubbling, text scale, and 900×650 usability.

Acceptance: isolated XAML harness 0/0; no binding to provisional names; no dead audio controls on non-spoken blocks.

## Expansion Pass 2 — full six-lesson A1 template and richer block rendering

Goal: author the complete approved A1 unit and make every new block kind useful, calm, and accessible.

- Core/validator: refine unit-level coverage and error paths; isolate the deliberate a1-u1-l1 thin-slice exemption so it cannot mask gaps in the completed unit.
- Content/audio: expand a1-u1 to six approved lessons with 4 sections, 6–8 blocks, 6–8 vocab, 1–2 grammar, 6–8 mixed exercises, and 1–2 speaking tasks per new lesson; cover all eight exercise types, five skills, and four speaking kinds; generate only missing original fr-FR-DeniseNeural MP3s.
- WPF behavior: add block-specific state/commands for Objective, WarmUp, Notice, Listening, Reading, GuidedPractice, Checkpoint, Recap, and Culture; preserve checkpoint/full-practice/review/search/notes/bookmarks/resume behavior.
- XAML detail: distinct but consistent block templates, compact outline at 900×650, clear checkpoint/recap states, and no unnecessary animation.
- Acceptance: validators 0; new audio checks 0; full A1 UIA covers six lessons and all block kinds; legacy IDs/media remain intact.

## Expansion Pass 3 — hardening, documentation, gate, and portable rebuild

Goal: prove the expanded course is safe, usable, documented, and packaged.

- Run settled Release build, both validators, isolated smoke, representative/new audio checks, full A1 UIA, restart persistence, backup/restore/version rejection, static offline/anti-streak/security audit, and content hash audit.
- Update CONTENT_AUTHORING, CURRICULUM_COVERAGE, CONTENT_PROVENANCE, ARCHITECTURE, UI_CONTRACT, VERIFICATION_PLAN, PORTABLE_RELEASE, README, goal.md, and Deepwork state.
- Request one oracle gate; fix only concrete blockers in a bounded pass.
- Rebuild with packaging/publish-portable.ps1; verify package content hashes, SHA256SUMS, zip sidecar, packaged smoke/audio/UIA, and final artifact hashes.

## Verification commands

From C:\Users\melodi\hobby\FrenchLearningApp:

- & 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo
- python tools/validate_content.py
- python tools/validate_content.py --full-course
- python tools/generate_audio.py
- Start-Process -Wait -PassThru .\src\FrenchLearningApp\bin\Release\net8.0-windows\FrenchLearningApp.exe -ArgumentList '--smoke'
- Start-Process -Wait -PassThru .\src\FrenchLearningApp\bin\Release\net8.0-windows\FrenchLearningApp.exe -ArgumentList '--audio-rate-check','content\media\audio\a1-u1-l1-block-09.mp3'
- & '.\packaging\publish-portable.ps1' -DotnetPath 'C:\Users\melodi\hobby\.dotnet\dotnet.exe'

## Expansion Pass 4 — six-lesson A2, B1, B2, and C1 units

Goal: apply the accepted A1 authoring template to every remaining CEFR level without changing application architecture or learner storage.

- Freeze all current 361 IDs and 161 MP3s. Append `a2-u1-l2`…`l6`, `b1-u1-l2`…`l6`, `b2-u1-l2`…`l6`, and `c1-u1-l2`…`l6`; never edit or reorder the frozen legacy L1 lessons.
- Each new lesson uses four sections/eight blocks: Orientation (Objective/WarmUp, non-spoken), Presentation (Explanation/Example, spoken), Communication (Listening or Reading plus GuidedPractice, spoken), Consolidation (Checkpoint/Recap, non-spoken).
- L2–L5 contain seven vocabulary items, two grammar points, seven exercises, and two speaking tasks; L6 contains eight vocabulary items and eight exercises. Every new lesson covers Recognition, Meaning, Listening, Grammar, and Production. Every unit covers all eight exercise types and all four speaking kinds.
- Shadowing copies a same-lesson spoken block verbatim and references it; other speaking tasks are text-only. Dictation owns a unique MP3; no dialogue audio is added. Checkpoints link same-lesson exercises in lesson order and collectively cover all five skills.
- Unit files are authored in disjoint lanes. The integrator alone updates the shared audio manifest, runs the generator once, updates unit summaries/canDo identically in manifest and unit files, and refreshes content docs.
### Per-level L2–L6 progression map

Every new lesson covers all five skills; the focus column names the additional emphasis.

| Level/lesson | Title and function | Grammar sequence | Vocabulary theme | Skill focus | Prerequisite |
|---|---|---|---|---|---|
| A2 L2 | Food and everyday shopping — buy food and ask prices | partitive articles; prendre/vouloir | food, quantities, prices | listening + meaning | L1 |
| A2 L3 | Getting around town — ask for and follow directions | simple imperatives; à/au/aux | transport, directions, distance | recognition + production | L2 |
| A2 L4 | Health and appointments — describe symptoms and book care | avoir mal; devoir | body, pharmacy, appointments | listening + grammar | L3 |
| A2 L5 | A past weekend — recount finished events | passé composé with avoir/être | weekend activities, time markers | meaning + production | L4 |
| A2 L6 | Plans and invitations — make and answer plans | futur proche; vouloir/pouvoir | invitations, plans, possibilities | integrated review | L1–L5 |
| B1 L2 | Telling a story — narrate and react | passé composé vs imparfait | narrative connectors, events | meaning + listening | L1 |
| B1 L3 | Giving opinions and reasons — explain preferences | parce que/car; adjective agreement | opinions, reasons, preferences | recognition + production | L2 |
| B1 L4 | Work and study — discuss schedules and responsibilities | devoir/pouvoir; work/study questions | work, study, colleagues | listening + grammar | L3 |
| B1 L5 | Advice and obligations — give and respond to advice | il faut; devoir; pronoun placement | advice, health, obligations | production + meaning | L4 |
| B1 L6 | Plans, stories, and opinions lab — integrate narrative and email | past/present/future contrast; connectors | plans, stories, opinions | integrated review | L1–L5 |
| B2 L2 | Hypotheses and consequences — discuss likely outcomes | si + conditionnel; consequence language | measures, impacts, sustainability | grammar + listening | L1 |
| B2 L3 | Register and public speaking — adapt formal/public language | passive; reported speech | citizens, policy, proposals | recognition + production | L2 |
| B2 L4 | Reading the news — analyse stance and sources | connectors; nominalisation | media, evidence, bias | reading + meaning | L3 |
| B2 L5 | Writing a balanced essay — concede and refute | concession; thesis/counterargument | arguments, objections, conclusions | writing + grammar | L4 |
| B2 L6 | City debate and presentation lab — debate and synthesise | concession/refutation; reported speech | mobility, trade-offs, solutions | integrated review | L1–L5 |
| C1 L2 | Implicit meaning and tone — interpret subtext | understatement; irony/euphemism | stance, nuance, reservation | listening + meaning | L1 |
| C1 L3 | Hedging and claims — calibrate evidence | modalisation; conditional claims | evidence, probability, limits | grammar + recognition | L2 |
| C1 L4 | Rhetoric and persuasion — analyse persuasive technique | anaphora/antithesis; rhetorical questions | framing, conviction, audience | reading + production | L3 |
| C1 L5 | Professional writing and diplomacy — disagree courteously | complex requests; concession/synthesis | diplomacy, proposals, tone | writing + meaning | L4 |
| C1 L6 | Executive briefing and discussion lab — summarise and defend a position | complex subordination; reported stance | briefing, evidence, recommendations | integrated review | L1–L5 |

- Acceptance: baseline preservation, both validators, generator idempotency, Release build, isolated smoke, representative A2–C1/L2–L6 audio, full live UIA, static offline/security audit, oracle gate, and a rebuilt portable package.

## Known limits carried forward

Human French/audio review and learner testing remain required before calling the course comprehensive. Audible pitch/output level, physical network disconnect, LiveSetting/external-focus behavior, Windows 10 caption fallback, recording backup exclusion, waveIn legacy, and non-Git workspace limitations remain documented.
