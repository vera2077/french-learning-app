using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Threading;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.ViewModels;
using Microsoft.Data.Sqlite;

namespace FrenchLearningApp.Services.Diagnostics;

/// <summary>
/// Durable local diagnostic for review policy, SQLite persistence, and safe backup/restore.
/// It creates two isolated databases under %LOCALAPPDATA%\Temp and deletes both when done.
/// </summary>
internal static class SmokeDiagnostic
{
    private sealed class SmokeException : Exception
    {
        public SmokeException(string message) : base(message) { }
    }

    /// <summary>Fake validator used to exercise the real startup validation gate.</summary>
    private sealed class RejectingValidator : IContentValidator
    {
        public ContentValidationResult Validate(Curriculum curriculum, string contentRoot)
            => new(false, new[] { "simulated malformed content", "simulated missing audio" }, 0, 0, 0);
    }


    /// <summary>Minimal audio boundary that counts Stop calls for the non-spoken gating check.</summary>
    private sealed class CountingAudioService : IAudioPlaybackService
    {
        public int StopCount { get; private set; }
        public bool IsPlaying => false;
        public bool HasSource => true;
        public double SpeedRatio { get; set; } = 1.0;
        public double Volume { get; set; } = 0.8;
        public TimeSpan Position => TimeSpan.Zero;
        public TimeSpan? NaturalDuration => null;
        public string StatusText { get; private set; } = "Audio is ready.";
        public IReadOnlyList<string> Playlist { get; private set; } = Array.Empty<string>();
        public int CurrentTrackIndex { get; private set; } = -1;
        public event EventHandler? StateChanged;
        public event EventHandler<int>? TrackChanged;
        public event EventHandler<string>? MediaFailed;

        public void SetPlaylist(IReadOnlyList<string> audioFiles, int startIndex = 0, bool autoPlay = false)
        {
            Playlist = audioFiles;
            CurrentTrackIndex = audioFiles.Count == 0 ? -1 : Math.Clamp(startIndex, 0, audioFiles.Count - 1);
        }
        public bool Open(string? audioFile) { StatusText = "Audio opened."; StateChanged?.Invoke(this, EventArgs.Empty); return true; }
        public bool OpenRecording(string pathOrName) => Open(pathOrName);
        public void Play() { StatusText = "Audio playing."; StateChanged?.Invoke(this, EventArgs.Empty); }
        public void Pause() { StatusText = "Audio paused."; StateChanged?.Invoke(this, EventArgs.Empty); }
        public void Stop() { StopCount++; StatusText = "Audio stopped."; StateChanged?.Invoke(this, EventArgs.Empty); }
        public void Seek(TimeSpan position) { }
        public void Replay() { Play(); }
        public void Previous() { if (CurrentTrackIndex > 0) CurrentTrackIndex--; TrackChanged?.Invoke(this, CurrentTrackIndex); }
        public void Next() { if (CurrentTrackIndex < Playlist.Count - 1) CurrentTrackIndex++; TrackChanged?.Invoke(this, CurrentTrackIndex); }
        public void SetRate(double rate) { SpeedRatio = rate; }
        public void Close() { Playlist = Array.Empty<string>(); CurrentTrackIndex = -1; }
        public void Dispose() { MediaFailed?.Invoke(this, string.Empty); }
    }
    private sealed record SmokeIds(
        string LessonId,
        string BlockId,
        string FutureItemId,
        string DueItemId,
        string ReviewedItemId,
        string SavedVocabularyId,
        string ExtraVocabularyId,
        string MutationVocabularyId);

    public static int Run()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp",
            $"french-learning-smoke-{Guid.NewGuid():N}");
        var primary = Path.Combine(root, "primary");
        var control = Path.Combine(root, "control");
        var exports = Path.Combine(root, "exports");
        var bootstraps = new List<CoreServices>();
        try
        {
            Directory.CreateDirectory(primary);
            Directory.CreateDirectory(control);
            Directory.CreateDirectory(exports);
            DiagnosticOutput.WriteLine("CHECK smoke: isolated review, persistence, backup/restore");
            RunCore(primary, control, exports, bootstraps);
            DiagnosticOutput.WriteLine("PASS smoke: all checks passed in an isolated temporary directory.");
            return 0;
        }
        catch (Exception ex)
        {
            DiagnosticOutput.WriteLine($"FAIL smoke: {ex.Message}");
            return 1;
        }
        finally
        {
            foreach (var bootstrap in bootstraps)
                bootstrap.Dispose();
            try
            {
                // Microsoft.Data.Sqlite keeps pooled handles after Dispose; release them first.
                SqliteConnection.ClearAllPools();
                if (Directory.Exists(root))
                    Directory.Delete(root, recursive: true);
            }
            catch (Exception)
            {
                DiagnosticOutput.WriteLine($"NOTE: temporary smoke directory could not be removed: {root}");
            }
        }
    }

    private static void RunCore(string primary, string control, string exports, List<CoreServices> bootstraps)
    {
        var contentRoot = Path.Combine(AppContext.BaseDirectory, "content");
        var primaryDb = Path.Combine(primary, "learner.db");
        var controlDb = Path.Combine(control, "learner.db");

        CoreServices Boot(string databasePath)
        {
            var bootstrap = new CoreServices(databasePath, contentRoot);
            bootstraps.Add(bootstrap);
            return bootstrap;
        }

        var primaryBoot = Boot(primaryDb);
        var content = primaryBoot.Content;
        var validator = primaryBoot.Validator;
        var scheduler = primaryBoot.Scheduler;

        // 1. Content validation and load; IDs come from content, never from array positions.
        var validation = validator.Validate(content.Curriculum, contentRoot);
        Ensure(validation.IsValid, $"content validation failed: {string.Join("; ", validation.Errors)}");
        var curriculum = content.Load();
        Ensure(curriculum.SchemaVersion == 3 &&
               curriculum.Version == CoreVersions.AppVersion &&
               curriculum.MinimumAppVersion == CoreVersions.AppVersion,
            "schema-3 mastery curriculum was not loaded");
        Ensure(ReferenceEquals(curriculum, content.Curriculum),
            "ContentService.Load did not return the same curriculum snapshot");
        var lesson = curriculum.Levels.SelectMany(l => l.Units).SelectMany(u => u.Lessons).FirstOrDefault();
        if (lesson is null || lesson.Lecture.Count == 0 || lesson.Vocabulary.Count < 4 ||
            lesson.Grammar.Count < 2 || lesson.Exercises.Count < 3)
            throw new SmokeException("content pack has too little data for the smoke diagnostic");
        // Keep scheduler/persistence IDs distinct from exercise IDs so the later PracticeViewModel
        // exercise starts from fresh item state and backup date checks stay plausible.
        var ids = new SmokeIds(
            lesson.Id,
            lesson.Lecture.First().Id,
            lesson.Grammar[0].Id,
            lesson.Grammar[1].Id,
            lesson.Vocabulary[0].Id,
            lesson.Vocabulary[1].Id,
            lesson.Vocabulary[2].Id,
            lesson.Vocabulary[3].Id);
        var contentVersion = content.ContentVersion;
        Ensure(contentVersion.Length == 64 && contentVersion.All(Uri.IsHexDigit),
            $"content version is not a 64-character SHA-256 value: {contentVersion}");
        DiagnosticOutput.WriteLine($"  content: {validation.LevelCount} levels, {validation.LessonCount} lessons, version {contentVersion[..Math.Min(12, contentVersion.Length)]}…");

        // 2. Scheduler: first attempt, retry, failure, UTC due behavior, no future due item.
        var now = DateTime.UtcNow;
        var first = scheduler.Apply(null, Skill.Meaning, ReviewOutcome.PassedFirstAttempt, now);
        if (first is null || first.DueAt.Kind != DateTimeKind.Utc || first.DueAt <= now)
            throw new SmokeException("first-attempt success did not schedule a future UTC due date");
        var retry = scheduler.Apply(first, Skill.Meaning, ReviewOutcome.PassedAfterRetry, now);
        if (retry is null || retry.DueAt.Kind != DateTimeKind.Utc ||
            retry.Repetitions > first.Repetitions || retry.Confidence > first.Confidence)
            throw new SmokeException("retry was treated as a fresh first-attempt success");
        var failed = scheduler.Apply(retry, Skill.Meaning, ReviewOutcome.Failed, now);
        if (failed is null || failed.DueAt.Kind != DateTimeKind.Utc ||
            failed.DueAt > now.AddSeconds(1) || failed.Confidence > retry.Confidence)
            throw new SmokeException("failure did not produce an immediately due UTC item");
        DiagnosticOutput.WriteLine($"  scheduler: first due {first.DueAt:O}, retry confidence {retry.Confidence}, failed due {failed.DueAt:O}");

        // Pass 6A: hostile persisted repetition counts must be bounded in constant time.
        var hostile = new ItemProgressRecord("smoke-hostile", Skill.Meaning, 5, int.MaxValue, 365,
            now.AddDays(1), now);
        var capped = scheduler.Apply(hostile, Skill.Meaning, ReviewOutcome.PassedFirstAttempt, now);
        Ensure(capped.Repetitions <= ReviewScheduler.MaxRepetitions && capped.IntervalDays <= 365 &&
               capped.DueAt.Kind == DateTimeKind.Utc && capped.DueAt <= now.AddDays(366),
            "scheduler did not bound hostile repetitions/interval at the cap");
        DiagnosticOutput.WriteLine("  PASS pass6a: hostile repetition count capped with a bounded interval");

        var store = primaryBoot.Store;
        Ensure(store.DatabasePath.StartsWith(primary, StringComparison.OrdinalIgnoreCase),
            "primary store does not point at the isolated database");
        store.SaveItemProgress(first with { ItemId = ids.FutureItemId });
        store.SaveItemProgress(failed with { ItemId = ids.DueItemId });
        var due = store.GetDueItems(DateTime.UtcNow);
        Ensure(due.Any(i => i.ItemId == ids.DueItemId), "immediately due item was not returned");
        Ensure(!due.Any(i => i.ItemId == ids.FutureItemId), "future item was returned early");
        DiagnosticOutput.WriteLine($"  due queue: {due.Count} item(s), none from the future");

        // 3. SQLite settings/progress/vocabulary/note/bookmark survive close and reopen.
        var expectedSettings = new AppSettings(0.75, false, false, "Dark", 987, 654);
        store.SaveSettings(expectedSettings);
        store.SaveLessonProgress(new LessonProgressRecord(ids.LessonId, LessonStatus.InProgress, 3, now));
        store.SaveVocabulary(ids.SavedVocabularyId);
        store.SaveNote(new NoteRecord("smoke-note", ids.LessonId, ids.BlockId, "A local note", now));
        store.SaveBookmark(new BookmarkRecord("smoke-bookmark", ids.LessonId, ids.BlockId, now));
        var reviewed = scheduler.Apply(null, Skill.Grammar, ReviewOutcome.PassedFirstAttempt, now);
        if (reviewed is null)
            throw new SmokeException("scheduler returned no progress for the recorded review");
        store.RecordReview(reviewed with { ItemId = ids.ReviewedItemId },
            new EventRecord("smoke-event", "smoke", ids.LessonId, ids.ReviewedItemId, "smoke review", now),
            new LessonProgressRecord(ids.LessonId, LessonStatus.Completed, 3, now));
        CloseIfDisposable(store);

        var reopenedBoot = Boot(primaryDb);
        var reopened = reopenedBoot.Store;
        var savedSettings = reopened.GetSettings();
        Ensure(savedSettings.PlaybackRate == expectedSettings.PlaybackRate &&
               savedSettings.ShowEnglish == expectedSettings.ShowEnglish &&
               savedSettings.ShowIpa == expectedSettings.ShowIpa &&
               savedSettings.Theme == expectedSettings.Theme &&
               savedSettings.WindowWidth == expectedSettings.WindowWidth &&
               savedSettings.WindowHeight == expectedSettings.WindowHeight,
            "settings did not survive reopen");
        var savedLesson = reopened.GetLessonProgress(ids.LessonId);
        Ensure(savedLesson is not null && savedLesson.Status == LessonStatus.Completed && savedLesson.LastBlockIndex == 3,
            "lesson progress did not survive reopen");
        var savedItem = reopened.GetItemProgress(ids.DueItemId);
        Ensure(savedItem is not null && Near(savedItem.DueAt, failed.DueAt),
            "item progress did not survive reopen");
        var savedReviewedItem = reopened.GetItemProgress(ids.ReviewedItemId);
        Ensure(savedReviewedItem is not null && savedReviewedItem.ItemId == ids.ReviewedItemId,
            "reviewed item progress did not survive reopen");
        Ensure(reopened.GetSavedVocabulary().Any(v => v.VocabularyId == ids.SavedVocabularyId), "vocabulary did not survive reopen");
        Ensure(reopened.GetNotes().Any(n => n.Id == "smoke-note"), "note did not survive reopen");
        Ensure(reopened.GetBookmarks().Any(b => b.Id == "smoke-bookmark"), "bookmark did not survive reopen");
        Ensure(reopened.GetRecentEvents(100).Any(e => e.Id == "smoke-event"), "review event did not survive reopen");
        DiagnosticOutput.WriteLine("  persistence: settings, lesson/item progress, vocabulary, note, bookmark, event reopened identically");

        // 3b. Drive the real PracticeViewModel against the isolated store and real lesson.
        // Start from InProgress so the final completion assertion cannot pass passively.
        reopened.SaveLessonProgress(new LessonProgressRecord(ids.LessonId, LessonStatus.InProgress, 3, now));
        Ensure(reopened.GetLessonProgress(ids.LessonId)?.Status == LessonStatus.InProgress,
            "could not reset isolated lesson progress to InProgress before practice");
        ExercisePractice(lesson, content, scheduler, reopened, bootstraps);

        // 4. Checksummed backup, mutation, restore, and state comparison.
        var backup = reopenedBoot.Backup;
        var exportPath = Path.Combine(exports, "backup.json");
        backup.Export(exportPath);
        Ensure(File.Exists(exportPath) && new FileInfo(exportPath).Length > 0, "backup export produced no file");
        using (var document = JsonDocument.Parse(File.ReadAllText(exportPath)))
        {
            var envelope = document.RootElement;
            Ensure(envelope.TryGetProperty("payloadSha256", out var checksum) && checksum.GetString() is { Length: > 0 },
                "backup envelope has no checksum");
            Ensure(envelope.TryGetProperty("snapshot", out var snapshot) &&
                   snapshot.TryGetProperty("contentVersion", out var version) &&
                   string.Equals(version.GetString(), contentVersion, StringComparison.Ordinal),
                "backup content version does not match loaded content");
            Ensure(envelope.TryGetProperty("formatVersion", out _), "backup envelope has no format version");
        }
        var filesBeforeRestore = Directory.GetFiles(primary, "*", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(exports, "*", SearchOption.AllDirectories))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        reopened.SaveSettings(new AppSettings(1.25, true, true, "Light", 800, 600));
        reopened.SaveVocabulary(ids.ExtraVocabularyId);
        Ensure(reopened.GetSavedVocabulary().Any(v => v.VocabularyId == ids.ExtraVocabularyId), "mutation before restore did not stick");
        CloseIfDisposable(reopened);
        var restoreBoot = Boot(primaryDb);
        restoreBoot.Backup.Restore(exportPath);
        var restored = restoreBoot.Store;
        CompareCoreState(restored, expectedSettings, ids, savedItem!, savedReviewedItem!);

        var safetyCandidates = Directory.GetFiles(primary, "*", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(exports, "*", SearchOption.AllDirectories))
            .Where(f => !filesBeforeRestore.Contains(f))
            .ToList();
        Ensure(safetyCandidates.Count > 0,
            "restore did not leave a rollback/safety copy in the isolated data directory");
        DiagnosticOutput.WriteLine($"  backup: checksummed restore matched pre-export state; safety copy: {Path.GetFileName(safetyCandidates[0])}");

        // 5. Wrong content version is rejected and leaves the mutated state intact.
        var wrongVersionPath = Path.Combine(exports, "wrong-version.json");
        WriteWrongVersionBackup(exportPath, wrongVersionPath, contentVersion);
        var mutatedSettings = new AppSettings(1.25, true, true, "Muted", 1111, 222);
        var mutator = Boot(primaryDb).Store;
        mutator.SaveSettings(mutatedSettings);
        mutator.SaveVocabulary(ids.MutationVocabularyId);
        CloseIfDisposable(mutator);
        var rejected = false;
        string? rejectionDetail = null;
        try
        {
            Boot(primaryDb).Backup.Restore(wrongVersionPath);
        }
        catch (Exception ex)
        {
            rejected = true;
            rejectionDetail = ex.Message;
        }
        var afterReject = Boot(primaryDb).Store;
        var gateSettings = afterReject.GetSettings();
        Ensure(gateSettings.WindowWidth == mutatedSettings.WindowWidth &&
               afterReject.GetSavedVocabulary().Any(v => v.VocabularyId == ids.MutationVocabularyId),
            "wrong-content-version restore changed isolated state");
        Ensure(rejected, "wrong-content-version restore was accepted without rejection");
        Ensure(rejectionDetail is not null &&
               rejectionDetail.Contains("different lesson pack", StringComparison.OrdinalIgnoreCase),
            "wrong-content-version rejection did not use the neutral lesson-pack message");
        DiagnosticOutput.WriteLine($"  version gate: wrong content version rejected ({rejectionDetail})");

        // 6. ResetAll clears only its own isolated database.
        var controlStore = Boot(controlDb).Store;
        var controlSettings = new AppSettings(1.0, true, false, "System", 700, 500);
        controlStore.SaveSettings(controlSettings);
        controlStore.SaveVocabulary(ids.SavedVocabularyId);
        controlStore.SaveLessonProgress(new LessonProgressRecord(ids.LessonId, LessonStatus.InProgress, 1, now));
        Ensure(controlStore.DatabasePath.StartsWith(control, StringComparison.OrdinalIgnoreCase),
            "control store does not point at its isolated database");

        Boot(primaryDb).Store.ResetAll();
        var reset = Boot(primaryDb).Store;
        Ensure(reset.GetSavedVocabulary().Count == 0 && reset.GetLessonProgress().Count == 0 &&
               reset.GetItemProgress(ids.DueItemId) is null && reset.GetRecentEvents(100).Count == 0,
            "ResetAll did not clear the isolated database");
        var controlAfter = Boot(controlDb).Store;
        Ensure(controlAfter.GetSavedVocabulary().Any(v => v.VocabularyId == ids.SavedVocabularyId) &&
               controlAfter.GetLessonProgress(ids.LessonId) is not null &&
               Math.Abs(controlAfter.GetSettings().WindowWidth - controlSettings.WindowWidth) < 0.01,
            "ResetAll changed data outside its own isolated database");
        DiagnosticOutput.WriteLine("  reset: isolated database cleared; control database unchanged");

        // 7. Learner-data, settings, and recovery semantics in isolated databases so the
        // backup snapshot compared above remains untouched.
        CheckLearnerDataSemantics(ids, scheduler, primary, now, bootstraps);
        CheckSettingsAndRecoveryStore(ids, lesson, content, primary, now, bootstraps);
        CheckCsvSanitization(exports);
        CheckReviewReveal(lesson, content, scheduler, primary, now, bootstraps);
        CheckTranscriptModes(lesson, content, primary, bootstraps);
        CheckPass6bBehavior(lesson, content, scheduler, primary, bootstraps);
        CheckExpansionPass1(lesson, content, scheduler, primary, now, bootstraps);
        CheckCompletedPracticeMonotonic(lesson, content, scheduler, primary, bootstraps);
        CheckPass3ProgressQueue(lesson, content, primary, bootstraps);
        CheckMasterySlice(content, primary, bootstraps);
        CheckInvalidDataOverrides();
    }

    /// <summary>Waits for the lecture's serialized progress writes, then settles briefly.</summary>
    private static void DrainLectureWrites(LectureViewModel lecture)
    {
        var field = typeof(LectureViewModel).GetField("_progressWriteQueue",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Ensure(field?.GetValue(lecture) is Task, "lecture progress write queue is missing");
        PumpUntil(() => field!.GetValue(lecture) is Task queue && queue.IsCompleted, TimeSpan.FromSeconds(10));
        PumpUntil(() => true, TimeSpan.FromMilliseconds(50));
    }

    /// <summary>Pass-3 serialized lecture position writes against the isolated store.</summary>
    private static void CheckPass3ProgressQueue(
        Lesson lesson, IContentService content, string primary, List<CoreServices> bootstraps)
    {
        var directory = Path.Combine(Path.GetDirectoryName(primary)!, "pass3-queue");
        Directory.CreateDirectory(directory);
        var boot = new CoreServices(Path.Combine(directory, "learner.db"), content.ContentRoot);
        bootstraps.Add(boot);
        var store = boot.Store;
        var audio = new AudioPlaybackService();
        try
        {
            var lecture = new LectureViewModel(
                content, store, audio, new DialogService(), new NavigationService(audio));
            var load = lecture.OnNavigatedToAsync(lesson.Id);
            PumpUntil(() => load.IsCompleted, TimeSpan.FromSeconds(10));
            load.GetAwaiter().GetResult();

            var flat = lesson.Lecture.ToList();
            var checkpoint = flat.First(b => b.Kind == LectureBlockKind.Checkpoint && b.ExerciseIds is { Count: > 0 });
            var checkpointIndex = flat.IndexOf(checkpoint);
            var returnIndex = Math.Min(checkpointIndex + 1, flat.Count - 1);
            var finalIndex = flat.Count - 1;
            var saveProgress = typeof(LectureViewModel).GetMethod("SaveProgress", BindingFlags.Instance | BindingFlags.NonPublic);
            var saveReturn = typeof(LectureViewModel).GetMethod("SaveProgressPreservingStatus", BindingFlags.Instance | BindingFlags.NonPublic);
            Ensure(saveProgress is not null && saveReturn is not null, "lecture progress save helpers are missing");

            var queueField = typeof(LectureViewModel).GetField("_progressWriteQueue", BindingFlags.Instance | BindingFlags.NonPublic);
            Ensure(queueField?.GetValue(lecture) is Task, "lecture progress write queue is missing");

            void DrainQueue()
            {
                PumpUntil(() => queueField!.GetValue(lecture) is Task queue && queue.IsCompleted,
                    TimeSpan.FromSeconds(10));
                PumpUntil(() => true, TimeSpan.FromMilliseconds(50)); // settle after completion
            }

            // A learner with no progress row gets InProgress at the checkpoint return position.
            saveReturn!.Invoke(lecture, new object[] { returnIndex });
            DrainQueue();
            var fresh = store.GetLessonProgress(lesson.Id);
            PumpUntil(() => true, TimeSpan.FromMilliseconds(50));
            fresh = store.GetLessonProgress(lesson.Id);
            Ensure(fresh is not null && fresh.Status == LessonStatus.InProgress && fresh.LastBlockIndex == returnIndex,
                "fresh checkpoint return did not create InProgress at the return block");

            // Ordinary exploration of the final block creates Completed.
            saveProgress!.Invoke(lecture, new object[] { finalIndex });
            DrainQueue();
            var completed = store.GetLessonProgress(lesson.Id);
            PumpUntil(() => true, TimeSpan.FromMilliseconds(50));
            completed = store.GetLessonProgress(lesson.Id);
            Ensure(completed is not null && completed.Status == LessonStatus.Completed &&
                   completed.LastBlockIndex == finalIndex,
                "final-block exploration did not create Completed");

            // Back-to-back writes must finish in enqueue order; checkpoint return wins the index.
            saveProgress.Invoke(lecture, new object[] { 0 });
            saveReturn.Invoke(lecture, new object[] { returnIndex });
            DrainQueue();
            var ordered = store.GetLessonProgress(lesson.Id);
            PumpUntil(() => true, TimeSpan.FromMilliseconds(50));
            ordered = store.GetLessonProgress(lesson.Id);
            Ensure(ordered is not null && ordered.LastBlockIndex == returnIndex,
                "back-to-back exploration and checkpoint return did not leave the return index");

            // A Completed lesson stays Completed through a checkpoint return.
            saveProgress.Invoke(lecture, new object[] { finalIndex });
            DrainQueue();
            saveReturn.Invoke(lecture, new object[] { returnIndex });
            DrainQueue();
            var preserved = store.GetLessonProgress(lesson.Id);
            PumpUntil(() => true, TimeSpan.FromMilliseconds(50));
            preserved = store.GetLessonProgress(lesson.Id);
            Ensure(preserved is not null && preserved.Status == LessonStatus.Completed &&
                   preserved.LastBlockIndex == returnIndex,
                "checkpoint return downgraded a Completed lesson or lost its index");
            DiagnosticOutput.WriteLine("  PASS pass3: serialized lecture position writes preserve status and order");
        }
        finally
        {
            audio.Close();
            audio.Dispose();
        }
    }

    /// <summary>Re-entering a Completed lesson for full practice must never reopen it.</summary>
    private static void CheckCompletedPracticeMonotonic(
        Lesson lesson, IContentService content, IReviewScheduler scheduler, string primary,
        List<CoreServices> bootstraps)
    {
        var directory = Path.Combine(Path.GetDirectoryName(primary)!, "completed-practice");
        Directory.CreateDirectory(directory);
        var boot = new CoreServices(Path.Combine(directory, "learner.db"), content.ContentRoot);
        bootstraps.Add(boot);
        var store = boot.Store;
        var now = DateTime.UtcNow;
        store.SaveLessonProgress(new LessonProgressRecord(lesson.Id, LessonStatus.Completed, 2, now));
        var audio = new AudioPlaybackService();
        try
        {
            var practice = new PracticeViewModel(content, store, scheduler, audio, new NavigationService(audio),
                new MasteryCatalog(content), new CumulativeSessionSelector(new MasteryCatalog(content)));
            var load = practice.OnNavigatedToAsync(lesson.Id);
            PumpUntil(() => load.IsCompleted, TimeSpan.FromSeconds(10));
            load.GetAwaiter().GetResult();
            var first = lesson.Exercises.First(e => e.Type != ExerciseType.Writing);
            SetAnswer(practice, first, "definitely-wrong-" + first.Id);
            practice.SubmitCommand.Execute(null);
            Ensure(WaitFor(() => store.GetRecentEvents(500).Any(e =>
                    e.Type == "practice.review" && string.Equals(e.ItemId, first.Id, StringComparison.Ordinal) &&
                    e.Detail.Contains("Failed", StringComparison.Ordinal)), TimeSpan.FromSeconds(8)),
                "wrong full-practice answer was not recorded");
            var progress = store.GetLessonProgress(lesson.Id);
            Ensure(progress is not null && progress.Status == LessonStatus.Completed,
                "full practice downgraded an already Completed lesson");
            DiagnosticOutput.WriteLine("  PASS pass2: full practice preserves Completed lesson status");
        }
        finally
        {
            audio.Close();
            audio.Dispose();
        }
    }

    /// <summary>Pass-1/pass-2 modular, section, checkpoint, and header evidence in an isolated store.</summary>
    private static void CheckExpansionPass1(
        Lesson lesson, IContentService content, IReviewScheduler scheduler, string primary,
        DateTime now, List<CoreServices> bootstraps)
    {
        var curriculum = content.Load();
        Ensure(curriculum.SchemaVersion == CoreVersions.ContentSchemaVersion &&
               curriculum.Version == CoreVersions.AppVersion &&
               curriculum.MinimumAppVersion == CoreVersions.AppVersion,
            "modular schema-3 curriculum was not loaded");
        var flat = lesson.Sections.SelectMany(s => s.Blocks).ToList();
        Ensure(lesson.Lecture.Count == flat.Count && flat.SequenceEqual(lesson.Lecture),
            "computed Lecture flattening differs from section order");
        var checkpoint = flat.FirstOrDefault(b =>
            b.Kind == LectureBlockKind.Checkpoint && b.ExerciseIds is { Count: > 0 });
        Ensure(checkpoint is not null, "A1 lesson has no checkpoint block with exercises");
        DiagnosticOutput.WriteLine("  PASS pass1: modular pack loaded and Lecture computed from sections");

        var directory = Path.Combine(Path.GetDirectoryName(primary)!, "expansion1");
        Directory.CreateDirectory(directory);
        var boot = new CoreServices(Path.Combine(directory, "learner.db"), content.ContentRoot);
        bootstraps.Add(boot);
        var store = boot.Store;
        var audio = new AudioPlaybackService();
        try
        {
            store.SaveLessonProgress(new LessonProgressRecord(lesson.Id, LessonStatus.InProgress, 0, now));
            var lecture = new LectureViewModel(content, store, audio, new DialogService(), new NavigationService(audio));
            var load = lecture.OnNavigatedToAsync(lesson.Id);
            PumpUntil(() => load.IsCompleted, TimeSpan.FromSeconds(10));
            load.GetAwaiter().GetResult();
            Ensure(lecture.LessonObjectives.Count > 0 && lecture.LessonEstimatedMinutes > 0,
                "lesson objectives and estimated minutes were not loaded into the lecture header");
            DiagnosticOutput.WriteLine("  PASS pass2: lesson objectives and estimated minutes loaded");

            var mapField = typeof(LectureViewModel).GetField("_blockToPlaylist",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var reflectedMap = mapField?.GetValue(lecture) as List<int>;
            Ensure(reflectedMap is not null && reflectedMap.Count == flat.Count,
                "block-to-playlist map is missing or has the wrong size");
            var map = reflectedMap!;
            var spokenCount = flat.Count(b => !string.IsNullOrWhiteSpace(b.AudioFile));
            Ensure(map!.Count(i => i >= 0) == spokenCount,
                "block-to-playlist map does not match the spoken-block count");
            var firstNonSpoken = flat.FindIndex(b => string.IsNullOrWhiteSpace(b.AudioFile));
            var spokenAfter = firstNonSpoken < 0 ? -1 :
                flat.FindIndex(firstNonSpoken + 1, b => !string.IsNullOrWhiteSpace(b.AudioFile));
            if (spokenAfter >= 0)
            {
                var expectedPlaylist = map.Take(spokenAfter).Count(i => i >= 0);
                Ensure(map[spokenAfter] == expectedPlaylist,
                    "spoken block after a non-spoken block was mapped to the wrong playlist index");
            }
            var checkpointIndex = flat.IndexOf(checkpoint!);
            Ensure(checkpointIndex >= 0 && map[checkpointIndex] == -1,
                "non-spoken checkpoint block was given a playlist slot");
            DiagnosticOutput.WriteLine("  PASS pass1: spoken playlist mapping survives appended non-spoken blocks");

            // Selecting a non-spoken block must stop a track left playing from a spoken block;
            // a counting audio boundary proves the call even on a headless machine.
            var gatedAudio = new CountingAudioService();
            var gatedLecture = new LectureViewModel(
                content, store, gatedAudio, new DialogService(), new NavigationService(gatedAudio));
            var gatedLoad = gatedLecture.OnNavigatedToAsync(lesson.Id);
            PumpUntil(() => gatedLoad.IsCompleted, TimeSpan.FromSeconds(10));
            gatedLoad.GetAwaiter().GetResult();
            var setBlock = typeof(LectureViewModel).GetMethod("SetBlockIndex",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Ensure(setBlock is not null, "SetBlockIndex helper is missing");
            var stopsBefore = gatedAudio.StopCount;
            setBlock!.Invoke(gatedLecture, new object[] { checkpointIndex, false, false });
            Ensure(gatedAudio.StopCount > stopsBefore,
                "selecting a non-spoken block did not stop the previous spoken track");
            DiagnosticOutput.WriteLine("  PASS pass1: non-spoken block selection stops spoken playback");

            // Next after the final spoken block advances visually into a non-spoken block.
            var lastSpoken = -1;
            for (var i = 0; i < map.Count; i++)
                if (map[i] >= 0)
                    lastSpoken = i;
            Ensure(lastSpoken >= 0 && lastSpoken + 1 < map.Count && map[lastSpoken + 1] < 0,
                "content has no non-spoken block after the final spoken block");
            setBlock!.Invoke(gatedLecture, new object[] { lastSpoken, false, false });
            var stopsBeforeNext = gatedAudio.StopCount;
            gatedLecture.NextCommand.Execute(null);
            Ensure(gatedLecture.CurrentBlockIndex == lastSpoken + 1 &&
                   gatedAudio.StopCount == stopsBeforeNext + 1,
                "Next at the final spoken block did not advance into the non-spoken block");
            DiagnosticOutput.WriteLine("  PASS pass2: final spoken Next advances into non-spoken block");

            var requestedIds = checkpoint!.ExerciseIds!.ToList();
            requestedIds.Reverse(); // deliberately opposite of lesson order
            var target = new PracticeTarget(lesson.Id, requestedIds, checkpoint.Id, true);
            var practice = new PracticeViewModel(content, store, scheduler, audio, new NavigationService(audio),
                new MasteryCatalog(content), new CumulativeSessionSelector(new MasteryCatalog(content)));
            var practiceLoad = practice.OnNavigatedToAsync(target);
            PumpUntil(() => practiceLoad.IsCompleted, TimeSpan.FromSeconds(10));
            practiceLoad.GetAwaiter().GetResult();
            Ensure(practice.IsCheckpoint && practice.CurrentTarget is not null &&
                   practice.ReturnToLectureCommand.CanExecute(null) &&
                   practice.QuestionCount == requestedIds.Count,
                "checkpoint subset target was not loaded");
            var firstExpected = lesson.Exercises.First(e => requestedIds.Contains(e.Id));
            var questionField = typeof(PracticeViewModel).GetField("_questions",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var subset = questionField?.GetValue(practice) as List<Exercise>;
            Ensure(subset is { Count: > 0 } && subset[0].Id == firstExpected.Id,
                "checkpoint subset did not follow lesson exercise order");
            var beforeCheckpointAnswer = store.GetLessonProgress(lesson.Id);
            SetAnswer(practice, subset![0], CorrectAnswer(subset[0]));
            practice.SubmitCommand.Execute(null);
            Ensure(WaitFor(() => store.GetRecentEvents(500).Any(e =>
                    e.Type == "practice.checkpoint" && string.Equals(e.ItemId, subset[0].Id, StringComparison.Ordinal)),
                TimeSpan.FromSeconds(8)),
                "checkpoint answer did not record an item event");
            var checkpointEvent = store.GetRecentEvents(500).First(e =>
                e.Type == "practice.checkpoint" && string.Equals(e.ItemId, subset[0].Id, StringComparison.Ordinal));
            Ensure(checkpointEvent.Detail.Contains("checkpoint attempt 1", StringComparison.Ordinal),
                "checkpoint event attempt detail was not captured at submit time");
            var afterAnswer = store.GetLessonProgress(lesson.Id);
            Ensure(afterAnswer is not null && beforeCheckpointAnswer is not null &&
                   afterAnswer.Status == beforeCheckpointAnswer.Status &&
                   afterAnswer.LastBlockIndex == beforeCheckpointAnswer.LastBlockIndex,
                "checkpoint answer changed lesson progress or status");
            DiagnosticOutput.WriteLine("  PASS pass1: checkpoint subset order and item-only writes verified");

            var returnLoad = lecture.OnNavigatedToAsync(
                new LectureTarget(lesson.Id, checkpoint.Id, AdvanceAfterReturn: true));
            PumpUntil(() => returnLoad.IsCompleted, TimeSpan.FromSeconds(10));
            returnLoad.GetAwaiter().GetResult();
            var expectedIndex = Math.Min(checkpointIndex + 1, flat.Count - 1);
            DrainLectureWrites(lecture);
            var returned = store.GetLessonProgress(lesson.Id);
            PumpUntil(() => true, TimeSpan.FromMilliseconds(50));
            returned = store.GetLessonProgress(lesson.Id);
            Ensure(returned is not null && returned.LastBlockIndex == expectedIndex,
                "checkpoint return did not persist the advanced LastBlockIndex");
            Ensure(returned is not null && returned.Status == LessonStatus.InProgress,
                "checkpoint return reopened or completed the lesson");

            store.SaveLessonProgress(new LessonProgressRecord(lesson.Id, LessonStatus.Completed, 0, now));
            var completedReturn = lecture.OnNavigatedToAsync(
                new LectureTarget(lesson.Id, checkpoint.Id, AdvanceAfterReturn: true));
            PumpUntil(() => completedReturn.IsCompleted, TimeSpan.FromSeconds(10));
            completedReturn.GetAwaiter().GetResult();
            DrainLectureWrites(lecture);
            var stillCompleted = store.GetLessonProgress(lesson.Id);
            PumpUntil(() => true, TimeSpan.FromMilliseconds(50));
            stillCompleted = store.GetLessonProgress(lesson.Id);
            Ensure(stillCompleted is not null && stillCompleted.LastBlockIndex == expectedIndex,
                "status-preserving return did not move LastBlockIndex");
            Ensure(stillCompleted is not null && stillCompleted.Status == LessonStatus.Completed,
                "status-preserving return reopened a Completed lesson");
            DiagnosticOutput.WriteLine("  PASS pass1: checkpoint return advances and preserves lesson status");

            // Ordinary exploration of a completed lesson must not downgrade its status.
            var explorationIndex = Math.Min(1, flat.Count - 1);
            store.SaveLessonProgress(new LessonProgressRecord(lesson.Id, LessonStatus.Completed, 0, now));
            setBlock!.Invoke(lecture, new object[] { explorationIndex, false, true });
            DrainLectureWrites(lecture);
            var exploration = store.GetLessonProgress(lesson.Id);
            PumpUntil(() => true, TimeSpan.FromMilliseconds(50));
            exploration = store.GetLessonProgress(lesson.Id);
            Ensure(exploration is not null && exploration.Status == LessonStatus.Completed &&
                   exploration.LastBlockIndex == explorationIndex,
                "ordinary lecture exploration downgraded a Completed lesson");
            DiagnosticOutput.WriteLine("  PASS pass2: Completed lesson status survives ordinary exploration");

            var note = new NoteRecord("pass1-section-note", lesson.Id, checkpoint.Id, "checkpoint note", now);
            var bookmark = new BookmarkRecord("pass1-section-bookmark", lesson.Id, checkpoint.Id, now);
            store.SaveNote(note);
            store.SaveBookmark(bookmark);
            var backupPath = Path.Combine(directory, "pass1-backup.json");
            boot.Backup.Export(backupPath);
            store.DeleteNote(note.Id);
            store.DeleteBookmark(bookmark.Id);
            CloseIfDisposable(store);
            var restoreBoot = new CoreServices(Path.Combine(directory, "learner.db"), content.ContentRoot);
            bootstraps.Add(restoreBoot);
            restoreBoot.Backup.Restore(backupPath);
            Ensure(restoreBoot.Store.GetNotes().Any(n => n.Id == note.Id && n.BlockId == checkpoint.Id) &&
                   restoreBoot.Store.GetBookmarks().Any(b => b.Id == bookmark.Id && b.BlockId == checkpoint.Id),
                "backup/restore lost notes or bookmarks on section block IDs");
            DiagnosticOutput.WriteLine("  PASS pass1: notes/bookmarks on section block IDs survive backup/restore");
        }
        finally
        {
            audio.Close();
            audio.Dispose();
        }
    }

    /// <summary>Mastery-slice evidence, library checks and session-only event writes.</summary>
    private static void CheckMasterySlice(IContentService content, string primary, List<CoreServices> bootstraps)
    {
        var catalog = new MasteryCatalog(content);
        var unit = catalog.FindUnit("a2-u2");
        Ensure(unit is not null && unit.CanDoGraph is { Count: > 0 } &&
               unit.InputLibrary is { Count: > 0 } && unit.CumulativeCheck is not null,
            "a2-u2 mastery content is incomplete");
        var evidenceService = new MasteryEvidenceService(catalog, new CoreServices(
            Path.Combine(Path.GetDirectoryName(primary)!, "mastery-evidence"), content.ContentRoot).Store);
        var evidence = evidenceService.Evaluate(unit!.Id, DateTime.UtcNow,
            Array.Empty<RecordingEvidence>());
        Ensure(evidence.Descriptors.Count > 0 &&
               evidence.Descriptors.All(d => d.Status is MasteryEvidenceStatus.NeedsEvidence
                   or MasteryEvidenceStatus.Developing or MasteryEvidenceStatus.SecureInThisApp),
            "mastery evidence did not produce valid descriptor statuses");
        DiagnosticOutput.WriteLine("  PASS mastery: schema-3 load and local evidence evaluation");

        var inputItem = unit.InputLibrary![0];
        var check = inputItem.Checks!.First(c => c.Options is { Count: > 0 });
        var checkExercise = catalog.ToExercise(inputItem, check);
        Ensure(checkExercise.Type == ExerciseType.MultipleChoice && checkExercise.Options is { Count: > 0 },
            "library check did not resolve to a multiple-choice exercise with options");

        var directory = Path.Combine(Path.GetDirectoryName(primary)!, "mastery-sessions");
        Directory.CreateDirectory(directory);
        var boot = new CoreServices(Path.Combine(directory, "learner.db"), content.ContentRoot);
        bootstraps.Add(boot);
        var store = boot.Store;
        var audio = new AudioPlaybackService();
        try
        {
            var target = new PracticeTarget(inputItem.LessonId, new[] { check.Id }, null, false,
                "a2-u2", null, PracticeSessionKind.Input, "Library");
            var practice = new PracticeViewModel(content, store, new ReviewScheduler(), audio,
                new NavigationService(audio), catalog, new CumulativeSessionSelector(catalog));
            var load = practice.OnNavigatedToAsync(target);
            PumpUntil(() => load.IsCompleted, TimeSpan.FromSeconds(10));
            load.GetAwaiter().GetResult();
            Ensure(practice.QuestionCount == 1 && practice.IsInputSession &&
                   !practice.ReturnToLectureCommand.CanExecute(null),
                "input session did not resolve its library check");
            SetAnswer(practice, checkExercise, CorrectAnswer(checkExercise));
            practice.SubmitCommand.Execute(null);
            Ensure(WaitFor(() => store.GetRecentEvents(500).Any(e =>
                    e.Type == "input.check" && string.Equals(e.ItemId, check.Id, StringComparison.Ordinal) &&
                    e.Detail.Contains("schemaVersion", StringComparison.Ordinal) &&
                    e.Detail.Contains("\"input\"", StringComparison.Ordinal)),
                TimeSpan.FromSeconds(8)),
                "input.check detail was not written in canonical JSON");
            Ensure(store.GetLessonProgress(inputItem.LessonId) is null,
                "input session created or completed a lesson");
            DiagnosticOutput.WriteLine("  PASS mastery: library check writes item event without lesson completion");

            var selector = new CumulativeSessionSelector(catalog);
            var session = selector.Build(unit.Id, unit.CumulativeCheck!.Id, DateTime.UtcNow);
            Ensure(session.Items.Count > 0 && session.Items.All(i =>
                    i.Exercise.Type != ExerciseType.Writing),
                "cumulative session included a non-auto-graded item");
            var cumulativeTarget = new PracticeTarget(session.Items[0].LessonId,
                session.Items.Select(i => i.Exercise.Id).ToList(), null, false,
                unit.Id, unit.CumulativeCheck.Id, PracticeSessionKind.Cumulative, "Diagnostics");
            var cumulative = new PracticeViewModel(content, store, new ReviewScheduler(), audio,
                new NavigationService(audio), catalog, selector);
            var cumulativeLoad = cumulative.OnNavigatedToAsync(cumulativeTarget);
            PumpUntil(() => cumulativeLoad.IsCompleted, TimeSpan.FromSeconds(10));
            cumulativeLoad.GetAwaiter().GetResult();
            var first = session.Items[0].Exercise;
            SetAnswer(cumulative, first, CorrectAnswer(first));
            cumulative.SubmitCommand.Execute(null);
            Ensure(WaitFor(() => store.GetRecentEvents(500).Any(e => e.Type == "cumulative.review"),
                TimeSpan.FromSeconds(8)),
                "cumulative.review event was not written");
            Ensure(store.GetLessonProgress(session.Items[0].LessonId) is null,
                "cumulative session created or completed a lesson");
            DiagnosticOutput.WriteLine("  PASS mastery: cumulative session writes events without lesson completion");

            // All new event types must survive export/restore.
            string Detail(string kind, string outcome, string? artefactRef = null)
                => JsonSerializer.Serialize(new
                {
                    schemaVersion = 1,
                    canDoIds = new[] { unit.CanDoGraph![0].Id },
                    sessionKind = kind,
                    outcome,
                    previousReviewedAt = (string?)null,
                    artefactRef,
                    rubricVersion = (string?)null
                }, BackupJson.CreateOptions());
            store.RecordEvent(new EventRecord(Guid.NewGuid().ToString("N"), "input.completed",
                inputItem.LessonId, null, Detail("input", "completed"), DateTime.UtcNow));
            store.RecordEvent(new EventRecord(Guid.NewGuid().ToString("N"), "task.completed",
                unit.Lessons.Last().Id, null, Detail("task", "completed", "note-1"), DateTime.UtcNow));
            store.RecordEvent(new EventRecord(Guid.NewGuid().ToString("N"), "revision.saved",
                unit.Lessons.Last().Id, null, Detail("writing", "completed", "note-2"), DateTime.UtcNow));
            var backupPath = Path.Combine(directory, "mastery-backup.json");
            boot.Backup.Export(backupPath);
            CloseIfDisposable(store);
            var restoredBoot = new CoreServices(Path.Combine(directory, "learner.db"), content.ContentRoot);
            bootstraps.Add(restoredBoot);
            restoredBoot.Backup.Restore(backupPath);
            var types = restoredBoot.Store.GetRecentEvents(500).Select(e => e.Type).ToHashSet(StringComparer.Ordinal);
            Ensure(types.Contains("input.check") && types.Contains("input.completed") &&
                   types.Contains("cumulative.review") && types.Contains("task.completed") &&
                   types.Contains("revision.saved"),
                "backup/restore lost a mastery event type");
            DiagnosticOutput.WriteLine("  PASS mastery: export/restore round-trip after all new event types");

            // Artefact notes on the same lesson/null block must not collapse into one row.
            var artefactBoot = new CoreServices(Path.Combine(directory, "artefacts.db"), content.ContentRoot);
            bootstraps.Add(artefactBoot);
            var artefactLessonId = unit.Lessons.Last().Id;
            var firstArtefact = new NoteRecord(Guid.NewGuid().ToString("N"), artefactLessonId, null,
                "revision one", DateTime.UtcNow);
            var secondArtefact = new NoteRecord(Guid.NewGuid().ToString("N"), artefactLessonId, null,
                "revision two", DateTime.UtcNow.AddSeconds(1));
            artefactBoot.Store.SaveArtefactNote(firstArtefact);
            artefactBoot.Store.SaveArtefactNote(secondArtefact);
            CloseIfDisposable(artefactBoot);
            var artefactReopen = new CoreServices(Path.Combine(directory, "artefacts.db"), content.ContentRoot);
            bootstraps.Add(artefactReopen);
            var artefactNotes = artefactReopen.Store.GetNotes()
                .Where(n => n.LessonId == artefactLessonId && n.BlockId is null).ToList();
            Ensure(firstArtefact.Id != secondArtefact.Id &&
                   artefactNotes.Any(n => n.Id == firstArtefact.Id && n.Text == "revision one") &&
                   artefactNotes.Any(n => n.Id == secondArtefact.Id && n.Text == "revision two"),
                "artefact notes on the same lesson/null block did not survive as distinct rows");

            // Oracle P1-1: a real L6 Writing revision attributes to its can-do descriptor.
            var revisionBoot = new CoreServices(Path.Combine(directory, "revision.db"), content.ContentRoot);
            bootstraps.Add(revisionBoot);
            var l6 = unit.Lessons.Last();
            var writing = l6.Exercises.First(e =>
                string.Equals(e.Id, "a2-u2-l6-ex-writ-02", StringComparison.Ordinal));
            var evidenceBefore = new MasteryEvidenceService(catalog, revisionBoot.Store)
                .Evaluate(unit.Id, DateTime.UtcNow, Array.Empty<RecordingEvidence>());
            var beforeCount = evidenceBefore.Descriptors
                .First(d => d.CanDoId == "a2-u2-can-06").Counts.Artefacts;
            var revisionTarget = new PracticeTarget(l6.Id, Array.Empty<string>(), null, false,
                unit.Id, null, PracticeSessionKind.Lesson, "Path");
            var revisionPractice = new PracticeViewModel(content, revisionBoot.Store, new ReviewScheduler(), audio,
                new NavigationService(audio), catalog, new CumulativeSessionSelector(catalog));
            var revisionLoad = revisionPractice.OnNavigatedToAsync(revisionTarget);
            PumpUntil(() => revisionLoad.IsCompleted, TimeSpan.FromSeconds(10));
            revisionLoad.GetAwaiter().GetResult();
            var revisionIndex = revisionPractice.IsComplete ? -1 : 0;
            var revisionQuestions = typeof(PracticeViewModel).GetField("_questions",
                BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(revisionPractice) as List<Exercise>;
            if (revisionQuestions is not null)
                revisionIndex = revisionQuestions.FindIndex(e => string.Equals(e.Id, writing.Id, StringComparison.Ordinal));
            Ensure(revisionIndex >= 0, "L6 Writing exercise was not loaded for the revision check");
            typeof(PracticeViewModel).GetField("_index", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(revisionPractice, revisionIndex);
            revisionPractice.RevisionText = "A revised summary with one checked detail.";
            revisionPractice.SaveRevisionCommand.Execute(null);
            var revisionQueue = typeof(PracticeViewModel).GetField("_writeQueue",
                BindingFlags.Instance | BindingFlags.NonPublic);
            PumpUntil(() => revisionQueue?.GetValue(revisionPractice) is Task write && write.IsCompleted,
                TimeSpan.FromSeconds(10));
            PumpUntil(() => true, TimeSpan.FromMilliseconds(50));
            var revisionEvent = revisionBoot.Store.GetRecentEvents(500)
                .First(e => e.Type == "revision.saved");
            Ensure(revisionEvent.ItemId is null &&
                   revisionEvent.Detail.Contains("a2-u2-can-06", StringComparison.Ordinal),
                "revision.saved did not carry the Writing exercise can-do IDs");
            var evidenceAfter = new MasteryEvidenceService(catalog, revisionBoot.Store)
                .Evaluate(unit.Id, DateTime.UtcNow, Array.Empty<RecordingEvidence>());
            var afterCount = evidenceAfter.Descriptors
                .First(d => d.CanDoId == "a2-u2-can-06").Counts.Artefacts;
            Ensure(afterCount > beforeCount,
                "saved Writing revision did not increase the descriptor artefact count");
            DiagnosticOutput.WriteLine("  PASS mastery: Writing revision attributes to can-do and increases artefacts");

            // Receptive input completion counts as an artefact; productive/mediation does not.
            var artefactBootMode = new CoreServices(Path.Combine(directory, "modes.db"), content.ContentRoot);
            bootstraps.Add(artefactBootMode);
            var receptive = unit.CanDoGraph!.First(d => d.Mode == FrenchLearningApp.Core.Models.CanDoActivityMode.Reception);
            var productive = unit.CanDoGraph!.First(d => d.Mode is FrenchLearningApp.Core.Models.CanDoActivityMode.Production
                or FrenchLearningApp.Core.Models.CanDoActivityMode.Mediation);
            string ArtefactDetail(string id) => JsonSerializer.Serialize(new
            {
                schemaVersion = 1,
                canDoIds = new[] { id },
                sessionKind = "input",
                outcome = "completed",
                previousReviewedAt = (string?)null,
                artefactRef = (string?)null,
                rubricVersion = (string?)null
            }, BackupJson.CreateOptions());
            EvidenceCounts ReadCounts(string descriptorId)
            {
                var report = new MasteryEvidenceService(catalog, artefactBootMode.Store)
                    .Evaluate(unit.Id, DateTime.UtcNow, Array.Empty<RecordingEvidence>());
                return report.Descriptors.First(d => d.CanDoId == descriptorId).Counts;
            }
            var receptiveBefore = ReadCounts(receptive.Id).Artefacts;
            var productiveBefore = ReadCounts(productive.Id).Artefacts;
            artefactBootMode.Store.RecordEvent(new EventRecord(Guid.NewGuid().ToString("N"),
                "input.completed", unit.Lessons.First().Id, null, ArtefactDetail(receptive.Id), DateTime.UtcNow));
            artefactBootMode.Store.RecordEvent(new EventRecord(Guid.NewGuid().ToString("N"),
                "input.completed", unit.Lessons.First().Id, null, ArtefactDetail(productive.Id), DateTime.UtcNow));
            Ensure(ReadCounts(receptive.Id).Artefacts > receptiveBefore &&
                   ReadCounts(productive.Id).Artefacts == productiveBefore,
                "receptive/productive artefact attribution from input.completed was wrong");
            DiagnosticOutput.WriteLine("  PASS mastery: receptive artefacts count, productive artefacts do not");
            DiagnosticOutput.WriteLine("  PASS mastery: artefact notes keep distinct IDs and texts after reopen");

            // A due library check is visible in Review with its options.
            var dueBoot = new CoreServices(Path.Combine(directory, "due.db"), content.ContentRoot);
            bootstraps.Add(dueBoot);
            var dueStore = dueBoot.Store;
            var prior = new ReviewScheduler().Apply(null, check.Skill, ReviewOutcome.Failed, DateTime.UtcNow.AddDays(-1))
                with { ItemId = check.Id, DueAt = DateTime.UtcNow.AddMinutes(-1) };
            dueStore.SaveItemProgress(prior);
            var review = new ReviewViewModel(content, dueStore, new ReviewScheduler(), audio,
                new NavigationService(audio), catalog);
            var reviewLoad = review.OnNavigatedToAsync(null);
            PumpUntil(() => reviewLoad.IsCompleted, TimeSpan.FromSeconds(10));
            reviewLoad.GetAwaiter().GetResult();
            Ensure(review.DueItems.Any(c => c.ItemId == check.Id && c.Options is { Count: > 0 }),
                "due library check did not expose a prompt and options in Review");
            DiagnosticOutput.WriteLine("  PASS mastery: due library check resolves prompt and options");
        }
        finally
        {
            audio.Close();
            audio.Dispose();
        }
    }

    /// <summary>Startup override validation must reject relative and UNC data directories.</summary>
    private static void CheckInvalidDataOverrides()
    {
        var variable = LearnerDataPaths.DataDirectoryOverrideVariable;
        var original = Environment.GetEnvironmentVariable(variable);
        var relativeRejected = false;
        var uncRejected = false;
        try
        {
            Environment.SetEnvironmentVariable(variable, "relative-data-dir");
            try { LearnerDataPaths.ResolveDatabasePath(); }
            catch (InvalidOperationException) { relativeRejected = true; }

            Environment.SetEnvironmentVariable(variable, @"\\intranet\shared\lesson-data");
            try { LearnerDataPaths.ResolveDatabasePath(); }
            catch (InvalidOperationException) { uncRejected = true; }
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, original);
        }
        Ensure(relativeRejected && uncRejected,
            "invalid relative or UNC FRENCH_LEARNING_DATA_DIR overrides were accepted");
        DiagnosticOutput.WriteLine("  PASS pass6c: invalid relative and UNC data overrides rejected");

        var databasePath = LearnerDataPaths.ResolveDatabasePath();
        DiagnosticOutput.WriteLine($"pass6c redaction probe: {databasePath}");
        var logPath = Path.Combine(Path.GetDirectoryName(databasePath)!, "diagnostics.log");
        var lastLine = File.ReadAllLines(logPath).LastOrDefault() ?? string.Empty;
        Ensure(lastLine.Contains("<data-root>", StringComparison.Ordinal) &&
               !lastLine.Contains(databasePath, StringComparison.OrdinalIgnoreCase),
            "diagnostic log did not redact the absolute data root");
    }

    /// <summary>Pass 6B pure-view-model state checks that do not need extra harnesses.</summary>
    private static void CheckPass6bBehavior(
        Lesson lesson, IContentService content, IReviewScheduler scheduler, string primary,
        List<CoreServices> bootstraps)
    {
        var directory = Path.Combine(Path.GetDirectoryName(primary)!, "pass6b");
        Directory.CreateDirectory(directory);
        var boot = new CoreServices(Path.Combine(directory, "learner.db"), content.ContentRoot);
        bootstraps.Add(boot);
        var store = boot.Store;
        var audio = new AudioPlaybackService();
        try
        {
            var placement = new PlacementViewModel(content, new NavigationService(audio));
            Ensure(string.IsNullOrEmpty(placement.ResultText) && !placement.IsComplete &&
                   !placement.HasCurrentQuestion && placement.AnswerReview.Count == 0,
                "placement showed a result before completion");
            var placementLoad = placement.OnNavigatedToAsync(null);
            PumpUntil(() => placementLoad.IsCompleted, TimeSpan.FromSeconds(10));
            placementLoad.GetAwaiter().GetResult();
            Ensure(string.IsNullOrEmpty(placement.ResultText) && !placement.IsComplete &&
                   placement.AnswerReview.Count == 0,
                "placement result appeared before the sample was completed");
            if (placement.HasCurrentQuestion)
            {
                var firstId = placement.CurrentQuestion!.Id;
                placement.UserAnswer = "trial answer";
                placement.SubmitCommand.Execute(null);
                Ensure(placement.CanGoBack && placement.AnswerReview.Count == 1,
                    "placement did not record the answered item for review");
                placement.PreviousCommand.Execute(null);
                Ensure(placement.HasCurrentQuestion && placement.CurrentQuestion!.Id == firstId &&
                       placement.UserAnswer == "trial answer" && placement.AnswerReview.Count == 0,
                    "Previous did not restore the prior placement question and answer");
                var guard = 0;
                while (placement.HasCurrentQuestion && guard++ < 12)
                    placement.SkipCommand.Execute(null);
                Ensure(placement.IsComplete && !placement.HasCurrentQuestion &&
                       placement.CurrentQuestion is null && !string.IsNullOrWhiteSpace(placement.ResultText),
                    "placement did not complete with a result and a hidden question card");
                DiagnosticOutput.WriteLine("  PASS pass6b: placement empty result, Previous restore, result only on completion");
            }

            var search = new SearchViewModel(content, store, new NavigationService(audio), audio);
            Ensure(search.SearchExamples.Count == 3 && search.RecentSearches.Count == 0,
                "search examples or initial recents are wrong");
            search.SearchText = "bonjour";
            search.SearchCommand.Execute(null);
            Ensure(search.HasSearched && search.RecentSearches.Count == 1 &&
                   search.RecentSearches[0] == "bonjour",
                "search did not record the query");
            search.ClearCommand.Execute(null);
            Ensure(!search.HasSearched && !search.HasResults && search.SearchText.Length == 0 &&
                   search.ResultCountText.Length == 0 && search.RecentSearches.Count == 1,
                "Clear did not reset search state while keeping session recents");
            for (var i = 0; i < 7; i++)
                search.RunRecentCommand.Execute($"query-{i}");
            Ensure(search.RecentSearches.Count == 5, "recent searches were not capped at five");
            DiagnosticOutput.WriteLine("  PASS pass6b: search examples, deduplicated recents cap, clear state");

            store.RecordEvent(new EventRecord(Guid.NewGuid().ToString("N"), "smoke.event",
                lesson.Id, idsForEvent(lesson), "readable activity", DateTime.UtcNow));
            var progress = new ProgressViewModel(content, store, scheduler,
                new NavigationService(audio), new DialogService());
            var progressLoad = progress.OnNavigatedToAsync(null);
            PumpUntil(() => progressLoad.IsCompleted, TimeSpan.FromSeconds(10));
            progressLoad.GetAwaiter().GetResult();
            Ensure(progress.RecentEvents.Count > 0 &&
                   progress.RecentEvents.All(e => !string.IsNullOrWhiteSpace(e.WhenText) &&
                       !string.IsNullOrWhiteSpace(e.Type) &&
                       !string.IsNullOrWhiteSpace(e.LessonTitle)),
                "progress events were not mapped to readable lesson-linked rows");
            DiagnosticOutput.WriteLine("  PASS pass6b: progress events mapped to readable lesson-linked rows");
        }
        finally
        {
            audio.Close();
            audio.Dispose();
        }
    }

    private static string idsForEvent(Lesson lesson) => lesson.Exercises.Count > 0
        ? lesson.Exercises[0].Id
        : lesson.Id;

    /// <summary>Learner-controlled cells must never be interpreted as spreadsheet formulas.</summary>
    private static void CheckCsvSanitization(string exports)
    {
        var path = Path.Combine(exports, "sanitized.csv");
        var hostile = new ItemMasteryRow(
            "=cmd|'/c calc'!A0", Skill.Meaning, "  +SUM(1,1)", CefrLevel.A1,
            "\t-2+2", 3, true, false, DateTime.UtcNow);
        var skill = new SkillMasteryRow(Skill.Meaning, 1, 1, 0, 3.5, "  @ guidance");
        var level = new LevelMasteryRow(CefrLevel.A1, 1, 1, 0, 3.5);
        LearnerExports.WriteProgressCsv(path, new[] { hostile }, new[] { skill }, new[] { level });
        var bytes = File.ReadAllBytes(path);
        Ensure(!(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF),
            "CSV export wrote a UTF-8 BOM");
        var text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
            .GetString(bytes);
        Ensure(text.Contains("'=cmd", StringComparison.Ordinal) &&
               text.Contains("'  +SUM(1,1)", StringComparison.Ordinal) &&
               text.Contains("'\t-2+2", StringComparison.Ordinal) &&
               text.Contains("'  @ guidance", StringComparison.Ordinal),
            "CSV formula/control prefixes were not neutralised");
        DiagnosticOutput.WriteLine("  PASS pass6a: CSV formula/control prefixes neutralised; UTF-8 without BOM");
    }

    /// <summary>Headless check that review answers stay hidden until an explicit reveal.</summary>
    private static void CheckReviewReveal(
        Lesson lesson, IContentService content, IReviewScheduler scheduler, string primary,
        DateTime now, List<CoreServices> bootstraps)
    {
        var directory = Path.Combine(Path.GetDirectoryName(primary)!, "review");
        Directory.CreateDirectory(directory);
        var boot = new CoreServices(Path.Combine(directory, "learner.db"), content.ContentRoot);
        bootstraps.Add(boot);
        var store = boot.Store;
        var exercise = lesson.Exercises.First(e => e.Type != ExerciseType.Writing);
        store.SaveItemProgress((scheduler.Apply(null, exercise.Skill, ReviewOutcome.Failed, now)
            with { ItemId = exercise.Id }));
        var audio = new AudioPlaybackService();
        try
        {
            var review = new ReviewViewModel(content, store, scheduler, audio,
                new NavigationService(audio), new MasteryCatalog(content));
            var load = review.OnNavigatedToAsync(null);
            PumpUntil(() => load.IsCompleted, TimeSpan.FromSeconds(10));
            load.GetAwaiter().GetResult();
            Ensure(review.CurrentItem is not null && !review.IsEmpty,
                "review did not load the due item");
            Ensure(!review.IsAnswerRevealed && string.IsNullOrEmpty(review.VisibleAnswer) &&
                   !review.AgainCommand.CanExecute(null) && !review.GoodCommand.CanExecute(null) &&
                   review.RevealAnswerCommand.CanExecute(null),
                "review answer was exposed or ratings were enabled before reveal");
            review.RevealAnswerCommand.Execute(null);
            Ensure(review.IsAnswerRevealed && review.VisibleAnswer == review.CurrentItem!.Answer &&
                   review.AgainCommand.CanExecute(null) && review.GoodCommand.CanExecute(null) &&
                   !review.RevealAnswerCommand.CanExecute(null),
                "reveal did not show the answer and enable ratings");
            review.AgainCommand.Execute(null);
            Ensure(WaitFor(() => store.GetRecentEvents(500).Any(e =>
                    e.Type == "review.answer" &&
                    string.Equals(e.ItemId, exercise.Id, StringComparison.Ordinal) &&
                    e.Detail.Contains("Failed", StringComparison.Ordinal)), TimeSpan.FromSeconds(8)),
                "review Again did not record a Failed answer event");
            PumpUntil(() => review.CurrentItem is null && review.IsEmpty, TimeSpan.FromSeconds(8));
            Ensure(review.IsEmpty && !review.IsAnswerRevealed && string.IsNullOrEmpty(review.VisibleAnswer),
                "review did not reset the hidden answer after the item was answered");
            DiagnosticOutput.WriteLine("  PASS pass6a: review answer hidden until reveal; Again recorded and reset");
        }
        finally
        {
            audio.Close();
            audio.Dispose();
        }
    }

    /// <summary>Headless check that the visible transcript follows mode and current block.</summary>
    private static void CheckTranscriptModes(
        Lesson lesson, IContentService content, string primary, List<CoreServices> bootstraps)
    {
        var directory = Path.Combine(Path.GetDirectoryName(primary)!, "transcript");
        Directory.CreateDirectory(directory);
        var boot = new CoreServices(Path.Combine(directory, "learner.db"), content.ContentRoot);
        bootstraps.Add(boot);
        var store = boot.Store;
        store.SaveSettings(new AppSettings(1.0, true, true, "System", 1000, 700,
            0.8, 1.0, TranscriptDisplayMode.Full, false));
        var audio = new AudioPlaybackService();
        try
        {
            var lecture = new LectureViewModel(
                content, store, audio, new DialogService(), new NavigationService(audio));
            Ensure(!lecture.HasLesson && !lecture.CanControlAudio,
                "lecture reported lesson/audio state before a lesson was loaded");
            var load = lecture.OnNavigatedToAsync(lesson.Id);
            PumpUntil(() => load.IsCompleted, TimeSpan.FromSeconds(10));
            load.GetAwaiter().GetResult();
            Ensure(lecture.HasLesson && lecture.CanControlAudio,
                "loaded lecture did not expose lesson and audio control");
            Ensure(lecture.Blocks.Count > 0 &&
                   lecture.VisibleTranscriptBlocks.Count == lecture.Blocks.Count,
                "Full transcript did not show every block");
            lecture.TranscriptMode = TranscriptDisplayMode.CurrentSegment;
            Ensure(lecture.VisibleTranscriptBlocks.Count == 1 &&
                   ReferenceEquals(lecture.VisibleTranscriptBlocks[0], lecture.CurrentBlock) &&
                   lecture.IsCurrentSegmentTranscript && !lecture.IsFullTranscript,
                "Current-segment transcript did not collapse to the current block");
            var setBlock = typeof(LectureViewModel).GetMethod("SetBlockIndex",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Ensure(setBlock is not null, "SetBlockIndex helper is missing");
            var next = Math.Min(1, lecture.Blocks.Count - 1);
            if (next > lecture.CurrentBlockIndex)
            {
                setBlock!.Invoke(lecture, new object[] { next, true, false });
                Ensure(lecture.VisibleTranscriptBlocks.Count == 1 &&
                       ReferenceEquals(lecture.VisibleTranscriptBlocks[0], lecture.CurrentBlock) &&
                       lecture.CurrentBlockIndex == next,
                    "visible transcript did not follow the current block");
            }
            lecture.TranscriptMode = TranscriptDisplayMode.Full;
            Ensure(lecture.VisibleTranscriptBlocks.Count == lecture.Blocks.Count,
                "switching back to Full did not restore every block");
            DiagnosticOutput.WriteLine("  PASS pass6a: Full/CurrentSegment transcript follows the current block");
        }
        finally
        {
            audio.Close();
            audio.Dispose();
        }
    }

    /// <summary>Isolated settings validation, event-only data, recording guards, and recovery checks.</summary>
    private static void CheckSettingsAndRecoveryStore(
        SmokeIds ids, Lesson lesson, IContentService content, string primary, DateTime now,
        List<CoreServices> bootstraps)
    {
        var root = Path.GetDirectoryName(primary)!;
        var pass5 = Path.Combine(root, "pass5");
        System.IO.Directory.CreateDirectory(pass5);
        var boot = new CoreServices(Path.Combine(pass5, "learner.db"),
            Path.Combine(AppContext.BaseDirectory, "content"));
        bootstraps.Add(boot);
        var store = boot.Store;

        // Settings form validates and clamps unreadable/out-of-range stored values.
        var badSettings = new AppSettings(
            PlaybackRate: double.PositiveInfinity, WindowWidth: -9, WindowHeight: double.NaN,
            PlaybackVolume: 2, TextScale: 9, TranscriptMode: (TranscriptDisplayMode)99, ReduceMotion: true);
        var form = new SettingsForm(badSettings);
        var corrected = form.ToAppSettings();
        Ensure(form.WasCorrected && form.PlaybackVolume <= 1 && form.TextScale <= 1.4 &&
               form.WindowWidth >= 1 && form.WindowHeight > 0 &&
               double.IsFinite(corrected.PlaybackRate) && double.IsFinite(corrected.WindowHeight) &&
               corrected.TranscriptMode == TranscriptDisplayMode.Full,
            "SettingsForm did not visibly clamp invalid stored settings");
        var validSettings = new AppSettings(1.0, true, true, "System", 1000, 700,
            0.35, 1.2, TranscriptDisplayMode.CurrentSegment, true);
        store.SaveSettings(validSettings);
        var roundTrip = store.GetSettings();
        Ensure(Math.Abs(roundTrip.PlaybackVolume - 0.35) < 0.001 &&
               Math.Abs(roundTrip.TextScale - 1.2) < 0.001 &&
               roundTrip.TranscriptMode == TranscriptDisplayMode.CurrentSegment && roundTrip.ReduceMotion,
            "New settings did not round-trip through the store");
        DiagnosticOutput.WriteLine("  PASS pass5: settings range validation and round-trip");

        // The startup gate must reject malformed content and surface the validator's errors.
        try
        {
            AppServices.EnsureContentValid(content, new RejectingValidator());
            throw new SmokeException("startup validation accepted malformed content");
        }
        catch (InvalidOperationException ex) when (
            ex.Message.Contains("simulated malformed content", StringComparison.Ordinal))
        {
            DiagnosticOutput.WriteLine("  PASS pass6a: startup validation rejected malformed content with errors");
        }

        // Speaking self-assessment is event-only and stays backup-valid.
        var speaking = lesson.Speaking?.FirstOrDefault();
        if (speaking is not null)
        {
            store.RecordEvent(new EventRecord(Guid.NewGuid().ToString("N"), "speaking.assessment",
                lesson.Id, speaking.Id, "2/3 checklist items", now));
            Ensure(store.GetItemProgress(speaking.Id) is null,
                "Speaking assessment created item progress");
            var backupPath = Path.Combine(pass5, "speaking-backup.json");
            boot.Backup.Export(backupPath);
            Ensure(File.Exists(backupPath) && new FileInfo(backupPath).Length > 0,
                "Speaking event made the backup invalid or empty");
            DiagnosticOutput.WriteLine("  PASS pass5: speaking event is backup-valid with no item progress");
        }

        // Deleting notes is transactional and event-free.
        store.SaveNote(new NoteRecord("pass5-note", ids.LessonId, ids.BlockId, "to delete", now));
        var eventCountBefore = store.GetRecentEvents(500).Count;
        store.DeleteAllNotes();
        Ensure(store.GetNotes().Count == 0 && store.GetRecentEvents(500).Count == eventCountBefore,
            "DeleteAllNotes was not event-free");
        DiagnosticOutput.WriteLine("  PASS pass5: DeleteAllNotes cleared notes without an event");

        // Recording paths are an index allowlist; content identity never depends on them.
        var recordingsDirectory = Path.Combine(pass5, "recordings");
        var index = new RecordingIndexStore(recordingsDirectory);
        var versionBefore = content.ContentVersion;
        System.IO.Directory.CreateDirectory(recordingsDirectory);
        var validWav = Path.Combine(recordingsDirectory, "valid.wav");
        using (var pcm = new MemoryStream(new byte[32000])) // 1 second of mono 16-bit 16 kHz silence
            RecordingIndexStore.WriteWav(validWav, pcm, TimeSpan.FromSeconds(1));
        var entry = index.Add("pass5-task", TimeSpan.FromSeconds(1), validWav);
        Ensure(index.TryResolve(entry.FileName, out _, out _, out _) &&
               !index.TryResolve("../valid.wav", out _, out _, out _) &&
               !index.TryResolve("C:\\temp\\valid.wav", out _, out _, out _) &&
               !index.TryResolve(new string('a', 121) + ".wav", out _, out _, out _),
            "Recording path validation accepted traversal, rooted, or overlong entries");
        var oversized = Path.Combine(recordingsDirectory, "oversized.wav");
        using (var stream = new FileStream(oversized, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            stream.SetLength(RecordingIndexStore.MaxFileBytes + 1);
        index.Save(new[]
        {
            new RecordingEntry("oversized", DateTime.UtcNow, 1, "pass5-task", "oversized.wav")
        });
        Ensure(!index.TryResolve("oversized.wav", out _, out _, out _),
            "Recording path validation accepted an oversized file");
        File.WriteAllText(index.IndexPath, "not json");
        index.Load(out var indexNotice);
        Ensure(!string.IsNullOrWhiteSpace(indexNotice), "A malformed recording index was silent");
        Ensure(string.Equals(versionBefore, content.ContentVersion, StringComparison.Ordinal),
            "Recording files changed the content version");
        DiagnosticOutput.WriteLine("  PASS pass5: recording index/path/size guards and unchanged content version");

        // Confirmed corruption quarantines files and a fresh database remains usable.
        var corruptDirectory = Path.Combine(root, "corrupt");
        System.IO.Directory.CreateDirectory(corruptDirectory);
        var corruptDb = Path.Combine(corruptDirectory, "learner.db");
        File.WriteAllBytes(corruptDb, Encoding.UTF8.GetBytes("this is not a sqlite database"));
        var recovery = DatabaseRecovery.EnsureHealthy(corruptDb);
        Ensure(recovery.WasQuarantined && !string.IsNullOrWhiteSpace(recovery.QuarantinedPath) &&
               File.Exists(recovery.QuarantinedPath),
            "Confirmed corruption did not quarantine the database");
        var freshBoot = new CoreServices(corruptDb, Path.Combine(AppContext.BaseDirectory, "content"));
        bootstraps.Add(freshBoot);
        Ensure(freshBoot.Store.GetSettings().PlaybackRate == 1.0,
            "Fresh database after quarantine is not usable");
        DiagnosticOutput.WriteLine("  PASS pass5: confirmed corruption quarantined and fresh database opened");

        // Reset is non-silent for recordings and clears notes with the learner state.
        index.Save(new[] { entry });
        var recorder = new AudioRecordingService(recordingsDirectory);
        try
        {
            var retained = recorder.DeleteAll();
            store.SaveNote(new NoteRecord("pass5-note-reset", ids.LessonId, ids.BlockId, "cleared", now));
            store.ResetAll();
            Ensure(store.GetNotes().Count == 0 && retained.Count > 0 &&
                   recorder.StatusText.Contains("moved", StringComparison.OrdinalIgnoreCase),
                "Reset did not clear notes and report retained recordings");
            DiagnosticOutput.WriteLine("  PASS pass5: reset cleared notes and reported retained recordings");
        }
        finally
        {
            recorder.Dispose();
        }
    }

    /// <summary>Isolated notes, bookmarks, all-item ordering, and reset semantics checks.</summary>
    private static void CheckLearnerDataSemantics(
        SmokeIds ids, IReviewScheduler scheduler, string primary, DateTime now,
        List<CoreServices> bootstraps)
    {
        var extras = Path.Combine(Path.GetDirectoryName(primary)!, "pass3-extras");
        Directory.CreateDirectory(extras);
        var boot = new CoreServices(Path.Combine(extras, "learner.db"),
            Path.Combine(AppContext.BaseDirectory, "content"));
        bootstraps.Add(boot);
        var store = boot.Store;

        // Notes reuse the existing ID for the same lesson/block pair and can be edited/deleted.
        var firstNote = new NoteRecord("pass3-note-a", ids.LessonId, ids.BlockId, "first text", now);
        var editedNote = new NoteRecord("pass3-note-b", ids.LessonId, ids.BlockId, "edited text", now.AddSeconds(1));
        store.SaveNote(firstNote);
        store.SaveNote(editedNote);
        var notes = store.GetNotes().Where(n => n.LessonId == ids.LessonId && n.BlockId == ids.BlockId).ToList();
        Ensure(notes.Count == 1 && notes[0].Id == firstNote.Id && notes[0].Text == editedNote.Text,
            "SaveNote did not reuse the existing note ID for the same lesson/block pair");
        store.DeleteNote(notes[0].Id);
        Ensure(store.GetNotes().All(n => n.Id != firstNote.Id), "DeleteNote did not remove the edited note");
        DiagnosticOutput.WriteLine("  PASS pass3: note edit reuses pair ID and delete removes it");

        // Bookmark re-add is idempotent for the same pair; delete removes it.
        var firstBookmark = new BookmarkRecord("pass3-bookmark-a", ids.LessonId, ids.BlockId, now);
        var secondBookmark = new BookmarkRecord("pass3-bookmark-b", ids.LessonId, ids.BlockId, now.AddSeconds(1));
        store.SaveBookmark(firstBookmark);
        store.SaveBookmark(secondBookmark);
        var bookmarks = store.GetBookmarks()
            .Where(b => b.LessonId == ids.LessonId && b.BlockId == ids.BlockId).ToList();
        Ensure(bookmarks.Count == 1 && bookmarks[0].Id == firstBookmark.Id,
            "SaveBookmark re-add duplicated the lesson/block pair");
        store.DeleteBookmark(bookmarks[0].Id);
        Ensure(store.GetBookmarks().All(b => b.Id != firstBookmark.Id), "DeleteBookmark did not remove the pair");
        DiagnosticOutput.WriteLine("  PASS pass3: bookmark re-add is idempotent and delete removes the pair");

        // All-item query and strict item reset with no event and no insert for missing IDs.
        var resetTime = now.AddMinutes(1);
        var low = scheduler.Apply(null, Skill.Meaning, ReviewOutcome.Failed, now) with { ItemId = ids.DueItemId };
        var high = scheduler.Apply(null, Skill.Meaning, ReviewOutcome.PassedFirstAttempt, now)
            with { ItemId = ids.ReviewedItemId, DueAt = now.AddDays(1) };
        store.SaveItemProgress(high);
        store.SaveItemProgress(low);
        var allItems = store.GetAllItemProgress();
        Ensure(allItems.Count == 2 && allItems[0].ItemId == low.ItemId && allItems[1].ItemId == high.ItemId,
            "GetAllItemProgress did not order by skill, confidence, and item ID");
        store.ResetItemProgress(ids.ReviewedItemId, resetTime);
        var resetItem = store.GetItemProgress(ids.ReviewedItemId);
        Ensure(resetItem is not null && resetItem.ItemId == ids.ReviewedItemId &&
               resetItem.Skill == high.Skill && resetItem.Confidence == 0 && resetItem.Repetitions == 0 &&
               resetItem.IntervalDays == 0 && resetItem.LastReviewedAt is null &&
               Near(resetItem.DueAt, resetTime),
            "ResetItemProgress did not strictly reset the existing row");
        Ensure(store.GetRecentEvents(100).Count == 0, "ResetItemProgress created a review event");
        store.ResetItemProgress("pass3-missing-item", resetTime);
        Ensure(store.GetItemProgress("pass3-missing-item") is null, "ResetItemProgress inserted a missing item");
        DiagnosticOutput.WriteLine("  PASS pass3: GetAllItemProgress ordering and strict ResetItemProgress semantics");

        // ResetAll also clears notes and bookmarks in this isolated database.
        store.SaveNote(new NoteRecord("pass3-note-c", ids.LessonId, ids.BlockId, "cleared", now));
        store.SaveBookmark(new BookmarkRecord("pass3-bookmark-c", ids.LessonId, ids.BlockId, now));
        store.ResetAll();
        Ensure(store.GetNotes().Count == 0 && store.GetBookmarks().Count == 0,
            "ResetAll did not clear notes and bookmarks");
        DiagnosticOutput.WriteLine("  PASS pass3: ResetAll cleared organization data in the isolated database");
    }

    private static void ExercisePractice(
        Lesson lesson, IContentService content, IReviewScheduler scheduler, ILearnerStore store,
        List<CoreServices> bootstraps)
    {
        DiagnosticOutput.WriteLine("CHECK practice: exercise loop against the isolated store");
        foreach (var type in Enum.GetValues<ExerciseType>())
        {
            var exercise = lesson.Exercises.FirstOrDefault(e => e.Type == type);
            if (exercise is null)
                throw new SmokeException($"content has no {type} exercise");
            var variant = AnswerNormalizer.Normalize(exercise.Answer).ToUpperInvariant() + "  !?";
            if (!AnswerNormalizer.Matches(variant, exercise) ||
                AnswerNormalizer.Matches("not-the-answer", exercise))
                throw new SmokeException($"AnswerNormalizer failed for {type}");
        }
        DiagnosticOutput.WriteLine("  PASS normalizer: all eight exercise types");

        var audio = new AudioPlaybackService();
        try
        {
        var emptyPractice = new PracticeViewModel(content, store, scheduler, audio, new NavigationService(audio),
                new MasteryCatalog(content), new CumulativeSessionSelector(new MasteryCatalog(content)));
        var emptyLoad = emptyPractice.OnNavigatedToAsync(null);
        PumpUntil(() => emptyLoad.IsCompleted, TimeSpan.FromSeconds(10));
        emptyLoad.GetAwaiter().GetResult();
        Ensure(!emptyPractice.HasQuestion && !emptyPractice.HasAudio,
            "practice without a lesson still reports a question or audio");
        DiagnosticOutput.WriteLine("  PASS pass6b: no-lesson practice has no question or audio");

        var practice = new PracticeViewModel(content, store, scheduler, audio, new NavigationService(audio),
                new MasteryCatalog(content), new CumulativeSessionSelector(new MasteryCatalog(content)));
        var navigation = practice.OnNavigatedToAsync(lesson.Id);
        PumpUntil(() => navigation.IsCompleted, TimeSpan.FromSeconds(10));
        navigation.GetAwaiter().GetResult();
        Ensure(practice.QuestionCount == lesson.Exercises.Count && practice.QuestionNumber == 1,
            "practice did not load the lesson exercises");

        var first = lesson.Exercises[0];
        var retryExercise = lesson.Exercises[1];
        Ensure(first.Type != ExerciseType.Writing && retryExercise.Type != ExerciseType.Writing,
            "first two exercises must remain auto-graded for retry checks");
        SetAnswer(practice, first, CorrectAnswer(first));
        practice.SubmitCommand.Execute(null);
        Ensure(practice.IsCorrect == true && practice.IsSubmitted && !practice.CanRetry,
            "first-attempt correct answer did not lock the question properly");
        Ensure(WaitFor(() => HasReviewEvent(store, first.Id, ReviewOutcome.PassedFirstAttempt), TimeSpan.FromSeconds(8)),
            "first-attempt correct answer was not recorded as PassedFirstAttempt");
        DiagnosticOutput.WriteLine("  PASS practice: first attempt recorded PassedFirstAttempt");
        practice.NextCommand.Execute(null);

        SetAnswer(practice, retryExercise, "definitely-wrong-" + retryExercise.Id);
        practice.SubmitCommand.Execute(null);
        Ensure(practice.IsCorrect == false && practice.IsSubmitted && practice.CanRetry,
            "wrong first answer did not offer exactly one retry");
        Ensure(WaitFor(() => HasReviewEvent(store, retryExercise.Id, ReviewOutcome.Failed), TimeSpan.FromSeconds(8)),
            "wrong first answer was not recorded as Failed");
        practice.RetryCommand.Execute(null);
        Ensure(!practice.CanRetry && !practice.IsSubmitted && practice.IsCorrect is null &&
               string.IsNullOrEmpty(practice.UserAnswer) && practice.SelectedOption is null,
            $"RetryCommand did not clear the locked answer state (CanRetry={practice.CanRetry}, IsSubmitted={practice.IsSubmitted}, IsCorrect={practice.IsCorrect}, UserAnswer='{practice.UserAnswer}', SelectedOption='{practice.SelectedOption}')");
        SetAnswer(practice, retryExercise, CorrectAnswer(retryExercise));
        practice.SubmitCommand.Execute(null);
        Ensure(practice.IsCorrect == true, "correct retry was not accepted");
        Ensure(WaitFor(() => HasReviewEvent(store, retryExercise.Id, ReviewOutcome.PassedAfterRetry), TimeSpan.FromSeconds(8)),
            "correct retry was not recorded as PassedAfterRetry");
        Ensure(!HasReviewEvent(store, retryExercise.Id, ReviewOutcome.PassedFirstAttempt),
            "retried answer was incorrectly recorded as PassedFirstAttempt");
        DiagnosticOutput.WriteLine("  PASS practice: one retry recorded PassedAfterRetry, never PassedFirstAttempt");
        practice.NextCommand.Execute(null);

        for (var i = 2; i < lesson.Exercises.Count; i++)
        {
            var exercise = lesson.Exercises[i];
            Ensure(practice.QuestionNumber == i + 1, "practice question number drifted");
            if (exercise.Type == ExerciseType.Writing)
            {
                AssertWriting(practice, store, exercise, lesson.Id);
                practice.NextCommand.Execute(null);
                continue;
            }
            SetAnswer(practice, exercise, CorrectAnswer(exercise));
            practice.SubmitCommand.Execute(null);
            Ensure(practice.IsCorrect == true,
                $"practise answer {i + 1} ({exercise.Id}, {exercise.Type}) was not accepted");
            practice.NextCommand.Execute(null);
        }
        var finalEventCount = store.GetRecentEvents(500).Count(e =>
            e.LessonId == lesson.Id && e.ItemId == lesson.Exercises[^1].Id);
        Ensure(WaitFor(() => store.GetLessonProgress(lesson.Id)?.Status == LessonStatus.Completed, TimeSpan.FromSeconds(15)),
            $"final practice answer did not persist LessonStatus.Completed (status {store.GetLessonProgress(lesson.Id)?.Status}, final events {finalEventCount}, practice status '{practice.StatusText}')");
        DiagnosticOutput.WriteLine("  PASS practice: final exercise persisted LessonStatus.Completed");
        Ensure(!practice.HasQuestion && !practice.HasAudio && practice.IsCorrect is null &&
               !practice.IsSubmitted,
            "final practice did not clear to a neutral completion state");
        DiagnosticOutput.WriteLine("  PASS pass6b: final practice is neutral with no question or audio");

        // Final wrong answer with skipped retry: Next must still persist completion.
        // Use a separate isolated database so repeated scheduler writes cannot inflate due dates
        // in the backup snapshot assembled from the primary database.
        var extraDirectory = Path.Combine(Path.GetDirectoryName(store.DatabasePath)!, "practice-extra");
        Directory.CreateDirectory(extraDirectory);
        var extraBoot = new CoreServices(
            Path.Combine(extraDirectory, "learner.db"), Path.Combine(AppContext.BaseDirectory, "content"));
        bootstraps.Add(extraBoot);
        var extraStore = extraBoot.Store;
        extraStore.SaveLessonProgress(new LessonProgressRecord(lesson.Id, LessonStatus.InProgress, 3, DateTime.UtcNow));
        var skippedRetry = new PracticeViewModel(content, extraStore, scheduler, audio, new NavigationService(audio),
                new MasteryCatalog(content), new CumulativeSessionSelector(new MasteryCatalog(content)));
        var secondNavigation = skippedRetry.OnNavigatedToAsync(lesson.Id);
        PumpUntil(() => secondNavigation.IsCompleted, TimeSpan.FromSeconds(10));
        secondNavigation.GetAwaiter().GetResult();
        var autoGraded = lesson.Exercises.Where(e => e.Type != ExerciseType.Writing).ToList();
        Ensure(autoGraded.Count > 0, "content has no auto-graded exercise for the skipped-retry check");
        var last = autoGraded[^1];
        var lastIndex = lesson.Exercises.ToList().IndexOf(last);
        for (var i = 0; i < lastIndex; i++)
        {
            var exercise = lesson.Exercises[i];
            if (exercise.Type == ExerciseType.Writing)
                SetAnswer(skippedRetry, exercise, "A short self-assessed response.");
            else
                SetAnswer(skippedRetry, exercise, CorrectAnswer(exercise));
            skippedRetry.SubmitCommand.Execute(null);
            skippedRetry.NextCommand.Execute(null);
        }
        SetAnswer(skippedRetry, last, "wrong-last-" + last.Id);
        skippedRetry.SubmitCommand.Execute(null);
        Ensure(skippedRetry.IsCorrect == false && skippedRetry.CanRetry,
            "final wrong answer did not offer a retry");
        skippedRetry.NextCommand.Execute(null);
        Ensure(WaitFor(() => extraStore.GetLessonProgress(lesson.Id)?.Status == LessonStatus.Completed, TimeSpan.FromSeconds(15)),
            "Next after a wrong final answer did not persist LessonStatus.Completed");
        DiagnosticOutput.WriteLine("  PASS practice: skipped retry on final wrong answer still persisted Completed");
        }
        finally
        {
            audio.Close();
            audio.Dispose();
        }
    }

    private static void AssertWriting(
        PracticeViewModel practice, ILearnerStore store, Exercise exercise, string lessonId)
    {
        var itemBefore = store.GetItemProgress(exercise.Id);
        var reviewBefore = store.GetRecentEvents(500).Count(e =>
            e.Type == "practice.review" && string.Equals(e.ItemId, exercise.Id, StringComparison.Ordinal));
        SetAnswer(practice, exercise, "A short self-assessed response.");
        practice.SubmitCommand.Execute(null);
        Ensure(practice.IsSubmitted && practice.IsCorrect is null && !practice.CanRetry &&
               practice.IsSelfAssessed && !string.IsNullOrWhiteSpace(practice.ModelAnswer) &&
               practice.Checklist.Count > 0,
            $"Writing {exercise.Id} did not reveal a neutral model/checklist without retry");
        Ensure(!practice.Feedback.Contains("Not quite", StringComparison.OrdinalIgnoreCase) &&
               !practice.Feedback.Contains("Incorrect", StringComparison.OrdinalIgnoreCase),
            "Writing feedback used incorrect/failure wording");
        Ensure(WaitFor(() => store.GetRecentEvents(500).Any(e =>
                e.Type == "practice.writing" && string.Equals(e.ItemId, exercise.Id, StringComparison.Ordinal) &&
                string.Equals(e.LessonId, lessonId, StringComparison.Ordinal)), TimeSpan.FromSeconds(8)),
            $"Writing {exercise.Id} did not record a writing history event");
        Ensure(itemBefore is null && store.GetItemProgress(exercise.Id) is null &&
               store.GetRecentEvents(500).Count(e =>
                   e.Type == "practice.review" && string.Equals(e.ItemId, exercise.Id, StringComparison.Ordinal)) == reviewBefore,
            $"Writing {exercise.Id} created item progress or a review event");
        DiagnosticOutput.WriteLine($"  PASS writing: {exercise.Id} recorded an event with neutral model/checklist and no review state");
    }

    private static string CorrectAnswer(Exercise exercise)
        => exercise.Options is not null
            ? exercise.Options.FirstOrDefault(o => AnswerNormalizer.Matches(o, exercise)) ?? exercise.Answer
            : exercise.Answer;

    private static void SetAnswer(PracticeViewModel practice, Exercise exercise, string answer)
    {
        if (exercise.Options is not null)
            practice.SelectedOption = answer;
        else
            practice.UserAnswer = answer;
    }

    private static bool HasReviewEvent(ILearnerStore store, string itemId, ReviewOutcome outcome)
        => store.GetRecentEvents(500).Any(e =>
            string.Equals(e.ItemId, itemId, StringComparison.Ordinal) &&
            e.Detail.Contains($"{outcome}: {itemId}", StringComparison.Ordinal));

    private static bool WaitFor(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < timeout)
        {
            if (condition())
                return true;
            PumpUntil(() => condition() || deadline.Elapsed >= timeout, TimeSpan.FromMilliseconds(25));
        }
        return condition();
    }

    private static void PumpUntil(Func<bool> done, TimeSpan timeout)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(20) };
        var clock = Stopwatch.StartNew();
        timer.Tick += (_, _) =>
        {
            if (done() || clock.Elapsed >= timeout)
            {
                timer.Stop();
                frame.Continue = false;
            }
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static void CompareCoreState(
        ILearnerStore store, AppSettings expected, SmokeIds ids,
        ItemProgressRecord expectedDueItem, ItemProgressRecord expectedReviewedItem)
    {
        var settings = store.GetSettings();
        Ensure(settings.PlaybackRate == expected.PlaybackRate && settings.Theme == expected.Theme &&
               settings.ShowEnglish == expected.ShowEnglish && settings.WindowWidth == expected.WindowWidth,
            "restored settings differ from the exported state");
        Ensure(store.GetSavedVocabulary().Any(v => v.VocabularyId == ids.SavedVocabularyId) &&
               !store.GetSavedVocabulary().Any(v => v.VocabularyId == ids.ExtraVocabularyId),
            "restored vocabulary does not match the exported state");
        var restoredDueItem = store.GetItemProgress(ids.DueItemId);
        Ensure(restoredDueItem is not null &&
               string.Equals(restoredDueItem.ItemId, expectedDueItem.ItemId, StringComparison.Ordinal) &&
               restoredDueItem.Skill == expectedDueItem.Skill &&
               Near(restoredDueItem.DueAt, expectedDueItem.DueAt),
            "restored due item progress differs from the exported state");
        var restoredReviewedItem = store.GetItemProgress(ids.ReviewedItemId);
        Ensure(restoredReviewedItem is not null &&
               string.Equals(restoredReviewedItem.ItemId, expectedReviewedItem.ItemId, StringComparison.Ordinal) &&
               Near(restoredReviewedItem.DueAt, expectedReviewedItem.DueAt),
            "restored reviewed item progress differs from the exported state");
        var lesson = store.GetLessonProgress(ids.LessonId);
        Ensure(lesson is not null && lesson.Status == LessonStatus.Completed, "restored lesson progress differs");
        Ensure(store.GetNotes().Any(n => n.Id == "smoke-note") &&
               store.GetBookmarks().Any(b => b.Id == "smoke-bookmark") &&
               store.GetRecentEvents(100).Any(e => e.Id == "smoke-event"),
            "restored notes/bookmarks/events differ");
    }

    // Canonical options come from Core so smoke serializes backups byte-compatibly.
    private static readonly JsonSerializerOptions BackupJsonOptions = BackupJson.CreateOptions();

    /// <summary>
    /// Rewrites only the content version, then recomputes the canonical payload hash with the
    /// same serializer options as the Core backup service so the version gate is what rejects it.
    /// </summary>
    private static void WriteWrongVersionBackup(string source, string destination, string originalVersion)
    {
        var envelope = JsonSerializer.Deserialize<BackupFile>(File.ReadAllText(source), BackupJsonOptions)
                       ?? throw new SmokeException("backup JSON is empty");
        if (envelope.Snapshot is null)
            throw new SmokeException("backup has no snapshot");
        var wrong = originalVersion + "-wrong-version";
        var snapshot = envelope.Snapshot with { ContentVersion = wrong };
        var payload = JsonSerializer.Serialize(snapshot, BackupJsonOptions);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
        var tampered = envelope with { Snapshot = snapshot, PayloadSha256 = hash };
        File.WriteAllText(destination, JsonSerializer.Serialize(tampered, BackupJsonOptions));
    }

    private static bool Near(DateTime a, DateTime b)
        => Math.Abs((a - b).TotalSeconds) <= 2;

    private static void CloseIfDisposable(object instance)
    {
        if (instance is IDisposable disposable)
            disposable.Dispose();
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
            throw new SmokeException(message);
    }
}
