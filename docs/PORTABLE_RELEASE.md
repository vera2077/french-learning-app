# Portable Windows release

## Build

From the repository root, with the .NET 8 SDK installed:

```powershell
.\packaging\publish-portable.ps1
```

The script publishes the WPF application as a self-contained `win-x64` package, copies the complete `content` directory, and creates both:

- `release/FrenchLearningApp-portable/`
- `release/FrenchLearningApp-portable.zip`

No administrator rights, installer, code-signing certificate, account, or activation step is required. The first build may need the NuGet packages referenced by the project; the resulting application and lessons run offline.

### Verified 30-unit package (2026-12-01)

The final 30-unit package was produced by the repository packaging script:

```powershell
& '.\packaging\publish-portable.ps1' -Configuration Release -OutputPath '.\release\FrenchLearningApp-portable' -DotnetPath 'C:\Users\melodi\hobby\.dotnet\dotnet.exe'
```

Explicit output and dotnet paths are required when invoking the script with `powershell.exe -File`, because `$PSScriptRoot` is empty in parameter defaults under that host. The command exited 0 in 85.560 seconds. It published the self-contained win-x64 app, copied the complete content directory, wrote a BOM-free `LEARNER-DATA.txt`, generated package-root `SHA256SUMS.txt`, created `release/FrenchLearningApp-portable.zip`, and wrote the zip checksum sidecar. A direct `dotnet publish` fallback remains available for environments where command-policy wrappers block recursive cleanup.

Final artifacts: `release/FrenchLearningApp-portable/` contains 4,513 files and 258,090,693 bytes; `release/FrenchLearningApp-portable.zip` is 143,180,684 bytes. SHA-256: executable `34AC6E54A44AB3C05602A3700A46264CD8CDB46F615F1ADCBC506D351D358FA0`, zip `A939066260CCD649C0E739B24982B9B6395C1E0FF65D0A0DE644669F33CAA8B8`, curriculum `942945AEA25D8F94E9C29C040E9FD0034D94B547FC91DC57C07728F7F8FB4DDA`, manifest `9A9F9EF7941213EE98B4D518D90F4D2C33DCDEE0FCF0A0BFBDC49DC0DF2A0D89`. The package root includes Create Desktop Shortcut.bat, which creates a French Learning desktop shortcut targeting the packaged EXE and using its embedded icon. The six legacy unit files remain byte-identical to the released 1.2.0 pack.

Verification passed: 4,041/4,041 packaged content files with zero missing/extra/hash mismatches; 4,512-line `SHA256SUMS.txt` with zero bad entries; matching zip sidecar; 4,514 safe zip entries; `UnsafeBinaryFormatterSerialization=false`; BOM-free learner-data notice. Packaged `--smoke` exit 0 with 4,089-byte stdout and zero stderr. Seven packaged audio-rate checks (A1/A2/B1/B2/C1 dictation samples plus `c1-u5-l3-block-06.mp3` and `c1-u6-l5-block-06.mp3`) exit 0. The packaged 30-unit UIA passed `MASTERY_UI_WORKFLOW_PASS` in 112.501 seconds with zero diagnostic exceptions: All=30 units, six A1 and six A2 cards, the a2-u2 card, eight visible rail entries, eight library inputs, library check/no completion, review options/reveal, 11-item cumulative/no completion, diagnostics evidence, writing revisions, task rubric/recording/completion, evidence/revision/task restart, and clean close. The same expanded probe passed against the source build in 114.053 seconds.

OS-level networking was not physically disabled during verification. Offline capability is evidenced by zero executable network APIs, zero remote-XAML references, bundled runtime/content/media, and successful packaged smoke/UIA execution.

## Run

Extract the zip anywhere the learner can write a cache, then run `FrenchLearningApp.exe`. The portable folder contains the .NET runtime and native dependencies, so a separate .NET installation is not required on the target Windows 10/11 x64 machine.

## Learner data

The portable build still stores learner data separately under:

```text
%LOCALAPPDATA%\FrenchLearningApp
```

For an explicitly isolated or portable data directory, set `FRENCH_LEARNING_DATA_DIR` before launch. It must be an absolute local non-UNC path; reparse-point ancestors are rejected. Do not place the portable `content` folder or its ancestors behind a junction, symlink, or other reparse point—the app intentionally refuses those paths with a clear startup message. The app uses `<directory>/learner.db` with the same SQLite, backup, and reset semantics and displays that path in Settings. The release package never contains the learner database. Learner microphone recordings are stored under `<data-root>/recordings/`; they are excluded from JSON backups and moved to retained `.deleted-<UTC>/` folders when deleted or reset.

## Required release checks

Before distributing a package:

1. Run `dotnet build FrenchLearningApp.sln -c Release -v:minimal -nologo` with zero errors.
2. Run the content validator and confirm zero missing media references.
3. Run the application smoke diagnostic against an isolated data directory.
4. Launch the packaged executable and run the full-course smoke diagnostic, representative A1–C1 audio-rate checks, content-hash audit, and WPF UI workflow. OS-level networking was not physically disabled during verification; offline capability is supported by zero executable network APIs, the bundled runtime/content, and packaged execution.
5. Confirm restart persistence, backup/restore, reset/delete, keyboard navigation, and the absence of streak mechanics.
6. Record exact commands, exit codes, and results in `goal.md`.
