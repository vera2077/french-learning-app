# French Mastery App — Architecture Design

Status: Draft for approval  
Date: 2026-11-30  
Scope: Mastery architecture beyond the verified 30-lesson A1–C1 course spine  
Research basis: docs/research/2026-11-30-mastery-app-implementation-research.md

## Intent

Turn the current structured course backbone into a mastery-oriented offline learning system. The app should help a learner build depth, retain language over time, revise produced work, complete practical solo tasks, and see evidence of what they can do—not merely whether they finished lessons.

This design does not promise mastery or CEFR certification. It defines the architecture and learning evidence needed to support serious long-term study.

Authentic dialogues are explicitly excluded for now. Scripted exercises and original graded monologues, notices, narratives, and announcements remain in scope.

## Current state

The verified release currently has:

- C#/.NET 8 WPF + MVVM, offline/personal, no accounts, cloud, telemetry, streaks, admin tooling, or paid services.
- App/content pack 1.1.0, content schema 2, learner DB migration 2, backup envelope/snapshot schema 1.
- Five CEFR levels, five units, 30 lessons, 121 sections, 243 blocks, 220 vocabulary items, 240 exercises, 60 grammar points, 70 speaking tasks, 989 IDs, and 405 MP3s.
- Eight visible routes plus hidden Placement and Speaking.
- Lecture-led sections, checkpoints, review scheduling, notes, bookmarks, search, backup/restore, native recording, accessibility features, and a verified portable package.

The course is technically complete for the approved one-unit-spine-per-level scope, but it is not yet a complete mastery system.

## Goals

1. Organize learning around local can-do outcomes and evidence.
2. Support multiple units per level with cumulative spiral reuse.
3. Add an offline library of original graded reading and listening input.
4. Add optional cumulative and interleaved practice without changing the core scheduler contract.
5. Add writing and speaking revision workflows using existing local artifacts.
6. Add solo real-world task packs that produce useful artefacts.
7. Add mastery diagnostics and inspectable study suggestions.
8. Preserve offline use, original content, keyboard access, no-streak philosophy, and the eight-item visible navigation rail.
9. Avoid learner DB and backup-format changes in the first mastery increment.

## Non-goals

- Authentic dialogues for now.
- Accounts, cloud sync, telemetry, AI tutoring, automated correction, or internet-dependent lessons.
- Automatic speech or pronunciation scoring.
- CEFR badges, DELF/DALF equivalence, exam scores, certification, or guaranteed time-to-mastery claims.
- C2 content.
- Online-interaction or peer-collaboration descriptor coverage.
- New test projects, mocks, harnesses, CI gates, admin/signing, or paid tools.
- Unlicensed third-party course text or audio.
- Replacing the existing course or invalidating existing IDs and media.

## Research conclusions that shape this design

- The CEFR is action-oriented and descriptor-based. It is not a syllabus, timer, or certification score.
- Can-do descriptors are illustrative and should be selected and adapted for local use.
- Reception, production, and mediation are central. Offline mediation can be summarized, rephrased, note-taking, or explaining a text.
- Retrieval practice and distributed practice have strong support. Interleaving is promising but should remain optional and transparent.
- Extensive reading has a small-to-medium positive effect; extensive listening evidence is weaker and more context-dependent.
- Corrective feedback can help, but effects decay and feedback must stay task-focused.
- Pronunciation work should target intelligibility and prosody, not native-like accent.
- Local mastery states must be described as practice evidence, never as CEFR levels.

## Approaches considered

### 1. Content-only expansion

Add more lessons, vocabulary, grammar, and audio while keeping the current architecture.

Pros: fastest content growth; minimal engineering risk.  
Cons: still optimizes for completion; no coherent can-do evidence, cumulative adaptation, revision workflow, or practical task layer.

### 2. Generic mastery score and adaptive engine

Compute one mastery percentage and use it to drive recommendations.

Pros: simple dashboard; easy to visualize.  
Cons: opaque; conflates recognition, production, mediation, retention, and self-assessment; invites false CEFR claims; likely requires new persisted tables and backup changes.

### 3. Can-do evidence architecture — recommended

Add a content-side can-do graph, input library, task packs, and evidence rules. Compute mastery evidence as a projection over existing learner state. Keep scheduling, notes, events, and recordings as the system of record.

Pros: aligns with CEFR action-oriented principles; explainable; offline; incremental; preserves existing data model; avoids a generic score.  
Cons: more design and authoring work; requires disciplined content provenance and human review.

## Architecture overview

The mastery system has four layers:

1. Content layer: can-do graph, spiral links, input library, task packs, rubrics.
2. Learning services: evidence projection, cumulative selection, study suggestions, revision and task workflows.
3. Learner state: existing ItemProgress, LessonProgress, Notes, Events, Bookmarks, and recordings.
4. UI surfaces: Path, Lecture, Practice, Review, Progress, plus hidden Library, Tasks, and Diagnostics routes launched from existing visible routes.

## Content model

### Version decision

Use a deliberate version step:

- AppVersion: 1.2.0
- ContentSchemaVersion: 3
- Manifest version and minimumAppVersion: 1.2.0
- DatabaseSchemaVersion: remains 2
- BackupFormatVersion and BackupSnapshotSchemaVersion: remain 1

This is a content architecture release. Existing 989 IDs and 405 MP3s remain byte-stable; new content is appended. Older backups remain intentionally rejected because the content version changes.

### Unit-level additions

Unit gains optional collections and metadata:

- canDoGraph
- canDoEdges
- inputLibrary
- taskPacks
- spiralLinks
- cumulativeCheck

Existing title, description, canDo strings, and lessons remain valid. The existing learner-facing canDo strings stay as the short unit summary; the graph provides the richer local structure behind them.

### Lesson-level additions

Lesson gains optional:

- spiralFromLessonIds
- recycledItemIds

prerequisiteLessonIds remains informational and never locks navigation.

### Can-do descriptor

Fields:

- id, prefixed by the owning unit
- level band
- activity mode: reception, production, or mediation in this release
- skill tags using the existing Skill enum
- local can-do wording
- provenance: local outcome, or adapted from a named Companion Volume scale
- parent outcome IDs
- evidence rule

Interaction and online interaction remain reserved in the model but are rejected by schema-3 validation for now. The app is solo/offline and authentic dialogues are excluded, so it must not author outcomes it cannot evidence.

Descriptors are local outcomes. They must not be labelled officially calibrated.

### Can-do edges

Unit also gains canDoEdges. Each edge has:

- id, prefixed by the owning unit
- fromId
- toId
- kind: Teaches, Practises, Evidences, or Reviews

FromId and ToId may reference a lesson, descriptor, exercise, library check, or task. Validation requires both endpoints to exist and rejects cycles in prerequisite/parent relationships. MasteryCatalog answers “descriptors by lesson” through these edges rather than inferring links from text or IDs.

### Evidence rule and local status

EvidenceRule is a small, explicit record:

- minFirstAttemptSuccesses, default 2
- minDelayedSuccesses, default 1
- minCumulativeSuccesses, default 1
- minArtefacts, default 1
- recencyDays, default 90

A descriptor may override these defaults. minArtefacts may be 0 for outcomes where an artefact is not meaningful.

Qualifying evidence is defined as:

- First-attempt success: a PassedFirstAttempt review event linked to the descriptor.
- Delayed success: a PassedFirstAttempt event whose detail records previousReviewedAt at least seven days earlier, or a currently mature ItemProgress row (Repetitions >= 3 && Confidence >= 4) linked to the descriptor whose LastReviewedAt is inside recencyDays. The fallback counts at most once per item.
- Cumulative success: a PassedFirstAttempt result in a cumulative session linked to the descriptor.
- Artefact: an input.completed, task.completed, revision.saved, or speaking.assessment event linked to the descriptor. For receptive outcomes, an input completion may satisfy this; for productive or mediation outcomes, a task/revision/recording artefact is required.

Local status vocabulary:

- Needs evidence: no qualifying evidence.
- Developing: at least one qualifying evidence item, but one or more rule minima are not met.
- Secure in this app: every minimum is met. Recency does not silently downgrade the status.

A separate needsRefresh flag is true for Developing or Secure when the latest qualifying evidence is older than recencyDays. The UI shows “revisit suggested” while preserving the evidence-based status. NeedsEvidence has no qualifying evidence and therefore has needsRefresh=false.

Evidence is recomputed from retained ItemProgress, Events, Notes, and recording indexes. Because Events are capped at 5,000 rows, counts can decrease if old history is pruned; the UI states that status is based on retained local evidence. Current mature ItemProgress can continue to satisfy delayed evidence even when old events are gone.

### Input-library item

Fields:

- id, prefixed by the owning unit
- lessonId, referencing a real lesson in the same unit for event/backup validity
- title
- mode: reading, listening, or listening plus reading
- original French text or transcript
- English summary or glosses
- optional MP3 reference
- linked vocabulary, grammar, and can-do IDs
- two to four comprehension checks
- optional mediation follow-up prompt
- provenance and licence note
- editorial difficulty band

Library checks use a library-owned record type so they do not inflate lesson exercise counts. Text-only items are preferred; narrated items are budgeted explicitly.

Library check answers are auto-graded and write ItemProgress plus an input.check event through the existing RecordReview transaction. Their IDs are valid review items and must be accepted by backup semantic validation. Completing the input item itself writes an event-only input.completed record; it does not create a second review item.

### Task pack

Fields:

- id, prefixed by the owning unit
- lessonId, referencing a real lesson in the same unit
- title
- English scenario
- input references
- artefact type: text note or local recording
- French prompt or model text where useful
- three or four rubric criteria
- can-do references
- optional completion reflection

Tasks are solo and offline. They do not simulate live interaction or authentic dialogue.

Task completion is event-only. It writes task.completed with links to the artefact note or recording and the relevant can-do IDs. It does not write ItemProgress, create due review items, or affect scheduling. Rubric checks are self-assessment evidence, not correctness scores.

### Cumulative check

Unit gains one optional cumulativeCheck metadata record:

- id, prefixed by the owning unit
- title
- description
- ordered itemIds referencing existing auto-graded lesson exercises (all ExerciseType values except Writing) and/or library checks in the same unit
- canDoIds

It is authored metadata, not a new exercise type. At runtime, ICumulativeSessionSelector builds a Practice session from the referenced IDs in the declared order. The referenced auto-graded items write ItemProgress through RecordReview exactly like ordinary practice; the cumulativeCheck ID itself never becomes a review item.

### Spiral link

Fields:

- id
- source lesson ID
- target lesson ID
- recycled vocabulary, grammar, exercise, or can-do IDs
- short note explaining the reuse

Spiral links power cumulative practice and study suggestions. They never block access.

## Learner state and compatibility

The first mastery increment uses existing tables only:

- ItemProgress for auto-graded lesson exercises, library checks, and cumulative-session items.
- Events for input completion, task completion, revision saves, cumulative context, and self-assessment.
- Notes for writing drafts and reflections.
- Existing recording index for speaking artefacts.
- LessonProgress for course position and completion.

No new table, column, or migration is required. Backup schema stays at 1. Backup semantic validation must accept library-check IDs wherever an exercise ID is currently accepted. New event-only records use null ItemId or an existing valid lesson/exercise/check/speaking ID, and export→restore must succeed after every new event type is written.

New event types are input.check, input.completed, cumulative.review, task.completed, and revision.saved. Their detail values use a versioned JSON payload with schemaVersion, canDoIds, sessionKind, outcome, previousReviewedAt, artefactRef, and rubricVersion as applicable. The evidence service ignores malformed or unknown detail safely.

Write semantics are explicit:

- Library checks: ItemProgress + input.check event.
- Input completion: input.completed event only.
- Cumulative checks: ItemProgress + cumulative.review event for each referenced auto-graded item.
- Tasks: task.completed event only; no ItemProgress or due item.
- Writing revisions: revision.saved event plus NoteRecord updates; no ItemProgress.
- Speaking self-assessment: existing speaking.assessment event only; no ItemProgress.

Mastery evidence is computed, not persisted as a score. Study plans are computed at view time. If durable plan preferences are later required, they should be added as optional AppSettings fields with an additive migration and an explicit backup decision.

## Services

### MasteryCatalog

Read-only query layer over the validated curriculum:

- descriptors by unit, level, skill, and lesson through typed can-do edges
- input items and checks
- task packs and rubrics
- spiral links and cumulative-check specifications
- item and lesson lookup for existing features

It may extend CurriculumIndex rather than replace it.

### IMasteryEvidenceService

Projects existing learner state into per-can-do evidence:

- first-attempt successes
- retry outcomes
- delayed review successes
- cumulative-session successes
- input completions
- task artefacts
- self-reflections

Output includes counts by evidence kind, most recent evidence, the rule minima, local status, needsRefresh, and a plain-English explanation. Status uses the explicit Needs evidence / Developing / Secure in this app vocabulary defined above. It never returns a CEFR level or certificate.

### ICumulativeSessionSelector

Builds optional mixed sessions from:

- due items
- older mature items selected for retention
- current unit items
- spiral-linked items from earlier lessons
- an authored cumulativeCheck specification when the learner starts the unit check

It preserves declared cumulative-check order, preserves lesson coherence for ad hoc sessions, and uses the existing scheduler for any review writes.

### IStudyPlanService

Produces inspectable suggestions:

- current unit work
- due review
- weak-skill practice
- spiral recycling
- optional input or task

Each suggestion includes a reason and a not-now action. No daily requirement, missed-day message, rank, or penalty.

### IRevisionService

Coordinates writing and speaking revision using Notes, Events, and recordings:

- draft or first recording
- model/checklist review
- revised artefact
- reflection
- optional human feedback pasted as plain text

No parser, scorer, AI, upload, or transcription.

### ITaskService

Loads task packs, records completion events, and links artefacts to local notes or recordings. Tasks never unlock or penalize.

## UI behavior

### Path

- Unit cards show local can-do progress and available input/task counts.
- Resume behavior remains primary.
- Input library and task packs appear as optional unit actions.
- No new visible navigation item is required.

### Lecture

- Lesson header continues to show objectives and time.
- A unit mastery panel links related can-dos, input items, and tasks.
- Existing section, audio, transcript, vocabulary, grammar, notes, and bookmark behavior is unchanged.

### Practice

- Supports ordinary lesson practice, checkpoints, input checks, and cumulative sessions.
- Writing gains a revision flow while remaining neutral and event-only.
- Auto-graded tasks retain first-attempt/retry semantics.

### Review

- Explains why an item is shown: due date, skill, source lesson, and cumulative context.
- Adds optional cumulative sessions without changing the scheduler.

### Progress

- Adds per-can-do evidence, input/task artefacts, and suggested next steps.
- Existing mastery, weakest-item, export, and reset behavior remains.
- Local states are labelled as practice evidence, not CEFR achievement.

### Hidden routes

Register Library, Tasks, and Diagnostics with showInNavigation=false. They are launched from Path, Lecture, or Progress. The visible rail remains eight items.

## First implementation vertical slice

Pilot the architecture on a new A2 unit: a2-u2, “Around town: services and practical errands.”

Scope:

- Six lessons using the proven modular template.
- Eight to twelve local can-do descriptors.
- Spiral links to A1 greetings, numbers, introductions, and A2 unit 1 routines.
- Eight input-library items: five text-only and three narrated.
- One authored cumulativeCheck metadata record that assembles a runtime mixed session from existing exercise and library-check IDs.
- One writing revision flow.
- One solo task pack.
- Mastery evidence and study suggestions in Progress/Path.
- Existing 989 IDs and 405 MP3s preserved; only new IDs and media are appended.

The pilot proves the full mastery loop without reopening the frozen A1 foundation or introducing a learner-state migration.

## Validation and content rules

- All IDs remain globally unique and parent-prefixed.
- All references resolve within the declared unit or to explicit earlier spiral targets.
- Can-do edges reference existing endpoints and use only Teaches, Practises, Evidences, or Reviews.
- Interaction and online interaction descriptor modes are rejected in schema 3.
- Evidence-rule counts are non-negative and bounded; recencyDays is positive and bounded.
- All audio paths are safe, manifested, non-empty, and hash-matched.
- Library checks do not count toward lesson exercise minimums, but their IDs are valid review/backup item IDs.
- Cumulative-check item IDs exist, are unique, and preserve declared order.
- Can-do provenance is required.
- Rubrics contain three or four task-focused criteria.
- No content claims official CEFR calibration, certification, or guaranteed mastery.
- No authentic dialogue assets are added.
- Existing unit and lesson records remain unchanged except for documented additive fields.

## Verification strategy

Use the existing project evidence path:

1. Release build with 0 warnings/errors.
2. Python default and full-course validators.
3. Generator idempotency and zero missing/unreferenced media.
4. Isolated smoke extended for mastery projections, cumulative selection, revision events, task events, and unchanged backup/reset semantics.
5. Representative audio-rate checks for new narrated input.
6. Temporary external WPF UIA for Path, Library, Tasks, Diagnostics, Practice revision, Progress evidence, keyboard use, restart persistence, and clean close.
7. Static offline/security/anti-streak/font audit.
8. Baseline preservation of existing IDs, lessons, MP3s, and manifest entries.
9. Portable rebuild and packaged smoke/audio/UIA.
10. Human French, IPA, listening, pedagogical, and rubric review.

No new test project, mock, harness, CI gate, cloud service, or paid tool is introduced.

## Risks and mitigations

| Risk | Mitigation |
|---|---|
| Content growth reaches file/package caps | Keep manifest small, split units, prefer text-only input, budget narrated items |
| Every content change rejects old backups | Batch releases, document fresh-backup guidance, never bypass the gate |
| Local mastery is mistaken for CEFR level | Use “local practice evidence,” explain rules, no badges or exam claims |
| Feedback becomes generic or judgmental | Task-focused criteria, neutral wording, learner-controlled depth |
| Interleaving harms coherence | Optional cumulative sessions only; preserve lesson sequence |
| Revision state becomes unstructured | Start with Notes/Events; add tables only after evidence shows need |
| New contracts break old runtimes | Deliberate 1.2.0/schema-3 version step; no silent compatibility claim |
| TTS provenance or licensing is unclear | Original text, recorded provenance, human/legal review before public redistribution |

## Approval boundary

This document is ready for builder review and user approval. Implementation begins only after approval. The next artifact after approval is the implementation plan, not source code.
