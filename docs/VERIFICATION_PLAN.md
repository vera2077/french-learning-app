# Verification plan — complete offline A1–C1 release

Status: COMPLETE - 30-unit/180-lesson curriculum fully authored, voiced and validated; Release build, isolated smoke, expanded 30-unit live UIA, and packaged audit/smoke/audio/UIA all pass.
Owner: orchestrator/integrator. Focused checks run during implementation; broad checks run only after all writers are reconciled.

## Claims and evidence path

| Claim | Minimum non-duplicative evidence | Current state |
| --- | --- | --- |
| Release compiles with shared Core/WPF contracts | Release solution build, exact exit status and warnings | Exit 0, 0 warnings/errors |
| A1–C1 course is structurally complete and media is resolved | Python default and `--full-course` validators; Core validation inside `--smoke` | 5 levels/30 units/180 lessons, 721 sections, 1,780 blocks, 2,567 vocabulary, 360 grammar, 1,377 exercises, 441 speaking tasks, 4,009 audio files/81,671,040 bytes, 8,703 IDs, zero missing/duplicate/invalid media; `RESULT: PASS — zero missing media` |
| Existing course content and audio remain stable | Compare against preserved baseline hashes | All six legacy unit files are byte-identical to the released 1.2.0 pack (a1-u1, a2-u1, a2-u2, b1-u1, b2-u1, c1-u1); the 989 legacy IDs, 30 legacy lessons, five legacy unit files and 405 legacy MP3/manifest entries are preserved; the 30-unit pack reaches 8,703 IDs and 4,009 MP3s by append-only addition |
| Learner state persists and backups are safe | Isolated `--smoke`, restart reopen, export/restore/checksum/version rejection/reset | Passed, including retained safety copy and old-pack rejection wording |
| All eight exercise types behave correctly | Smoke exercise branches plus real WPF UIA | First-attempt/retry/final completion passed; Writing records an event only and reveals a neutral model/checklist without review-state side effects |
| Placement is optional and never writes learner state | Placement UIA plus source inspection | All-correct recommends C1; skipped answers are unproven; all-skipped gives no suggestion; hidden route leaves eight visible navigation entries |
| Audio is present and rate timing works | Real Release executable against each new dictation MP3 | All five dictation checks, representative legacy A1–C1 block-01 checks, new A1 L2–L6 samples, and new A2/B1/B2/C1 L2 samples exit 0 at 0.75x/1.25x; no `MediaFailed`; real WAV replay passed in UIA. Separate WAV rate checks were rejected only because retained clips were 1.024 s and 1.536 s, below the diagnostic's 2-second guard. |
| Personal organization and mastery still work | Pass 3 smoke plus Pass 4 UIA | Notes/bookmarks, phrase playback/status, skill/level mastery, safe reset, exports, and window persistence remain green |
| Keyboard/main-flow and screen-reader-visible labels work | Built-in Windows UI Automation probes, including keyboard-only paths | Full Pass-5 UIA passed: real microphone capture/index/list refresh/replay/checklist/self-assessment/second capture/retained delete; accessibility save/reflow/restart; Delete Notes; Reset safety backup/retained recordings; corruption banner/fresh Path; clean closes and zero diagnostic exceptions. Existing Path/Lecture/Practice/Review/Vocabulary/Progress/Search/Settings/placement routes remain exposed. |
| Pass-6B UX/accessibility workflows remain usable | Release build, isolated smoke, static font audit, and full real-WPF UIA | Build 0 warnings/errors; smoke exit 0 with 2646-byte stdout and zero stderr; `PASS6B_UI_WORKFLOW_PASS` covered resume, no-lesson gating, placement Previous/review, Search example/recent/clear/zero state, dirty Save, neutral 12-question completion, linked progress events, Speaking labels/task title, scoped Enter, clean close, and zero diagnostic exceptions. |
| Pass-6C cleanup/P3 security hardening remains sound | Release build/restore, smoke, exact content hash, startup guards, static audit, runtimeconfig/lock-file/package audit, audio checks, and full UIA | Build 0/0; smoke exit 0 with 2762-byte stdout/zero stderr; full content hash `f7261c815a436d1fd31e49d7bf5d6f99cca4ad303287702ae63d19d21dc5dead`; `PASS6C_STARTUP_GUARDS_PASS` rejected oversize/root-junction/descendant-junction/relative-override cases; 51 C#/18 XAML audit found network/remote/secrets/font/pass-label issues zero; full UIA passed native Enter submit/advance, human progress wording, neutral completion, and zero exceptions; A1–C1 audio checks exit 0. |
| Expansion Pass 3 cache/position hardening | Release build, isolated smoke with queue drain, focused checkpoint/restart UIA | Build exit 0/0; smoke exit 0 with 3520-byte stdout/zero stderr; same-snapshot Load() and prefix `a557905fd1cb` asserted; fresh checkpoint row creation, final-block Completed, back-to-back ordering, and Completed preservation passed after draining `_writeQueue`; `B3_UI_WORKFLOW_PASS` exit 0 in 72.9 seconds with fresh resume, Completed preservation, restart persistence, cache navigation, skip-link focus, and zero diagnostic exceptions |
| Expansion Pass 4 all-level authoring/media | Generator, both validators, baseline/structural audit, Release build, isolated smoke, representative new-level audio | Generator 244 new/0 regenerated/161 skipped; rerun 0/0/405; validators exit 0 with 30 lessons/989 IDs/405 MP3s; 361 legacy IDs/10 lessons/161 MP3s and manifest entries preserved; build 0/0; smoke exit 0 with 3520-byte stdout/zero stderr; ten audio checks exit 0; full all-level UIA `P4_UI_WORKFLOW_PASS` passed in 231.916 seconds with zero diagnostic exceptions |
| Mastery schema and evidence are local and explainable | Core build, schema-3 validators, isolated smoke, source review | App/content 1.3.0/schema 3; DB migration 2 and backup format/schema 1 unchanged; evidence uses retained events/ItemProgress/Notes/recordings, passed-first delayed evidence, mature-row fallback, separate NeedsRefresh, and never writes learner state; oracle attempt 2 passed |
| Library and cumulative sessions do not complete lessons | Smoke plus live UIA | Smoke passed library-check item/event writes and cumulative item/event writes without LessonProgress completion; live UIA passed Library check/no-completion and 11-item cumulative/no-completion |
| Review supports library checks and delayed evidence | Smoke plus live UIA | Due library check resolves prompt/options; Review writes canonical JSON with previousReviewedAt/catalog can-do IDs and resolves library lesson IDs; live UIA passed options and hidden-answer reveal |
| Writing revision and solo tasks produce artefacts, not mastery scores | Smoke plus live UIA | Revision note+event is queued with error status; task completion links to a text note or recording and never writes ItemProgress; blank-text guard is source/smoke verified; live UIA passed revisions, task rubric/recording/completion, and restart persistence; oracle P1 evidence-attribution fixes passed attempt 2 |
| Hidden mastery routes preserve the eight-route shell | Source inspection plus live UIA | Library/Tasks/Diagnostics are registered with `showInNavigation:false`; live UIA asserted exactly eight visible rail entries |
| App is offline and non-competitive | Static source audit plus packaged runtime evidence | Current 71-file source audit: executable network APIs 0; two `MFSTARTUP_NOSOCKET` constants only; remote XAML 0; secret patterns 0; hardcoded font consumers 0; anti-streak mechanics 0. Only benign copy explains that review is not ordered by streak/rank. |
| Nested scrolling, app icon, and dark title bar work | Real WPF wheel/icon/caption probe plus packaged targeted UIA | `WHEEL_ICON_TITLEBAR_UI_PASS`: Path and Lecture wheel bubbling moved route content after inner lists reached their boundary; window/taskbar icon handles were nonzero; `ExtractIconEx` returned two EXE icons; dark caption pixels were `(0,0,0)`. Windows 10 fallback and DWM getters are not verifiable on this host. |
| Skip-to-content is accessible without permanent visual distraction | Source inspection plus packaged focus/action UIA | `SKIP_LINK_UI_PASS`: the control remains visually hidden until keyboard focus, changes 507 pixels when focused, moves focus to the Path resume action, closes with exit 0, and reports zero diagnostic exceptions. |
| Portable release is usable | Final self-contained package, content/checksum audit, packaged smoke/audio/full WPF UIA | 30-unit package: 4,041 content files copied exactly; 4,513 files/258,090,693 bytes; zip 143,180,684 bytes; 4,512 checksums/zero bad; sidecar valid; 4,514 zip entries/zero unsafe; `PACKAGE_AUDIT_PASS`; packaged smoke exit 0/4,089-byte stdout/zero stderr; exe SHA-256 `34AC6E54A44AB3C05602A3700A46264CD8CDB46F615F1ADCBC506D351D358FA0` (unchanged apphost); zip SHA-256 `A939066260CCD649C0E739B24982B9B6395C1E0FF65D0A0DE644669F33CAA8B8`; packaged 30-unit UIA exit 0 in 112.501s with `MASTERY_UI_WORKFLOW_PASS`; seven packaged audio checks exit 0. |

Expected content hashes after the 30-unit release:

- Curriculum SHA-256: `942945AEA25D8F94E9C29C040E9FD0034D94B547FC91DC57C07728F7F8FB4DDA`
- A2 unit `a2-u2` SHA-256: `9E2940899FE15DC49561B40BA58412A57E3AB62E963ABDDDEB889BA3E3C3A8B0`
- Audio manifest SHA-256: `9A9F9EF7941213EE98B4D518D90F4D2C33DCDEE0FCF0A0BFBDC49DC0DF2A0D89`
- Audio total: 4,009 MP3s, 81,671,040 bytes.
- Content changes intentionally change `ContentVersion`; backups from another lesson pack must be rejected without modifying current data.

## Exact commands

Run from `C:\Users\melodi\hobby\FrenchLearningApp` after all writers finish:

```powershell
$dotnet = 'C:\Users\melodi\hobby\.dotnet\dotnet.exe'
& $dotnet build FrenchLearningApp.sln -c Release -v:minimal -nologo

python tools/validate_content.py
python tools/validate_content.py --full-course

$env:FRENCH_LEARNING_DATA_DIR = 'C:\Users\melodi\AppData\Local\Temp\opencode\fla-final-verification-data'
$exe = Join-Path $PWD 'src\FrenchLearningApp\bin\Release\net8.0-windows\FrenchLearningApp.exe'

$p = Start-Process -FilePath $exe -ArgumentList '--smoke' -WorkingDirectory $PWD -Wait -PassThru `
    -RedirectStandardOutput 'C:\Users\melodi\AppData\Local\Temp\opencode\fla-final-smoke.out' `
    -RedirectStandardError  'C:\Users\melodi\AppData\Local\Temp\opencode\fla-final-smoke.err'
if ($p.ExitCode -ne 0) { throw "smoke failed: $($p.ExitCode)" }

foreach ($level in @('a1','a2','b1','b2','c1')) {
    $audio = "content\media\audio\$level-u1-l1-ex-dict-01.mp3"
    $out = "C:\Users\melodi\AppData\Local\Temp\opencode\fla-audio-$level.out"
    $err = "C:\Users\melodi\AppData\Local\Temp\opencode\fla-audio-$level.err"
    $p = Start-Process -FilePath $exe -ArgumentList @('--audio-rate-check', $audio) `
        -WorkingDirectory $PWD -Wait -PassThru -RedirectStandardOutput $out -RedirectStandardError $err
    if ($p.ExitCode -ne 0) { throw "$level audio check failed: $($p.ExitCode)" }
}

$masteryAudio = 'content\media\audio\a2-u2-in-03.mp3'
$p = Start-Process -FilePath $exe -ArgumentList @('--audio-rate-check', $masteryAudio) `
    -WorkingDirectory $PWD -Wait -PassThru `
    -RedirectStandardOutput 'C:\Users\melodi\AppData\Local\Temp\opencode\fla-audio-mastery.out' `
    -RedirectStandardError  'C:\Users\melodi\AppData\Local\Temp\opencode\fla-audio-mastery.err'
if ($p.ExitCode -ne 0) { throw "mastery audio check failed: $($p.ExitCode)" }
```

Use `Start-Process -Wait -PassThru` for WinExe diagnostics; direct PowerShell invocation does not reliably capture a WinExe exit code.

## Runtime evidence to retain

- Smoke log: content version, scheduler/due/reopen persistence, all eight normalizers, first-attempt versus retry outcomes, Writing event with no item/review state, final completion, backup/restore checksum and safety copy, wrong-content-version rejection, reset, notes/bookmarks/item-reset organization checks. Mastery smoke additionally asserts schema-3 evidence evaluation, library/cumulative item events without lesson completion, export/restore after all new event types, and due library-check prompt/options resolution.
- Audio logs: `MediaOpened`, natural duration, reset position, measured 0.75x and 1.25x, no `MediaFailed`. Dictation durations are A1 00:03.168, A2 00:03.576, B1 00:03.960, B2 00:04.752, C1 00:04.200.
- UIA log: optional placement all-correct/skip paths; A1 dictation hidden transcript/replay/typed answer; reading option; neutral Writing model/checklist with no Retry; dialogue option; skill mastery; clean close exit 0; zero diagnostic exceptions.
- Static audit: executable network API and remote-XAML matches remain zero; anti-streak search finds only privacy copy explaining that accounts/streaks/internet are not required.
- Release package audit: all content hashes match source, packaged smoke/audio/UI pass, no admin or signing requirement.

## Limitations and release gates

- Audible pitch, pause/resume/seek/end, native-speaker/IPA review, and learner testing remain manual/human checks; timing diagnostics do not prove pronunciation quality.
- The OS network adapter was not physically disabled. Offline capability is established by bundled content/runtime, zero application network APIs, and packaged execution evidence.
- The final package was built with `packaging/publish-portable.ps1`; a direct publish fallback remains documented for environments where command-policy wrappers block recursive cleanup.
- The final expanded portable package is rebuilt and verified; its content intentionally rejects backups from earlier lesson packs.
- No new test project, mock harness, CI gate, cloud service, AI correction, speech-scoring engine, paid tool, or administrator action is part of this verification path.

## Pass 5 claims and minimum evidence

| Claim | Required evidence |
| --- | --- |
| Speaking practice stays offline and non-scoring | Hidden Speaking route launched from Lecture; model audio/transcript/guidance/checklist work without a microphone; no `RecordReview`, ItemProgress, mastery, network, AI, or cloud speech path. |
| Local recording is bounded and safe | Real `winmm` PCM WAV capture where a microphone exists; duration/size caps; checked MMRESULT; pin/lifetime cleanup; stop on navigation/close/dispose; mic-less UI remains usable. |
| Recordings cannot affect content or backups | Files/index live under the validated data root; ContentVersion unchanged; recordings excluded from JSON backup with explicit user copy; path/index/traversal/symlink/size checks pass. |
| Playback and deletion are deliberate | `OpenRecording` accepts only index-listed relative WAVs; real WAV `MediaOpened`/no `MediaFailed`; deletion moves to `.deleted-<UTC>` and reports retained path. |
| Accessibility settings are real and persistent | Volume, text scale, transcript mode, and reduced-motion round-trip through store/backup/restart; ranges clamp; invalid stored enum falls back visibly; UIA confirms reflow and startup application. |
| Corruption recovery preserves evidence | `PRAGMA quick_check` corrupt database is quarantined as `.corrupt-<UTC>` with retained files, fresh usable store, and visible StartupNotice; transient lock/I/O failure is not misclassified. |
| Deletion is non-silent | Confirmed Delete Notes is transactional and event-free; full Reset creates safety backup then clears learner data and moves recordings; path report is visible. |
| Release is offline and no-admin | Both content validators, Release build, isolated smoke, real MP3/WAV audio checks, full temporary UIA, static network/anti-streak audit, direct portable publish, packaged smoke/audio/UIA, and source/package content hash comparison all pass. |

`--smoke` gains checks for new settings validation/round-trip, event-only speaking backup validity, `DeleteAllNotes`, recording index/path guards, ContentVersion invariance, and confirmed-corruption quarantine/fresh-DB behavior. External UIA covers volume/text-scale/transcript/reduced-motion persistence, Speaking model→record→stop→replay→delete/checklist, mic-less fallback, corruption banner, deletion confirmations, keyboard use, clean close, and zero diagnostic exceptions. Microphone-dependent evidence may be environment-limited and must be reported as such. Audible pitch/volume quality and human pronunciation/content review remain manual.
