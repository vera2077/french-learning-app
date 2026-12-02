# French Learning App — Product Goal

Status: COMPLETE — 30-unit/180-lesson A1–C1 expansion verified, packaged and release-closed
Last updated: 2026-12-01

## Product goal

Build a calm, offline Windows application for English speakers who want to learn French from CEFR A1 through C1. The app is lecture-led: each unit moves from clear explanation and modeled examples into guided practice, independent practice, and review.

The app must be useful without an account, an internet connection, a subscription, or a daily streak. Progress should reflect demonstrated ability and willingness to return, not consecutive-day compliance.

## Decisions already made

- **Platform:** Windows desktop.
- **Audience:** English-speaking learners of French.
- **Scope:** CEFR A1, A2, B1, B2, and C1.
- **Usage model:** Personal and offline.
- **Teaching model:** Lectures supported by practice and review.
- **Implementation language:** C# on .NET.
- **Current UI recommendation:** WPF. The final framework choice belongs in the technical design.
- **Anti-goal:** No daily streaks, streak counters, leaderboards, daily obligations, or guilt-based mechanics.

## Product principles

1. **Offline first.** Every learning feature works without a network connection.
2. **Lecture-led, not quiz-only.** Explanations, examples, and listening input precede practice.
3. **English scaffolding.** Instructions and grammar explanations are in English; French examples remain prominent.
4. **CEFR-aware.** Lessons state practical “can-do” outcomes and develop listening, speaking, reading, and writing together.
5. **Mastery over attendance.** Review scheduling responds to performance and difficulty, not consecutive days.
6. **Calm and optional.** The learner chooses what to study and may stop at any time without loss or punishment.
7. **Local ownership.** The learner can inspect, export, back up, and delete their data.
8. **Original or properly licensed content.** Course material must not be copied from third-party courses without permission.

## Feature priorities

- **P0 — First usable version:** Required to prove the complete learning loop.
- **P1 — Complete A1–C1 release:** Required for the intended full product.
- **P2 — Enhancement:** Valuable, but not required for the first complete release.

## Feature inventory

### 1. Onboarding and learning path

| Priority | Feature | Description |
|---|---|---|
| P0 | English-first onboarding | Explain the app in clear English and identify the learner’s goals. |
| P0 | CEFR level map | Show A1–C1 as a visible path with practical outcomes for each level. |
| P0 | Skip/choose starting level | Let the learner select a level immediately; placement must not block access. |
| P1 | Placement diagnostic | A short, skippable diagnostic covering listening, vocabulary, grammar, and reading. |
| P1 | Recommended starting point | Explain the placement result and allow the learner to override it. |
| P0 | Continue learning | Resume the last lecture, exercise, or review session. |
| P1 | Flexible study plan | Let the learner choose topics or skills to focus on without imposing daily obligations. |
| P1 | Level completion summary | Show completed outcomes and suggested next work at the end of a level. |
| P2 | Optional local profiles | Support more than one learner on the same Windows account with separate progress. |

### 2. Lectures and core lesson experience

| Priority | Feature | Description |
|---|---|---|
| P0 | Structured lecture player | Present short teaching blocks that alternate explanation, French examples, and practice prompts. |
| P0 | Bundled lecture audio | Include narration with the app so lectures work offline. |
| P0 | Synchronized transcript | Highlight the current spoken segment while keeping the full lecture readable. |
| P0 | Playback controls | Play, pause, stop, seek, replay segment, previous/next segment, and resume position. |
| P0 | Playback speed | Offer slower and faster narration without changing pitch where supported. |
| P0 | English/French display controls | Toggle English explanations, translations, IPA, or other learner-selected aids. |
| P0 | Sentence replay | Replay an individual French sentence or dialogue turn. |
| P1 | Bookmarks and timestamps | Save important lecture moments and jump back to them later. |
| P1 | Lesson notes | Write notes attached to a lesson or a specific lecture segment. |
| P1 | Phrase lookup | Select a French word or phrase to see its meaning, pronunciation, and related vocabulary. |
| P0 | Vocabulary saving | Save any lesson word or phrase to a personal vocabulary list. |
| P1 | Lecture completion states | Mark lectures as not started, in progress, and completed without using streak logic. |
| P1 | Prerequisite guidance | Show suggested prior lessons while still allowing the learner to proceed. |
| P2 | Optional video lectures | Support video only if its storage and accessibility costs are justified. |
| P2 | Offline device speech fallback | Use installed Windows speech voices for custom text when bundled audio is unavailable. |

### 3. Curriculum and level coverage

| Priority | Feature | Description |
|---|---|---|
| P0 | A1–C1 curriculum structure | Organize content by CEFR level, unit, lesson, and skill. |
| P0 | CEFR can-do outcomes | Give every unit a small set of observable learning outcomes. |
| P0 | Complete learning loop per lesson | Each lesson includes lecture input, practice, feedback, and saved progress. |
| P1 | Vocabulary progression | Introduce high-frequency vocabulary, revisit it, and increase complexity by level. |
| P1 | Grammar progression | Teach grammar in context with English explanations and contrasting examples. |
| P1 | Listening progression | Move from slow, clear speech to natural-speed dialogues and longer audio. |
| P1 | Reading progression | Move from short messages to graded articles and extended texts. |
| P1 | Writing progression | Move from guided sentences to coherent emails, essays, and summaries. |
| P1 | Speaking progression | Move from repetition and modeled dialogue to independent responses and discussion. |
| P1 | Pronunciation progression | Cover French sounds, rhythm, liaison, elision, and difficult contrasts. |
| P1 | Cultural and pragmatic content | Include register, politeness, everyday conventions, and Francophone contexts. |
| P1 | Review across units | Reintroduce earlier vocabulary, grammar, and functions at higher levels. |
| P2 | Topic-based elective paths | Allow optional paths such as travel, work, study, media, or literature. |

### 4. Vocabulary and grammar tools

| Priority | Feature | Description |
|---|---|---|
| P0 | Vocabulary cards | Show French word, English meaning, gender/article, plural, example, and audio where relevant. |
| P0 | Grammar explanations | Provide concise English explanations with French examples and common errors. |
| P1 | IPA and pronunciation audio | Support learners who want phonetic guidance and native-model audio. |
| P1 | Word families and related forms | Link nouns, verbs, adjectives, and derived forms where useful. |
| P1 | Grammar pattern practice | Practice grammatical patterns inside meaningful sentences. |
| P1 | Contrastive notes | Explain frequent English–French differences, such as articles, tense, and preposition use. |
| P1 | Personal vocabulary collections | Group saved words by level, lesson, topic, or custom list. |
| P2 | Etymology and memory aids | Offer optional origin notes and mnemonics without replacing accurate meanings. |

### 5. Practice and exercises

| Priority | Feature | Description |
|---|---|---|
| P0 | Multiple-choice recognition | Recognize French words, phrases, and grammar in context. |
| P0 | Meaning selection | Choose the correct English meaning or French equivalent. |
| P0 | Fill-in-the-blank | Complete sentences with the correct word or grammatical form. |
| P0 | Sentence ordering | Build a French sentence from shuffled words or phrases. |
| P0 | Immediate feedback | Show correctness, the correct answer, and a short explanation. |
| P0 | Wrong-answer retry | Requeue missed items later in the same session. |
| P0 | Session summary | Show what was answered, what needs attention, and suggested next work. |
| P1 | Listening dictation | Type what was heard, with optional hints and replay. |
| P1 | Listening comprehension | Answer questions about dialogues and longer audio passages. |
| P1 | Translation practice | Practice English-to-French and French-to-English with acceptable alternatives. |
| P1 | Reading comprehension | Answer questions about graded French texts. |
| P1 | Writing prompts | Provide guided and independent writing tasks with models and checklists. |
| P1 | Dialogue completion | Complete or choose appropriate responses in everyday conversations. |
| P1 | Error review | Revisit recurring mistakes by type, such as agreement, articles, or word order. |
| P2 | Timed practice | Optional timed exercises for exam preparation, never the default. |

### 6. Speaking and pronunciation

| Priority | Feature | Description |
|---|---|---|
| P0 | Model pronunciation | Play native-model audio for words, sentences, and dialogue turns. |
| P0 | Slow playback | Allow slower repetition for shadowing and pronunciation practice. |
| P1 | Shadowing practice | Play a sentence, record the learner, then compare recordings. |
| P1 | Voice recording | Record short responses locally without uploading audio. |
| P1 | Minimal-pair practice | Contrast commonly confused French sounds. |
| P1 | Rhythm and intonation guidance | Explain sentence stress, liaison, elision, and questioning intonation. |
| P1 | Speaking prompts | Ask the learner to answer aloud using a model, keywords, or a scenario. |
| P1 | Self-assessment checklist | Let learners compare their response with a model and checklist. |
| P2 | Offline speech scoring | Add only if a reliable local engine can score pronunciation without cloud access. |

### 7. Review and progress

| Priority | Feature | Description |
|---|---|---|
| P0 | Review queue | Gather due vocabulary, grammar, listening, and error items in one place. |
| P0 | Performance-based spacing | Schedule review according to difficulty and recall performance. |
| P0 | Weakest-skill ordering | Prioritize items that need attention rather than using date streaks. |
| P0 | Persistent progress | Save progress after meaningful actions and restore it after restart. |
| P0 | Mastery by skill | Track recognition, listening, production, and usage separately where appropriate. |
| P1 | Level and skill dashboard | Show progress by CEFR level and by skill. |
| P1 | Learning history | Display completed lectures, practice sessions, and review activity. |
| P1 | Mastery definitions | Explain what each progress state means and how it is calculated. |
| P1 | Reset individual items | Allow a learner to mark an item for fresh practice. |
| P1 | Safe progress reset | Reset all progress only after confirmation and after creating a backup. |
| P2 | Long-term trends | Show optional trends over time without framing missed days as failure. |

### 8. Search and personal organization

| Priority | Feature | Description |
|---|---|---|
| P0 | Search lessons | Find lessons by title, level, topic, grammar, or vocabulary. |
| P1 | Search vocabulary and grammar | Search saved words, phrases, examples, and grammar notes. |
| P1 | Favorites | Bookmark lessons, vocabulary, grammar explanations, and lecture segments. |
| P1 | Custom study lists | Create focused lists for a trip, exam, work, or personal interest. |
| P1 | Notes export | Export notes as Markdown or another readable local format. |
| P2 | Filters and tags | Filter content by skill, topic, media type, or completion state. |

### 9. Offline data, reliability, and privacy

| Priority | Feature | Description |
|---|---|---|
| P0 | Local database | Store progress, notes, bookmarks, and review state locally using SQLite. |
| P0 | Atomic saves | Protect progress from corruption caused by interruption or a crash. |
| P0 | Missing-file recovery | Keep the app usable when a media file is missing or unreadable. |
| P0 | Full backup | Export all learner data and settings to a local file. |
| P0 | Restore backup | Restore a backup with validation and a safety copy of current data. |
| P1 | Data location control | Support a normal local-data folder and an optional portable-data location. |
| P1 | Export progress | Export progress in a readable format such as JSON or CSV. |
| P1 | Delete personal data | Provide a clear way to delete notes, recordings, profiles, or all app data. |
| P1 | No required network access | Do not require activation, login, telemetry, or online services. |
| P1 | Graceful startup recovery | Recover or preserve unreadable settings/progress instead of failing silently. |
| P2 | Optional content packs | Allow additional original lessons and media to be imported locally. |

### 10. Accessibility and settings

| Priority | Feature | Description |
|---|---|---|
| P0 | Keyboard navigation | Reach every primary control without a mouse. |
| P0 | Visible focus | Show clear focus indicators and a logical navigation order. |
| P0 | Scalable text | Support readable text sizing and layout resizing. |
| P0 | Light and dark themes | Maintain readable contrast in both themes. |
| P0 | Captions/transcripts | Keep lecture text available when audio cannot be used. |
| P1 | Screen-reader labels | Provide meaningful names for controls and status updates. |
| P1 | Adjustable audio defaults | Save preferred playback speed, volume, and transcript behavior. |
| P1 | Reduced-motion support | Avoid unnecessary animation and honor Windows motion settings. |
| P1 | Accessible exercise feedback | Announce correctness and feedback without relying on color alone. |
| P1 | Window size/position persistence | Restore a comfortable window layout after restart. |
| P2 | Dyslexia-friendly display options | Offer optional spacing and typeface choices where practical. |

### 11. Content quality and release support

| Priority | Feature | Description |
|---|---|---|
| P0 | Consistent lesson schema | Use a validated structure for lectures, vocabulary, grammar, exercises, and media references. |
| P0 | Content validation | Detect missing audio, broken references, duplicate IDs, and invalid CEFR labels. |
| P0 | Original/licensed material record | Record authorship, source, and permission for every content asset. |
| P1 | Content authoring workflow | Make it straightforward to add or revise lessons without hand-editing application code. |
| P1 | Media packaging checks | Verify that all required audio is included in the release. |
| P1 | Windows installer or portable release | Provide a no-admin portable version at minimum; an installer may follow. |
| P1 | Release documentation | Document installation, backups, data locations, content scope, and known limitations. |
| P2 | Curriculum coverage report | Show which CEFR outcomes, grammar points, and vocabulary themes are covered. |

## Proposed A1–C1 learning emphasis

| Level | Practical emphasis |
|---|---|
| A1 | Greetings, introductions, everyday objects, numbers, time, simple present tense, basic questions, short messages. |
| A2 | Routines, travel, shopping, health, past events, near future, descriptions, short dialogues. |
| B1 | Opinions, plans, experiences, narratives, connected speech, common work/study situations, informal writing. |
| B2 | Abstract topics, nuanced opinions, formal and informal registers, longer texts, essays, presentations, natural-speed listening. |
| C1 | Implicit meaning, persuasion, complex grammar, academic/professional discussion, synthesis, stylistically controlled writing and speaking. |

Every level should include listening, speaking, reading, writing, vocabulary, grammar, pronunciation, and cultural or pragmatic content. The exact number of lessons and depth of coverage remain curriculum decisions.

## First usable version — proposed definition

The first usable version is complete when a learner can:

1. Open the app offline without creating an account.
2. Choose a starting level and enter the A1–C1 learning path.
3. Open a lecture, control audio playback, follow the transcript, and replay a sentence.
4. Save vocabulary for later review.
5. Complete several exercise types and receive explanatory feedback.
6. Review due items using performance-based scheduling.
7. See saved progress, close the app, and resume later.
8. Export and restore a backup.
9. Use the main workflow with keyboard navigation and readable contrast.
10. Use the app without encountering streak, leaderboard, daily-obligation, or guilt mechanics.

## Complete A1–C1 release — proposed definition

The full release adds:

- At least one complete, original unit at every CEFR level, with enough lessons to support the stated outcomes.
- All four productive/receptive skills represented at every level.
- Placement, review, progress, search, backup/restore, accessibility, and release documentation.
- Validated content and media references.
- A documented curriculum coverage report and known limitations.
- A verified offline launch and learning session on a clean Windows 10/11 machine.

This is a usable A1–C1 foundation, not a claim of exhaustive coverage of every CEFR descriptor. Deeper coverage is an ongoing content expansion.

## Explicit non-goals

- Daily streaks or any consecutive-day counter.
- Leaderboards, social competition, or public rankings.
- Loss-aversion messages, punitive reminders, or “you missed a day” language.
- Mandatory accounts, subscriptions, activation, or cloud synchronization.
- Internet-dependent lessons, AI tutoring, or cloud speech recognition.
- Official DELF/DALF certification or a guarantee of exam success.
- Mobile applications in the initial scope.
- Automatic expert-level correction of arbitrary French writing in the first version.
- Unlicensed copying of textbooks, official word lists, course text, or third-party audio.

## Assumptions to confirm during design

- **Lecture media:** Text and bundled audio are the default. Video is optional later because it increases release size and accessibility work.
- **Speech practice:** Recording, shadowing, models, and self-assessment come before automated speech scoring.
- **Learner profiles:** One local learner is sufficient initially; multiple local profiles are an enhancement.
- **UI framework:** WPF is the current recommendation because it is mature and well suited to a local, data-heavy Windows application.
- **Curriculum depth:** The first release should cover every level with complete units, then expand depth over time.

## Approval boundary

This document defines the product and its feature scope. Technical architecture, screen design, database schema, content format, and the implementation roadmap should be planned separately after this goal is approved.

## Implementation status and verification evidence

### 2026-11-27 — Pass 1 started

- Workspace isolated at `C:\Users\melodi\hobby\FrenchLearningApp`; the parent workspace is not a Git repository. Every pre-edit check was attempted and returned exit 1 because the target is not a Git worktree; no branch-protected edits were possible.
- SDK available: .NET SDK 8.0.428 at `C:\Users\melodi\hobby\.dotnet\dotnet.exe`.
- Solution scaffolded with WPF app `src/FrenchLearningApp` (`net8.0-windows`) and Core library `src/FrenchLearningApp.Core` (`net8.0`), pinned to `Microsoft.Data.Sqlite` 8.0.21.
- Build evidence: `& 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -v:minimal -nologo` from the project root exited 0 with **Build succeeded. 0 Warning(s) 0 Error(s)**.
- Shared content, learner-state, and service contracts are in `src/FrenchLearningApp.Core/Models` and `src/FrenchLearningApp.Core/Services/ServiceContracts.cs`. Stable content IDs, content schema/pack versions, UTC learner state, transactional review recording, and checksummed backups are required by the implementation contract.
- UI binding contract established at `docs/UI_CONTRACT.md` for eight WPF route views and their ViewModels.
- Four implementation lanes are active: Core services; original A1 content/audio; XAML visual layer; WPF MVVM/audio wiring. Runtime, media, persistence, backup/restore, and offline smoke evidence will be appended after reconciliation.

### 2026-11-27 — A1 content and Core first build

- Original A1 unit `a1-u1` and lesson `a1-u1-l1` (`Bonjour / introductions`) are authored in `content/curriculum.json`: 8 lecture blocks, 8 vocabulary items, 8 exercises covering all four exercise types, and 2 grammar points. A2–C1 are present as ordered empty levels for later passes.
- `content/media/audio/` contains 18 French MP3s (352,512 bytes total) generated with `edge_tts` 7.3.1, `fr-FR-DeniseNeural`, rate `-10%`; `manifest.json` records per-file hashes and provenance metadata.
- Content validation evidence: `python tools/validate_content.py` from the project root exited 0 with `RESULT: PASS — zero missing media`; 5 levels, 1 unit, 1 lesson, 8 blocks, 8 vocabulary, 8 exercises, 18 audio references, 28 unique IDs, 0 duplicates, 0 invalid audio paths.
- Core service evidence: `& 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build src\FrenchLearningApp.Core\FrenchLearningApp.Core.csproj -v:minimal -nologo` exited 0 with **Build succeeded. 0 Warning(s) 0 Error(s)**. Integration review then corrected the validator for bidirectional translation, required French lecture transcripts, and non-empty `.mp3` checks; the independent rebuild again exited 0 with 0 warnings/errors. Runtime validation against the real pack remains part of the WPF smoke gate.
- Portable-release scaffolding added at `packaging/publish-portable.ps1` and documented in `docs/PORTABLE_RELEASE.md`; PowerShell parse check exited 0. The package itself has not yet been built or smoke-tested.
- Course scope and authoring rules added at `docs/CEFR_SCOPE.md` and `docs/CONTENT_AUTHORING.md`. The Python validator was generalized for incremental A1–C1 authoring: `python tools/validate_content.py` exited 0 with the intact A1 pack and zero missing media; `python tools/validate_content.py --full-course` correctly exited 1 with exactly four errors for the intentionally empty A2, B1, B2, and C1 levels. Full-solution integration, real audio-rate behavior, persistence, backup/restore, offline launch, and UI inspection remain pending.

### 2026-11-27 — WPF integration review and audio blocker

- The WPF lane delivered all eight ViewModels/routes, navigation, local dialogs, settings/backup/reset flows, and a durable `--smoke` diagnostic. Its reported full solution build exited 0 with 0 warnings/errors, and `--smoke` exited 0 against isolated databases; independent integration reruns are still required.
- The real-MP3 `--audio-rate-check` exited 1 with `MediaFailed: Windows Media Player version 10 or later is required`; this host lacks a working WPF MediaPlayer decoder path. Audio is therefore not accepted as complete.
- Integration inspection found and sent back three concrete fixes: pending playback must wait for media-loaded events (replay/auto-advance currently call `Play` too early), final practice completion was not persisted, and settings should not rely on init-only record-property binding.
- Official Media Foundation research confirmed a native offline `IMFMediaEngine` backend is viable on Windows 10/11. The same wiring specialist is replacing the audio backend, extending the existing smoke diagnostic for retry/completion, and adding an isolated data-directory override. No Core/content/visual scope was changed by this follow-up.

### 2026-11-28 — Pass 1 integrated build and runtime evidence

- Independent Release build: `& 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo` exited 0 with **Build succeeded. 0 Warning(s) 0 Error(s)**.
- Independent content validation: `python tools/validate_content.py` exited 0 with 5 levels, 1 unit/lesson, 8 blocks, 8 vocabulary items, 8 exercises, 18 audio files (352,512 bytes), and zero missing/invalid media. `--full-course` still exits 1 only for the intentionally empty A2/B1/B2/C1 levels.
- Authoritative smoke invocation (PowerShell `Start-Process -Wait -PassThru`, because direct WinExe invocation does not expose a reliable `$LASTEXITCODE` here): `Start-Process -FilePath '.\src\FrenchLearningApp\bin\Release\net8.0-windows\FrenchLearningApp.exe' -ArgumentList '--smoke' -Wait -PassThru` returned exit 0 with `FRENCH_LEARNING_DATA_DIR` isolated. The diagnostic log passed content, scheduler, due queue, reopen persistence, all four answer normalizers, first-attempt success, retry-not-first-attempt, final completion, skipped-retry completion, checksummed restore/safety copy, version rejection, restored item progress, reset, and overall PASS.
- Real audio-rate invocation: `Start-Process -FilePath '.\src\FrenchLearningApp\bin\Release\net8.0-windows\FrenchLearningApp.exe' -ArgumentList '--audio-rate-check','content\media\audio\a1-u1-l1-block-01.mp3' -Wait -PassThru` returned exit 0. Media opened, duration was 00:04.056, measured rates were 0.75 and 1.27 at 0.75x/1.25x settings, with no `MediaFailed`. Audible pitch remains unmeasured.
- Static audit over source-only C#/XAML found `NETWORK_MATCHES=0`; anti-streak pattern matches were only two privacy-copy statements saying no account/sign-in/internet is needed. All 20 content files in the Release output matched source SHA-256 hashes with zero missing/mismatched files.
- **Resolved blocker:** the blank route was caused by XAML-only controls whose generated `InitializeComponent` had never run, followed by derived-value bindings that defaulted to TwoWay against getter-only properties. Route initialization now calls the generated initializer; every derived/read-only `Run` and progress binding is explicitly one-way. `AppServices` is disposable and normal window close exits 0.

### 2026-11-28 — Pass 1 full workflow and portable release verified

- Independent settled Release build: `& 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo` exited 0 with **Build succeeded. 0 Warning(s) 0 Error(s)** in 1.84s.
- Independent content validation: `python tools/validate_content.py` exited 0 with A1's 1 unit/lesson, 8 blocks, 8 vocabulary items, 8 exercises, 2 grammar points, 18 audio files (352,512 bytes), 28 unique IDs, and zero missing/invalid media.
- Actual WPF UI Automation passed the complete source-executable workflow: Path → keyboard-open Lecture → play/pause/replay/stop/next/save vocabulary → wrong-then-retry Q1 → all eight exercises across all four types → Review Again → Vocabulary → Progress → Search → Settings → clean close exit 0 → restart persistence. A keyboard-only practice pass also reached Q2. Diagnostic exception matches were 0.
- Portable self-contained `win-x64` publish exited 0 using `dotnet publish src\FrenchLearningApp\FrenchLearningApp.csproj --configuration Release --runtime win-x64 --self-contained true --output release\FrenchLearningApp-portable -p:PublishSingleFile=false -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false --nologo`. The package is `release/FrenchLearningApp-portable/` with zip `release/FrenchLearningApp-portable.zip` (71,411,071 bytes).
- Packaged smoke diagnostic exited 0 with empty stderr and passed content/scheduler/due/persistence, all four normalizers, first-attempt and retry scheduling, final and skipped-retry completion, checksummed backup/restore with retained safety copy, exact content-version rejection, restored item progress, and reset. Packaged audio-rate check exited 0: MediaOpened true, duration 00:04.056, measured 0.75x/1.27x at 0.75x/1.25x, no `MediaFailed`. All 20 packaged content files matched source SHA-256 (`MISSING=0 HASH_MISMATCH=0`).
- The packaged executable passed the same full UI workflow, keyboard-only practice pass, clean close, restart persistence, and zero diagnostic exceptions. Temporary UIA scripts and isolated learner data were kept outside the repository.
- Source-only static audit found `NETWORK_API_MATCHES=0` and `REMOTE_XAML_MATCHES=0`; anti-streak matches were only benign copy stating no account/sign-in/internet is required. Persisted learner timestamps remain UTC. OS-level network adapter disabling was not performed, so offline evidence is static plus bundled packaged-runtime execution rather than a physically disconnected session.
- Pass 1 oracle gate verdict: **approved with changes**, no architectural blocker. Acceptance required the Settings English/IPA toggles to actually hide supported English/IPA text in Lecture and Vocabulary. Bounded follow-up lanes also made Word Order tokens interactive, repaired the active-route status binding, removed scaffold residue, and added rejection of normalized multiple-choice option collisions.
- The follow-up Release build again exited 0 with 0 warnings/errors; smoke, audio-rate, and content validation all exited 0. The expanded WPF UIA workflow passed display-toggle visibility, active-route status mirroring, interactive token assembly/clear, all eight exercises, review, progress, search, settings, clean close, restart persistence, and keyboard-only practice with `DIAGNOSTIC_EXCEPTION_MATCHES=0`.
- Pass 1 oracle gate attempt 2 returned **Approved. No remaining blocker.** Known later-pass limits: only A1 is populated; audible pitch/pause/resume/seek/end are not fully evidenced; notes/bookmarks/placement/dictation/shadowing remain unimplemented; OS networking was not physically disabled; the packaging wrapper was blocked by a host command-policy false positive though direct publish passes.

### 2026-11-28 — Pass 2 started: A2 unit spine

- Pass 2 authors and verifies one complete original unit for each remaining CEFR level, one level at a time. A2 `Everyday routines / A day in Lyon` is in progress with lecture/audio, vocabulary, grammar, listening, reading, speaking/self-assessment, writing, production practice, and review links.
- A1 IDs and media must remain byte-stable. Each level will run the existing content/media validator; final Pass 2 acceptance requires `python tools/validate_content.py --full-course` to exit 0 with all five levels populated and zero missing media.

### 2026-11-28 — A2 spine verified

- Original unit `a2-u1` / lesson `a2-u1-l1` (`A day in Lyon`) adds 2 grammar points, 8 lecture blocks, 8 vocabulary items, and 8 exercises across all four exercise types and all five A2+ skills. Lecture prompts cover listening, schedule reading, shadowing/self-assessment, writing/self-check, pronunciation, and review. A2 adds 19 French MP3s; the pack now contains 37 MP3s / 816,192 bytes.
- Independent A1 preservation check against the verified Pass-1 portable pack: `A1_JSON_IDENTICAL=true`, all 18 A1 MP3 SHA-256 hashes match, zero mismatches. Manifest SHA-256 is `2f6057716ee7c51b08e3f2d5b2ea429880129a5a662733c023efa64e5e07fe2f`.
- Independent `python tools/validate_content.py` exited 0 with 5 levels, 2 units/lessons, 16 blocks/vocabulary/exercises, 4 grammar points, 56 unique IDs, 37 audio references, and zero missing/invalid media. `python tools/validate_content.py --full-course` exited 1 with exactly the three expected empty-level errors for B1, B2, and C1.
- A2's initial missing Recognition tag was repaired (`a2-u1-l1-ex-mc-02`); the validator now enforces all five exercise skills for A2–C1. A1 is explicitly grandfathered because its listening work is lecture-based and its verified bytes remain unchanged.
- Independent settled Release build: `& 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo` exited 0 with **Build succeeded. 0 Warning(s) 0 Error(s)**.
- Isolated `--smoke` exited 0 with empty stderr and passed content/scheduler/persistence, all four normalizers, first attempt/retry/final completion, checksummed restore/safety copy, content-version rejection, restored item progress, and reset. Installed content version is `bcac2a544ae088ded39a4045f08d1fb5268a269154323bf8039cb6a1425c91c1`.
- Real A2 audio check on `a2-u1-l1-block-01.mp3` exited 0 with empty stderr: MediaOpened true, duration 00:04.032, measured 0.75x and 1.27x at 0.75/1.25 settings, no MediaFailed.
- Live WPF UIA passed A2 Path rendering, Lecture opening/play/stop, Practice first prompt with four options, and clean close exit 0. The temporary inline probe's accented-text selector initially failed due PowerShell encoding; the ASCII-safe rerun passed and exposed the four expected option names.
- B1–C1 remain empty. Next increment is one verified B1 unit; A1 and A2 content/media must remain byte-stable.

### 2026-11-28 — B1 spine verified

- Original unit `b1-u1` / lesson `b1-u1-l1` (`A weekend to remember`) adds 2 grammar points (passé composé with avoir/être and agreement; futur proche), 8 lecture blocks, 8 vocabulary items, and 8 exercises across all four types and all five B1+ skills. The lecture explicitly covers listening before reading, narrative reading, shadowing/self-assessment, past-versus-future dialogue, writing/self-check, pronunciation, and review. B1 adds 19 French MP3s; the pack now contains 56 MP3s / 1,393,632 bytes.
- A1 and A2 preservation was checked against `C:\Users\melodi\AppData\Local\Temp\opencode\fla-pass2-a2-baseline`: both Level JSON objects are identical; all 37 prior MP3 hashes and all 37 prior manifest entries match with zero differences. Curriculum SHA-256 is `328B48E02B7D65EDD6F356A0AEAF3EC72EE20A2C41436F5693FACA3062CD5769`; manifest SHA-256 is `8F0B66E47848AB74A2F6117A42005201F6985C6162603b863d36130b8d41ea0d`.
- Independent `python tools/validate_content.py` exited 0 with 5 levels, 3 units/lessons, 6 grammar points, 24 blocks/vocabulary/exercises, 56 audio references, 84 unique IDs, and zero missing/duplicate/invalid media. `python tools/validate_content.py --full-course` exited 1 with exactly two errors for the still-empty B2 and C1 levels.
- The B1 quality follow-up removed an over-specific acceptable translation answer that introduced Léa although the English prompt did not, and corrected the A1/A2/B1 provenance heading/hash. No IDs or MP3 bytes changed.
- Independent settled Release build: `& 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo` exited 0 with **Build succeeded. 0 Warning(s) 0 Error(s)**.
- Isolated `--smoke` exited 0 with empty stderr and passed content/scheduler/persistence, all four normalizers, first attempt/retry/final completion, checksummed restore/safety copy, content-version rejection, restored item progress, and reset. Installed content version is `8dae989e8a1407d4543d96af4cc3f6f5af388899bb9f45e8656d58de7fa7b44f`.
- Real B1 audio check on `b1-u1-l1-block-01.mp3` exited 0 with empty stderr: MediaOpened true, duration 00:05.304, measured 0.75x and 1.27x at 0.75/1.25 settings, no MediaFailed.
- Live WPF UIA passed B1 Path rendering, Lecture opening/play/stop, Practice prompt with all four expected options, correct-answer feedback, clean close exit 0, and `B1_DIAGNOSTIC_EXCEPTION_MATCHES=0`. The B1 content is original and level-appropriate; no native-speaker/IPA review or learner testing has been performed, and audible pitch remains unmeasured.
- B2 and C1 remain empty. Next increments are one verified B2 unit and then one verified C1 unit; A1/A2/B1 content/media must remain byte-stable.

### 2026-11-28 — B2 spine verified

- Original unit `b2-u1` / lesson `b2-u1-l1` (*Should city centres be car-free?*) adds 2 grammar points (hypotheses/contrasts/concessions and passive/formal register), 8 lecture blocks, 8 vocabulary items, and 8 exercises across all four types and all five B2+ skills. The lecture explicitly covers listen-before-reading, longer reading, formal/informal register, shadowing/self-assessment, balanced writing/self-check, connected speech/pronunciation, and review. B2 adds 19 French MP3s / 827,856 bytes; the pack now contains 75 MP3s / 2,221,488 bytes.
- Independent preservation check against `C:\Users\melodi\AppData\Local\Temp\opencode\fla-pass3-b1-baseline`: A1/A2/B1 Level JSON objects are identical, all 56 baseline MP3 hashes match, and all 56 legacy manifest entries match with zero differences. Curriculum SHA-256 is `B2D405483722F2280718002EBFB7ED2E6D6F7197640973D17E80A14955197239`; manifest SHA-256 is `5DE9A5115484595B156507A5EE38944CB47E24714915174BAD5D58C9F5B7A57D`.
- Independent `python tools/validate_content.py` exited 0 with 5 levels, 4 units/lessons, 8 grammar points, 32 blocks/vocabulary/exercises, 75 audio references, 112 unique IDs, and zero duplicate/missing/invalid media. `python tools/validate_content.py --full-course` exited 1 with exactly one error for the still-empty C1 level.
- Independent settled Release build: `& 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo` exited 0 with **Build succeeded. 0 Warning(s) 0 Error(s)**.
- Fresh-binary isolated `--smoke` exited 0 with empty stderr and passed content/scheduler/persistence, all four normalizers, first attempt/retry/final completion, checksummed restore/safety copy, content-version rejection, restored item progress, and reset. Installed content version is `66d47b2b331520333a96500b7f21e3ed7b88ac0a4518568111840ed9e9f7591d`. An initial diagnostic command accidentally referenced the older `win-x64` publish folder; that stale-binary result was discarded and the fresh `bin\Release\net8.0-windows` executable passed.
- Real B2 audio check on `b2-u1-l1-block-01.mp3` exited 0 with empty stderr: MediaOpened true, duration 00:09.888, measured 0.75x and 1.27x at 0.75/1.25 settings, no MediaFailed.
- Live WPF UIA passed B2 Path rendering, Lecture opening/play/stop, Practice prompt with all four expected options, correct-answer feedback, clean close exit 0, and `B2_DIAGNOSTIC_EXCEPTION_MATCHES=0`. B2 content is original and level-appropriate; no native-speaker/IPA review or learner testing has been performed, and audible pitch remains unmeasured.
- C1 remains empty. Next increment is one verified C1 unit; A1/A2/B1/B2 content/media must remain byte-stable.

### 2026-11-28 — C1 spine verified; Pass 2 content complete

- Original unit `c1-u1` / lesson `c1-u1-l1` (*The future of work: flexibility or control?*) adds 2 grammar points (nominalisation/complex subordination; reported speech/stance/hedging), 8 lecture blocks, 8 vocabulary items, and 8 exercises across all four types and all five C1 skills. It covers implicit-attitude listening, stance analysis, register contrast, shadowing/self-assessment, persuasive writing/self-check, connected speech, and review. C1 adds 19 French MP3s; the complete A1–C1 spine now contains 94 MP3s / 3,108,672 bytes.
- Independent preservation check against `C:\Users\melodi\AppData\Local\Temp\opencode\fla-pass4-b2-baseline`: A1/A2/B1/B2 Level JSON objects, all 75 prior MP3 hashes, all 75 legacy manifest entries, and top-level curriculum fields are unchanged. Curriculum SHA-256 is `73DAAA81D4B7272650DA350986F8B556C8D01D57990EFE61D040BD2E17814A39`; manifest SHA-256 is `C6FED08F44B780851AB5F280669735C10B102BCE2DDCDFCCEAAF38554809794D`.
- Independent `python tools/validate_content.py` and `python tools/validate_content.py --full-course` both exited 0: 5 levels, 5 units/lessons, 10 grammar points, 40 blocks/vocabulary/exercises, 94 audio references, 140 unique IDs, and zero missing/duplicate/invalid media.
- Independent Release build exited 0 with 0 warnings/errors; isolated `--smoke` exited 0 with empty stderr and passed persistence, review, backup/restore, content-version rejection, and reset. Installed content version is `4c5e145fde22d216b9a0d006eb5cfc9d75632582b5a6f4ce5130224cb225a974`.
- The C1 audio-rate check exposed a real replay race: `Replay()` called `Play()` before asynchronous seek-to-zero completed, and the diagnostic could measure from the previous position. The WPF audio owner fixed seek-completion playback and the measurement baseline; C1 and representative A1–B2 audio checks now pass, as recorded below.
- Replay is now correct: it pauses, requests position zero, and defers playback until `MF_MEDIA_ENGINE_EVENT_SEEKED`; stale seek events are rejected with a sequence/position guard. The rate diagnostic waits for reset and uses a bounded 600 ms sample window to avoid end-of-stream jumps.
- Independent settled Release build exited 0 with **Build succeeded. 0 Warning(s) 0 Error(s)** (0.57s). Fresh isolated `--smoke` exited 0 with 1312-byte stdout and zero stderr; all content/scheduler/persistence, four normalizers, first-attempt/retry/final/skipped-retry completion, checksummed restore + safety copy, content-version rejection, restored item progress, and reset checks passed.
- Seven independent real-audio runs exited 0 with zero stderr: A1, A2, B1, B2, and C1 three times. C1 duration is 00:07.584; repeated second-rate samples logged `replay reset: prior=0.645s, after=0.000s` and measured 0.75x/1.25x with no `MediaFailed`.
- Live C1 WPF UIA passed Path, Lecture open/play/stop, Practice first prompt with all four expected options (`Guarded support`, `Open opposition`, `Complete enthusiasm`, `Indifference`), correct-answer feedback, clean close exit 0, and `C1_DIAGNOSTIC_EXCEPTION_MATCHES=0`.
- Pass 2 content acceptance is complete: both `python tools/validate_content.py` and `python tools/validate_content.py --full-course` exit 0 with 5 levels, 5 units/lessons, 10 grammar points, 40 blocks/vocabulary/exercises, 94 audio files (3,108,672 bytes), 140 unique IDs, and zero missing/duplicate/invalid media. A1–B2 byte preservation is proven against the B2 baseline. The remaining limits are content review/learner testing and audible pitch; the portable release still needs rebuilding after final depth/release work.

### 2026-11-28 — Pass 2 oracle approved

- The independent Pass 2 oracle gate returned **Approved. No Pass-2 blocker found.** It re-derived structure, IDs, media references, normalized answer uniqueness, byte preservation, replay seek sequencing, and offline/anti-streak invariants from the current files.
- The gate's two documentation nits were closed: provenance/coverage now include the C1 rate/live-UI evidence, and the audio generator description says A1–C1 rather than A1.
- Later-pass issues remain ranked: rebuild the stale A1 portable package; human content/pronunciation/listening review; Edge TTS redistribution terms; additional unit breadth and depth tasks; notes/bookmarks/placement/mastery/window-size UI; explicit service registration; and a user-facing note that old content-version backups are intentionally rejected.

### 2026-11-28 — Pass 3 personal organization and mastery verified

- Pass 3 added learner-owned notes/bookmarks with jump-back, phrase lookup with save/open/play, skill/level mastery and weakest-item ordering, confirmed single-item reset, notes Markdown export, full progress CSV export, and persisted window size/position. No schema, table, backup-format, content, or audio changes were required; installed content version remains `4c5e145fde22d216b9a0d006eb5cfc9d75632582b5a6f4ce5130224cb225a974`.
- Core safety was verified in source and runtime: note/bookmark pair idempotency is enforced inside SQLite transactions; `GetAllItemProgress` orders skill/confidence/item; `ResetItemProgress` only updates an existing row to fresh state without inserting a review event; backups still cover notes/bookmarks/items.
- Independent Release build: `& 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo` exited 0 with **Build succeeded. 0 Warning(s) 0 Error(s)** (1.08s after the reset-status integration fix).
- Isolated `Start-Process -Wait -PassThru` `--smoke` exited 0 with zero stderr and passed all existing content/scheduler/persistence/backup/version/reset checks plus note edit/reuse/delete, bookmark idempotency/delete, all-item ordering, strict item reset, and organization-data reset. Safety-copy backup restore still passed.
- Actual WPF UIA passed Path → Lecture note create/edit → bookmark toggle/jump → Markdown export → Search phrase detail/save/play/status/open → one A1 exercise → Progress all five skill rows and level mastery → full CSV export → confirmed item reset → mastery-ordered Review → Settings resize to 1000×720 → clean close exit 0 → restart with same size → Path/Lecture note+bookmark persistence → saved-vocabulary persistence → export-content checks. Final result: `PASS3_UI_WORKFLOW_PASS`, `PASS3_DIAGNOSTIC_EXCEPTION_MATCHES=0`.
- A real UI defect found during verification was repaired: the reset success message was immediately overwritten by the mastery reload. `ProgressViewModel` now preserves that confirmation through the reload. A stale-save window-layout hazard was also corrected so a user resize after restore/reset is persisted and closing saves before store disposal.
- Export files were inspected outside the repo: Markdown contains the revised note; CSV contains every tracked item including `a1-u1-l1-ex-mc-01`. SQLite inspection after restart confirmed one revised note, one bookmark, and one saved vocabulary item. The temporary UIA probe and its isolated data are not product test harnesses.
- Pass 3 remains pending its independent oracle gate. Later passes still cover placement, dictation/reading/writing/dialogue depth, shadowing/local recording, accessibility refinements, corruption recovery/delete-all, explicit service registration, and rebuilding/reverifying the full A1–C1 portable package.

### 2026-11-28 — Pass 3 oracle approved

- Pass 3's first oracle gate found one close-time settings overwrite defect: `MainWindow` rebuilt settings from its startup/restore snapshot, so changing playback rate, English/IPA visibility, or theme and then closing could restore stale values.
- The close handler now reads current settings from the store and replaces only `WindowWidth`/`WindowHeight` from normal or restored bounds. The snapshot is used only for restore/reset suppression, and the save completes synchronously before store disposal.
- Independent Release build exited 0 with 0 warnings/errors; isolated smoke exited 0 with 1604-byte stdout and zero stderr. Targeted WPF UIA toggled **Show English explanations** OFF, saved, closed, reopened, and verified it remained OFF with zero diagnostic exceptions.
- Pass 3 oracle re-review attempt 2 returned **approved; no remaining Pass-3 blockers.** Pass 3 is closed. Pass 4 now covers placement and deeper practice: dictation, reading comprehension, self-assessed writing, and dialogue completion.

### 2026-11-28 — Pass 4 verified

- Added an optional, session-only placement route using five stable `*-ex-fb-01` samples. It stays hidden from the eight-item navigation rail, writes no learner state, recommends C1 when all samples are correct, treats skipped samples as unproven, and gives no suggestion when all are skipped. It is explicitly a short grammar/structure sample, not certification or a full four-skill diagnosis.
- Added Dictation, ReadingComprehension, Writing, and DialogueCompletion additively to the exercise model and appended four exercises to every A1–C1 lesson. The pack now has 5 levels/units/lessons, 40 blocks, 40 vocabulary items, 60 exercises, 10 grammar points, 99 audio references (3,226,608 bytes), and 160 unique IDs. All 94 legacy MP3s and manifest entries, all 130 legacy lesson-owned records, and top-level curriculum versions are unchanged; only 20 exercises and five dictation MP3s were added. Curriculum SHA-256 is `CEF3FFE7B6A269ABBD1B66CF9DAC96E7502C9C442CE9D45D3A0DA33C65111567`; manifest SHA-256 is `AD93DA7BEEB4C5BA75C773F24C12FBCB460678A23E63D22B2F83EF04FAC37E62`.
- Independent `python tools/validate_content.py` and `python tools/validate_content.py --full-course` both exited 0 with all eight exercise types present and zero duplicate, missing, or invalid media. The baseline comparison found 140 legacy/160 current total IDs, 20 additions, zero missing/changed legacy records, 94/94 audio hashes matching, and 94/94 legacy manifest entries matching.
- Independent settled Release build `& 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo` exited 0 with **0 warnings and 0 errors**. Isolated `Start-Process -Wait -PassThru --smoke` exited 0 with 1517-byte stdout and zero stderr. It passed all eight normalizer types, first-attempt/retry/final-completion semantics, Writing event-only neutral model/checklist with no ItemProgress/review state, checksummed restore/safety copy, clear old-content rejection, reset/control checks, and all Pass-3 organization/mastery checks.
- All five new dictation MP3s passed real Release `--audio-rate-check` with MediaOpened, no MediaFailed, and measured 0.75x/1.25x. Durations: A1 00:03.168, A2 00:03.576, B1 00:03.960, B2 00:04.752, C1 00:04.200. Audible pitch remains unmeasured.
- Live WPF UIA passed all placement paths (all-correct → C1 lecture; all-skipped → no suggestion), A1 dictation with hidden transcript/replay/typed answer, reading-comprehension option, neutral Writing model/checklist with no Retry or false “Correct”, dialogue-completion option, subsequent skill mastery, and clean close. Result: `PASS4_UI_WORKFLOW_PASS`. No new test project, mock, cloud/AI service, or automatic speech scoring was added.
- Remaining limits: no native-speaker/IPA review or learner testing; content changes intentionally reject older backups with a clear message; the portable package still contains the verified Pass-1 A1 artifact and must be rebuilt after release-depth work.

### 2026-11-28 — Pass 4 oracle approved

- Pass 4 gate attempt 1 returned **approved; no concrete blocker found.**
- Oracle verified additive exercise/checklist models and unchanged schema/backup versions, transaction-safe event-only Writing, option-based Reading and Dialogue handling, neutral writing feedback, hidden session-only placement with stable non-audio samples and unproven skips, content/media hashes and validator rules, explicit old-backup wording, smoke coverage, and the absence of network/AI/speech-scoring changes.
- Pass 4 is closed. Pass 5 will add structured speaking/shadowing with local recording and self-assessment, accessibility refinements, recovery/delete-all, and a full portable rebuild. Later issues remain human audio/content review, audible-pitch and physical-offline limitations, explicit dependency registration, and broader content depth.

### 2026-11-29 — Pass 5 started

- Pass 5 design was reviewed and approved with conditions: native offline `waveIn` recording; a hidden Speaking route launched from Lecture; optional schema-version-1 speaking tasks with event-only self-assessment; append-only accessibility settings; confirmed-corruption quarantine with a visible notice; and non-silent recordings deletion.
- The verified Pass-4 pack was preserved outside the repo at `C:\Users\melodi\AppData\Local\Temp\opencode\fla-pass5-pass4-baseline`: curriculum SHA-256 `CEF3FFE7B6A269ABBD1B66CF9DAC96E7502C9C442CE9D45D3A0DA33C65111567`, manifest SHA-256 `AD93DA7BEEB4C5BA75C773F24C12FBCB460678A23E63D22B2F83EF04FAC37E62`, all 99 MP3s, and all 160 existing IDs. Pass 5 content must preserve those records and media.
- Four disjoint lanes are active: Core contracts/recovery; original speaking content and Python validation; XAML for Speaking/accessibility controls; WPF recording/playback, accessibility application, startup recovery, deletion, and smoke coverage. No schema, backup-format, or content-version bump is planned, and recordings remain outside both content and JSON backups.
- Verification evidence will be appended after reconciliation: Release build, both content validators, isolated smoke, real recording/playback checks, accessibility/recovery UIA, the Pass-5 oracle gate, and a rebuilt full A1–C1 portable package.

### 2026-11-29 — Pass 5 verified

- Structured speaking is implemented as 20 original schema-1 `Lesson.Speaking` tasks (four per CEFR level) with event-only self-assessment and no automatic speech scoring. The pack now has 180 stable IDs, 20 speaking tasks, 60 exercises, 40 lecture blocks, 40 vocabulary items, 10 grammar points, and 99 MP3s (3,226,608 bytes). Curriculum SHA-256 is `EBC7FACEFBF66CE759E3C758623208131A45C966C18E42A5CAC5C77814A16F79`; manifest SHA-256 remains `AD93DA7BEEB4C5BA75C773F24C12FBCB460678A23E63D22B2F83EF04FAC37E62`.
- Preservation against the Pass-4 baseline passed: 160 legacy IDs remain, all 150 legacy leaf records are unchanged, only five unit and five lesson containers gained `speaking` arrays, and all 99 legacy MP3 hashes and manifest entries match. Top-level version fields are unchanged.
- SQLite database migration 2 additively persists PlaybackVolume, TextScale, TranscriptMode, and ReduceMotion while backup envelope/snapshot/content versions remain 1. Local reads clamp and fall back safely; snapshots and restore round-trip all ten settings fields.
- Native `winmm` recording captures 16 kHz/16-bit mono PCM with pinned buffers, checked MMRESULT, 60-second/5 MB caps, a strict data-directory JSON index, RIFF/WAVE/duration validation, and retained `.deleted-<UTC>` deletion. Recordings are deliberately excluded from content hashes and JSON backups; docs/UI state this explicitly. Playback uses an index-validated `OpenRecording` allowlist without widening content `Resolve`.
- Accessibility evidence passed: public clamped playback volume, live and restart-persistent volume/text-scale/transcript/reduced-motion settings, real Lecture reflow at TextScale 1.25 after all font consumers were moved to DynamicResource tokens, and transcript-mode persistence. The host ignores the Win32 client-area-animation flag even on a direct set/query test; the app has no animations and persists the preference, so this remains an explicit OS limitation rather than an app defect.
- Reliability evidence passed: `PRAGMA quick_check` quarantines only confirmed corruption, clears pools, moves `-wal`/`-shm` first with rollback, moves the main DB last, retains `.corrupt-<UTC>` files, and shows a non-blocking StartupNotice while opening a fresh Path. Transient lock/I/O/permission errors do not trigger quarantine.
- Independent settled Release build `& 'C:\Users\melodi\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo` exited 0 with 0 warnings/errors. Both Python content validators exited 0; generator rerun reported 0 generated/0 regenerated/99 skipped.
- Isolated Release `--smoke` exited 0 with 1922-byte stdout and zero stderr. It passed content/scheduler/reopen persistence, all eight exercise types, first-attempt/retry/final completion, event-only Writing and Speaking, checksummed backup restore with retained safety copy, old-pack rejection, Pass-3 organization/mastery/reset checks, settings round-trip/range validation, recording index/path/size guards with unchanged ContentVersion, confirmed-corruption quarantine, and reset with retained recordings.
- Full real-WPF UIA passed `PASS5_UI_WORKFLOW_PASS`: real microphone capture/index/list refresh/replay/checklist/self-assessment/second capture/retained delete; accessibility save/reflow/restart; Delete Notes; Reset safety backup and retained recordings; deliberate DB corruption banner and fresh Path; clean closes; zero diagnostic exceptions. Representative A1–C1 block-01 MP3 rate checks all exited 0 at 0.75/1.25 with correct replay reset. Real WAV replay passed; separate WAV rate checks were rejected only because retained clips were 1.024 s and 1.536 s, below that diagnostic's 2-second guard.
- Final source-only static audit passed 67 files: network API matches 0, remote XAML matches 0, secret-pattern matches 0, anti-streak mechanics 0, hardcoded numeric font consumers 0. The sole anti-streak text match is benign copy saying review is not ordered by streak or rank. Persisted learner timestamps remain UTC.
- Remaining limits: no human native-speaker/IPA/learner review; audible pitch and manual listening remain unmeasured; physical networking was not disabled; `waveIn` is a legacy but locally supported Windows API; recordings are not in JSON backups; the host's animation flag limitation above; explicit DI and broader content depth remain later work; old backups remain intentionally rejected; the workspace is non-Git. The full A1–C1 portable package has been rebuilt and reverified; see the final release evidence below.

### 2026-11-29 — Pass 5 oracle approved; release rebuild started

- Pass-5 oracle attempt 2 returned **approved; no remaining concrete blocker**. The only gate defect was saved playback volume not being applied before audio-only routes.
- `App.OnStartup` now applies `_services.Audio.Volume = startupSettings.PlaybackVolume` immediately after loading settings and before any route ViewModel runs; existing playback reapplies volume after media-engine creation.
- Independent Release build remained exit 0 with 0 warnings/errors, isolated smoke remained exit 0 with 1922-byte stdout and zero stderr, and targeted UIA `STARTUP_VOLUME_UI_PASS` saved volume 0.55, restarted directly into Vocabulary before any Lecture/Settings reload, invoked `Play this word`, observed queued playback, and verified 0.55 persisted with zero diagnostic exceptions. Audible output level remains unmeasured.
- Pass 5 is complete and oracle-approved. The verified release artifacts are `release/FrenchLearningApp-portable/` and `release/FrenchLearningApp-portable.zip`.

### 2026-11-29 — Full A1–C1 portable release verified

- Published the settled WPF app as a self-contained Windows x64 package to `release/.portable-final`, then replaced the stale Pass-1 `release/FrenchLearningApp-portable` folder and zip with the verified full package. No installation, administrator rights, signing, account, or internet connection is required at runtime.
- Final folder: 571 files, 173,644,064 bytes. Final zip: 73,910,454 bytes. Executable SHA-256: `41FBD9D929C7E8BE10256BD1E4FEDA751346D0F7BA61162C024FFEAD091536F1`. Zip SHA-256: `0FC7528B44279C7260E1BCAD33F92A9B630CAF2232E284E506B94492D0242520`.
- Packaged content audit: 101/101 source content files copied, zero missing files and zero hash mismatches. Curriculum SHA-256 remains `EBC7FACEFBF66CE759E3C758623208131A45C966C18E42A5CAC5C77814A16F79`; manifest SHA-256 remains `AD93DA7BEEB4C5BA75C773F24C12FBCB460678A23E63D22B2F83EF04FAC37E62`.
- Packaged `--smoke` exited 0 with 1,922-byte stdout and zero stderr, covering content, persistence, all eight exercise types, Writing event-only behavior, review/completion, checksummed backup restore and retained safety copy, old-pack rejection, reset, organization/mastery, settings round-trip, speaking event validity, recording guards, and confirmed-corruption quarantine.
- Packaged A1–C1 block-01 audio-rate checks all exited 0. Packaged real-WPF UIA printed `PORTABLE_UI_PASS`: Path → Lecture play/pause → Practice with 12 questions and the first MC rendered → clean close, with zero diagnostic exceptions.
- Offline capability is evidenced by the 67-file static audit's zero executable network/remote-XAML APIs, bundled .NET runtime/content/media, and successful packaged execution. Physical network disconnection was not performed in this environment and remains a verification limitation rather than a claimed test result.
- The release is complete for the approved one-spine-per-level scope. Remaining later improvements are human native-speaker/IPA/learner review, audible pitch/output-level measurement, recording backup inclusion, waveIn replacement if Windows deprecates it, explicit dependency registration, and broader curriculum depth.

### 2026-11-29 — Pass 6A independent-review hardening approved

- Pass 6A is complete and oracle-approved with no remaining concrete blocker. The native recording Start/teardown guard now prevents a new capture while an old teardown or callback is pending, disables recording during deferred cleanup, restores availability only after safe close, and clamps callback completion at zero.
- Review answers stay hidden until reveal; Full/Current-segment transcript mode works and persists; dark-safe controls/shell, human UIA names, a wrapped polite status region, named route focus, and note/recording deletion confirmations are implemented.
- Core/WPF hardening covers bounded review repetitions, finite/clamped settings, startup content validation, CSV formula neutralization, dispatcher-safe route prefixes, authoritative learner-data paths, preserved bootstrap errors, explicit command requery, startup volume, and concise recovery notices.
- Settled evidence: Release build exit 0 with 0 warnings/errors; isolated smoke exit 0 with 2293-byte stdout and zero stderr; full targeted UIA passed Review reveal, transcript modes, Dark/Current-segment settings, accessible names/status, delete confirmations, recording exit save, named route focus, restart persistence, and zero diagnostic exceptions; startup checks passed malformed-content exit 3 and corrupt-database quarantine/fresh Path; real-microphone stress completed 10 Start/Stop cycles plus close-while-recording with 11 valid WAV/index entries and no native failure statuses.
- Remaining limitations are documented: forced driver-timeout paths are source-proven rather than fault-injected; audible pitch/manual listening and human content review remain unmeasured; LiveSetting was not exposed to the UIA probe; unrelated desktop focus theft can affect global focus checks; recordings remain excluded from JSON backups.
- Pass 6B will address the remaining UX/accessibility findings, Pass 6C will handle cleanup and P3 security hardening, and the portable package will be rebuilt/reverified after both are accepted.

### 2026-11-29 — Pass 6B verified and oracle-approved

- Pass 6B added a Continue learning/resume card; readable, linked progress events; placement Previous/back, reviewed answers, and result-only-on-completion; Search examples/recents/clear/count/distinct zero state; dirty/busy Settings with app version and app-local ReduceMotion; disabled no-lesson Lecture/Practice controls; neutral 12-question completion; human Speaking kind labels and recording task titles; Review VisibleAnswer/helper copy; useful empty-state actions; and Enter scoped to text-entry controls.
- Integration repairs verified in source: SpeakingView selects `SelectedTaskRow`; Settings Save requires `!IsBusy && IsDirty`; Practice uses a separate neutral completion panel instead of its no-question empty state; Placement `RefreshPreviousState` notifies `CanGoBack` and requeries Previous after Submit/Skip/Previous/Complete.
- Independent settled Release build exited 0 with 0 warnings/errors. Isolated smoke exited 0 with 2646-byte stdout and zero stderr, covering all prior Pass 3/4/5/6A checks plus no-lesson practice, neutral final practice, placement empty/Previous/completion, Search examples/recents/clear, and readable progress rows. Static hardcoded-font consumer audit returned 0.
- Full real-WPF UIA printed `PASS6B_UI_WORKFLOW_PASS` with all 20 markers in 43.1 seconds: resume and empty-state gating; placement Previous restore and hidden-then-shown result; Search returned one lesson and five phrase matches with example/recent/clear, distinct zero state, Search Enter, and non-hijacked navigation Enter; dirty Save cycle; neutral 12-question completion; readable practice-review event and open-lesson action; Speaking labels `Shadowing`, `Speak freely`, `Sound pair`, `Rhythm and stress` plus recording task title; clean close and zero diagnostic exceptions.
- Pass-6B oracle gate returned **approved; no concrete blocker**. Later cleanup items are Practice Enter-to-advance behavior, the unused persisted ReduceMotion flag while the app has no animations, duplicate completion headings, raw Progress event detail tokens, and unused Settings mirrors. Pass 6C now owns cleanup/P3 security hardening before the final portable rebuild.

### 2026-11-29 — Pass 6C cleanup/P3 security approved

- Pass 6C is complete and oracle-approved with no concrete blocker. Core now preserves the exact content-hash framing while streaming with size caps and rejecting reparse points before reads; learner-data overrides must be absolute local non-UNC paths; AtomicFile and canonical backup JSON are shared without changing backup bytes; backup mismatch wording is neutral.
- WPF now uses explicit CoreServices composition instead of reflection bootstrap, derives recordings from the composed database root, performs path/recovery inside the startup failure boundary, writes safe redacted data-root diagnostics, and preserves replay seek-token ordering while centralizing deferred audio resets. Practice Enter submits and then advances; human progress-event wording and dead-code cleanup are in place.
- Packaging/config hardening is source-verified: dependency lock files, UnsafeBinaryFormatterSerialization=false, Python bytecode ignores, BOM-free package SHA256SUMS.txt and zip sidecars, and recording backup-exclusion/retained-deletion notices.
- Settled evidence: Release build exit 0 with 0 warnings/errors; both content validators exit 0; isolated smoke exit 0 with 2762-byte stdout and zero stderr; independent full content hash `f7261c815a436d1fd31e49d7bf5d6f99cca4ad303287702ae63d19d21dc5dead`; startup guards rejected oversized content, root/descendant junctions, and invalid relative data overrides with exit 3; static audit found zero network/remote-XAML/secrets/hardcoded-font/pass-label issues; full UIA passed native Enter submit/advance, neutral completion, human progress events, and zero diagnostic exceptions; representative A1–C1 audio-rate checks all exited 0.
- Deployment note: the portable content root and its ancestors must not be junction/symlink/reparse paths, and `FRENCH_LEARNING_DATA_DIR` must be an absolute local non-UNC path. These guards intentionally fail closed with a clear startup message. ReduceMotion remains a persisted, disclosed no-op because the app has no animations.
- The final post-6C portable folder/zip replaces the Pass-5 artifact and has been rebuilt and verified with packaged smoke, audio, content-hash, checksum, and full WPF UIA evidence recorded below.

### 2026-11-29 — Final post-6C portable release verified

- Ran `& '.\packaging\publish-portable.ps1' -DotnetPath 'C:\Users\melodi\hobby\.dotnet\dotnet.exe'` from the project root; exit 0 in 17.703 seconds. The script performed self-contained win-x64 restore/build/publish, bundled the complete content, and wrote the BOM-free learner-data notice, package SHA256SUMS.txt, zip, and zip checksum sidecar.
- Final artifacts: `release/FrenchLearningApp-portable/` contains 572 files and 173,754,614 bytes; `release/FrenchLearningApp-portable.zip` is 73,953,488 bytes. Executable SHA-256 is `41FBD9D929C7E8BE10256BD1E4FEDA751346D0F7BA61162C024FFEAD091536F1`; zip SHA-256 is `84B969E7CC8DA65867D01E9A4957FAE79790F9977E6716677792DA5B1BC46A14`; curriculum SHA-256 remains `EBC7FACEFBF66CE759E3C758623208131A45C966C18E42A5CAC5C77814A16F79`; audio-manifest SHA-256 remains `AD93DA7BEEB4C5BA75C773F24C12FBCB460678A23E63D22B2F83EF04FAC37E62`.
- Artifact audit passed: all 101 source content files are present in the package with zero missing files and zero SHA-256 mismatches; package `SHA256SUMS.txt` has 571 lines with zero bad entries; the zip sidecar matches; packaged runtime configuration has UnsafeBinaryFormatterSerialization=false.
- Packaged `--smoke` exited 0 with 2762-byte stdout and zero stderr. It passed content version `f7261c815a43`, bounded scheduler, reopen persistence, all eight normalizers, Pass-6B no-lesson/neutral completion, first-attempt/retry/Writing/final completion, checksummed restore with safety copy, neutral different-pack rejection, reset/control, Pass-3 organization, Pass-5 settings/speaking/recording/corruption, Pass-6A CSV/reveal/transcript, Pass-6B placement/search/progress, invalid override rejection, and diagnostic redaction.
- Packaged A1/A2/B1/B2/C1 block-01 audio-rate checks all exited 0 with 496-byte stdout and zero stderr. C1 opened at 00:07.584, reset 0.645→0, measured 0.75x/1.25x, and had no MediaFailed.
- Packaged real-WPF UIA exited 0 in 44.316 seconds and printed `PASS6B_UI_WORKFLOW_PASS`. It passed resume/empty states, placement Previous/review, Search example/recent/clear/zero state, dirty Settings, native Practice Enter submit/advance, neutral 12-question completion, readable progress events/open-lesson, Speaking labels/task title, clean close, restart persistence, and zero diagnostic exceptions.
- `LEARNER-DATA.txt` is BOM-free and states that recordings are excluded from JSON backups and deleted from Speaking into retained `.deleted-<UTC>` folders.
- Physical network disconnection was not performed. Offline capability is supported by zero executable network APIs, zero remote-XAML references, bundled runtime/content/media, and successful packaged smoke/UIA execution.
- The approved one-original-unit-spine-per-CEFR-level release and all independent-review hardening passes are complete. Remaining later improvements are human native-speaker/IPA/learner review, audible pitch/output-level measurement, recording backup inclusion, waveIn replacement if Windows deprecates it, and broader curriculum depth.

### 2026-11-29 — Scroll, icon, and dark title-bar polish verified

- Nested mouse-wheel scrolling now lets the innermost ScrollViewer scroll normally and forwards one system-derived notch to the nearest scrollable ancestor only at a vertical boundary. Popup/ComboBox ancestry is excluded so dropdowns and bounded independent lists keep their own behavior.
- Added an original open-book/bookmark app icon in the existing teal/cream/terracotta palette. `assets/app-icon.svg`, a 1024×1024 PNG, and a seven-entry 16/24/32/48/64/128/256 RGBA ICO are generated by `tools/generate_app_icon.py`; the ICO is embedded as the EXE application icon and WPF window/taskbar resource.
- Dark theme now applies a black Windows 11 caption with light caption text, with immersive-dark fallback; Light/System restore default caption colors. The setting is reapplied when the window handle is created.
- Source verification: Release build exit 0 with 0 warnings/errors; isolated smoke exit 0 with 2762-byte stdout and zero stderr. Real WPF UIA printed `WHEEL_ICON_TITLEBAR_UI_PASS`: Path route content moved 525 px and Lecture content moved 199 px after the inner transcript list reached its bottom; window/taskbar icon handles were nonzero; `ExtractIconEx` returned two EXE icons; dark caption pixels were `(0,0,0)` at three sample points.
- The shell-level skip-to-content control is now visually hidden until it receives keyboard focus. It remains Tab/screen-reader accessible, appears on focus, and moves focus to the first named control in the current route. Source and packaged probes printed `SKIP_LINK_UI_PASS`, measured 507 changed pixels on focus, reached the Path resume action, closed cleanly with exit 0, and found zero diagnostic exceptions.
- Final portable rebuild: `& '.\packaging\publish-portable.ps1' -DotnetPath 'C:\Users\melodi\hobby\.dotnet\dotnet.exe'` exited 0 in 19.078 seconds. Folder: 572 files/173,841,654 bytes. Zip: 74,038,826 bytes. Executable SHA-256 `34AC6E54A44AB3C05602A3700A46264CD8CDB46F615F1ADCBC506D351D358FA0`; zip SHA-256 `9D46FB59FFCAE3597C79851FADFB9C7BB17E244A4B32729604E1378FDD437680`; curriculum and manifest hashes are unchanged.
- Packaged audit: 101/101 content files with zero missing/extra/hash mismatches; 571-line `SHA256SUMS.txt` with zero bad entries; matching zip sidecar; 573 zip entries with zero bad names; UnsafeBinaryFormatterSerialization=false. Packaged smoke exited 0 with 2762-byte stdout/zero stderr; all five A1–C1 audio checks exited 0; targeted packaged wheel/icon/title-bar and skip-link UIA passed; full packaged Pass-6B/6C UIA exited 0 in 52.401 seconds with `PASS6B_UI_WORKFLOW_PASS` and zero diagnostic exceptions.
- Limitations: DWM caption attributes are set-only on this Windows build, so rendered pixels are authoritative; the Windows 10 fallback was not runnable here; wheel-notch distance is approximate; physical network disconnect and human audio review remain unperformed.

### 2026-11-30 — Expansive CEFR lecture expansion approved

- The user approved the hybrid spiral modular-course design: level → unit → lesson → section → block, a schema-2 modular content pack, a richer Lecture workspace, checkpoint reuse of Practice, unit-aware Path, and one complete six-lesson A1 template unit before later A1–C1 authoring.
- Approved design: `docs/superpowers/specs/2026-11-30-expansive-cefr-lecture-system-design.md`. Implementation plan: `docs/superpowers/plans/2026-11-30-expansive-cefr-lecture-system-plan.md`.
- Hard invariants: preserve all 180 existing content IDs and 99 MP3s; keep learner DB migration 2 and backup schema 1; hard-cut to content schema 2/app 1.1.0; old backups remain intentionally rejected by the content-version gate.
- Expansion Pass 1 will prove modular loading, section-aware Lecture/PATH, and checkpoint subset/return behavior. Pass 2 will author the full A1 unit and block templates. Pass 3 will harden, document, gate, and rebuild the portable package.
- No application source has changed for this expansion yet. The next step is an oracle review of the Pass-1 plan before four disjoint implementation lanes are dispatched.

### 2026-11-30 — Expansion Pass 1 verified

- Schema-2 modular loading is implemented: the curriculum manifest points to five unit JSON files; 21 sections and 43 flattened blocks load through the computed `Lesson.Lecture` view. Content schema is 2/app 1.1.0; learner DB migration 2 and backup schema 1 remain unchanged.
- A1 now has five sections and 11 blocks. Block-09 is a new spoken GuidedPractice recording; block-10 is a non-spoken Checkpoint linking all 12 A1 exercises in lesson order; block-11 is a non-spoken Recap. Non-spoken blocks stop previous audio and gate playback controls.
- Checkpoint practice writes item progress/events only, preserves lesson completion status, and returns to Recap without completing/reopening the lesson. Full practice still completes normally. Notes/bookmarks on section blocks survive backup/restore.
- Content: 100 audio references/3,256,272 bytes, 204 unique IDs, zero missing media. All 180 legacy IDs, legacy leaf content, first eight A1 blocks, and all 99 legacy MP3/manifest entries are unchanged; one new MP3 was added. Curriculum SHA-256 `AAC6284F21434D2B931C520FC35ACA7CDE97F3CE84C8AB30A68AE72AFDC00B63`; audio manifest SHA-256 `E8D79E2EA1852FC160811058E7F8D96989C3BCCC3FAE72A51D901DF0874FED16`.
- Verification: default and full-course Python validators exit 0; generator rerun generated 0/skipped 100; settled Release build exit 0 with 0 warnings/errors; isolated smoke exit 0 with 3185-byte stdout/zero stderr and six Expansion Pass-1 PASS lines. Block-09 audio-rate check exit 0 (00:04.944; 0.75x/1.25x; replay reset; no MediaFailed).
- Live WPF UIA `EXP1_UI_WORKFLOW_PASS` passed all 18 markers in 139.8 seconds: unit-aware Path, nested lesson commands, section navigation, block-09 playback, non-spoken audio gating, checkpoint context/answer/return, no checkpoint lesson completion, full practice, notes/bookmarks restart persistence, clean close, and zero diagnostic exceptions.
- The existing portable package predates this expansion and must be rebuilt only after the full A1 template and final hardening. Pass-1 oracle gate is next; Pass 2 will expand A1 to six complete lessons.

### 2026-11-30 — Expansion Pass 1 approved; Pass 2 started

- Pass-1 oracle gate approved with no blockers after independently checking schema/version/hash compatibility, modular loading, computed flattening, section/audio validation, checkpoint subset/item-only writes, status-preserving return, full-practice completion, backup semantics, and XAML bindings.
- Pass 2 design review approved the six-lesson A1 budget and template with mandatory conditions: update A1 canDo identically in manifest/unit; narrow the Python five-skill grandfather to `a1-u1-l1` only; keep new lessons at four sections; Shadowing must exactly copy a same-lesson spoken block; minimal-pair/rhythm remain text-only; L6 deliberately covers all eight exercise types.
- Pass 2 appends `a1-u1-l2` through `a1-u1-l6`, adding 157 IDs and 61 unique MP3s while preserving all 204 current IDs and 100 current MP3/manifest entries. New lessons use the fixed Orientation/Presentation/Communication/Consolidation template, seven exercises each (L6 eight), and cumulative review.
- In parallel, Lecture polish will surface lesson objectives/estimated minutes, show section completion, advance from the final spoken block to a following non-spoken checkpoint instead of replaying audio, and keep Completed status monotonic during exploration.
- Baseline: `C:\Users\melodi\AppData\Local\Temp\opencode\fla-expansion-pass2-baseline-20261130`; curriculum `AAC6284F…00B63`, audio manifest `E8D79E2E…4FED16`, 100 MP3s. Final verification will require both validators, generator idempotency, baseline preservation, Release build, smoke, representative new audio, and live UIA before the Pass-2 gate.

### 2026-11-30 — Expansion Pass 2 verified

- A1 is now a six-lesson template unit. `a1-u1-l1` remains byte-identical; L2–L6 add names, questions/tu-vous, numbers/age, introducing others, and an integrated conversation lab. New lessons use four sections/eight blocks, seven exercises each (L6 eight), seven vocabulary items (L6 eight), two grammar points, and two speaking tasks. Every new lesson independently covers all five skills; L6 covers all eight exercise types.
- Content totals: 5 levels/5 units/10 lessons, 41 sections, 83 blocks, 76 vocabulary, 20 grammar, 96 exercises, 30 speaking, 361 unique IDs, 161 audio references/4,281,840 bytes, zero duplicate/missing/invalid media. Curriculum SHA-256 `DFF597D17683E6435CA2BFD1F51896796DD5FE6129A44A8CE66769646703A620`; A1 unit SHA-256 `75913DB99E95AA6AFB6B521A8162976FAF3C9ED4918C0690FEE0E075A126A7AE`; audio manifest SHA-256 `6F3A90E9A436785F44681301DD7578F61525DEA8554DFA9CBD9683CCF04124ED`.
- Preservation: all 204 baseline IDs remain with zero legacy leaf differences; L1 and A2–C1 unit files are byte-identical; all 100 legacy MP3 hashes and manifest entries are unchanged. Only identical A1 canDo updates, five appended lessons (157 IDs), and 61 new MP3/manifest entries were added.
- Lecture polish is implemented and verified: lesson objectives/estimated minutes, Current/Completed section states, Next from final spoken block into following non-spoken Checkpoint/Recap, and monotonic Completed status during exploration.
- Verification: generator exit 0 (0 generated/0 regenerated/161 skipped); default and full-course validators exit 0; settled Release build exit 0 with 0 warnings/errors; real-content isolated smoke exit 0 with 3381-byte stdout/zero stderr and all prior + Expansion Pass-1/2 checks; five new L2–L6 audio-rate checks exit 0; static audit of 71 source files found zero network APIs, remote XAML, secret patterns, or hardcoded fonts (the only streak text explicitly negates streak ordering).
- Full live UIA `EXP2_UI_WORKFLOW_PASS` passed all 20 markers in 172.0 seconds: six-lesson Path, nested L2/L6 commands, L2 objectives/time, section states/navigation, block06→block07 audio gating, checkpoint return/no completion, full L2 practice/completion, Completed persistence after restart, L6 eight-question practice with neutral Writing and dictation replay, notes/bookmarks restart, skip-link focus, clean close, and zero diagnostic exceptions.
- Pass-2 oracle attempt 2 approved with no regressions after verifying B1/B2 source, corrected content/audio, hashes, validators, build/smoke/audio, and focused UIA. Pass 2 is closed.

### 2026-11-30 — Expansion Pass 2 approved; Pass 3 next

- Oracle confirmed full-practice Completed status remains monotonic, checkpoint item-only behavior is unchanged, L6 Reading text/audio use `Enchantée !`, L2 prerequisite is `a1-u1-l1`, and regenerated media/manifest hashes are consistent. Both validators, Release build, real-content smoke, corrected audio-rate, and `GATE_B1B2_PASS` remain green.
- Pass 3 will cache the validated modular curriculum, serialize checkpoint-position writes so missing rows are created and earlier queued writes cannot overwrite resume state, update final architecture/verification/release docs, and rebuild/reverify the portable package.
- Remaining non-blockers: A1 Listening practice is currently dictation-only; section completion is position-derived; human French/audio review and learner testing remain required; the current portable package predates the expansion.

### 2026-11-30 — Expansion Pass 3 started

- Oracle design review is conditionally approved. The cache, transactional status-preserving position write, and backup compatibility are sound; implementation must preserve one Lecture write queue across navigations and smoke must drain that queue before asserting final state.
- Core lane owns constructor-loaded curriculum caching and ILearnerStore.SaveLessonProgressPosition. WPF lane owns one lifetime Lecture progress queue and existing-smoke extensions. A temporary external UIA probe is being prepared for fresh checkpoint-return resume and Completed preservation.
- Current expanded pack: 5 levels/5 units/10 lessons (A1 six), 41 sections, 83 blocks, 76 vocabulary, 20 grammar, 96 exercises, 30 speaking tasks, 361 IDs, 161 MP3s/4,281,840 bytes. Curriculum SHA-256 `DFF597D17683E6435CA2BFD1F51896796DD5FE6129A44A8CE66769646703A620`; A1 unit SHA-256 `95DFD5D448C64933031C6742FF244DE11B62BD6FD35CFF90FD8837FD7E04F9DF`; audio manifest SHA-256 `C311C6F96C22EF1923133D8FB5F9792B7DF9196DA2FC0E80FC3FD421ECACE4FA`; smoke content-version prefix `a557905fd1cb`.
- No learner schema, backup format, content version, visible-route, offline/no-streak, or test-project changes are planned. Final evidence will include settled build/smoke, focused checkpoint/restart UIA, updated docs, oracle gate, and a rebuilt portable package.

### 2026-11-30 — Expansion Pass 3 verified

- Core now loads the schema-2 modular curriculum once and returns the same immutable snapshot from Load(); ContentVersion remains the startup-fixed fingerprint. SqliteLearnerStore.SaveLessonProgressPosition performs an atomic status-preserving position upsert and creates missing rows.
- LectureViewModel now serializes every position write through one lifetime queue that is never reset on navigation. Checkpoint return requests InProgress, ordinary final-block exploration requests Completed, and the store preserves an existing Completed status. Smoke drains the queue before final-state assertions.
- Settled Release build exit 0 with 0 warnings/errors. Isolated real-content --smoke exit 0 with 3520-byte stdout/zero stderr; it asserts cache reference identity and prefix a557905fd1cb, fresh checkpoint row creation, final-block Completed, back-to-back ordering, Completed preservation, and all prior checks.
- Focused external UIA exit 0 in 72.9 seconds with B3_UI_WORKFLOW_PASS: fresh checkpoint return advanced to Recap and resumed as InProgress after restart; full L2 practice produced Completed; later checkpoint return/restart preserved Completed and the Recap position; cross-route cache navigation, skip-link focus, clean close, and zero diagnostic exceptions passed.
- Current content hashes are unchanged: curriculum DFF597D1…03A620, A1 unit 95DFD5D4…F9DF, audio manifest C311C6F9…CE4FA. No learner schema/backup/content-version changes.
- Pass-3 oracle gate is next. After approval, update final release numbers and rebuild/reverify the post-expansion portable package.

### 2026-11-30 — Expansion Pass 3 approved

- Oracle attempt 1 approved with no blockers after verifying constructor-loaded cache identity/prefix behavior, transaction-bound status-preserving position upserts, the never-reset Lecture queue, queue-drain smoke assertions, current content hashes/counts, and supplied build/smoke/UIA evidence.
- Accepted stale-navigation policy: a superseded navigation may be discarded before enqueue so newer route state wins; once a position write is queued, generation checks affect only UI/error callbacks and never cancel or reorder it.
- Later non-blockers remain: unify PracticeViewModel lesson-progress writes through the atomic store method, optional defensive status/index validation and two-store concurrency evidence, A1 listening balance, position-derived section completion, human French/audio review, and learner testing.
- Next: rebuild the portable package from the expanded ten-lesson/161-MP3 source, run packaged content/checksum/smoke/audio/UIA verification, and refresh final release numbers and documentation.

### 2026-11-30 — Expanded portable release verified

- Rebuilt the final no-admin self-contained win-x64 package with `packaging/publish-portable.ps1`; command exit 0 in 18.908 seconds.
- Final folder: 639 files/175,054,538 bytes. Final zip: 74,965,619 bytes. EXE SHA-256 `34AC6E54A44AB3C05602A3700A46264CD8CDB46F615F1ADCBC506D351D358FA0`; zip SHA-256 `5A5285003609877A76918A26D37BB3C5A5BC9A5F175EF8713387E5646A9B8A41`.
- Package audit passed: 168/168 content files with zero missing/extra/hash mismatches; 638-line `SHA256SUMS.txt` with zero bad entries; matching zip sidecar; 640 safe zip entries; UnsafeBinaryFormatterSerialization=false; BOM-free learner-data notice. Curriculum SHA-256 `DFF597D17683E6435CA2BFD1F51896796DD5FE6129A44A8CE66769646703A620`; A1 unit SHA-256 `95DFD5D448C64933031C6742FF244DE11B62BD6FD35CFF90FD8837FD7E04F9DF`; audio manifest SHA-256 `C311C6F96C22EF1923133D8FB5F9792B7DF9196DA2FC0E80FC3FD421ECACE4FA`.
- Packaged `--smoke` exit 0 with 3520-byte stdout and zero stderr, including cache identity, serialized checkpoint-position writes, monotonic completion, backup/restore/version/reset, recording/recovery, and all prior checks.
- Ten packaged audio-rate checks (legacy A1–C1 block-01 plus new A1 L2–L6 samples) exited 0 with zero stderr; Media Foundation opened each file, replay reset to zero, 0.75x/1.25x timing passed, and no MediaFailed occurred.
- Packaged live WPF UIA passed: Expansion Pass 2 `EXP2_UI_WORKFLOW_PASS` in 170.962 seconds, Expansion Pass 3 `B3_UI_WORKFLOW_PASS` in 72.677 seconds, and `WHEEL_ICON_TITLEBAR_UI_PASS` in 5.692 seconds. These cover six-lesson A1 navigation/practice, checkpoint resume and Completed preservation, nested wheel bubbling, embedded EXE/window/taskbar icons, black dark caption, clean close, and zero diagnostic exceptions.
- The expanded release is complete for the approved scope. Remaining non-blockers are A1 listening balance, position-derived section completion, human French/audio review and learner testing, plus the previously documented platform/audio/recording limitations.

### 2026-11-30 — Other-level expansion started

- The user asked to continue with the other CEFR levels. Expansion Pass 4 will apply the verified A1 six-lesson template to A2, B1, B2, and C1, appending five new lessons to each unit while freezing every existing lesson, ID, section, block, exercise, speaking task, and MP3.
- Baseline preserved at `C:\Users\melodi\AppData\Local\Temp\opencode\fla-other-levels-baseline-20261130`: 161 MP3s; curriculum SHA-256 `DFF597D17683E6435CA2BFD1F51896796DD5FE6129A44A8CE66769646703A620`; audio manifest SHA-256 `C311C6F96C22EF1923133D8FB5F9792B7DF9196DA2FC0E80FC3FD421ECACE4FA`.
- Planned budget: five new lessons per level, four sections/eight blocks per new lesson, seven vocabulary items and seven exercises in L2–L5, eight in L6, two grammar points, two speaking tasks, and approximately 61 new original MP3s per level. Every new lesson must independently cover all five skills; each unit must cover all eight exercise types and all four speaking kinds.
- Content schema 2/app 1.1.0, learner DB migration 2, backup schema 1, visible routes, offline/no-streak invariants, and the existing A1 template stay unchanged. Content changes will intentionally reject older backups.
- Expansion Pass 4 design review approved-with-changes with no hard blocker. The required per-level progression map and explicit 12/13-MP3-per-lesson authoring rule are now in the implementation plan, shared authoring brief, and content authoring guide.
- Four disjoint content lanes are active: A2 `ses_dd403bbd4ffe76JBAeREZ2vvqM`, B1 `ses_dd403bbd2ffe3Eh3HtzI3O7C45`, B2 `ses_dd403bbceffeISzhg4XkeLBlBt`, and C1 `ses_dd403bbcdffe6i2ECBm6cEnoVc`. Each edits only its unit file; the integrator owns shared manifest/audio/docs and one generator pass.
- All four units are authored and quality-corrected. Structural validation reports 989 IDs/405 audio references with zero errors; baseline comparison preserves all 361 legacy IDs, 10 legacy lessons, 161 legacy MP3s, and 161 legacy manifest entries. The shared brief/authoring guide now enforce lesson-specific non-spoken text, writing-model length, text-only “notice” wording, and the corrected 12/13-MP3 budget.
- Audio generation completed: 244 new MP3s, 405 total / 12,241,728 bytes. Generator rerun reported 0 generated / 0 regenerated / 405 skipped with zero missing or unreferenced media. Default and full-course validators both exited 0 with 30 lessons, 989 unique IDs, and zero duplicate/missing/invalid media. Baseline audit preserved all 361 legacy IDs, 10 legacy lessons, 161 legacy MP3 hashes, and 161 legacy manifest entries.
- Settled Release build exited 0 with 0 warnings/errors. Isolated smoke exited 0 with 3520-byte stdout and zero stderr after updating its expected content-version prefix to `08b613877da9`; all prior and Expansion Pass 1–3 checks passed. Ten representative legacy/new audio-rate checks exited 0 with zero stderr.
- Full other-level WPF UIA exited 0 in 231.916 seconds with `P4_UI_WORKFLOW_PASS` and zero diagnostic exceptions: five unit cards, six lesson rows at A2/B1/B2/C1, each L2 objectives/four sections/audio/checkpoint return, each L6 eight-question first prompt, A2 L3 note/bookmark restart persistence, and new-vocabulary Search returning two lesson and two phrase matches. Every earlier probe failure was classified as automation mechanics; no application defect remained.
- Content provenance and curriculum coverage docs now record settled 30-lesson/989-ID/405-MP3 counts, hashes, baseline preservation, and quality corrections.

### 2026-11-30 — Expansion Pass 4 approved; final corrections started

- Oracle attempt 1 approved with no blocker. It independently rechecked all content hashes, validators, baseline preservation, 405-media integrity, template invariants, checkpoints, Shadowing model equality, content version, offline/no-streak scope, and CEFR progression.
- Ranked non-blockers are being folded into the pending rebuild: replace duplicated French scaffolding in two B2 English support fields, correct one A2 distance-grammar sentence, correct the C1 `dès lors que` gloss, and refresh the UI-contract header. French transcripts/audio remain unchanged, so no MP3 regeneration is expected; the content hash will still change and old backups remain intentionally rejected.
- After corrections: rerun generator/validators/build/smoke/audio as needed, refresh hashes/docs, rebuild the portable package, and run packaged audit/smoke/UIA before final closure.

### 2026-11-30 — Expansion Pass 4 corrections verified

- Corrected two B2 English-support fields that repeated French, one A2 distance-grammar explanation, and the C1 `dès lors que` gloss. French transcripts, answers, IDs, audio paths, and all 405 MP3s are unchanged; the generator reported 0 generated/0 regenerated/405 skipped.
- New unit hashes: A2 `B7D5E02DBC52C5B51B0DCF38D9301C3C3D4DA96F95F4B38E0F04B17918FDB7CC`; B2 `66CEF3292A482746756E652D97A0E339A0A7E589777B3610A9BD05A03AFA561D`; C1 `C9B1086363FBA58E1208BEDF6614EAE12D5A0C85C2C46F6CC9759878EEBD3656`. Curriculum, A1, B1, and manifest hashes are unchanged.
- Recomputed content version is `fbcd52b416903342f2686c06b297082a22242aa7eb8d68d97aee0bd0b6d42cd0` (prefix `fbcd52b41690`); SmokeDiagnostic now asserts that prefix.
- Independent default/full-course validators exited 0 with 30 lessons/989 IDs/405 MP3s and zero missing media. Release build exited 0 with 0 warnings/errors. Isolated smoke exited 0 with 3520-byte stdout/zero stderr and the new prefix. Baseline preservation remains 361 legacy IDs, 10 legacy lessons, and 161 legacy MP3/manifest entries unchanged.
- Content docs and verification plan now carry the corrected hashes/prefix.

### 2026-11-30 — Expanded 30-lesson portable release verified

- Expansion Pass 4 is complete and oracle-approved. Every CEFR level now has six original modular lessons: 5 levels/5 units/30 lessons, 121 sections, 243 blocks, 220 vocabulary items, 240 exercises, 60 grammar points, 70 speaking tasks, 989 unique IDs, and 405 MP3s/12,241,728 bytes with zero missing/duplicate/invalid media.
- Final content version is `fbcd52b416903342f2686c06b297082a22242aa7eb8d68d97aee0bd0b6d42cd0` (prefix `fbcd52b41690`). Curriculum SHA-256 `BEC2AD6A7332DFB026E4B43D64A31DDDDD267A26728F707FFE17D5029FD06681`; A1 unit `95DFD5D448C64933031C6742FF244DE11B62BD6FD35CFF90FD8837FD7E04F9DF`; A2 `B7D5E02DBC52C5B51B0DCF38D9301C3C3D4DA96F95F4B38E0F04B17918FDB7CC`; B1 `389733362AD414C423D6F5FFD2D1156F2D1A19989D8E1FC00147EFA71FA37693`; B2 `66CEF3292A482746756E652D97A0E339A0A7E589777B3610A9BD05A03AFA561D`; C1 `C9B1086363FBA58E1208BEDF6614EAE12D5A0C85C2C46F6CC9759878EEBD3656`; audio manifest `D791CE856F44D1225DAAC88D09428A57171026A2990FCF71D156B21116F8A551`.
- Packaging command `& '.\packaging\publish-portable.ps1' -DotnetPath 'C:\Users\melodi\hobby\.dotnet\dotnet.exe'` exited 0 in 24.324 seconds. Final folder: 883 files/183,484,435 bytes. Final zip: 81,939,728 bytes. EXE SHA-256 `34AC6E54A44AB3C05602A3700A46264CD8CDB46F615F1ADCBC506D351D358FA0`; zip SHA-256 `C3E147DD0313CB6E44D130AF002DCC3A9E300D4A366DAA6D66C61E5C6F99E5E2`.
- Package audit passed: 412/412 content files with zero missing/extra/hash mismatches; 882-line checksum manifest with zero bad entries; matching zip sidecar; 884 safe zip entries; UnsafeBinaryFormatterSerialization=false; BOM-free learner-data notice. Packaged smoke exited 0 with 3520-byte stdout and zero stderr.
- Ten packaged audio-rate checks exited 0 with zero stderr. Packaged all-level UIA exited 0 in 233.524 seconds with `P4_UI_WORKFLOW_PASS`: five unit cards, six lesson rows at A2/B1/B2/C1, each L2 objectives/four sections/audio/checkpoint return, each L6 eight-question prompt, note/bookmark restart, new-vocabulary Search, clean close, and zero diagnostic exceptions.
- All 361 pre-expansion IDs, 10 legacy lessons, and 161 legacy MP3/manifest entries remain unchanged. Changed content intentionally rejects older backups.
- Release scope is complete. Remaining non-blockers are human French/audio review and learner testing, A1 listening balance, position-derived section completion, physical network not disconnected, Windows 10 caption fallback/DWM getter verification, approximate wheel-notch distance, and prior documented recording/audio/platform limitations.

### 2026-11-30 — Mastery architecture approved; implementation plan drafted

- The user approved the can-do evidence design after primary-source CEFR and learning-science research. The design is recorded in `docs/superpowers/specs/2026-11-30-mastery-app-design.md`; the cited research is in `docs/research/2026-11-30-mastery-app-implementation-research.md`.
- The first mastery slice will add schema-3 unit can-do graphs, typed edges, an offline input library, cumulative checks, a writing revision loop, a solo task pack, and local diagnostics. Library, Tasks, and Diagnostics remain hidden routes so the visible eight-route shell is unchanged.
- Version plan: app/content pack 1.2.0 and content schema 3; learner DB migration 2 and backup schema/format 1 remain unchanged. All 989 existing IDs and 405 MP3s are frozen; new content is append-only and old backups remain intentionally rejected after the content-version change.
- Evidence is recomputed from retained ItemProgress, Events, Notes, and recording metadata. Statuses are local practice evidence, not CEFR certification. Interaction/online interaction and authentic dialogues remain excluded.
- Implementation plan: `docs/superpowers/plans/2026-11-30-mastery-app-plan.md`. It freezes model/service/UI contracts, the new A2 unit `a2-u2` vertical slice, four disjoint lane scopes, and build/validator/smoke/audio/UIA/package evidence requirements.
- No application source or content has changed for mastery implementation yet. Next: oracle-review the plan, then dispatch Core, content, WPF-logic, and XAML lanes.

### 2026-11-30 — Mastery implementation started

- Oracle plan review blocked dispatch on six concrete issues; the plan and design were amended and the oracle re-review approved dispatch. Integrator clarifications pinned delayed-evidence maturity/recency, legacy event attribution, cumulative first-attempt filtering, and legacy speaking history-only behavior.
- Four disjoint lanes are active: Core `ses_de18a4effffe9IoQJqT42y0Tn3`, content `ses_de18a4efcffepDaenTrHaFtvFE`, WPF logic `ses_dd8ebbbf6ffeSOOt51ZPtYle8i`, and XAML `ses_de18a4ef6fferNelbf9MSUEsiq`.
- Preservation baseline: `C:\Users\melodi\AppData\Local\Temp\opencode\fla-mastery-baseline-20261130` with 412 content files/405 MP3s; curriculum `BEC2AD6A…FD06681`, manifest `D791CE85…8A551`.
- Planned first slice: a2-u2 six lessons, 10 can-do descriptors, typed edges, eight input items, one cumulative check, one text task pack, one writing revision flow, three new MP3s, and hidden Library/Tasks/Diagnostics routes. No learner schema or backup-format change.
- Content and Core verification is recorded below. Full WPF integration, build/smoke/UIA, oracle gate, and portable rebuild remain pending.

### 2026-11-30 — Mastery content and Core verified

- a2-u2 is complete with six lessons, 10 can-do descriptors, 17 typed edges, five spiral links, eight input items (three narrated), one four-criterion task pack, one 11-item cumulative check, and a writing revision flow. It intentionally contains no Dialogue blocks or DialogueCompletion exercises; legacy units retain all eight exercise types.
- Current pack totals: 6 units, 36 lessons, 145 sections, 291 blocks, 263 vocabulary, 72 grammar, 283 exercises, 82 speaking tasks, 1,242 unique IDs, and 481 MP3s/13,816,224 bytes. Exercise types: MC41, FillBlank41, WordOrder41, Translation31, Dictation36, Reading36, Writing27, DialogueCompletion30. Speaking: Shadowing36, Prompt17, Pair11, Rhythm18.
- Curriculum SHA-256 `7684B9670456141B95FBA31C87BCB8F574CD3615AD1A1743D36A897D532C230E`; a2-u2 unit SHA-256 `9E2940899FE15DC49561B40BA58412A57E3AB62E963ABDDDEB889BA3E3C3A8B0`; audio manifest SHA-256 `FBF9580EDF4ED593F18396257219A2EEDEFA21350C9E0CFB66DED6D676A1F761`.
- Preservation audit passed: all 989 legacy IDs remain, all 30 legacy lessons and five legacy unit files are byte-identical, and all 405 legacy MP3 hashes and manifest entries are unchanged. New content adds 253 IDs and 76 MP3s.
- Independent generator exit 0 (0 generated/0 regenerated/481 skipped, zero missing or unreferenced media). Default and full-course Python validators exit 0 with zero duplicate/missing/invalid media. Five new a2-u2 audio-rate checks exit 0, including in-03 at 00:06.096 with replay reset and 0.75x/1.25x timing.
- Core Release build exit 0 with 0 warnings/errors. Schema/app versions are 3/1.2.0; learner DB migration 2 and backup format/schema 1 remain unchanged. Cumulative fallback uses only Practises/Evidences edges, study suggestions navigate with route-correct unit/lesson/null parameters, and backup validation accepts mastery event IDs.
- XAML Library detail binding was corrected and the isolated XAML harness remains green.

### 2026-11-30 — Mastery WPF integration and smoke verified

- WPF correctness repairs are complete: only full Lesson sessions can complete a lesson; Input/Cumulative sessions preserve each item's source lesson and can-do IDs; Back returns to the correct unit route; writing revisions use the serialized write queue and report failures; task recording commands re-query correctly; Diagnostics uses human status labels; Review writes canonical delayed-evidence JSON and resolves library lessons; parameterless cumulative/diagnostics actions infer the relevant unit.
- Settled Release build exit 0 with 0 warnings/errors. Independent isolated real-content `--smoke` exit 0 with 3864-byte stdout and zero stderr; content version prefix is `effe93ddab14`.
- Smoke passed all prior checks plus `PASS mastery: schema-3 load and local evidence evaluation`, library item-event/no-completion, cumulative event/no-completion, export/restore after all new event types, and due library-check prompt/options resolution.
- A final task-artefact guard now rejects blank Text task completion before any note/event write. Recording tasks still require a recording; no ItemProgress or mastery score is created.
- The temporary mastery UIA probe has verified six unit cards, eight visible rail entries, Library input/check/no-completion, Review options/reveal, cumulative completion/no-completion, Diagnostics evidence, writing revision, task recording/completion, and evidence restart. It exposed a real artefact-persistence defect: normal note pair deduplication could overwrite revision/task notes on the same lesson/block. Core SaveArtefactNote and WPF call sites/smoke are now complete; Release build is 0/0 and smoke exits 0 with 3937-byte stdout/zero stderr, including distinct artefact IDs/texts after reopen.

### 2026-11-30 — Mastery live UIA verified

- Full real-WPF mastery UIA exited 0 in 108.183 seconds with `MASTERY_UI_WORKFLOW_PASS` and zero diagnostic exceptions.
- Passed markers: six unit cards, exactly eight visible rail entries, eight Library inputs, Library check/no lesson completion, Review options and hidden-answer reveal (`Monday to Friday`), 11-item cumulative check/no lesson completion, Diagnostics evidence (`41` rows, NeedsRefresh not visible in this fresh profile), writing revisions at questions 7 and 8, Back-to-unit, task rubric, real microphone task recording, task completion, evidence restart (`41`), distinct revision-note persistence after restart, task note/event persistence after restart, and clean close.
- The final artefact fix preserves multiple revision/task notes on the same lesson/null block through SaveArtefactNote while ordinary SaveNote pair deduplication remains unchanged. Smoke independently proves distinct IDs/texts after reopen.
- Remaining before release closure: mastery oracle gate, final docs/status, portable rebuild, and packaged audit/smoke/audio/UIA.

### 2026-11-30 — Mastery oracle gate blocked; evidence fixes started

- Oracle attempt 1 confirmed all six named invariants: Input/Cumulative never complete lessons, Review delayed evidence uses canonical previousReviewedAt detail, backup accepts mastery IDs/events, artefact notes remain distinct, hidden routes preserve eight visible items, and offline/no-streak/version invariants hold.
- P1-1: Lesson-session writing revisions used the empty `_canDoIds` field, so a2-u2 L6 `ex-writ-02` could not credit `a2-u2-can-06`. WPF owner is deriving revision can-do IDs from the active Writing exercise and adding a real revision→evidence smoke assertion.
- P1-2: `input.completed` with no artefact could satisfy Production/Mediation descriptors. Core owner is restricting null-ref input completion to Reception; productive/mediation descriptors require a valid note/recording artefact. WPF smoke will assert receptive completion counts while productive completion does not.
- No content, schema, backup-format, or version changes are needed. After fixes: Release build, smoke, focused UIA/evidence recheck, oracle attempt 2, then portable rebuild.

### 2026-11-30 — P1 evidence fixes verified

- P1-1 fixed in `PracticeViewModel.SaveRevision` (line 727): Lesson-session revisions now derive can-do IDs from the active Writing exercise via `_catalog.CanDoIdsForItem`, so `a2-u2-l6-ex-writ-02` credits `a2-u2-can-06` through its Evidences edge. `ItemId` stays null for backup compatibility.
- P1-2 fixed in `MasteryEvidenceService.HasValidArtefact` (line 193): null-ref `input.completed` now counts only for `CanDoActivityMode.Reception`; Production/Mediation require a valid non-rooted note/recording artefact. Rooted/UNC rejection and all prior semantics unchanged.
- Release solution build exit 0 with 0 warnings/errors. Isolated `--smoke` exit 0 with 4088-byte stdout and zero stderr, including `PASS mastery: Writing revision attributes to can-do and increases artefacts` and `PASS mastery: receptive artefacts count, productive artefacts do not`.
- Full live UIA rerun and oracle attempt 2 are running; portable rebuild follows a clean gate.
- Confirmatory full live UIA rerun exited 0 in 108.453 seconds with `MASTERY_UI_WORKFLOW_PASS`: six units, eight-route rail, eight Library inputs, Library check/no-completion, Review options/reveal, 11-item cumulative/no-completion, Diagnostics evidence `41`, revisions Q7/Q8, Back-to-unit, task rubric/recording/completion, evidence/revision/task restart, and zero diagnostic exceptions.

### 2026-11-30 — Mastery oracle gate PASSED (attempt 2)

- Attempt 2 returned gate **PASS** with no P0–P2 findings. Confirmed: revision attribution reaches the Evidences-linked `a2-u2-can-06` (real `PracticeViewModel` smoke, not a vacuous check); mode gating cannot be bypassed by any other event path; first-attempt/delayed/cumulative/mature-row/NeedsRefresh semantics unchanged; schema 3, DB 2, backup 1/1, app 1.2.0 unchanged; no network or no-streak regression.
- Carried P3s: mediation input-completion artefacts are stricter than the plan wording (no writer emits them); unit collections added inside the lesson loop in backup validation; Input fallback context; static master catalog.
- Remaining: confirmatory full live UIA rerun, final docs/status, portable rebuild, packaged audit/smoke/audio/UIA.

### 2026-11-30 — Mastery portable package rebuilt

- `packaging/publish-portable.ps1` rebuilt the self-contained win-x64 package in 26.682 seconds (exit 0) after the gate; the explicit `-OutputPath`/`-DotnetPath` form is required because the script's `$PSScriptRoot` default is empty under `powershell.exe -File` on this host.
- Package audit `PACKAGE_AUDIT_PASS`: 489 content files copied with zero missing/extra/hash mismatches; 960 package files / 185,352,521 bytes; zip 83,345,861 bytes; 959 checksum lines, zero bad; zip sidecar valid; 961 zip entries with zero unsafe names; runtimeconfig unsafe-binary false; notice BOM-free.
- `CURRICULUM_SHA=7684B967...C230E`, `MANIFEST_SHA=FBF9580E...F761` match source. `EXE_SHA=34AC6E54...8FA0` is unchanged because `PublishSingleFile=false` ships an identical apphost; IL lives in `FrenchLearningApp.dll`. New `ZIP_SHA=560426C09FFDFDBFE1DBFAF7D70CC69A690B551374BEB7E4465E408144D342F2`.
- Packaged `--smoke` exit 0 with 4088-byte stdout and zero stderr, ending `PASS smoke: all checks passed in an isolated temporary directory.`
- Packaged mastery UIA exited 0 in 109.121 seconds with `MASTERY_UI_WORKFLOW_PASS` against the packaged EXE: six units, eight-route rail, eight Library inputs, Library check/no lesson completion, Review options/reveal, 11-item cumulative/no lesson completion, Diagnostics evidence `41`, revisions Q7/Q8, Back-to-unit, task rubric/13, real recording, task completion, evidence/revision/task restart, and zero diagnostic exceptions.
- Packaged audio: all six `--audio-rate-check` runs exit 0 with zero stderr (five level dictation files plus `a2-u2-in-03.mp3`).
- Final package: 960 files / 185,352,521 bytes, zip 83,345,861 bytes, `ZIP_SHA=560426C09FFDFDBFE1DBFAF7D70CC69A690B551374BEB7E4465E408144D342F2`. Mastery slice is release-closed; remaining items are the carried P3 known issues and human French/audio review + learner testing.

### 2026-11-30 — Carried P3 cleanup verified

- Backup semantic validation now collects library checks, task packs, and can-do descriptor IDs per unit, outside the lesson loop, so a unit without lessons can still restore its own event targets (`BackupService.cs:283-306`).
- Input sessions that resolve no library checks now attribute fallback lesson exercises to the lesson and `_catalog.CanDoIdsForItem(...)` instead of writing `input.check` with no context (`PracticeViewModel.cs:383-392`).
- `CurriculumIndex` now exposes a read-only `MasteryCatalog` configured through `ConfigureMasteryCatalog`; the first composition wins via `Interlocked.CompareExchange`, so later compositions cannot cross-wire item descriptions (`CurriculumIndex.cs:13-26`, `AppServices.cs:24`).
- Accepted difference: mediation input artefacts remain stricter than the original plan wording; no writer emits null-ref mediation completion, and the stricter rule preserves the P1-2 guarantee.
- Release solution build exit 0, 0 warnings/errors. Isolated source `--smoke` exit 0 with 4088-byte stdout and zero stderr. Source live UIA exit 0 in 109.238 seconds with `MASTERY_UI_WORKFLOW_PASS` and zero diagnostic exceptions.
- Portable package rebuilt in 25.954 seconds: 960 files / 185,353,545 bytes; zip 83,346,145 bytes; audit pass with 959 checksums and zero bad; 961 entries and zero unsafe names; packaged `--smoke` exit 0 with 4088-byte stdout and zero stderr; six packaged audio checks exit 0 with zero stderr. `EXE_SHA=34AC6E54A44AB3C05602A3700A46264CD8CDB46F615F1ADCBC506D351D358FA0`; new `ZIP_SHA=C2852788F0D9A0FF0C9A8EF996A928B7575E90436404D27B6EAAF3269F2BE95E`.
- Packaged mastery UIA passed `MASTERY_UI_WORKFLOW_PASS` in 108.757 seconds with zero diagnostic exceptions: six units, eight-route rail, library input/check/no-completion, review options/reveal, 11-item cumulative/no-completion, diagnostics evidence `41`, revisions Q7/Q8, task rubric/recording/completion, and evidence/revision/task restart.
- Final probe synchronization: review waits for the due list (12 s) and for the `input.check` event row before asserting; the earlier packaged miss was a probe race, not an app defect. The 108.757-second pass used this final probe against the packaged EXE.

### 2026-11-30 — Full CEFR curriculum approved

- User approved the 30-unit expansion: six units per level, 180 lessons, 16 cards per new lesson (2,304 new, 2,567 total), one extended graded reading per unit, full schema-3 mastery for every new unit, and full audio.
- Design: docs/superpowers/specs/2026-11-30-full-cefr-curriculum-design.md. Plan: docs/superpowers/plans/2026-11-30-full-cefr-curriculum.md.
- Existing six units, legacy IDs and 405 legacy MP3s stay untouched. App/content moves to 1.3.0; content schema 3, DB schema 2 and backup format 1/schema 1 stay unchanged.
- The Units route gains an All/A1–C1 filter defaulted to the resume lesson's level. Placement sampling stays unchanged because its five fixed samples still cover all levels.
- Execution: c1-u2 pilot, then Wave 1 (12 units) and Wave 2 (11 units), one writer per unit and independent language review. No authentic dialogues.
- Honest limit: 2,567 active cards is a broad core, not the full receptive lexicon of an educated C1 speaker; readings add exposure and native review remains recommended.

### 2026-11-30 — Pilot c1-u2 complete

- c1-u2 now has 6 lessons, 96 vocabulary cards, 12 grammar points, 49 exercises, 12 speaking items, 6 input-library items, 18 mastery edges, an 11-item cumulative check and 2 spiral links; its L2 reading is 625 words across three audio blocks.
- Structural and full-course validation pass: 7 units / 42 lessons / 349 blocks / 359 vocabulary / 332 exercises / 84 grammar / 94 speaking / 169 sections; 627 audio files / 19,787,904 bytes; 1,550 unique IDs; zero duplicate IDs, missing media or unreferenced audio.
- Audio repair regenerated the suspicious c1-u2-l5-block-06 file (35,136 bytes) and the changed block-07 (49,104 bytes).
- Release build exits 0 with 0 warnings/errors. Isolated smoke exits 0 with 4,088-byte stdout, zero stderr and the full prior mastery suite.
- c1-u2 SHA-256 is 73E34D74485BFA3F01DAEDE83E4D0D54827A4559A5BD21BAFE984E4A1B654B34. Curriculum SHA is 72613BF810215AFC6693A1DBD178DE54E44C604BE82928EAC3C0E8C889BBC7F4; audio manifest SHA is 3C51941FEBB29EB11DDA58AC22C4AD68491C3961F1A3593893AC82A87405F3B6.
- All six legacy unit files still match the released 1.2.0 package byte-for-byte, so the expansion has not altered the original course or its audio.
- The Units route level filter is implemented and live-UIA verified: All/A1/A2 filters, resume-level default and eight-route shell all pass.
- Remaining: Wave 1 (12 units), Wave 2 (11 units), expanded UIA, and portable rebuild/audit.

### 2026-12-01 - Full 30-unit curriculum content built

- 30 units / 180 lessons, six units per CEFR level; 1,780 blocks, 2,567 vocabulary cards, 1,377 exercises, 360 grammar points, 441 speaking items, 721 sections, 8,703 unique IDs, zero duplicates.
- Structural validation passed with tools/validate_content.py --no-media (exit 0). All 24 new units are registered under A1-C1; app/content version is 1.3.0 with content schema 3, DB migration 2 and backup schema 1 unchanged.
- The six legacy units, all legacy IDs and all legacy audio remain untouched.
- Release solution build exit 0, 0 warnings / 0 errors.
- Audio generation resumed after the shutdown interruption. The curriculum references 4,009 MP3s; the missing count is falling (269 to 257 at the last check), with c1-u5 and c1-u6 still completing. Full media validation, live UIA, portable rebuild and packaged checks follow.
### 2026-12-01 â€” 30-unit release verified and packaged

- Full content validation: 30 units / 180 lessons, six units per level; 721 sections, 1,780 blocks, 2,567 vocabulary cards, 1,377 exercises, 360 grammar points, 441 speaking items, 8,703 unique IDs and zero duplicates.
- Audio: 4,009 bundled MP3s / 81,671,040 bytes; zero missing, unreferenced, zero-byte or invalid media. The audio resume completed with exit 0 after the shutdown interruption.
- Release build exit 0 with 0 warnings / 0 errors. Isolated smoke exit 0 with 4,089-byte stdout and zero stderr, ending in `PASS smoke: all checks passed in an isolated temporary directory.`
- The 64 MiB content cap was raised to 128 MiB in `ContentService` for the larger voiced pack; no other behavior changed.
- Source 30-unit live UIA passed in 114.053 seconds with `MASTERY_UI_WORKFLOW_PASS`: All=30, A1=6, A2=6, eight rail entries, library check/no completion, review reveal, cumulative 11/no completion, diagnostics 41, revisions Q7/Q8, task recording/completion, restart persistence, and zero diagnostic exceptions.
- Portable rebuild exit 0 in 85.560 seconds. Package audit `PACKAGE_AUDIT_PASS`: 4,041/4,041 content files exact, 4,513 files / 258,090,693 bytes, zip 143,180,684 bytes, 4,512 checksums with zero bad, 4,514 zip entries with zero unsafe names, valid sidecar, safe runtime config and BOM-free notice.
- Packaged smoke exit 0 with 4,089-byte stdout and zero stderr. Packaged 30-unit UIA passed in 112.501 seconds with `MASTERY_UI_WORKFLOW_PASS`. Seven packaged audio-rate checks passed across A1, A2, B1, B2, C1 and the new c1-u5/c1-u6 reading assets.
- Hashes: EXE `34AC6E54A44AB3C05602A3700A46264CD8CDB46F615F1ADCBC506D351D358FA0`; zip `A939066260CCD649C0E739B24982B9B6395C1E0FF65D0A0DE644669F33CAA8B8`; curriculum `942945AEA25D8F94E9C29C040E9FD0034D94B547FC91DC57C07728F7F8FB4DDA`; manifest `9A9F9EF7941213EE98B4D518D90F4D2C33DCDEE0FCF0A0BFBDC49DC0DF2A0D89`.
- All six legacy unit files remain byte-identical to 1.2.0. App/content version is 1.3.0; content schema 3, DB migration 2 and backup format/schema 1 are unchanged.
- Honest limit: 2,567 cards are a broad C1-oriented core, not a complete C1 lexicon. Human French/audio review, learner testing and authentic dialogues remain future work.

