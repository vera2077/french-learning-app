# Mastery app implementation plan

Status: Approved for dispatch after oracle re-review and integrator contract clarifications.
Design: docs/superpowers/specs/2026-11-30-mastery-app-design.md
Research: docs/research/2026-11-30-mastery-app-implementation-research.md

## Goal

Turn the verified 30-lesson course into the first mastery-oriented vertical slice without changing the offline, personal, no-streak, no-account, no-cloud, no-AI, WPF/no-admin constraints. The slice adds can-do evidence, an offline input library, cumulative checks, a writing revision loop, a solo task pack, and local diagnostics. It does not claim CEFR certification or guaranteed mastery.

## Frozen decisions

- AppVersion 1.2.0; ContentSchemaVersion 3; manifest version/minimumAppVersion 1.2.0.
- Learner DB migration stays 2; backup schema/format stay 1. No new learner tables or columns.
- Preserve all 989 existing IDs and 405 existing MP3s. Append content only. Changed content intentionally rejects older backups through the existing content-version gate.
- Preservation baseline: `C:\Users\melodi\AppData\Local\Temp\opencode\fla-mastery-baseline-20261130` (412 content files, 405 MP3s; curriculum `BEC2AD6A…FD06681`, manifest `D791CE85…8A551`).
- Keep exactly eight visible navigation routes. Library, Tasks, and Diagnostics are hidden routes launched from Path, Lecture, Progress, or Review.
- Interaction and OnlineInteraction can-do modes are reserved but rejected in schema 3. Authentic dialogues remain out of scope.
- Library checks are multiple-choice in v1 and are adapted to existing Exercise objects so Practice remains the single answering/review pipeline.
- Evidence is recomputed from retained ItemProgress, Events, Notes, and available recording metadata. UI says “based on retained local evidence.”
- Event detail for new mastery events is versioned JSON. Malformed detail is ignored safely.
- No new test project, mock harness, CI gate, cloud service, speech scorer, account, or paid/admin tool.

## Content model contract

Add optional unit-level fields to Unit:

    IReadOnlyList<CanDoDescriptor>? CanDoGraph
    IReadOnlyList<CanDoEdge>? CanDoEdges
    IReadOnlyList<InputLibraryItem>? InputLibrary
    IReadOnlyList<TaskPack>? TaskPacks
    IReadOnlyList<SpiralLink>? SpiralLinks
    CumulativeCheck? CumulativeCheck

Add optional lesson-level fields:

    IReadOnlyList<string>? SpiralFromLessonIds
    IReadOnlyList<string>? RecycledItemIds

New records and enums:

    CanDoActivityMode { Reception, Production, Interaction, OnlineInteraction, Mediation }
    CanDoEdgeKind { Teaches, Practises, Evidences, Reviews }
    InputMode { Reading, Listening, ListeningAndReading }
    TaskArtefactType { Text, Recording }

    EvidenceRule(
      int MinFirstAttemptSuccesses = 2,
      int MinDelayedSuccesses = 1,
      int MinCumulativeSuccesses = 1,
      int MinArtefacts = 1,
      int RecencyDays = 90)

    CanDoDescriptor(
      string Id,
      CefrLevel Level,
      CanDoActivityMode Mode,
      IReadOnlyList<Skill> Skills,
      string Text,
      string Provenance,
      IReadOnlyList<string>? ParentIds = null,
      EvidenceRule? EvidenceRule = null)

    CanDoEdge(string Id, string FromId, string ToId, CanDoEdgeKind Kind)

    InputCheck(
      string Id,
      string Prompt,
      IReadOnlyList<string> Options,
      string Answer,
      string Explanation,
      Skill Skill)

    InputLibraryItem(
      string Id,
      string LessonId,
      string Title,
      InputMode Mode,
      string French,
      string English,
      string? AudioFile = null,
      IReadOnlyList<string>? VocabularyIds = null,
      IReadOnlyList<string>? GrammarIds = null,
      IReadOnlyList<string>? CanDoIds = null,
      IReadOnlyList<InputCheck>? Checks = null,
      string? MediationPrompt = null,
      string Provenance = "",
      string LicenceNote = "",
      string DifficultyBand = "")

    RubricCriterion(string Id, string Text, string Guidance)

    TaskPack(
      string Id,
      string LessonId,
      string Title,
      string ScenarioEnglish,
      IReadOnlyList<string>? InputIds = null,
      TaskArtefactType ArtefactType = TaskArtefactType.Text,
      string? FrenchPrompt = null,
      string? ModelText = null,
      IReadOnlyList<RubricCriterion>? Rubric = null,
      IReadOnlyList<string>? CanDoIds = null,
      string? ReflectionPrompt = null)

    CumulativeCheck(
      string Id,
      string Title,
      string Description,
      IReadOnlyList<string> ItemIds,
      IReadOnlyList<string>? CanDoIds = null)

    SpiralLink(
      string Id,
      string FromLessonId,
      string ToLessonId,
      IReadOnlyList<string>? ItemIds = null,
      string Note = "")

JSON uses camelCase and the existing case-insensitive serializer policy. Existing unit files may omit all new fields; schema 3 treats them as optional. New content must use stable globally unique IDs with the unit/lesson prefix rules already enforced by the validators.

## Validation contract

Python and C# validators must enforce:

- Schema 3 and version 1.2.0/minimumAppVersion 1.2.0.
- Can-do IDs are globally unique and lesson/unit-prefixed where applicable.
- Can-do mode is defined; Interaction and OnlineInteraction are rejected in schema 3.
- EvidenceRule ranges: successes/artefacts 0–20, recency 1–365; defaults apply when omitted.
- Can-do edge endpoints are restricted to existing lesson, descriptor, exercise, input-check, or task IDs; grammar, vocabulary, and lecture-block IDs are not edge endpoints in schema 3. Kind is defined and parent/descriptor relationships are acyclic.
- Input item lessonId resolves in the same unit. Input mode/audio rules: Reading has no audio; Listening and ListeningAndReading require a safe existing MP3.
- Each input item has 1–4 checks; checks have 2–4 distinct options, answer in options, non-empty explanation, and valid skill. Normalized option collisions are rejected.
- Input vocabulary/grammar/can-do references resolve in the same unit. Cross-unit reuse is expressed only through SpiralLink.
- Task pack lesson exists in the same unit; rubric has 3–4 criteria; text tasks have a model; recording tasks have no model text; can-do/input references resolve.
- CumulativeCheck item IDs resolve in the same unit to auto-graded exercises (all ExerciseType values except Writing) or input checks, remain in authored order, and never include the cumulativeCheck ID itself.
- Spiral links reference existing lessons and may cross units; recycled item IDs resolve.
- The a2-u2 unit contains no LectureBlockKind.Dialogue blocks and no ExerciseType.DialogueCompletion exercises. This scoped rule is machine-checked; broader authentic-dialogue review remains editorial.
- Backup semantic validation includes input-check IDs in the valid item-ID set. New event-only records use null ItemId or an existing valid lesson/exercise/check/speaking ID as specified in the event table.
- Export to restore succeeds after every new event type has been written.
- Content hash includes the new unit, input audio, and all unchanged content through the existing streaming hash.

## Core service contract

Add Core-only services with no WPF dependency:

    IMasteryCatalog
      Curriculum Curriculum
      Unit? FindUnit(string unitId)
      CanDoDescriptor? FindDescriptor(string canDoId)
      IReadOnlyList<string> CanDoIdsForItem(string itemId)
      MasteryExerciseItem? ResolveExercise(string itemId)
      IReadOnlyList<MasteryExerciseItem> ResolveExerciseItems(IReadOnlyList<string> itemIds)
      Exercise ToExercise(InputLibraryItem item, InputCheck check)

    IMasteryEvidenceService
      UnitMasteryEvidence Evaluate(string unitId, DateTime now, IReadOnlyList<RecordingEvidence> recordings)

    ICumulativeSessionSelector
      CumulativeSession Build(string unitId, string? checkId, DateTime now)

    IStudyPlanService
      IReadOnlyList<StudySuggestion> Build(string unitId, DateTime now)

Result records:

    RecordingEvidence(string Id, string TaskId, DateTime CreatedAt)
    MasteryExerciseItem(Exercise Exercise, string LessonId, string SourceKind, IReadOnlyList<string> CanDoIds)
    EvidenceCounts(int FirstAttempt, int Delayed, int Cumulative, int Artefacts)
    MasteryEvidenceStatus { NeedsEvidence, Developing, SecureInThisApp }
    CanDoEvidence(
      string CanDoId,
      string Text,
      CanDoActivityMode Mode,
      IReadOnlyList<Skill> Skills,
      EvidenceCounts Counts,
      EvidenceRule Rule,
      MasteryEvidenceStatus Status,
      bool NeedsRefresh,
      string Explanation)
    UnitMasteryEvidence(string UnitId, IReadOnlyList<CanDoEvidence> Descriptors)
    CumulativeSession(string UnitId, string? CheckId, string Title, IReadOnlyList<MasteryExerciseItem> Items)
    StudySuggestion(string Id, string Kind, string Title, string Reason, string Route, object? Parameter)

MasteryCatalog builds lookup maps once from the cached curriculum. ResolveExerciseItems preserves requested order, converts InputCheck to a MultipleChoice Exercise with the parent input item’s audioFile, and throws a clear argument error for unknown IDs. SourceKind is lesson-exercise or input-check; LessonId always resolves to a real lesson for event/backup validity.

CumulativeSessionSelector validates the authored check, returns its items in authored order, and never writes learner state. If checkId is null it selects auto-graded unit items linked to descriptors by Practises/Evidences edges, ordered by unit content order then ID, capped at 12.

MasteryEvidenceService reads GetRecentEvents(5000), GetAllItemProgress, GetNotes, and the supplied recording metadata. It counts:
- First-attempt successes from practice.review, practice.checkpoint, review.answer, input.check, and cumulative.review. JSON detail is preferred; legacy detail is parsed for PassedFirstAttempt/PassedAfterRetry/Failed tokens.
- Delayed successes from JSON previousReviewedAt at least seven days before the event. Legacy fallback: at most one per item from current ItemProgress where the row is mature (Repetitions >= 3 && Confidence >= 4) and LastReviewedAt is inside RecencyDays.
- Cumulative successes from cumulative.review events with PassedFirstAttempt outcome only.
- Artefacts from input.completed, task.completed, revision.saved, or speaking.assessment only when artefactRef is null for receptive input completion or resolves to a current NoteRecord/RecordingEvidence for productive artefacts. Absolute paths are never accepted as artefactRef.

Status table:
- NeedsEvidence: no qualifying retained evidence; NeedsRefresh is false.
- Developing: at least one qualifying evidence item, but one or more minima are unmet.
- SecureInThisApp: every minimum is met; recency does not change the status.
- NeedsRefresh: true for Developing or Secure when the latest qualifying evidence is older than RecencyDays. The UI may show “revisit suggested” without downgrading status.

Event-to-descriptor attribution prefers detail.canDoIds; otherwise it uses CanDoIdsForItem(Event.ItemId); if neither yields a descriptor, the event is ignored for mastery counts. Vocabulary/grammar ItemIds are not edge endpoints and therefore remain history-only unless future JSON detail explicitly links them.

The evaluator never writes to the store. After backup restore, recordings are absent unless separately restored by the user, so recording-backed artefacts stop counting until the recording exists again; retained events remain visible as history. Legacy speaking.assessment events without artefactRef/canDoIds are history-only.

StudyPlanService returns at most five deterministic suggestions: due Review, weak Library input, cumulative check, task pack, or lesson practice. It does not create obligations or streaks.

## Event contract

Canonical event table:

| Event type | ItemProgress | Event ItemId | Event LessonId | Purpose |
|---|---|---|---|---|
| practice.review | yes | exercise ID | source lesson ID | ordinary full practice |
| practice.checkpoint | yes | exercise ID | source lesson ID | checkpoint practice |
| review.answer | yes | exercise/vocabulary/grammar ID | resolved source lesson ID or null | Review route |
| input.check | yes | input-check ID | input item's lessonId | library comprehension check |
| input.completed | no | null | input item's lessonId | final library check completed |
| cumulative.review | yes | referenced exercise/check ID | resolved source lesson ID | cumulative session |
| task.completed | no | null | task pack lessonId | solo task artefact |
| revision.saved | no | null or source exercise ID | source lesson ID | writing revision artefact |
| speaking.assessment | no | speaking task ID | source lesson ID | existing speaking self-assessment |

Mastery event detail JSON:

    {
      "schemaVersion": 1,
      "canDoIds": ["..."],
      "sessionKind": "lesson|checkpoint|review|input|cumulative|task|writing|speaking",
      "outcome": "passed-first|passed-retry|failed|completed",
      "previousReviewedAt": "UTC ISO-8601 or null",
      "artefactRef": "note-id|recording-id|null",
      "rubricVersion": "string|null"
    }

Use BackupJson.CreateOptions or an equivalent canonical option set. New writers capture current ItemProgress.LastReviewedAt into previousReviewedAt before applying the scheduler. The evaluator parses JSON first, then compatible legacy detail: practice.review/practice.checkpoint text tokens, review.answer outcome.ToString(), and existing speaking detail. Unknown/malformed detail is ignored safely. Ordinary lesson events remain backward compatible and may omit mastery detail.

## WPF contract

Extend PracticeTarget with optional fields while preserving existing calls:

    PracticeSessionKind { Lesson, Checkpoint, Input, Cumulative }
    PracticeTarget(
      string LessonId,
      IReadOnlyList<string> ExerciseIds,
      string? ReturnBlockId,
      bool IsCheckpoint,
      string? UnitId = null,
      string? CheckId = null,
      PracticeSessionKind SessionKind = PracticeSessionKind.Lesson,
      string? ReturnRoute = null)

Shared rows:
- InputLibraryRow(Id, Title, ModeLabel, DifficultyBand, CheckCount, CanDoCount, Item)
- TaskPackRow(Id, Title, ArtefactLabel, CanDoCount, RubricCount, Pack)
- CanDoEvidenceRow(CanDoId, Text, ModeLabel, StatusLabel, NeedsRefresh, CountsText, Evidence)
- StudySuggestionRow(Id, Kind, Title, Reason, Route, Suggestion)

New hidden routes and minimum bindings:
- Library: UnitTitle, Items, SelectedItem, CurrentItem, StatusText, StartChecksCommand, BackCommand.
- Tasks: UnitTitle, Items, SelectedItem, CurrentTask, Rubric, ArtefactText, IsRecording, Elapsed, StatusText, StartRecordingCommand, StopRecordingCommand, CompleteTaskCommand, BackCommand.
- Diagnostics: UnitTitle, Evidence, Suggestions, StatusText, StartCumulativeCommand, OpenSuggestionCommand, BackCommand.

Session-kind dispatch table:

| SessionKind | Item source | Event type | LessonProgress write | Completion behavior | Back navigation |
|---|---|---|---|---|---|
| Lesson | lesson.Exercises | practice.review | yes, monotonic | existing lesson completion | Path |
| Checkpoint | ordered lesson exercise subset | practice.checkpoint | no | neutral checkpoint copy | Lecture ReturnBlockId |
| Input | MasteryCatalog input checks | input.check, then input.completed | no | input-complete copy | ReturnRoute (Library) |
| Cumulative | CumulativeSessionSelector items | cumulative.review | no | cumulative-complete copy | ReturnRoute (Diagnostics) |

PracticeViewModel must branch on SessionKind before any PersistLessonCompletion or lesson-progress upsert. Input and Cumulative sessions never mark a lesson Completed. Writing submission keeps the existing practice.writing event; the revision panel writes only revision.saved and must not double-write practice.writing.

Existing route additions:
- Path: OpenLibraryCommand, OpenTasksCommand, OpenDiagnosticsCommand on unit rows.
- Lecture: OpenDiagnosticsCommand for the current unit.
- Progress: OpenDiagnosticsCommand, compact evidence summary, and MasteryCatalog-backed item descriptions/exports.
- Review: StartCumulativeCommand for a unit; ToCard resolves input checks through MasteryCatalog and exposes MC options. ReviewCard gains IReadOnlyList<string>? Options for input-check cards.
- Practice: Input/Cumulative session resolution, mastery event detail, final input.completed, a Writing revision panel with RevisionText/SaveRevisionCommand, and BackCommand using ReturnRoute or Path.
- CurriculumIndex.DescribeItem resolves input checks so Progress rows and CSV exports never show raw IDs or empty prompts.

Register Library, Tasks, and Diagnostics with showInNavigation:false. The visible rail remains eight items.

## Content slice: a2-u2

Create content/units/a2-u2.json and add its manifest sourceFile. Unit title: “Around town: services and practical errands.”

Six lessons:
1. Opening hours and simple requests
2. Shopping for food and quantities
3. Transport and tickets
4. Problems and asking for help
5. Practical errands integration
6. Review, summary, and solo mediation

Each new lesson follows the approved four-section/eight-block template, has 2 grammar points, 7 vocabulary items, 7 mixed exercises, 2 speaking tasks, all five skills, and a same-lesson checkpoint. L6 has 8 vocabulary and all eight exercise types.

Unit additions:
- 10 original can-do descriptors spanning reception, production, and mediation.
- Typed can-do edges for teaches/practises/evidences/reviews.
- Spiral links to A1 and a2-u1.
- Eight input items: five text-only and three narrated; no authentic dialogues.
- One authored cumulativeCheck with 10–12 ordered item IDs.
- One text task pack with a four-criterion rubric and model text.
- One Writing revision flow using a new L6 Writing exercise.
- Three new MP3s for narrated input items.

Preserve every existing ID, lesson, and MP3. Update content authoring, provenance, and coverage docs with exact counts/hashes after generation.

## Lane plan

1. Core lane — src/FrenchLearningApp.Core/** only. Models, CoreVersions, ContentValidator, BackupService, mastery services, focused Core build. Core owns all C# content/backup validation.
2. Content lane — content/**, tools/generate_audio.py, tools/validate_content.py, and content docs only. a2-u2 authoring, three MP3s, manifest/unit/Python-validator updates, generator and Python validators. No C# files.
3. WPF logic lane — ViewModels/**, Services/**, AppServices, MainWindow code, SmokeDiagnostic. Hidden routes, session kinds, events, evidence/revision/task wiring, CurriculumIndex resolution, smoke extensions.
4. Designer lane — Views/**, Controls/**, Themes/** only. New route XAML, Path/Lecture/Progress/Review actions, Practice revision panel, accessible names and dark-safe styles.

All lanes report changed files, exact commands/exit statuses, and unverified behavior. Integrator owns reconciliation, full build, validators, smoke, audio, UIA, oracle gate, docs, and portable rebuild.

## Verification

- Release build: workspace dotnet build FrenchLearningApp.sln -c Release -v:minimal -nologo; require 0 warnings/0 errors.
- python tools/generate_audio.py twice (second run 0 generated/0 regenerated); python tools/validate_content.py; python tools/validate_content.py --full-course.
- Baseline audit: all 989 legacy IDs and all 405 legacy MP3/manifest entries remain byte-identical; totals increase. Compare legacy unit-file hashes as well as IDs/media.
- Isolated Release --smoke with a fresh FRENCH_LEARNING_DATA_DIR.
- Smoke additions: schema-3 load; can-do edge/reference and a2-u2 no-dialogue validation; evidence defaults/status/refresh; library check ItemProgress+event; input.completed event-only; cumulative order/writes; task/revision event-only; backup accepts input-check IDs; export→restore after every new event type; no DB migration; due library check resolves a visible prompt/options.
- Audio-rate checks for the three new MP3s and representative legacy A1–C1 audio.
- External UIA: Path unit actions; Library item/check flow; due library check in Review with prompt/options; cumulative check; Writing revision; task completion; Diagnostics evidence/suggestions; hidden-route count; keyboard/dark-mode spot checks; restart persistence; clean close; zero diagnostic exceptions.
- Static audit: zero executable network APIs, remote XAML, secrets, hardcoded fonts, and anti-streak mechanics.
- Rebuild portable package; audit content/checksum/zip; packaged smoke/audio/UIA; update final hashes and docs.

## Rollout

1. Oracle reviews this plan and frozen contracts.
2. Dispatch four lanes after any plan corrections.
3. Reconcile and run focused checks per lane.
4. Run broad settled verification once.
5. Oracle gate for the mastery slice.
6. Update goal/README/verification/architecture/UI contract and rebuild the portable package.

## Known limits

- Local evidence is not CEFR certification and does not guarantee mastery.
- No human French/audio review or learner testing yet.
- Authentic dialogues, live conversation, cloud AI, and automatic speech scoring remain excluded.
- Event pruning can reduce historical evidence counts; UI must disclose retained-evidence scope.
- Existing A1 listening balance and position-derived section completion remain later improvements.
