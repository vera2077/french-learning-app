# WPF UI contract

Status: implementation contract through Expansion Pass 4 and the oracle-approved, release-closed schema-3 mastery slice; live and packaged UIA pass. Owner: integrator. This file is the binding boundary between the XAML and ViewModel lanes.

## Application shell

- Target: WPF on `net8.0-windows`, MVVM, one local learner, offline-only.
- `MainWindow` hosts a left navigation list and a `ContentControl` named `MainContent`.
- Navigation labels, in order: Path, Lecture, Practice, Review, Vocabulary, Progress, Search, Settings.
- Each label uses `NavigateCommand` with the stable route string: `Path`, `Lecture`, `Practice`, `Review`, `Vocabulary`, `Progress`, `Search`, `Settings`.
- `CurrentView` is the active `FrameworkElement` view instance. Route view models are resolved by the UI wiring lane; the designer only binds controls.
- Every route view model exposes `string Title { get; }`, `string StatusText { get; }`, and `bool IsBusy { get; }`.
- Use standard WPF controls only. No code-behind in route views. XAML may use `x:Name` for automation/accessibility but must not handle business events.
- Main flow must be keyboard operable: visible focus, logical tab order, `Enter` submits/searches, `Escape` closes transient UI. Shortcut wiring belongs to the UI wiring lane.

## Shared row types

These small UI types are owned by the UI wiring lane and may be consumed by XAML by property name.

- `PathItem`: `CefrLevel Level`, `string UnitTitle`, `string LessonTitle`, `string LessonId`, `LessonStatus Status`, `string Summary`.
- `VocabularyCard`: `string VocabularyId`, `string French`, `string English`, `string Gender`, `string Ipa`, `string AudioFile`, `string ExampleFrench`, `string ExampleEnglish`.
- `ReviewCard`: `string ItemId`, `Skill Skill`, `string Prompt`, `string Answer`, `string AudioFile`.
- `LevelProgressRow`: `CefrLevel Level`, `int LessonsCompleted`, `int LessonsTotal`, `double CompletionRatio`.
- `SearchResult`: `string LessonId`, `string LessonTitle`, `string UnitTitle`, `CefrLevel Level`, `string MatchText`.

## Route bindings

### Path

- `Items`: `ObservableCollection<PathItem>`
- `SelectedLesson`: `PathItem?`
- `OpenLectureCommand`: command parameter is `string lessonId`
- `StartPracticeCommand`: command parameter is `String lessonId`

Display all levels and units without rank, score pressure, or daily-obligation language.

### Lecture

- `LessonTitle`: `string`
- `Blocks`: `ObservableCollection<LectureBlock>`
- `CurrentBlock`: `LectureBlock?`
- `CurrentBlockIndex`: `int` (zero-based; `-1` when empty)
- `IsPlaying`: `bool`
- `PlaybackRate`: `double` (allowed values 0.75, 1.0, 1.25)
- `PlayCommand`, `PauseCommand`, `StopCommand`, `PreviousCommand`, `NextCommand`, `ReplayCommand`: parameterless commands
- `SaveVocabularyCommand`: command parameter is `string vocabularyId`
- `StatusText`: inherited
- `IsBusy`: inherited

Block text is the synchronized transcript. French/English/IPA visibility follows current settings. Missing media must produce a visible, non-fatal status message.

### Practice

- `Prompt`: `string`
- `French`: `string`
- `Options`: `ObservableCollection<string>`
- `SelectedOption`: `string?`
- `Tokens`: `ObservableCollection<string>`
- `UserAnswer`: `string`
- `Feedback`: `string`
- `IsCorrect`: `bool?` (`null` before submission)
- `IsSubmitted`: `bool`
- `CanRetry`: `bool` (true only after the first incorrect submission and before retry/next)
- `QuestionNumber`: `int` (one-based)
- `QuestionCount`: `int`
- `SubmitCommand`: parameterless
- `RetryCommand`: parameterless
- `NextCommand`: parameterless
- `ReplayAudioCommand`: parameterless

Submission must lock the current answer until `NextCommand` or `RetryCommand`. A first incorrect submission records `Failed` and enables exactly one retry. `RetryCommand` clears the answer/feedback and submission state while keeping the same exercise. A correct retry records `PassedAfterRetry`; a second incorrect submission records `Failed` and disables further retries. First-attempt success records `PassedFirstAttempt`. Advancing with `NextCommand` clears retry state.

### Review

- `DueItems`: `ObservableCollection<ReviewCard>`
- `CurrentItem`: `ReviewCard?`
- `AgainCommand`: parameterless, records `Failed`
- `GoodCommand`: parameterless, records `PassedFirstAttempt`
- `IsEmpty`: `bool` (true when no item is due)

Empty state copy: “Nothing is due right now.” Never imply a streak or obligation.

### Vocabulary

- `Items`: `ObservableCollection<VocabularyCard>`
- `RemoveCommand`: command parameter is `string vocabularyId`
- `PlayAudioCommand`: command parameter is `string audioFile`

Saved vocabulary is a bookmark list, not review scheduling state.

### Progress

- `Summary`: `ProgressSummary`
- `LevelProgress`: `ObservableCollection<LevelProgressRow>`
- `RecentEvents`: `ObservableCollection<EventRecord>`

Progress is descriptive. Do not add daily targets, loss aversion, ranking, or consecutive-day indicators.

### Search

- `SearchText`: `string`
- `Results`: `ObservableCollection<SearchResult>`
- `SearchCommand`: parameterless
- `OpenLessonCommand`: command parameter is `string lessonId`

Search is local and covers lesson titles, summaries, lecture text, vocabulary, and grammar explanations.

### Settings

- `Settings`: `SettingsForm` (mutable wrapper mapped to `AppSettings` on save)
- `PlaybackRates`: `double[]` with 0.75, 1.0, 1.25
- `SaveCommand`, `BackupCommand`, `RestoreCommand`, `ResetCommand`: parameterless
- `DataLocation`: `string`
- `StatusText`: inherited

Backup export and restore use user-selected file paths. Reset requires explicit in-app confirmation. Settings must show that learning data is local.

## Service boundaries

- Content root is `AppContext.BaseDirectory/content`. The Core project must not depend on WPF.
- `IContentService` returns validated content and a deterministic SHA-256 `ContentVersion`.
- All JSON/SQLite/file I/O runs off the WPF dispatcher. A single serialized writer owns SQLite mutations.
- One WPF-facing audio service owns native Media Foundation `IMFMediaEngine` on the WPF dispatcher and marshals asynchronous media events through it. It must handle loaded/pending autoplay, `Ended`, `Failed`, seek, replay, navigation close, and missing-file cancellation.
- The real `--audio-rate-check` 0.75/1/1.25 timing spike must pass before the Lecture UI is treated as verified. Pause/resume, seek, end-of-track, audible output, and pitch preservation still require direct runtime or manual listening checks and must not be inferred from timing alone.

## Acceptance evidence

The integrator owns final validation after all writers reconcile. Each lane reports changed files, exact commands, exit codes, and unverified behavior. A green build alone does not prove behavior, audio timing, persistence, or backup/restore.

## Pass 3 additions

No SQLite table/column, backup format, content schema, or version migration is added in this pass.

### Shared rows and navigation target

- `LectureTarget(string LessonId, string? BlockId)` identifies a lecture and optional segment for cross-route navigation.
- `NoteRow(string Id, string LessonId, string? BlockId, string Text, DateTime UpdatedAt, string LessonTitle, string BlockLabel, int BlockIndex)`.
- `BookmarkRow(string Id, string LessonId, string BlockId, DateTime CreatedAt, string LessonTitle, string BlockLabel, int BlockIndex)`.
- `PhraseLookupResult(string Key, PhraseLookupKind Kind, string? LessonId, string? BlockId, string LessonTitle, string French, string English, string Ipa, string AudioFile, string Detail, string RelatedText)` with `PhraseLookupKind { Vocabulary, Grammar, Lecture, Exercise }`.
- `SkillMasteryRow(Skill Skill, int Tracked, int Mature, int Due, double AverageConfidence, string Definition)`.
- `ItemMasteryRow(string ItemId, Skill Skill, string Prompt, CefrLevel Level, string LessonTitle, int Confidence, bool IsMature, bool IsDue, DateTime DueAt)`.
- `LevelMasteryRow(CefrLevel Level, int Tracked, int Mature, int Due, double AverageConfidence)`.

### Core additions

- `ILearnerStore.GetAllItemProgress()` returns all tracked items ordered by `Skill`, `Confidence`, `ItemId`.
- `ILearnerStore.ResetItemProgress(string itemId, DateTime now)` strictly updates an existing row: preserve `ItemId`/`Skill`, set confidence/repetitions/interval to zero, due time to UTC `now`, clear `LastReviewedAt`; missing ID is a no-op. It creates no review event and uses the serialized writer/transaction.
- `IReviewScheduler.IsMature(ItemProgressRecord)` forwards the existing rule `Repetitions >= 3 && Confidence >= 4`.
- `SqliteLearnerStore.SaveNote` and `SaveBookmark` enforce lesson/block pair idempotency inside `_writeGate` and a transaction. Notes reuse/update the existing ID for the same pair; bookmark re-add is a no-op. ViewModel checks are convenience only.

### Lecture bindings

- `Notes`: `ObservableCollection<NoteRow>`
- `SelectedNote`: `NoteRow?`
- `NoteText`: `string`
- `SaveNoteCommand`: parameterless; attaches to the current lesson/block and reuses the existing note ID for that pair
- `DeleteNoteCommand`: parameter is `NoteRow`
- `Bookmarks`: `ObservableCollection<BookmarkRow>`
- `SelectedBookmark`: `BookmarkRow?`
- `ToggleBookmarkCommand`: parameterless; adds/removes the current lesson/block bookmark
- `JumpToBookmarkCommand`: parameter is `BookmarkRow`; same-lesson jumps update the current block, other lessons navigate with `LectureTarget`
- `ExportNotesCommand`: parameterless; user-selected Markdown export, atomic UTF-8 write
- `LectureTarget`: accepted as navigation parameter for opening a specific lesson/block

The Lecture view adds a notes/bookmarks card after vocabulary without renaming existing automation targets.

### Search bindings

- Existing `Results`, `SearchText`, `SearchCommand`, `OpenLessonCommand` remain unchanged.
- `PhraseMatches`: `ObservableCollection<PhraseLookupResult>`
- `SelectedPhrase`: `PhraseLookupResult?`
- `SavePhraseCommand`: parameterless; enabled only for Vocabulary or Lecture kinds
- `OpenPhraseCommand`: parameterless; enabled only with a valid lesson target
- `PlayPhraseCommand`: parameterless; enabled only with a valid audio file
- Vocabulary saves use the vocabulary ID; Lecture saves create a block bookmark. Grammar/exercise results are read-only lookup entries. All command eligibility is enforced in `CanExecute`, not only by XAML visibility.

### Progress and review bindings

- Existing `Summary`, `LevelProgress`, `RecentEvents`, `DueItems`, `CurrentItem`, `AgainCommand`, and `GoodCommand` remain.
- `SkillMastery`: `ObservableCollection<SkillMasteryRow>`
- `WeakestItems`: `ObservableCollection<ItemMasteryRow>`
- `LevelMastery`: `ObservableCollection<LevelMasteryRow>`
- `ResetItemCommand`: parameter is `ItemMasteryRow`; confirmation required
- `ReviewWeakestCommand`: parameterless; opens Review
- `ExportProgressCommand`: parameterless; user-selected CSV export, atomic UTF-8 write
- Review due cards are ordered by weakest skill average confidence, then item confidence, due time, and item ID. Copy must state that this is mastery-based ordering, never an obligation or ranking.

### Window persistence and exports

- Theme and finite window dimensions are read once before `MainWindow.Show`. Dimensions are clamped to minimum size and the current work area.
- `MainWindow.ApplySavedLayout(AppSettings)` applies startup bounds; `Closing` persists normal or maximized restore bounds.
- Successful Settings restore/reset must not be overwritten by stale window bounds on close: either reapply immediately or suppress one window save.
- `SettingsViewModel.Save` preserves the store's current window width/height when mapping the settings form.
- `LearnerExports.WriteNotesMarkdown` and `WriteProgressCsv` use UTF-8 without BOM, strict escaping, write-through flush, atomic replacement, and temp cleanup. No recordings or new backup fields are introduced.

### Pass 3 verification

The existing `--smoke` diagnostic is extended for note edit/delete, bookmark pair idempotency, all-item queries, item reset semantics, and reset clearing organization data. External UIA verifies note/bookmark/jump/export, phrase detail/save/play, mastery/weakest ordering/reset, window resize/restart persistence, and zero diagnostic exceptions.

## Pass 4 — Placement and deeper practice

### Shared model additions

- `ExerciseType` is extended additively at the end with `Dictation`, `ReadingComprehension`, `Writing`, and `DialogueCompletion`; existing enum ordinals remain stable.
- `Exercise.Checklist` is an optional JSON list of English self-check statements. No new skill values are added.
- Dictation uses Listening; reading uses Recognition/Meaning; writing uses Production; dialogue uses Production/Meaning.
- `ILearnerStore.RecordEvent(EventRecord)` logs self-assessed writing history under the existing writer lock/transaction and event-retention policy. It must not create item progress or a review event.
- Learner/schema/backup versions remain 1. Content-version mismatch remains intentional and must explain that the backup is from an older lesson pack and that nothing changed.

### Practice behavior and bindings

- Option-based answering is selected by `Options is not null`, not by `ExerciseType`. This covers MultipleChoice, ReadingComprehension, and option-based DialogueCompletion. Token handling remains keyed on `Tokens`.
- `IsSelfAssessed`, `ModelAnswer`, and `Checklist` are exposed by PracticeViewModel.
- `IsDictation` is a read-only bool reflecting the current exercise type. Dictation hides the French transcript until feedback and uses `UserAnswer`, `ReplayAudioCommand`, and the normal first-attempt/retry pipeline.
- Reading shows `French` as the passage with options; dialogue supports options or a typed answer with `acceptableAnswers`.
- Writing submit does not use AnswerNormalizer, scheduler, `RecordReview`, item progress, due review, or mastery. It reveals the model/checklist neutrally (`IsCorrect=null`), disables retry, records a writing event, and advances normally. `Next` still preserves lesson completion.
- Existing Practice automation names and OneWay bindings remain unchanged. New feedback must not use the incorrect/failure brush for self-assessed writing.

### Hidden Placement route

- `INavigationService.Register` gains `showInNavigation=true`; only true entries appear in the left rail. Placement is registered false, leaving exactly eight visible routes.
- Path adds `StartPlacementCommand`.
- `PlacementViewModel` is standalone and session-only: `CurrentQuestion`, `QuestionNumber`, `QuestionCount`, `UserAnswer`, `Feedback`, `ResultText`, `RecommendedLessonId`, `SubmitCommand`, `SkipCommand`, `StartRecommendedCommand`, and `OverrideCommand`.
- It reuses stable existing `*-ex-fb-01` questions from each level and calls `AnswerNormalizer.Matches` directly. It never writes to the learner store or scheduler.
- Copy must describe this as an optional short grammar/structure sample, not a certification or full four-skill diagnosis. Learners can skip, accept a recommendation, or override it.

### Content, validation, and verification

- Each A1–C1 lesson gains one `-ex-dict-01`, `-ex-read-01`, `-ex-writ-01`, and `-ex-dlg-01`. Dictation adds five unique French MP3s. Existing IDs and media remain byte-identical.
- Python and Core validators enforce all eight required exercise types and per-type fields, including non-empty writing checklists, reading options, dictation audio, and dialogue options or acceptable answers. Generator/manifest and normalized-answer checks remain intact.
- Existing `--smoke` branches by exercise type and covers all eight. Writing asserts a real event, no item-progress row/review event, neutral model/checklist reveal, and normal advancement; final and skipped-retry checks remain on auto-graded questions.
- External UIA covers placement answer/skip/recommendation/override; all four new types in A1; dictation replay; neutral writing feedback; no writing review/mastery row; spot checks at A2–C1; keyboard use; restart; zero diagnostic exceptions.

## Pass 5 — speaking, accessibility, recovery, and deletion

- Core/content stay additive at schemaVersion 1. `Lesson` gains optional `Speaking` tasks; `SpeakingTask` has stable `Id`, `Kind` (Shadowing, SpeakingPrompt, MinimalPair, RhythmGuidance), `Title`, `French`, `EnglishGuidance`, `Checklist`, `Guidance`, and optional `ModelItemId` referencing an existing lecture block or vocabulary item. Speaking IDs join global uniqueness and backup event validation. Minimal pairs are text-only in this pass; no duplicated media references, new exercise type, scheduler state, or mastery row.
- Recordings are local learner files under `<data-root>/recordings/` with a JSON index. They are deliberately excluded from content hashes and JSON backups; UI/docs must state that. Accepted entries are index-listed relative `.wav` names only. Rooted, traversal, UNC, symlink-escape, malformed, oversized, or overlong entries are rejected with visible status. `AudioPlaybackService.OpenRecording(path)` validates this allowlist without widening `Resolve` or changing `_allowAbsoluteFiles`.
- Recording uses native `winmm` PCM mono WAV capture, pinned buffers/callback state, checked MMRESULT, bounded duration/size, queue draining off the winmm thread, and dispatcher-marshalled state. Stop on navigation, close, and dispose. Missing/denied microphones disable record/replay only; model audio, transcript, guidance, and checklist remain usable. Construct the service explicitly in `AppServices`.
- Hidden `Speaking` route is launched from Lecture with `SpeakingTarget(LessonId, BlockId?)`; exactly eight routes remain visible. Bindings: `LessonTitle`, `SpeakingTasks`, `SelectedTask`, `TaskTitle`, `TaskFrench`, `TaskGuidance`, `TaskChecklist`, `Recordings`, `IsRecording`, `Elapsed`, `CanRecord`, `CanReplay`, `StatusText`; commands `PlayModelCommand`, `StartRecordingCommand`, `StopRecordingCommand`, `PlayRecordingCommand(RelayCommand<object>)`, `DeleteRecordingCommand(RelayCommand<object>)`, `ToggleCheckCommand(RelayCommand<object>)`, `SaveAssessmentCommand`. `SpeakingChecklistRow(Text, IsChecked)` and `RecordingRow(Id, CreatedAt, Duration, TaskId, FileName)` are shared rows. Self-assessment records only an event; it never calls `RecordReview` or changes item mastery.
- Lecture adds `Open speaking practice for this lesson` (`OpenSpeakingCommand`) using the current lesson/block target. Existing audio, transcript, notes, bookmarks, and automation names remain intact.
- `AppSettings` appends `PlaybackVolume` (0–1, default 0.8), `TextScale` (0.9–1.4, default 1), `TranscriptMode` (`Full`/`CurrentSegment`, default `Full`), and `ReduceMotion` (default false). SettingsForm mirrors and clamps them on load/edit/restore; startup and restore validate and fall back visibly rather than aborting on an unreadable stored value. No backup format/version bump.
- `IAudioPlaybackService` adds clamped public `Volume`; startup/settings apply it through `IMFMediaEngine.SetVolume` on the UI dispatcher. Settings adds accessible volume/text-scale/transcript/reduced-motion controls with explicit names. `App.ApplyTextScale` swaps a font-size resource dictionary like theme application; no animation is introduced.
- Core database health checks run before `AppServices.Create`. `PRAGMA quick_check` corruption quarantines only confirmed-corrupt `db`/`-wal`/`-shm` files as `.corrupt-<UTC>` after clearing pools; transient I/O/lock/permission errors do not trigger quarantine. Core owns detection/fresh-DB creation; WPF shows `StartupNotice` in a banner and still opens Path.
- Settings gains confirmed Delete Notes. Full Reset keeps the existing safety backup, then clears learner state and recordings. Recording deletion is non-silent: move to `<recordings>/.deleted-<UTC>/` and report the retained path; never silently hard-delete user speech. No new destructive bypass.
- Extend existing `--smoke` for settings round-trip/range validation, event-only speaking backup validity, `DeleteAllNotes`, recording path/index validation, ContentVersion invariance, and corruption quarantine. External UIA covers settings persistence/reflow, Speaking model→record/stop/replay/delete/checklist, mic-less fallback, corrupt-DB banner, confirmations, keyboard use, clean close, and zero diagnostic exceptions. Report microphone limitations honestly.

## Pass 6A — approved independent-review hardening (2026-11-29)

- **Scope:** fix the approved correctness, security, and accessibility findings without changing curriculum/content, schema or backup format, visible route count, offline/no-streak invariants, or adding a new test project/harness. Preserve all prior automation names unless a clearer name is the fix. Pass 6B later owns remaining UX, cleanliness, and P3 work; rebuild the portable package only after both passes.

- **Core lane:** bound persisted/loaded review repetitions and make `ReviewScheduler.NextInterval` constant-time at its cap; make `ReadSettings` finite/clamp the original playback/window fields as well as the new accessibility fields. Keep `CoreVersions`/backup format at version 1.

- **Native audio lane:** synchronize `waveIn` callback/teardown with an in-flight counter and shared lock; drain reset-returned `WIM_DATA` before freeing pinned headers/handles; defer frees until callbacks finish; check all MMRESULT results; track the asynchronous WAV-save/index task and await it with a bounded timeout during disposal. Tie pending `MediaFoundation` seek playback to an explicit seek token rather than a racy sequence snapshot.

- **WPF logic lane:** run route-load prefixes on the UI dispatcher; use `LearnerDataPaths.ResolveDatabasePath` as the single path source; preserve inner `ServiceBootstrap` construction failures; run `IContentValidator.Validate` during `AppServices.Create` and show a clear content error; sanitize spreadsheet-dangerous leading characters in exported CSV; add Review answer reveal state, a filtered/current-segment transcript collection, single-note/recording delete confirmations, focus handoff, and the WPF-owned `StartupNotice` view model.

- **XAML lane:** provide dark-safe ComboBox/TextBox/ListBox templates and shell/nav/status tokens; expose human item names and a single wrapped polite live-status region; bind Review reveal and transcript-mode controls; place recovery notices in content rather than over navigation; preserve existing route and command names.

- **Integrator verification:** Release build; existing isolated `--smoke`; focused real recording stress/exit and retained-tail checks; Review answer remains hidden until reveal; Full/Current-segment transcript changes and persists; dark input contrast meets at least 4.5:1; UIA names/live status/focus handoff and delete confirmations; startup validation rejects malformed content; CSV formula prefixes; bounded scheduler/settings behavior; repeated A1–C1 audio checks; zero diagnostic exceptions. Then request one oracle hardening gate before the final portable rebuild.

### Pass 6A closure and Pass 6B UX/accessibility contract

- Pass 6A is closed and oracle-approved. Preserve its recording guards, Review reveal, filtered transcript, dark templates, accessible names/live status/focus, confirmations, startup validation, CSV sanitization, scheduler/settings bounds, dispatcher/bootstrap fixes, and recovery notices.
- Pass 6B changes UX and presentation only: no curriculum/content, database schema, backup format, content version, visible-route count, offline/no-streak invariant, or new test-project changes.
- Practice/Lecture: collapse or disable lesson/audio controls when no lesson is loaded; remove nested option scrolling so the page can reach feedback; reset the final practice summary to neutral completion instead of retaining a Correct heading.
- Placement: add Previous/back and a reviewed-answer summary; show results only after completion; collapse the question card after the final skip instead of leaving a blank final question.
- Search: add clear/recent/example help, a nearby result count, and a distinct zero-results state; preserve phrase save/open/play and existing accessible names.
- Settings: track dirty state, disable Save until a change, show busy/saving feedback, add slider endpoint labels and app version, and make ReduceMotion app-local (the app has no animations) rather than changing the Windows-wide client-area animation flag.
- Path/Progress: add a quiet Continue learning/resume card; make recent events readable and linked to their lesson, with a useful first-use empty state.
- Speaking/Review: show human task-kind labels and recording task titles; bind Review to VisibleAnswer; add clarifying Again/Good helper text while preserving established automation names.
- MainWindow: scope the global Enter shortcut to the active Search/Practice input context instead of firing regardless of focus. Empty Review/Vocabulary/Search states should offer a clear next action where practical.
- Integrator verification: Release build, existing isolated --smoke, and focused external UIA for no-lesson states, placement back/review, search clear/zero/recent, dirty Save, resume, speaking labels/titles, neutral practice completion, event links, keyboard Enter scope, and zero diagnostic exceptions. Pass 6C cleanup/P3 and the final portable rebuild follow acceptance.

### Pass 6B binding names (implementation boundary)

- Shared rows: add `SpeakingTaskRow(SpeakingTask Task, string KindLabel)`, append `RecordingRow.TaskTitle`, and add `ProgressEventRow(Type, WhenText, LessonId, LessonTitle, Detail)`.
- Path: `ResumeLesson` (`PathItem?`), `HasResumeLesson`, `ResumeLessonCommand`; button `ResumeLessonButton` / `Continue learning`.
- Progress: `RecentEvents` becomes `ObservableCollection<ProgressEventRow>`; `OpenEventLessonCommand`; row button `OpenEventLessonButton` / `Open lesson for this activity`.
- Placement: `IsComplete`, `HasCurrentQuestion`, `CanGoBack`, `PreviousCommand`, `AnswerReview`; `ResultText` stays empty until completion; buttons `PlacementPreviousButton` / `Previous question` and result review list `PlacementAnswerReviewList`.
- Search: `SearchExamples`, `RecentSearches`, `ClearCommand`, `RunExampleCommand`, `RunRecentCommand`, `HasSearched`, `HasResults`, `ResultCountText`; controls `SearchClearButton` / `Clear search`, `SearchExamplesPanel`, `RecentSearchesPanel`, `SearchResultCountText`, and distinct `SearchZeroResultsPanel`.
- Settings: `IsDirty`, `AppVersionText`; Save requires `!IsBusy && IsDirty`; `SettingsAppVersionText`, `SettingsSaveBusyIndicator`, slider endpoint labels, and app-local ReduceMotion copy.
- Practice: `HasQuestion`, `HasAudio`; existing `IsComplete`; final completion clears `IsCorrect`/`IsSubmitted` and shows a neutral summary. Lecture: `HasLesson`, `CanControlAudio`; no-lesson player/speaking controls collapse or disable.
- Speaking: display `SpeakingTaskRow` with human `KindLabel` and recording `TaskTitle`; Review binds `VisibleAnswer` and adds Again/Good helper text. MainWindow Enter handling applies only when the key originates from a text-entry control in Search/Practice.

### Pass 6B gate closure

- Pass 6B is complete and oracle-approved with no concrete blocker. Preserve resume, linked/readable progress events, placement Previous/review/completion, Search examples/recents/clear/zero state, dirty/busy Settings with app version and app-local ReduceMotion, no-lesson controls, neutral practice completion, human Speaking labels/task titles, Review VisibleAnswer/helper copy, empty-state actions, and scoped Enter behavior.
- Later cleanup items remain in Pass 6C: Practice Enter-to-advance behavior, the unused persisted ReduceMotion flag while the app has no animations, duplicate completion headings, raw Progress event detail tokens, and unused Settings mirrors.

### Pass 6C approved cleanup/P3 security contract

- Pass 6C starts only after Pass 6B writers are reconciled. It changes implementation hygiene/security, not curriculum/content, schema, backup format, content version, visible routes, offline/no-streak behavior, or test-project policy.
- Composition: replace reflection-based `ServiceBootstrap` with one explicit disposable Core-services factory constructing exactly one ContentService, SqliteLearnerStore, ReviewScheduler, ContentValidator, and BackupService using the same Content/Store instances. Update every smoke call site and retain `EnsureContentValid` with a rejecting validator.
- Content fingerprinting: preserve the exact existing SHA-256 framing/order; stream bytes in chunks; reject reparse points rather than skipping them; cap curriculum at 1 MiB, each file at 5 MiB, and total content at 128 MiB. Current content version must remain unchanged.
- Learner paths/startup: validate `FRENCH_LEARNING_DATA_DIR` as an absolute local non-UNC path and reject reparse-point ancestors. Wrap path resolution/recovery in the existing startup failure boundary with a clear native message and exit 3. DiagnosticOutput must remain console-only if its data-root log cannot be safely derived.
- Diagnostics/atomic writes: use `<data-root>/diagnostics.log` with reparse protection and redact absolute data/content roots only in written lines. Extract AtomicFile only for BackupService.Export, LearnerExports.WriteAtomic, and RecordingIndexStore.WriteAtomic; do not change WAV temp naming or safety-copy hashing/copy behavior.
- Compatibility/dependencies: use a neutral different-lesson-pack backup message; share canonical backup JSON options without changing bytes; keep ReviewViewModel.VisibleAnswer; set EnableUnsafeBinaryFormatterSerialization=false; add RestorePackagesWithLockFile to both projects and commit lock files; ignore Python bytecode; emit publish SHA-256 sidecars outside content after artifacts are final.
- Cleanup: remove verified-unused Settings mirrors/dead APIs, derive text-scale base sizes from the resource dictionary with the current table as fallback, centralize repeated audio deferred-state resets without changing seek-token ordering, and correct stale pass-era comments/messages. Preserve all names/strings that smoke or UIA intentionally assert.
- Verification: Release build/restore, existing isolated smoke, content-version prefix comparison, backup/export/recording round trips, invalid-override startup message, diagnostic log path/redaction, runtimeconfig/lock-file/package audit, audio-rate checks, and focused UIA before the final portable rebuild.

### Pass 6C gate closure

- Pass 6C is complete and oracle-approved with no concrete blocker. Preserve explicit CoreServices composition, exact streaming content fingerprints/caps/reparse guards, validated absolute local non-UNC learner paths, AtomicFile/canonical backup JSON, safe data-root diagnostics, audio seek-token ordering, scoped Practice Submit/Next Enter behavior, human progress wording, dependency lock files, UnsafeBinaryFormatterSerialization=false, and package checksum sidecars.
- Deployment constraint: the portable content root and its existing ancestors must not be junction/symlink/reparse paths, and `FRENCH_LEARNING_DATA_DIR` must be an absolute local non-UNC path. The app intentionally fails closed with a clear startup message and exit 3.
- ReduceMotion remains a persisted, disclosed no-op because the app contains no animations. Diagnostic redaction re-resolves the configured data path per line; invalid mid-run overrides are outside the normal product path and remain a documented hardening limit.
- The final post-6C portable rebuild and packaged smoke/audio/content-hash/UIA verification are complete.

### Final scroll/icon/title-bar polish

- `ScrollWheelBubbling` installs a global `ScrollViewer.PreviewMouseWheel` class handler. The innermost viewer scrolls while it can; at a vertical boundary the event forwards one system-derived notch to the nearest scrollable ancestor. Popup/ComboBox ancestry short-circuits forwarding.
- `WindowTitleBar` applies a black caption/light text in Dark with immersive-dark fallback and restores default caption colors in Light/System. `App.ApplyTheme` and `MainWindow.SourceInitialized` keep the caption synchronized with the selected theme.
- The original app icon is embedded through `ApplicationIcon` and a linked WPF resource; `MainWindow.Icon` uses the pack URI. Multi-size ICO/PNG/SVG sources and provenance live under `assets/`.
- `SkipToContentButton` stays at opacity 0 until `IsKeyboardFocused=True`, then becomes visible and invokes the existing route-focus command. It remains in the Tab order and available to screen readers without permanently occupying visual attention.
- Verification: Release build 0 warnings/errors; isolated smoke exit 0; `WHEEL_ICON_TITLEBAR_UI_PASS` for Path/Lecture wheel bubbling, window/taskbar/EXE icons, black dark-caption pixels, clean close, and zero diagnostics; `SKIP_LINK_UI_PASS` for focus-only visibility and route focus; full packaged Pass-6B/6C UIA also passed.

### Expansion Pass 1 — schema-2 lecture/checkpoint contract

- Core/content hard-cut to content schema 2 and app/content-pack version 1.1.0. `curriculum.json` is a manifest with `version = "1.1.0"`, `minimumAppVersion = "1.1.0"`, and safe relative unit `sourceFile` references under `content/units/`. Unit files use the same strict JSON/UTF-8 policy, 5 MiB cap, hidden/system/reparse rejection, and reparse-ancestor guards as the curriculum. Learner DB migration 2 and backup envelope/snapshot schema 1 remain unchanged.
- `Lesson` serializes `sections` only. `[JsonIgnore]` get-only `Lesson.Lecture` is the computed flattening of `Sections`, preserving backup semantics, search, curriculum index, speaking model references, and smoke. Structural validation traverses sections once. Spoken blocks require French + audio; non-spoken blocks prohibit audio and do not require French.
- Shared rows: `LectureSectionRow(LectureSection Section, int Index, string Title, string KindLabel, int BlockCount, int EstimatedMinutes, bool IsCurrent, bool IsComplete)`; `UnitPathRow(string UnitId, string Title, string Description, IReadOnlyList<string> CanDo, int LessonCount, int CompletedCount, IReadOnlyList<PathItem> Lessons)`; `PracticeTarget(string LessonId, IReadOnlyList<string> ExerciseIds, string? ReturnBlockId, bool IsCheckpoint)`. `ReturnBlockId` is the checkpoint block ID. Extend `LectureTarget(string LessonId, string? BlockId, bool AdvanceAfterReturn = false)`.
- LectureViewModel exposes `Sections`, `CurrentSection`, flattened `Blocks`, `CurrentBlock`, `CurrentBlockIndex`, `HasCurrentBlockAudio`, `PreviousSectionCommand`, `NextSectionCommand`, and `OpenCheckpointCommand`. It maintains an explicit block-index → playlist-index map (or -1) for playback, Previous/Next, and audio-track changes. Checkpoint return loads the checkpoint block, advances one block when possible, and saves LastBlockIndex through a status-preserving path that never completes or reopens a lesson.
- PracticeViewModel resets lesson/target/completion state on every navigation, builds checkpoint subsets in lesson exercise order, writes item progress + event only for checkpoint answers, and exposes `IsCheckpoint`, `CurrentTarget`, and `ReturnToLectureCommand`. Return is hidden/disabled for full practice and navigates with `LectureTarget(AdvanceAfterReturn:true)`. Full practice keeps existing completion behavior.
- PathViewModel exposes `Units` as the primary collection; flattened `Items` may remain as a compatibility alias. Resume selection remains latest in-progress, then first not-started.
- Lecture XAML binds audio controls to `HasCurrentBlockAudio`, not the old lesson-level `CanControlAudio`. Path binds unit cards/lesson rows; Lecture binds section outline/navigation/checkpoint; Practice binds checkpoint context/return. Preserve all existing automation names unless a clearer name is the fix.
- Pass-1 content appends A1 `block-09` GuidedPractice (spoken, new MP3), `block-10` Checkpoint (non-spoken, linked exercises), and `block-11` Recap (non-spoken). All 99 legacy MP3s stay byte-identical; the new MP3 is permitted and must pass the real audio-rate check.
- Existing smoke must prove modular loading, computed flattening, spoken-block mapping after non-spoken blocks, checkpoint subset/no-completion/status-preserving return, correct LastBlockIndex, unchanged full-practice completion, and backup/restore with notes/bookmarks on section block IDs. External UIA covers unit grouping, section navigation, checkpoint open/return, audio gating, keyboard use, restart resume, clean close, and zero diagnostic exceptions.

### Expansion Pass 2 — six-lesson A1 and lecture polish

- Freeze `a1-u1-l1` exactly, including blocks 01–11, all 12 exercises, vocabulary, grammar, speaking tasks, section order, and audio paths. Append `a1-u1-l2`…`a1-u1-l6`; never move or reuse legacy IDs/media. Update A1 `canDo` strings identically in the manifest and unit file.
- New lessons use four lesson-prefixed sections and eight blocks: Orientation Objective/WarmUp; Presentation Explanation/Example; Communication Listening or Reading plus GuidedPractice; Consolidation Checkpoint/Recap. Spoken blocks require French + unique audio; non-spoken blocks prohibit audio. Checkpoints reference a same-lesson ordered subset. New lesson objectives are 2–4 and estimated minutes are positive.
- Each new lesson has seven vocabulary items (L6 eight), two grammar points, seven exercises (L6 eight), and two speaking tasks. L2/L4 use MC/FillBlank/WordOrder/Translation/Dictation/Reading/Dialogue; L3/L5 replace Translation with Writing; L6 covers all eight. Every L2–L6 lesson independently covers all five skills. Python grandfathering is narrowed to lesson ID `a1-u1-l1`; Core remains unit-level.
- Speaking: Shadowing exactly copies a same-lesson spoken block French and uses its audio; prompt/pair/rhythm tasks have `modelItemId=null` and no audio. Checklists contain 3–4 English items. Dictation uses natural spoken answer text and normalization-equal variants; Writing uses model answer + checklist with no acceptableAnswers.
- Lecture adds `LessonObjectives` and `LessonEstimatedMinutes` to the header. Section rows display `IsComplete` with text or glyph plus accessible state; `IsCurrent` remains distinct.
- Lecture Next at the final spoken block advances to a following non-spoken block (for example GuidedPractice block-09 → Checkpoint block-10) instead of replaying/stopping audio. Existing spoken-to-spoken playlist behavior remains.
- Lesson completion is monotonic: exploring appended blocks or checkpoint return must not downgrade an already Completed lesson to InProgress. Explicit reopen behavior, if any, remains separate.
- Verification: preserve all 204 current IDs and 100 current MP3/manifest entries; expected totals after authoring are 361 IDs/161 MP3s. Run generator/default/full-course validators, settled build/smoke, representative new audio, and live UIA for six-lesson Path, lesson header objectives/time, section completion, final-spoken navigation, checkpoint/full practice, restart persistence, and zero diagnostics.

### Expansion Pass 3 — cached content and serialized lecture position writes

- No curriculum/content, learner schema, backup format, content version, visible-route, offline/no-streak, or test-project changes. This pass hardens runtime behavior and release documentation only.
- ContentService loads and validates the curriculum once in its constructor through a private load core, stores that immutable snapshot, and then computes the startup-fixed ContentVersion. Public Load() returns the same Curriculum instance. Later on-disk content tampering is intentionally not re-read; backup gating remains tied to the startup fingerprint.
- Add ILearnerStore.SaveLessonProgressPosition(string lessonId, int lastBlockIndex, LessonStatus requestedStatus, DateTime now). The store reads the existing row inside the same _writeGate transaction, preserves Completed when present, otherwise applies requestedStatus, and upserts LastBlockIndex/UpdatedAt. A missing row is created; checkpoint return therefore creates InProgress rather than doing nothing. No table/column/version change.
- LectureViewModel owns one progress-write Task queue for its lifetime. Do not reset that queue on navigation. Both ordinary exploration and checkpoint-return saves enqueue captured lessonId/index/status/UTC time in call order. A stale navigation may be discarded before enqueue so newer route state wins. Once a position write is enqueued, generation checks affect only UI/error callbacks and never cancel or reorder it.
- Checkpoint return may advance from a missing/NotStarted row to InProgress, must preserve an existing Completed row, and must not complete a lesson. Ordinary exploration at the final block may still create Completed. Full-practice completion semantics remain unchanged.
- Existing --smoke must assert ReferenceEquals(content.Load(), content.Curriculum), the approved content-version prefix a557905fd1cb, fresh checkpoint-return row creation, final last-block Completed creation, back-to-back exploration/checkpoint ordering after draining LectureViewModel._writeQueue, and Completed preservation. Re-read state after queue completion; first-true polling alone is insufficient.
- External UIA must prove fresh checkpoint return→restart resumes the advanced block as InProgress, and full practice→Completed→checkpoint return remains Completed, with clean close and zero diagnostic exceptions.
- Update ARCHITECTURE/VERIFICATION_PLAN/README/PORTABLE_RELEASE with current expanded counts/hashes only after settled evidence, then rebuild and fully reverify the portable package.

### Final expanded portable release closure

- Expansion Pass 3 and all prior passes are oracle-approved. The final package contains 5 levels/5 units/10 lessons (A1 six), 361 IDs, 161 MP3s, and the cached/serialized lecture-position behavior.
- Final package audit, packaged smoke, ten audio-rate checks, Expansion Pass 2/3 UIA, and wheel/icon/title-bar UIA all pass with zero diagnostic exceptions. Preserve the package checksum sidecars, embedded icon, nested wheel bubbling, black dark caption, and focus-only skip link.
- Final artifact facts and hashes are recorded in `goal.md`, `README.md`, `docs/PORTABLE_RELEASE.md`, and `docs/VERIFICATION_PLAN.md`.

### Expansion Pass 4 — six-lesson A2, B1, B2, and C1 content

- No Core, WPF, XAML, route, learner schema, backup format, or visible-UI contract changes. The existing unit/section/checkpoint/Path/Lecture behavior must continue to work unchanged for the larger pack.
- Freeze all current 361 IDs and 161 MP3s. Append five lessons to each A2/B1/B2/C1 unit; preserve every existing L1 lesson semantically and keep unit headers unchanged until the integrator updates `canDo` identically in manifest and unit files.
- New lessons follow the accepted four-section/eight-block template, with 2 grammar points, 7 vocabulary/7 exercises in L2–L5, 8/8 in L6, 2 speaking tasks, 2–4 objectives, positive estimated minutes, and informational prerequisites.
- Every new lesson covers all five skills. Every unit covers all eight exercise types and all four speaking kinds. L6 deliberately covers all eight exercise types. Checkpoints link same-lesson exercises in lesson order and cover all five skills.
- Each L2–L5 lesson has exactly 12 unique MP3 references; L6 has 13. Four spoken blocks, every vocabulary item, and one dictation are the only audio sources. Speaking tasks, non-spoken blocks, MC, Translation, Reading exercise, Writing, and Dialogue add no media.
- Content lanes edit disjoint unit files only. The integrator alone updates shared manifest/audio manifest/docs, runs the generator once, and verifies baseline preservation, counts, caps, hashes, validators, build/smoke/audio/UIA/security before the oracle gate and portable rebuild.
- Content changes intentionally create a new ContentVersion and reject older backups; learner recordings remain outside content and JSON backups.

### Expansion Pass 4 final portable closure

- Expansion Pass 4 is complete and oracle-approved. The pack has 5 levels/5 units/30 lessons (six per level), 121 sections, 243 blocks, 220 vocabulary items, 240 exercises, 60 grammar points, 70 speaking tasks, 989 IDs, and 405 MP3s/12,241,728 bytes.
- Current content version is `fbcd52b416903342f2686c06b297082a22242aa7eb8d68d97aee0bd0b6d42cd0` (prefix `fbcd52b41690`). Curriculum SHA-256 is `BEC2AD6A7332DFB026E4B43D64A31DDDDD267A26728F707FFE17D5029FD06681`; audio manifest SHA-256 is `D791CE856F44D1225DAAC88D09428A57171026A2990FCF71D156B21116F8A551`.
- Final package: 883 files/183,484,435 bytes; zip 81,939,728 bytes; EXE SHA-256 `34AC6E54A44AB3C05602A3700A46264CD8CDB46F615F1ADCBC506D351D358FA0`; zip SHA-256 `C3E147DD0313CB6E44D130AF002DCC3A9E300D4A366DAA6D66C61E5C6F99E5E2`.
- Verification: 412/412 packaged content hashes, 882 valid checksum lines, 884 safe zip entries, packaged smoke exit 0/3520-byte stdout/zero stderr, ten packaged audio checks, and packaged all-level UIA `P4_UI_WORKFLOW_PASS` in 233.524 seconds with zero diagnostic exceptions.

### Mastery slice — schema 3 can-do evidence, Library, Tasks, Diagnostics

- Authoritative plan: `docs/superpowers/plans/2026-11-30-mastery-app-plan.md`. App/content pack 1.3.0; content schema 3; learner DB migration 2 and backup schema/format 1 unchanged. Preserve all 989 existing IDs and 405 MP3s; append only. Old backups remain intentionally rejected after the content-version change.
- Unit adds optional canDoGraph, canDoEdges, inputLibrary, taskPacks, spiralLinks, and cumulativeCheck. Lesson adds optional spiralFromLessonIds/recycledItemIds. Input items and task packs carry a real same-unit lessonId. Interaction/OnlineInteraction modes are reserved but rejected; authentic dialogues remain excluded.
- Hidden routes: Library, Tasks, Diagnostics. They do not appear in the eight-item visible rail. Path unit rows launch Library/Tasks/Diagnostics; Lecture/Progress/Review launch Diagnostics or cumulative checks.
- Core services: IMasteryCatalog, IMasteryEvidenceService, ICumulativeSessionSelector, IStudyPlanService. Evidence is read-only and based on retained ItemProgress/Events/Notes/recording metadata. Status is NeedsEvidence/Developing/SecureInThisApp; NeedsRefresh is separate and may apply to Developing or Secure.
- Canonical events: practice.review, practice.checkpoint, review.answer, input.check, input.completed, cumulative.review, task.completed, revision.saved, speaking.assessment. New detail is versioned JSON; legacy detail is parsed conservatively. Input/cumulative sessions never upsert LessonProgress or complete a lesson.
- PracticeTarget gains SessionKind (Lesson/Checkpoint/Input/Cumulative) and ReturnRoute. Input checks are MC-only in v1 and reuse Practice. Cumulative IDs are same-unit auto-graded exercises except Writing plus input checks. ReviewCard gains Options for library-check cards; CurriculumIndex/Progress/CSV resolve library items.
- Writing keeps neutral practice.writing behavior and adds revision.saved with a note artefact; no double-write. Tasks are solo/event-only with text or recording artefacts. No automatic speech scoring or CEFR certification is implied.
- First content slice: a2-u2 “Around town: services and practical errands,” six lessons, 10 descriptors, typed edges, eight input items (five text/three narrated), one cumulative check, one text task pack, one writing revision flow, and three new MP3s. The unit machine-validates no Dialogue blocks/DialogueCompletion exercises.
- Existing smoke must cover schema-3 load, evidence/status/refresh, library/cumulative/task/revision events, backup export→restore after all new events, due library-check prompt/options, no DB migration, and legacy preservation. External UIA covers all hidden routes, keyboard/dark spot checks, restart persistence, clean close, and zero diagnostics.


