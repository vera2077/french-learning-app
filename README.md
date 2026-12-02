# FrenchLearningApp

An offline, personal Windows French-learning app for English speakers, targeting CEFR A1–C1. It is lecture-led and deliberately has no streaks, leaderboards, daily obligations, accounts, cloud sync, or required telemetry.

## Status

Passes 1-6C, Expansion Passes 1-4, the mastery slice and the full 30-unit CEFR expansion are complete. The current pack has five levels, **30 units and 180 lessons**: 2,567 vocabulary cards, 1,377 exercises, 360 grammar points, 441 speaking items, 8,703 stable content IDs and **4,009 bundled MP3s (81,671,040 bytes)**, with zero missing media. Release build is 0/0; structural and full-media validation, isolated smoke, the expanded 30-unit live UIA, and packaged audit/smoke/audio/UIA all pass. Local can-do evidence, the offline input library, cumulative checks, writing revision, solo tasks and Diagnostics stay hidden from the eight-route visible shell. Existing lectures/checkpoints, eight exercise types, placement, review, notes/bookmarks/search, backup/restore, recording, accessibility, recovery, wheel scrolling, embedded icon, and dark title bar remain intact. See `goal.md` for dated evidence, `docs/VERIFICATION_PLAN.md` for the acceptance path, and `docs/CEFR_SCOPE.md` for the 30-unit course map.

## Technology

- C# / .NET 8
- WPF + MVVM (`net8.0-windows`)
- SQLite learner store through `Microsoft.Data.Sqlite` 8.0.21
- Schema-3 JSON manifest plus modular unit sources with bundled MP3 audio and local can-do/evidence metadata
- Native Windows Media Foundation `IMFMediaEngine` playback on the WPF dispatcher; no Windows Media Player dependency
- Local learner data under `%LOCALAPPDATA%\FrenchLearningApp`; set `FRENCH_LEARNING_DATA_DIR` for an absolute local non-UNC override

## Build

With the workspace SDK installed:

```powershell
& 'C:\Users\{USERNAME}\hobby\.dotnet\dotnet.exe' build FrenchLearningApp.sln -v:minimal -nologo
```

## Run

```powershell
& '.\src\FrenchLearningApp\bin\Release\net8.0-windows\FrenchLearningApp.exe'
```

The release target is Windows 10/11 x64. The verified 30-unit package is under `release/FrenchLearningApp-portable/` (4,513 files/258,090,693 bytes) and `release/FrenchLearningApp-portable.zip` (143,180,684 bytes; SHA-256 `A939066260CCD649C0E739B24982B9B6395C1E0FF65D0A0DE644669F33CAA8B8`). It contains the self-contained runtime, all 180 lessons, 4,009 MP3s, the embedded app/taskbar/EXE icon, nested wheel scrolling, and the dark title bar. The package root also includes Create Desktop Shortcut.bat, which creates a French Learning desktop shortcut using the embedded app icon. No installation, administrator rights, account, or internet connection is required. See `docs/PORTABLE_RELEASE.md`.

## Repository map

- `src/FrenchLearningApp` — WPF shell, views, ViewModels, audio service
- `src/FrenchLearningApp.Core` — content validation, SQLite store, review scheduler, backup service
- `content` — original curriculum JSON and bundled audio
- `tools` — content/audio generation and validation utilities
- `packaging` — no-admin portable release script
- `docs` — architecture/UI/content/verification/release documentation
- `goal.md` — product scope, non-goals, priorities, and implementation evidence

## Data and privacy

All learning data stays on the local Windows account. Lessons and audio are bundled with the app. Backup export and restore are local file operations; the app does not upload learner data.

## License

- Source code: MIT License. See `LICENSE`.
- Course content, lesson text and bundled audio: Creative Commons Attribution 4.0 International (CC BY 4.0). See `content/LICENSE`.
- Content provenance and third-party notes: see `docs/CONTENT_PROVENANCE.md`.
