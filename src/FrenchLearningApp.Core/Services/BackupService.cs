using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FrenchLearningApp.Core.Models;
using Microsoft.Data.Sqlite;

namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Exports and restores learner state only — never content or audio.
///
/// <para>Format: a versioned JSON envelope (<see cref="BackupFile"/>) whose
/// <c>payloadSha256</c> is the SHA-256 of the canonical UTF-8 serialization of the
/// <see cref="BackupSnapshot"/>. Export writes to a temp file in the destination folder,
/// flushes to disk, then atomically replaces the destination. Restore verifies format,
/// hash, schema/app/content compatibility, and semantic validity before touching the
/// database; a safety copy of the current database is created and verified first and is
/// always retained. Any failure leaves the learner data unchanged.</para>
/// </summary>
public sealed class BackupService : IBackupService
{
    private static readonly JsonSerializerOptions JsonOptions = BackupJson.CreateOptions();

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly IContentService _content;
    private readonly ILearnerStore _store;
    private readonly string _appVersion;

    public BackupService(IContentService contentService, ILearnerStore learnerStore, string? appVersion = null)
    {
        _content = contentService ?? throw new ArgumentNullException(nameof(contentService));
        _store = learnerStore ?? throw new ArgumentNullException(nameof(learnerStore));
        _appVersion = appVersion ?? CoreVersions.AppVersion;
    }

    // ------------------------------------------------------------------ export

    /// <summary>Writes an atomically replaced, versioned backup of learner state.</summary>
    public void Export(string destinationPath)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("A destination path is required.", nameof(destinationPath));

        var destination = Path.GetFullPath(destinationPath);
        var directory = Path.GetDirectoryName(destination);
        if (string.IsNullOrEmpty(directory))
            throw new ArgumentException("Destination path has no parent directory.", nameof(destinationPath));
        Directory.CreateDirectory(directory);

        var current = _store.CreateSnapshot();
        var snapshot = current with
        {
            SchemaVersion = CoreVersions.BackupSnapshotSchemaVersion,
            AppVersion = _appVersion,
            ContentVersion = _content.ContentVersion,
            ExportedAt = DateTime.UtcNow
        };

        // Canonical payload: the exact same serialization is used on restore to recompute
        // the hash, so any tampering or truncation is detected before any destructive work.
        var payload = JsonSerializer.Serialize(snapshot, JsonOptions);
        var hash = Sha256Hex(StrictUtf8.GetBytes(payload));
        var envelope = new BackupFile(CoreVersions.BackupFormatVersion, hash, snapshot);

        // Canonical UTF-8 without BOM, flushed to disk and atomically replaced via AtomicFile.
        AtomicFile.WriteAllTextUtf8NoBom(destination, JsonSerializer.Serialize(envelope, JsonOptions));
    }

    // ------------------------------------------------------------------ restore

    /// <summary>
    /// Validates the backup and replaces learner rows with it. Refuses to restore when the
    /// content version does not exactly match the installed content pack.
    /// </summary>
    public void Restore(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            throw new ArgumentException("A source path is required.", nameof(sourcePath));
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Backup file not found.", sourcePath);

        string json;
        try
        {
            json = StrictUtf8.GetString(File.ReadAllBytes(sourcePath));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            throw new InvalidDataException($"Backup file cannot be read as UTF-8: {sourcePath}", ex);
        }

        BackupFile? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<BackupFile>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Backup file contains invalid JSON: {sourcePath}", ex);
        }

        if (envelope is null || envelope.Snapshot is null)
            throw new InvalidDataException("Backup file has no snapshot.");

        if (envelope.FormatVersion != CoreVersions.BackupFormatVersion)
            throw new InvalidDataException(
                $"Backup format version {envelope.FormatVersion} is not supported; expected {CoreVersions.BackupFormatVersion}.");

        var payload = JsonSerializer.Serialize(envelope.Snapshot, JsonOptions);
        var actualHash = Sha256Hex(StrictUtf8.GetBytes(payload));
        if (!string.Equals(actualHash, envelope.PayloadSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Backup payload hash mismatch; the file is corrupted or was modified. Nothing was restored.");

        var snapshot = envelope.Snapshot;

        // Schema compatibility.
        if (snapshot.SchemaVersion != CoreVersions.BackupSnapshotSchemaVersion)
            throw new InvalidDataException(
                $"Backup schema version {snapshot.SchemaVersion} is not supported; expected {CoreVersions.BackupSnapshotSchemaVersion}.");

        // App compatibility: never restore a backup created by a newer app, and require the
        // running app to satisfy the installed content pack's minimum version.
        if (!TryParseVersion(snapshot.AppVersion, out _, out _, out _))
            throw new InvalidDataException($"Backup app version '{snapshot.AppVersion}' is invalid.");
        if (CompareVersions(snapshot.AppVersion, _appVersion) > 0)
            throw new InvalidDataException(
                $"Backup was created by app version {snapshot.AppVersion}, newer than {_appVersion}. Nothing was restored.");
        if (!TryParseVersion(_content.Curriculum.MinimumAppVersion, out _, out _, out _) ||
            CompareVersions(_appVersion, _content.Curriculum.MinimumAppVersion) < 0)
            throw new InvalidDataException(
                $"App version {_appVersion} is older than the content minimum {_content.Curriculum.MinimumAppVersion}.");

        // Content compatibility: exact match required, because IDs and media can change.
        if (!string.Equals(snapshot.ContentVersion, _content.ContentVersion, StringComparison.Ordinal))
            throw new InvalidDataException(
                "the backup is from a different lesson pack and nothing changed.");

        ValidateSemantics(snapshot, _content.Curriculum);

        // Destructive phase: quiesce SQLite, make a verified safety copy, then replace rows.
        var databasePath = _store.DatabasePath;
        QuiesceDatabase(databasePath);
        var safetyPath = CreateAndVerifySafetyCopy(databasePath); // retained on purpose

        try
        {
            _store.RestoreSnapshot(snapshot);
        }
        catch (Exception ex)
        {
            SqliteConnection.ClearAllPools();
            throw new InvalidOperationException(
                $"Restore failed and was rolled back. Safety copy retained at: {safetyPath}", ex);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
        }
    }

    // -------------------------------------------------------- semantic validation

    private static void ValidateSemantics(BackupSnapshot snapshot, Curriculum curriculum)
    {
        var errors = new List<string>();
        var now = DateTime.UtcNow;

        if (snapshot.Settings is null)
            errors.Add("settings are missing.");
        else
        {
            if (!double.IsFinite(snapshot.Settings.PlaybackRate) ||
                snapshot.Settings.PlaybackRate < 0.25 || snapshot.Settings.PlaybackRate > 4.0)
                errors.Add("settings.playbackRate is outside 0.25-4.0 or is not finite.");
            if (!double.IsFinite(snapshot.Settings.WindowWidth) ||
                snapshot.Settings.WindowWidth <= 0 || snapshot.Settings.WindowWidth > 10000)
                errors.Add("settings.windowWidth is outside 1-10000 or is not finite.");
            if (!double.IsFinite(snapshot.Settings.WindowHeight) ||
                snapshot.Settings.WindowHeight <= 0 || snapshot.Settings.WindowHeight > 10000)
                errors.Add("settings.windowHeight is outside 1-10000 or is not finite.");
            if (string.IsNullOrWhiteSpace(snapshot.Settings.Theme))
                errors.Add("settings.theme is empty.");
            if (!double.IsFinite(snapshot.Settings.PlaybackVolume) ||
                snapshot.Settings.PlaybackVolume < 0.0 || snapshot.Settings.PlaybackVolume > 1.0)
                errors.Add("settings.playbackVolume is outside 0-1.");
            if (!double.IsFinite(snapshot.Settings.TextScale) ||
                snapshot.Settings.TextScale < 0.9 || snapshot.Settings.TextScale > 1.4)
                errors.Add("settings.textScale is outside 0.9-1.4.");
            if (!Enum.IsDefined(typeof(TranscriptDisplayMode), snapshot.Settings.TranscriptMode))
                errors.Add("settings.transcriptMode must be Full or CurrentSegment.");
            // reduceMotion is a plain boolean; an absent or non-boolean JSON value is
            // rejected by deserialization rather than silently coerced here.
        }

        CheckDate(errors, snapshot.ExportedAt, "exportedAt", now);

        var lessons = snapshot.LessonProgress ?? Array.Empty<LessonProgressRecord>();
        var items = snapshot.ItemProgress ?? Array.Empty<ItemProgressRecord>();
        var vocabulary = snapshot.SavedVocabulary ?? Array.Empty<SavedVocabularyRecord>();
        var notes = snapshot.Notes ?? Array.Empty<NoteRecord>();
        var bookmarks = snapshot.Bookmarks ?? Array.Empty<BookmarkRecord>();
        var events = snapshot.Events ?? Array.Empty<EventRecord>();

        CheckUnique(errors, lessons.Select(x => x?.LessonId), "lessonProgress.lessonId");
        CheckUnique(errors, items.Select(x => x?.ItemId), "itemProgress.itemId");
        CheckUnique(errors, vocabulary.Select(x => x?.VocabularyId), "savedVocabulary.vocabularyId");
        CheckUnique(errors, notes.Select(x => x?.Id), "notes.id");
        CheckUnique(errors, bookmarks.Select(x => x?.Id), "bookmarks.id");
        CheckUnique(errors, events.Select(x => x?.Id), "events.id");

        foreach (var lesson in lessons)
        {
            if (lesson is null) { errors.Add("lessonProgress contains a null row."); continue; }
            if (string.IsNullOrWhiteSpace(lesson.LessonId)) errors.Add("lessonProgress has an empty lessonId.");
            if (!Enum.IsDefined(typeof(LessonStatus), lesson.Status)) errors.Add($"lessonProgress '{lesson.LessonId}' has an invalid status.");
            if (lesson.LastBlockIndex < -1) errors.Add($"lessonProgress '{lesson.LessonId}' has lastBlockIndex < -1.");
            CheckDate(errors, lesson.UpdatedAt, $"lessonProgress '{lesson.LessonId}'.updatedAt", now);
        }

        foreach (var item in items)
        {
            if (item is null) { errors.Add("itemProgress contains a null row."); continue; }
            if (string.IsNullOrWhiteSpace(item.ItemId)) errors.Add("itemProgress has an empty itemId.");
            if (!Enum.IsDefined(typeof(Skill), item.Skill)) errors.Add($"itemProgress '{item.ItemId}' has an invalid skill.");
            if (item.Confidence < 0 || item.Confidence > 5) errors.Add($"itemProgress '{item.ItemId}' confidence is outside 0-5.");
            if (item.Repetitions < 0)
                errors.Add($"itemProgress '{item.ItemId}' repetitions is negative.");
            else if (item.Repetitions > ReviewScheduler.MaxRepetitions)
                errors.Add($"itemProgress '{item.ItemId}' repetitions ({item.Repetitions}) exceeds the supported cap of {ReviewScheduler.MaxRepetitions}.");
            if (item.IntervalDays < 0) errors.Add($"itemProgress '{item.ItemId}' intervalDays is negative.");
            CheckDate(errors, item.DueAt, $"itemProgress '{item.ItemId}'.dueAt", now);
            if (item.LastReviewedAt is not null)
                CheckDate(errors, item.LastReviewedAt.Value, $"itemProgress '{item.ItemId}'.lastReviewedAt", now);
        }

        foreach (var word in vocabulary)
        {
            if (word is null) { errors.Add("savedVocabulary contains a null row."); continue; }
            if (string.IsNullOrWhiteSpace(word.VocabularyId)) errors.Add("savedVocabulary has an empty vocabularyId.");
            CheckDate(errors, word.SavedAt, $"savedVocabulary '{word.VocabularyId}'.savedAt", now);
        }

        foreach (var note in notes)
        {
            if (note is null) { errors.Add("notes contains a null row."); continue; }
            if (string.IsNullOrWhiteSpace(note.Id)) errors.Add("notes has an empty id.");
            if (string.IsNullOrWhiteSpace(note.LessonId)) errors.Add($"note '{note.Id}' has an empty lessonId.");
            if (note.Text is null) errors.Add($"note '{note.Id}' has null text.");
            CheckDate(errors, note.UpdatedAt, $"note '{note.Id}'.updatedAt", now);
        }

        foreach (var bookmark in bookmarks)
        {
            if (bookmark is null) { errors.Add("bookmarks contains a null row."); continue; }
            if (string.IsNullOrWhiteSpace(bookmark.Id)) errors.Add("bookmarks has an empty id.");
            if (string.IsNullOrWhiteSpace(bookmark.LessonId)) errors.Add($"bookmark '{bookmark.Id}' has an empty lessonId.");
            if (string.IsNullOrWhiteSpace(bookmark.BlockId)) errors.Add($"bookmark '{bookmark.Id}' has an empty blockId.");
            CheckDate(errors, bookmark.CreatedAt, $"bookmark '{bookmark.Id}'.createdAt", now);
        }

        if (events.Count > SqliteLearnerStore.EventRetentionLimit)
            errors.Add($"events contains {events.Count} rows; the retention limit is {SqliteLearnerStore.EventRetentionLimit}.");
        foreach (var @event in events)
        {
            if (@event is null) { errors.Add("events contains a null row."); continue; }
            if (string.IsNullOrWhiteSpace(@event.Id)) errors.Add("events has an empty id.");
            if (string.IsNullOrWhiteSpace(@event.Type)) errors.Add($"event '{@event.Id}' has an empty type.");
            CheckDate(errors, @event.CreatedAt, $"event '{@event.Id}'.createdAt", now);
        }

        // Content references.
        var lessonIds = new HashSet<string>(StringComparer.Ordinal);
        var blockIds = new HashSet<string>(StringComparer.Ordinal);
        var vocabularyIds = new HashSet<string>(StringComparer.Ordinal);
        var itemIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var level in curriculum.Levels ?? Array.Empty<Level>())
        {
            if (level?.Units is null) continue;
            foreach (var unit in level.Units)
            {
                if (unit is null) continue;
                foreach (var lesson in unit.Lessons ?? Array.Empty<Lesson>())
                {
                    if (lesson is null) continue;
                    if (!string.IsNullOrEmpty(lesson.Id)) lessonIds.Add(lesson.Id);
                    foreach (var grammar in lesson.Grammar ?? Array.Empty<GrammarPoint>())
                        if (!string.IsNullOrEmpty(grammar?.Id)) itemIds.Add(grammar.Id);
                    foreach (var word in lesson.Vocabulary ?? Array.Empty<VocabularyItem>())
                        if (!string.IsNullOrEmpty(word?.Id)) { vocabularyIds.Add(word.Id); itemIds.Add(word.Id); }
                    foreach (var block in lesson.Lecture ?? Array.Empty<LectureBlock>())
                        if (!string.IsNullOrEmpty(block?.Id)) { blockIds.Add(block.Id); itemIds.Add(block.Id); }
                    foreach (var exercise in lesson.Exercises ?? Array.Empty<Exercise>())
                        if (!string.IsNullOrEmpty(exercise?.Id)) itemIds.Add(exercise.Id);
                    foreach (var task in lesson.Speaking ?? Array.Empty<SpeakingTask>())
                        if (!string.IsNullOrEmpty(task?.Id)) itemIds.Add(task.Id);
                }
                // Unit-level mastery IDs are valid review items/event targets even without lessons.
                foreach (var input in unit.InputLibrary ?? Array.Empty<InputLibraryItem>())
                    foreach (var check in input?.Checks ?? Array.Empty<InputCheck>())
                        if (!string.IsNullOrEmpty(check?.Id)) itemIds.Add(check.Id);
                foreach (var pack in unit.TaskPacks ?? Array.Empty<TaskPack>())
                    if (!string.IsNullOrEmpty(pack?.Id)) itemIds.Add(pack.Id);
                foreach (var descriptor in unit.CanDoGraph ?? Array.Empty<CanDoDescriptor>())
                    if (!string.IsNullOrEmpty(descriptor?.Id)) itemIds.Add(descriptor.Id);
            }
        }

        foreach (var lesson in lessons)
            if (lesson?.LessonId is { Length: > 0 } id && !lessonIds.Contains(id))
                errors.Add($"lessonProgress references unknown lesson '{id}'.");
        foreach (var item in items)
            if (item?.ItemId is { Length: > 0 } id && !itemIds.Contains(id))
                errors.Add($"itemProgress references unknown item '{id}'.");
        foreach (var word in vocabulary)
            if (word?.VocabularyId is { Length: > 0 } id && !vocabularyIds.Contains(id))
                errors.Add($"savedVocabulary references unknown vocabulary '{id}'.");
        foreach (var note in notes)
        {
            if (note?.LessonId is { Length: > 0 } id && !lessonIds.Contains(id))
                errors.Add($"note '{note.Id}' references unknown lesson '{id}'.");
            if (note?.BlockId is { Length: > 0 } block && !blockIds.Contains(block))
                errors.Add($"note '{note.Id}' references unknown block '{block}'.");
        }
        foreach (var bookmark in bookmarks)
        {
            if (bookmark?.LessonId is { Length: > 0 } id && !lessonIds.Contains(id))
                errors.Add($"bookmark '{bookmark.Id}' references unknown lesson '{id}'.");
            if (bookmark?.BlockId is { Length: > 0 } block && !blockIds.Contains(block))
                errors.Add($"bookmark '{bookmark.Id}' references unknown block '{block}'.");
        }
        foreach (var @event in events)
        {
            if (@event?.LessonId is { Length: > 0 } lesson && !lessonIds.Contains(lesson))
                errors.Add($"event '{@event.Id}' references unknown lesson '{lesson}'.");
            if (@event?.ItemId is { Length: > 0 } item && !itemIds.Contains(item))
                errors.Add($"event '{@event.Id}' references unknown item '{item}'.");
        }

        if (errors.Count > 0)
            throw new InvalidDataException("Backup failed semantic validation: " + string.Join("; ", errors));
    }

    private static void CheckUnique(List<string> errors, IEnumerable<string?> values, string where)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in values)
            if (!string.IsNullOrEmpty(value) && !seen.Add(value))
                errors.Add($"{where} has duplicate '{value}'.");
    }

    private static void CheckDate(List<string> errors, DateTime value, string where, DateTime now)
    {
        var utc = ToUtc(value);
        if (utc.Year < 2000 || utc > now.AddDays(1))
            errors.Add($"{where} is outside the plausible date range.");
    }

    // ------------------------------------------------------------- safe restore

    private static void QuiesceDatabase(string databasePath)
    {
        // Close pooled connections so the copy below sees a single, quiescent writer state.
        SqliteConnection.ClearAllPools();
        if (!File.Exists(databasePath))
            return;

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Pooling = false,
            DefaultTimeout = 30
        };
        using var connection = new SqliteConnection(builder.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000; PRAGMA wal_checkpoint(TRUNCATE);";
        command.ExecuteNonQuery();
        SqliteConnection.ClearAllPools();
    }

    private static string CreateAndVerifySafetyCopy(string databasePath)
    {
        var full = Path.GetFullPath(databasePath);
        if (!File.Exists(full))
            return "(no existing database to copy)";

        var directory = Path.GetDirectoryName(full)!;
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
        var name = Path.GetFileNameWithoutExtension(full);
        var extension = Path.GetExtension(full);
        var copyPath = Path.Combine(directory, $"{name}.pre-restore-{stamp}{extension}");

        using (var source = new FileStream(full, FileMode.Open, FileAccess.Read,
                   FileShare.ReadWrite | FileShare.Delete, 8192, FileOptions.SequentialScan))
        using (var destination = new FileStream(copyPath, FileMode.CreateNew, FileAccess.Write,
                   FileShare.None, 8192, FileOptions.WriteThrough))
        {
            source.CopyTo(destination);
            destination.Flush(flushToDisk: true);
        }

        if (new FileInfo(copyPath).Length == 0)
            throw new IOException($"Safety copy is empty: {copyPath}. Restore aborted.");
        if (!string.Equals(Sha256File(full), Sha256File(copyPath), StringComparison.OrdinalIgnoreCase))
            throw new IOException($"Safety copy verification failed: {copyPath}. Restore aborted.");

        return copyPath;
    }

    // ------------------------------------------------------------------ helpers

    private static string Sha256Hex(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static string Sha256File(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static bool TryParseVersion(string? text, out int major, out int minor, out int patch)
    {
        major = minor = patch = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        var core = text.Split('-', '+')[0];
        var parts = core.Split('.');
        if (parts.Length != 3)
            return false;
        return int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out major)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out minor)
            && int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out patch);
    }

    private static int CompareVersions(string left, string right)
    {
        TryParseVersion(left, out var lm, out var ln, out var lp);
        TryParseVersion(right, out var rm, out var rn, out var rp);
        var comparison = lm.CompareTo(rm);
        if (comparison != 0) return comparison;
        comparison = ln.CompareTo(rn);
        if (comparison != 0) return comparison;
        return lp.CompareTo(rp);
    }
}
