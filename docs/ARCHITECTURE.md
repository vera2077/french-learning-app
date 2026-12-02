# Architecture

Status: 30-unit/180-lesson CEFR expansion complete — schema-3 content, 4,009 voiced assets, Core, WPF smoke, expanded 30-unit live UIA, and packaged audit/smoke/audio/UIA verified. Owner: integrator.

## Shape

```text
WPF shell / route ViewModels
  ├── IContentService ──────────────> JSON curriculum + bundled audio
  ├── ILearnerStore ───────────────> SQLite learner database
  ├── IReviewScheduler ────────────> performance-based item scheduling
  ├── IBackupService ──────────────> checksummed local backup files
  └── IAudioPlaybackService ───────> native Media Foundation IMFMediaEngine
```

`FrenchLearningApp.Core` has no WPF dependency. The desktop project owns navigation, ViewModels, dialogs, and audio playback. Learner mutations are serialized through one store writer; JSON, SQLite, hashing, export, and restore work runs off the UI thread.

## Content

- `content/curriculum.json` is the schema-3 versioned manifest. Full units live in safe relative `content/units/*.json` sources; the manifest and all unit/media files participate in the deterministic content fingerprint. Schema 3 adds optional unit can-do graphs/edges, input libraries, task packs, cumulative checks, and lesson spiral links while preserving the schema-2 section/block model.
- IDs are immutable content-authored slugs. Code never derives identity from array position or display title.
- Audio paths are relative to the content root and must resolve inside it.
- `Curriculum.SchemaVersion` controls JSON compatibility. `Curriculum.Version` identifies the pack; `MinimumAppVersion` prevents unsupported app/pack combinations.
- `IContentService.ContentVersion` is a deterministic SHA-256 over the curriculum and all content files, including media. A media change therefore changes the content identity used by backups.
- ContentService loads and validates the modular curriculum once during construction. `Load()` returns that same immutable snapshot for concurrent route readers; later on-disk tampering is intentionally not re-read, and backup gating remains tied to the startup-fixed fingerprint.
- Validation fails fast with field/file errors for malformed JSON, invalid enums, missing required values, duplicate IDs, broken links/order, and missing or escaping media paths.

## Learner data

Default location:

```text
%LOCALAPPDATA%\FrenchLearningApp\learner.db
```

The store enables `foreign_keys` and `busy_timeout` on every connection, uses WAL with `synchronous=NORMAL`, and records UTC timestamps. `PRAGMA user_version` plus a migration runner makes schema changes explicit. The documented power-loss tradeoff is that WAL/NORMAL favors performance while the last transaction may be lost on an OS/power failure; application writes remain atomic.

Saved vocabulary is a bookmark. Item progress is review state. Notes and bookmarks use stable IDs. Events are capped at the newest 5000 rows so learning history cannot grow without bound.

`RecordReview` writes item progress, its event, and optional lesson progress in one transaction. Due-item queries use `due_at <= UTC now`; future items are never shown early.
- `SaveLessonProgressPosition` updates lesson position and status in one store transaction. It preserves an existing Completed status, otherwise applies the requested status, and creates a missing row. LectureViewModel serializes all position writes through one lifetime queue that is never reset on navigation, so checkpoint return cannot be overwritten by an earlier exploration write.

## Review policy

- `Failed` and `PassedAfterRetry` reset repetition/interval growth and are not fresh successes.
- `PassedFirstAttempt` increases confidence and repetitions.
- Successful intervals progress 1, 3, 6, 12, 24, 48 days, then continue with a bounded reasonable policy.
- Mature means at least 3 repetitions and confidence at least 4.
- The policy is transparent learning-state logic, not a streak, attendance metric, or CEFR certification claim.

## Backup and restore

- Backups contain learner state and settings only, never curriculum/audio.
- Envelope includes format/schema/app/content versions and a SHA-256 of the canonical payload.
- Export uses a temporary file, flush/fsync, and atomic replacement.
- Restore validates checksum, versions, ranges, duplicates, references, and dates before mutation.
- Restore is gated on exact content version. Mismatched content is rejected.
- Destructive restore closes/clears SQLite pools, creates and verifies a safety/rollback copy, then replaces learner rows in a transaction. The safety copy is retained.
- `ResetAll` clears learner state but does not delete bundled content.

## Audio

One WPF-facing service owns native Windows Media Foundation `IMFMediaEngine` playback on the WPF dispatcher and marshals asynchronous media events through that dispatcher. This avoids the host's missing Windows Media Player decoder and requires no third-party playback package or network access. The service models opened, playing, paused, ended, failed, seek, replay, and closed states. Playback speed is limited to 0.75, 1.0, and 1.25. Pending play is queued until media-loaded/CANPLAY events arrive. Missing/unreadable media cancels the pending load, produces a visible status message, and leaves the transcript usable.

The real-MP3 `--audio-rate-check` diagnostic verifies successful media open, duration, and position progression at the supported rates. Pause/resume, seek, end-of-track, audible output, and pitch preservation still require direct runtime or manual listening checks and are not inferred from timing alone.

## Speaking, accessibility, and recovery

- SQLite database schema migration 2 adds `PlaybackVolume`, `TextScale`, `TranscriptMode`, and `ReduceMotion` to the settings row with backward-compatible defaults. The backup envelope and `BackupSnapshot` schema stay at version 1 because the JSON fields are additive/defaulted.
- Speaking practice uses a hidden `Speaking` route launched from Lecture. `Lesson.Speaking` holds optional stable-ID `Shadowing`, `SpeakingPrompt`, `MinimalPair`, and `RhythmGuidance` tasks. Minimal pairs and rhythm guidance are text-only in this pass. Self-assessment records only `speaking.assessment`; it never creates item progress, due dates, mastery, or automatic speech scores.
- Local recording uses native `winmm` 16 kHz, 16-bit mono PCM capture with pinned buffers and a rooted callback. Files and `index.json` live under the learner data root at `recordings/`, outside both `content` and JSON backups. The service checks every audio MMRESULT, caps capture at 60 seconds/5 MB, stops on navigation/close/dispose, and keeps model audio/transcript/guidance/checklists usable when a microphone is unavailable.
- Recording entries accept only index-listed relative `.wav` names with valid RIFF/WAVE PCM headers, data duration, file size, IDs, and task IDs. Rooted, traversal, UNC, outside-root, malformed, duplicate, oversized, and overlong entries are rejected with visible status. `AudioPlaybackService.OpenRecording` uses this allowlist and does not widen content `Resolve`. Deleted recordings move to retained `.deleted-<UTC>` folders and the retained path is reported.
- `IAudioPlaybackService.Volume` applies a clamped 0–1 volume through `IMFMediaEngine.SetVolume` on the WPF dispatcher. Accessibility settings add volume, 0.9–1.4 text scale, `Full`/`CurrentSegment` transcript display, and reduced motion. Text scale swaps a runtime dictionary containing scaled versions of all eight base font keys; all view consumers use those dynamic resources. Transcript mode is applied when Lecture opens. Reduced motion remains a persisted, disclosed no-op because the app itself introduces no animations; it does not change the OS-wide client-area animation setting.
- `DatabaseRecovery.EnsureHealthy` runs before `AppServices.Create`. It uses `PRAGMA quick_check` and quarantines only confirmed corruption, not transient lock/I/O/permission failures. Pools are cleared, WAL/SHM sidecars move first with rollback on failure, and the main database moves last to a retained `.corrupt-<UTC>` path. WPF displays `StartupNotice` and opens a fresh usable database/Path route.

## Window shell and input

- `ScrollWheelBubbling` installs a global `ScrollViewer.PreviewMouseWheel` handler. The innermost viewer scrolls while it can; at a vertical boundary it forwards one system-derived notch to the nearest scrollable ancestor. Popup/ComboBox ancestry is excluded so dropdowns remain independent.
- `WindowTitleBar` applies a black caption/light text in Dark with immersive-dark fallback and restores default caption colors in Light/System. Theme application and `SourceInitialized` keep the caption synchronized with the saved theme.
- The original open-book/bookmark icon is embedded as the EXE application icon and WPF window/taskbar resource. Multi-size ICO/PNG/SVG sources and provenance live under `assets/`.
- The shell skip-to-content button is transparent until keyboard focus, then becomes visible and moves focus to the first named focusable control in the active route. This preserves keyboard/screen-reader access without a permanently visible distraction.

## Mastery evidence and solo study

- Hidden `Library`, `Tasks`, and `Diagnostics` routes extend the app without changing the eight visible navigation entries. They are launched from unit-aware Path, Lecture, Progress, Review, or Practice context.
- Schema-3 unit content can declare stable-ID can-do descriptors, typed `Teaches`/`Practises`/`Evidences`/`Reviews` edges, an offline input library, task packs with rubrics, cumulative-check metadata, and spiral links. Lesson spiral/recycled-item links support cumulative reuse. The a2-u2 pilot intentionally excludes dialogue blocks and DialogueCompletion exercises; interaction modes remain reserved and rejected in schema 3.
- Library checks reuse Practice as Input sessions. They adapt authored checks to multiple-choice exercises, carry parent audio when present, write ItemProgress plus `input.check`, and never upsert LessonProgress. Input completion is event-only. Cumulative sessions use authored ordered item IDs or a deterministic Practises/Evidences fallback, write ItemProgress plus `cumulative.review`, exclude Writing, and never complete a lesson.
- Review resolves lesson exercises, library checks, and task items through `MasteryCatalog`. Review cards can show answer options, keep the answer concealed until reveal, and record canonical JSON detail with can-do IDs, session kind, outcome, and previousReviewedAt for delayed-evidence evaluation.
- `MasteryEvidenceService` recomputes local evidence from retained ItemProgress, Events, Notes, and recording metadata. It uses first-attempt successes, mature delayed successes, cumulative first-attempt successes, and retained artefact references. `Needs evidence`, `Developing`, and `Secure in this app` are practice-evidence labels, never CEFR certification; `NeedsRefresh` is separate. Event pruning can reduce counts, so the UI states that evidence is based on retained local data.
- Writing revision saves a note plus `revision.saved` through the Practice write queue. Solo tasks save a text note or recording plus `task.completed`; blank text is rejected and recording tasks require a recording. Tasks, revisions, and speaking self-assessment never create ItemProgress, due dates, or mastery scores.
- Backup validation accepts mastery event item IDs. New event detail is versioned JSON with safe legacy parsing; malformed detail is ignored rather than breaking restore. Content changes intentionally change ContentVersion and reject backups from another lesson pack.

## Offline and portability

- No account, activation, subscription, cloud sync, telemetry requirement, or internet-dependent lesson.
- Build-time audio generation may use the network; the shipped app and lessons do not.
- The portable release must contain the app, Core dependency, and `content/**` under no-admin packaging.
- Normal data remains under `%LOCALAPPDATA%`. Diagnostics and advanced portable use can set `FRENCH_LEARNING_DATA_DIR`; the resulting `learner.db` is reported in Settings and uses the same backup/reset semantics.

## Verification boundaries

See `docs/VERIFICATION_PLAN.md`. A green build is necessary but not sufficient. Each pass also requires real content/media validation, audio-rate evidence, isolated persistence and backup/restore diagnostics, anti-streak audit, keyboard/UI inspection, and an offline launch.
