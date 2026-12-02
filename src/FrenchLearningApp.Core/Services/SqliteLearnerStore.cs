using System.Globalization;
using FrenchLearningApp.Core.Models;
using Microsoft.Data.Sqlite;

namespace FrenchLearningApp.Core.Services;

/// <summary>
/// SQLite-backed learner store.
///
/// <para>Connection policy: every open connection enables <c>foreign_keys</c> and a
/// <c>busy_timeout</c>, and uses WAL with <c>synchronous=NORMAL</c>. All timestamps are
/// persisted as UTC ISO-8601 ("O") strings and returned with <see cref="DateTimeKind.Utc"/>.
/// A single per-instance writer lock serializes every mutating transaction.</para>
///
/// <para>Retention policy: only the newest <see cref="EventRetentionLimit"/> events are kept.
/// "Newest" means descending <c>CreatedAt</c> with insertion order (SQLite <c>rowid</c>) as
/// the tie-breaker. Events beyond the limit are pruned on every event write, so the table
/// never grows without bound. Notes, bookmarks, settings, and progress are never pruned.</para>
///
/// <para>Schema policy: <c>PRAGMA user_version</c> drives a one-way migration runner. Restore
/// and reset only delete/reinsert learner rows inside a transaction; they never drop tables
/// or change the schema version.</para>
/// </summary>
public sealed class SqliteLearnerStore : ILearnerStore
{
    /// <summary>Maximum number of recent events retained (newest first).</summary>
    public const int EventRetentionLimit = 5000;

    private const int BusyTimeoutMilliseconds = 5000;
    private const int CommandTimeoutSeconds = 30;

    // Safe persisted-setting ranges. Out-of-range or non-finite values fall back to defaults;
    // they are never allowed to break startup or produce an invalid backup snapshot.
    private const double MinPlaybackRate = 0.25;
    private const double MaxPlaybackRate = 4.0;
    private const double MinWindowWidth = 320.0;
    private const double MaxWindowWidth = 3840.0;
    private const double MinWindowHeight = 240.0;
    private const double MaxWindowHeight = 2160.0;
    private const int MaxIntervalDays = 365;

    private readonly string _databasePath;
    private readonly object _writeGate = new();

    /// <summary>Uses %LOCALAPPDATA%\FrenchLearningApp\learner.db.</summary>
    public SqliteLearnerStore() : this(DefaultDatabasePath()) { }

    /// <summary>Uses an explicit database path; useful for smoke checks in a temp folder.</summary>
    public SqliteLearnerStore(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
            throw new ArgumentException("A database path is required.", nameof(databasePath));

        _databasePath = Path.GetFullPath(databasePath);
        var directory = Path.GetDirectoryName(_databasePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            RunMigrations(connection, transaction);
            transaction.Commit();
        }
    }

    public string DatabasePath => _databasePath;

    /// <summary>Returns the default path shared with startup recovery.</summary>
    public static string DefaultDatabasePath() => LearnerDataPaths.ResolveDatabasePath();

    // ---------------------------------------------------------------- settings

    public AppSettings GetSettings()
    {
        using var connection = OpenConnection();
        return ReadSettings(connection, null);
    }

    public void SaveSettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            UpsertSettings(connection, transaction, settings);
            transaction.Commit();
        }
    }

    // --------------------------------------------------------- lesson progress

    public IReadOnlyList<LessonProgressRecord> GetLessonProgress()
    {
        using var connection = OpenConnection();
        using var command = Command(connection, null,
            "SELECT LessonId, Status, LastBlockIndex, UpdatedAt FROM LessonProgress ORDER BY LessonId;");
        using var reader = command.ExecuteReader();
        var result = new List<LessonProgressRecord>();
        while (reader.Read())
            result.Add(new LessonProgressRecord(
                reader.GetString(0),
                (LessonStatus)reader.GetInt64(1),
                reader.GetInt32(2),
                FromDb(reader.GetString(3))));
        return result;
    }

    public LessonProgressRecord? GetLessonProgress(string lessonId)
    {
        using var connection = OpenConnection();
        using var command = Command(connection, null,
            "SELECT LessonId, Status, LastBlockIndex, UpdatedAt FROM LessonProgress WHERE LessonId = @id;");
        Add(command, "@id", lessonId);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;
        return new LessonProgressRecord(
            reader.GetString(0),
            (LessonStatus)reader.GetInt64(1),
            reader.GetInt32(2),
            FromDb(reader.GetString(3)));
    }

    public void SaveLessonProgress(LessonProgressRecord progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            UpsertLessonProgress(connection, transaction, progress);
            transaction.Commit();
        }
    }

    /// <summary>
    /// Persists a lecture resume position without ever downgrading a completed lesson.
    /// A missing row is created with the requested status, so a checkpoint return can start
    /// an InProgress record. The status read and the upsert share one transaction/connection.
    /// </summary>
    public void SaveLessonProgressPosition(string lessonId, int lastBlockIndex, LessonStatus requestedStatus, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(lessonId))
            throw new ArgumentException("A lesson id is required.", nameof(lessonId));

        var utc = ToUtc(now);
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();

            var effectiveStatus = requestedStatus;
            using (var read = Command(connection, transaction,
                "SELECT Status FROM LessonProgress WHERE LessonId = @id;"))
            {
                Add(read, "@id", lessonId);
                var stored = read.ExecuteScalar();
                if (stored is not null && stored is not DBNull)
                {
                    var statusValue = Convert.ToInt64(stored, CultureInfo.InvariantCulture);
                    // The enum's underlying type is int: narrow and range-check before
                    // Enum.IsDefined, which rejects a long with ArgumentException.
                    if (statusValue is >= int.MinValue and <= int.MaxValue)
                    {
                        var status = (LessonStatus)(int)statusValue;
                        if (Enum.IsDefined(typeof(LessonStatus), status) && status == LessonStatus.Completed)
                            effectiveStatus = LessonStatus.Completed;
                    }
                }
            }

            UpsertLessonProgress(connection, transaction,
                new LessonProgressRecord(lessonId, effectiveStatus, lastBlockIndex, utc));
            transaction.Commit();
        }
    }

    // ----------------------------------------------------------- item progress

    public IReadOnlyList<ItemProgressRecord> GetDueItems(DateTime now)
    {
        var utc = ToUtc(now);
        using var connection = OpenConnection();
        using var command = Command(connection, null, """
            SELECT ItemId, Skill, Confidence, Repetitions, IntervalDays, DueAt, LastReviewedAt
            FROM ItemProgress
            WHERE DueAt <= @now
            ORDER BY DueAt ASC, ItemId ASC;
            """);
        Add(command, "@now", ToDb(utc));
        using var reader = command.ExecuteReader();
        var result = new List<ItemProgressRecord>();
        while (reader.Read())
            result.Add(ReadItemProgress(reader));
        return result;
    }

    /// <summary>Returns every tracked item ordered by skill, confidence, then item id.</summary>
    public IReadOnlyList<ItemProgressRecord> GetAllItemProgress()
    {
        using var connection = OpenConnection();
        using var command = Command(connection, null, """
            SELECT ItemId, Skill, Confidence, Repetitions, IntervalDays, DueAt, LastReviewedAt
            FROM ItemProgress
            ORDER BY Skill ASC, Confidence ASC, ItemId ASC;
            """);
        using var reader = command.ExecuteReader();
        var result = new List<ItemProgressRecord>();
        while (reader.Read())
            result.Add(ReadItemProgress(reader));
        return result;
    }

    public ItemProgressRecord? GetItemProgress(string itemId)
    {
        using var connection = OpenConnection();
        using var command = Command(connection, null, """
            SELECT ItemId, Skill, Confidence, Repetitions, IntervalDays, DueAt, LastReviewedAt
            FROM ItemProgress WHERE ItemId = @id;
            """);
        Add(command, "@id", itemId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadItemProgress(reader) : null;
    }

    public void SaveItemProgress(ItemProgressRecord progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            UpsertItemProgress(connection, transaction, progress);
            transaction.Commit();
        }
    }

    /// <summary>
    /// Resets an already-tracked item to fresh practice. Strictly updates the existing row:
    /// preserves ItemId and Skill, zeroes confidence/repetitions/interval, sets the due time
    /// to UTC <paramref name="now"/>, and clears LastReviewedAt. A missing item is a no-op;
    /// no row is inserted and no event is written.
    /// </summary>
    public void ResetItemProgress(string itemId, DateTime now)
    {
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            using var command = Command(connection, transaction, """
                UPDATE ItemProgress
                SET Confidence = 0, Repetitions = 0, IntervalDays = 0,
                    DueAt = @due, LastReviewedAt = NULL
                WHERE ItemId = @id;
                """);
            Add(command, "@id", itemId);
            Add(command, "@due", ToDb(now));
            command.ExecuteNonQuery(); // zero rows when the item does not exist
            transaction.Commit();
        }
    }

    /// <summary>
    /// Atomically writes item progress, the review event, and (when supplied) lesson
    /// progress in one transaction, then prunes events beyond the retention limit.
    /// </summary>
    public void RecordReview(ItemProgressRecord progress, EventRecord reviewEvent, LessonProgressRecord? lessonProgress = null)
    {
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(reviewEvent);

        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            UpsertItemProgress(connection, transaction, progress);
            InsertEvent(connection, transaction, reviewEvent);
            PruneEvents(connection, transaction);
            if (lessonProgress is not null)
                UpsertLessonProgress(connection, transaction, lessonProgress);
            transaction.Commit();
        }
    }

    // --------------------------------------------------------- saved vocabulary

    public IReadOnlyList<SavedVocabularyRecord> GetSavedVocabulary()
    {
        using var connection = OpenConnection();
        using var command = Command(connection, null,
            "SELECT VocabularyId, SavedAt FROM SavedVocabulary ORDER BY SavedAt DESC, VocabularyId ASC;");
        using var reader = command.ExecuteReader();
        var result = new List<SavedVocabularyRecord>();
        while (reader.Read())
            result.Add(new SavedVocabularyRecord(reader.GetString(0), FromDb(reader.GetString(1))));
        return result;
    }

    public void SaveVocabulary(string vocabularyId)
    {
        if (string.IsNullOrWhiteSpace(vocabularyId))
            throw new ArgumentException("A vocabulary id is required.", nameof(vocabularyId));

        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            using var command = Command(connection, transaction, """
                INSERT INTO SavedVocabulary(VocabularyId, SavedAt) VALUES(@id, @at)
                ON CONFLICT(VocabularyId) DO UPDATE SET SavedAt = excluded.SavedAt;
                """);
            Add(command, "@id", vocabularyId);
            Add(command, "@at", ToDb(DateTime.UtcNow));
            command.ExecuteNonQuery();
            transaction.Commit();
        }
    }

    public void RemoveVocabulary(string vocabularyId)
    {
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            using var command = Command(connection, transaction, "DELETE FROM SavedVocabulary WHERE VocabularyId = @id;");
            Add(command, "@id", vocabularyId);
            command.ExecuteNonQuery();
            transaction.Commit();
        }
    }

    // ------------------------------------------------------------------- notes

    public IReadOnlyList<NoteRecord> GetNotes()
    {
        using var connection = OpenConnection();
        using var command = Command(connection, null, """
            SELECT Id, LessonId, BlockId, Text, UpdatedAt FROM Notes
            ORDER BY UpdatedAt DESC, Id ASC;
            """);
        using var reader = command.ExecuteReader();
        var result = new List<NoteRecord>();
        while (reader.Read())
        {
            var blockId = reader.IsDBNull(2) ? null : reader.GetString(2);
            result.Add(new NoteRecord(reader.GetString(0), reader.GetString(1), blockId, reader.GetString(3), FromDb(reader.GetString(4))));
        }
        return result;
    }

    /// <summary>
    /// Saves a note with lesson/block pair idempotency. Inside the serialized writer and one
    /// transaction, an existing note for the same pair is reused: its Id, LessonId, and
    /// BlockId are preserved while Text and UpdatedAt are updated. Otherwise the note is
    /// inserted with the existing Id-upsert behavior.
    /// </summary>
    public void SaveNote(NoteRecord note)
    {
        ArgumentNullException.ThrowIfNull(note);
        var id = string.IsNullOrWhiteSpace(note.Id) ? Guid.NewGuid().ToString("N") : note.Id;
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();

            var existingId = FindNoteIdForPair(connection, transaction, note.LessonId, note.BlockId);
            if (existingId is not null)
            {
                using var update = Command(connection, transaction,
                    "UPDATE Notes SET Text = @text, UpdatedAt = @at WHERE Id = @id;");
                Add(update, "@text", note.Text);
                Add(update, "@at", ToDb(note.UpdatedAt));
                Add(update, "@id", existingId);
                update.ExecuteNonQuery();
            }
            else
            {
                using var insert = Command(connection, transaction, """
                    INSERT INTO Notes(Id, LessonId, BlockId, Text, UpdatedAt)
                    VALUES(@id, @lesson, @block, @text, @at)
                    ON CONFLICT(Id) DO UPDATE SET
                        LessonId = excluded.LessonId, BlockId = excluded.BlockId,
                        Text = excluded.Text, UpdatedAt = excluded.UpdatedAt;
                    """);
                Add(insert, "@id", id);
                Add(insert, "@lesson", note.LessonId);
                Add(insert, "@block", note.BlockId);
                Add(insert, "@text", note.Text);
                Add(insert, "@at", ToDb(note.UpdatedAt));
                insert.ExecuteNonQuery();
            }
            transaction.Commit();
        }
    }

    /// <summary>
    /// Saves a writing revision or task artefact note. Unlike <see cref="SaveNote"/>, notes
    /// with the same lesson and block are kept distinct: only the note Id is de-duplicated.
    /// Uses the same serialized writer and transaction as ordinary note writes.
    /// </summary>
    public void SaveArtefactNote(NoteRecord note)
    {
        ArgumentNullException.ThrowIfNull(note);
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            UpsertNote(connection, transaction, note);
            transaction.Commit();
        }
    }

    private static string? FindNoteIdForPair(
        SqliteConnection connection, SqliteTransaction transaction, string lessonId, string? blockId)
    {
        using var command = Command(connection, transaction, """
            SELECT Id FROM Notes
            WHERE LessonId = @lesson AND ((BlockId IS NULL AND @block IS NULL) OR BlockId = @block)
            ORDER BY rowid LIMIT 1;
            """);
        Add(command, "@lesson", lessonId);
        Add(command, "@block", blockId);
        return command.ExecuteScalar() as string;
    }

    public void DeleteNote(string noteId)
    {
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            using var command = Command(connection, transaction, "DELETE FROM Notes WHERE Id = @id;");
            Add(command, "@id", noteId);
            command.ExecuteNonQuery();
            transaction.Commit();
        }
    }

    /// <summary>Deletes only note rows under the serialized writer; idempotent, no event.</summary>
    public void DeleteAllNotes()
    {
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            using var command = Command(connection, transaction, "DELETE FROM Notes;");
            command.ExecuteNonQuery();
            transaction.Commit();
        }
    }

    // --------------------------------------------------------------- bookmarks

    public IReadOnlyList<BookmarkRecord> GetBookmarks()
    {
        using var connection = OpenConnection();
        using var command = Command(connection, null, """
            SELECT Id, LessonId, BlockId, CreatedAt FROM Bookmarks
            ORDER BY CreatedAt DESC, Id ASC;
            """);
        using var reader = command.ExecuteReader();
        var result = new List<BookmarkRecord>();
        while (reader.Read())
            result.Add(new BookmarkRecord(
                reader.GetString(0), reader.GetString(1), reader.GetString(2), FromDb(reader.GetString(3))));
        return result;
    }

    /// <summary>
    /// Adds a bookmark with lesson/block pair idempotency. Inside the serialized writer and
    /// one transaction, re-adding an existing pair is a no-op (its Id and CreatedAt stay
    /// untouched). Otherwise the bookmark is inserted with the existing Id-upsert behavior.
    /// </summary>
    public void SaveBookmark(BookmarkRecord bookmark)
    {
        ArgumentNullException.ThrowIfNull(bookmark);
        var id = string.IsNullOrWhiteSpace(bookmark.Id) ? Guid.NewGuid().ToString("N") : bookmark.Id;
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();

            if (!BookmarkPairExists(connection, transaction, bookmark.LessonId, bookmark.BlockId))
            {
                using var insert = Command(connection, transaction, """
                    INSERT INTO Bookmarks(Id, LessonId, BlockId, CreatedAt)
                    VALUES(@id, @lesson, @block, @at)
                    ON CONFLICT(Id) DO UPDATE SET
                        LessonId = excluded.LessonId, BlockId = excluded.BlockId, CreatedAt = excluded.CreatedAt;
                    """);
                Add(insert, "@id", id);
                Add(insert, "@lesson", bookmark.LessonId);
                Add(insert, "@block", bookmark.BlockId);
                Add(insert, "@at", ToDb(bookmark.CreatedAt));
                insert.ExecuteNonQuery();
            }
            transaction.Commit();
        }
    }

    private static bool BookmarkPairExists(
        SqliteConnection connection, SqliteTransaction transaction, string lessonId, string blockId)
    {
        using var command = Command(connection, transaction,
            "SELECT 1 FROM Bookmarks WHERE LessonId = @lesson AND BlockId = @block LIMIT 1;");
        Add(command, "@lesson", lessonId);
        Add(command, "@block", blockId);
        return command.ExecuteScalar() is not null;
    }

    public void DeleteBookmark(string bookmarkId)
    {
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            using var command = Command(connection, transaction, "DELETE FROM Bookmarks WHERE Id = @id;");
            Add(command, "@id", bookmarkId);
            command.ExecuteNonQuery();
            transaction.Commit();
        }
    }

    // ------------------------------------------------------------------ events

    /// <summary>
    /// Records a standalone event without touching item progress or synthesizing a review
    /// outcome. Uses the existing ID/timestamp semantics and event retention policy, under
    /// the serialized writer and a single transaction.
    /// </summary>
    public void RecordEvent(EventRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            InsertEvent(connection, transaction, record);
            PruneEvents(connection, transaction);
            transaction.Commit();
        }
    }

    public IReadOnlyList<EventRecord> GetRecentEvents(int limit = 100)
    {
        var bounded = Math.Clamp(limit, 0, EventRetentionLimit);
        if (bounded == 0)
            return Array.Empty<EventRecord>();

        using var connection = OpenConnection();
        using var command = Command(connection, null, """
            SELECT Id, Type, LessonId, ItemId, Detail, CreatedAt FROM Events
            ORDER BY CreatedAt DESC, rowid DESC LIMIT @limit;
            """);
        Add(command, "@limit", bounded);
        using var reader = command.ExecuteReader();
        var result = new List<EventRecord>();
        while (reader.Read())
        {
            var lessonId = reader.IsDBNull(2) ? null : reader.GetString(2);
            var itemId = reader.IsDBNull(3) ? null : reader.GetString(3);
            result.Add(new EventRecord(
                reader.GetString(0), reader.GetString(1), lessonId, itemId,
                reader.GetString(4), FromDb(reader.GetString(5))));
        }
        return result;
    }

    // ----------------------------------------------------------------- summary

    public ProgressSummary GetProgressSummary(DateTime now)
    {
        using var connection = OpenConnection();
        using var command = Command(connection, null, """
            SELECT
                (SELECT COUNT(*) FROM LessonProgress WHERE Status = @completed),
                (SELECT COUNT(*) FROM LessonProgress WHERE Status = @inprogress),
                (SELECT COUNT(*) FROM ItemProgress),
                (SELECT COUNT(*) FROM ItemProgress WHERE DueAt <= @now),
                (SELECT COUNT(*) FROM SavedVocabulary),
                (SELECT COALESCE(AVG(Confidence), 0) FROM ItemProgress);
            """);
        Add(command, "@completed", (long)(int)LessonStatus.Completed);
        Add(command, "@inprogress", (long)(int)LessonStatus.InProgress);
        Add(command, "@now", ToDb(ToUtc(now)));
        using var reader = command.ExecuteReader();
        reader.Read();
        return new ProgressSummary(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetInt32(3),
            reader.GetInt32(4),
            reader.GetDouble(5));
    }

    // ------------------------------------------------------- snapshot / restore

    public BackupSnapshot CreateSnapshot()
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        var settings = ReadSettings(connection, transaction);

        var lessons = new List<LessonProgressRecord>();
        using (var command = Command(connection, transaction,
            "SELECT LessonId, Status, LastBlockIndex, UpdatedAt FROM LessonProgress ORDER BY LessonId;"))
        using (var reader = command.ExecuteReader())
            while (reader.Read())
                lessons.Add(new LessonProgressRecord(reader.GetString(0), (LessonStatus)reader.GetInt64(1),
                    reader.GetInt32(2), FromDb(reader.GetString(3))));

        var items = new List<ItemProgressRecord>();
        using (var command = Command(connection, transaction, """
            SELECT ItemId, Skill, Confidence, Repetitions, IntervalDays, DueAt, LastReviewedAt
            FROM ItemProgress ORDER BY ItemId;
            """))
        using (var reader = command.ExecuteReader())
            while (reader.Read())
                items.Add(ReadItemProgress(reader));

        var vocabulary = new List<SavedVocabularyRecord>();
        using (var command = Command(connection, transaction,
            "SELECT VocabularyId, SavedAt FROM SavedVocabulary ORDER BY VocabularyId;"))
        using (var reader = command.ExecuteReader())
            while (reader.Read())
                vocabulary.Add(new SavedVocabularyRecord(reader.GetString(0), FromDb(reader.GetString(1))));

        var notes = new List<NoteRecord>();
        using (var command = Command(connection, transaction,
            "SELECT Id, LessonId, BlockId, Text, UpdatedAt FROM Notes ORDER BY Id;"))
        using (var reader = command.ExecuteReader())
            while (reader.Read())
                notes.Add(new NoteRecord(reader.GetString(0), reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2), reader.GetString(3), FromDb(reader.GetString(4))));

        var bookmarks = new List<BookmarkRecord>();
        using (var command = Command(connection, transaction,
            "SELECT Id, LessonId, BlockId, CreatedAt FROM Bookmarks ORDER BY Id;"))
        using (var reader = command.ExecuteReader())
            while (reader.Read())
                bookmarks.Add(new BookmarkRecord(reader.GetString(0), reader.GetString(1),
                    reader.GetString(2), FromDb(reader.GetString(3))));

        var events = new List<EventRecord>();
        using (var command = Command(connection, transaction, """
            SELECT Id, Type, LessonId, ItemId, Detail, CreatedAt FROM Events
            ORDER BY CreatedAt DESC, rowid DESC;
            """))
        using (var reader = command.ExecuteReader())
            while (reader.Read())
                events.Add(new EventRecord(reader.GetString(0), reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    reader.GetString(4), FromDb(reader.GetString(5))));

        transaction.Commit();

        // The store does not know the installed content pack; BackupService fills these in.
        return new BackupSnapshot(
            CoreVersions.BackupSnapshotSchemaVersion,
            CoreVersions.AppVersion,
            string.Empty,
            DateTime.UtcNow,
            settings,
            lessons,
            items,
            vocabulary,
            notes,
            bookmarks,
            events);
    }

    /// <summary>
    /// Replaces all learner rows with the supplied snapshot inside one transaction. The
    /// schema (tables, indices, user_version) is left untouched.
    /// </summary>
    public void RestoreSnapshot(BackupSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            ClearLearnerRows(connection, transaction);

            UpsertSettings(connection, transaction, snapshot.Settings ?? new AppSettings());
            foreach (var lesson in snapshot.LessonProgress ?? Array.Empty<LessonProgressRecord>())
                if (lesson is not null) UpsertLessonProgress(connection, transaction, lesson);
            foreach (var item in snapshot.ItemProgress ?? Array.Empty<ItemProgressRecord>())
                if (item is not null) UpsertItemProgress(connection, transaction, item);
            foreach (var word in snapshot.SavedVocabulary ?? Array.Empty<SavedVocabularyRecord>())
                if (word is not null) UpsertVocabulary(connection, transaction, word);
            foreach (var note in snapshot.Notes ?? Array.Empty<NoteRecord>())
                if (note is not null) UpsertNote(connection, transaction, note);
            foreach (var bookmark in snapshot.Bookmarks ?? Array.Empty<BookmarkRecord>())
                if (bookmark is not null) UpsertBookmark(connection, transaction, bookmark);
            foreach (var @event in snapshot.Events ?? Array.Empty<EventRecord>())
                if (@event is not null) InsertEvent(connection, transaction, @event);

            PruneEvents(connection, transaction);
            transaction.Commit();
        }
    }

    /// <summary>Deletes all learner rows inside one transaction; the schema is preserved.</summary>
    public void ResetAll()
    {
        lock (_writeGate)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            ClearLearnerRows(connection, transaction);
            transaction.Commit();
        }
    }

    // ----------------------------------------------------------- schema helpers

    private static void RunMigrations(SqliteConnection connection, SqliteTransaction transaction)
    {
        int version;
        using (var command = Command(connection, transaction, "PRAGMA user_version;"))
            version = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);

        if (version < 0)
            throw new InvalidOperationException($"Invalid database user_version: {version}.");

        if (version < 1)
        {
            ExecuteScript(connection, transaction, SchemaVersion1);
            SetUserVersion(connection, transaction, 1);
            version = 1;
        }

        // Additive accessibility settings on both fresh (v1 tables) and upgraded (v1 rows)
        // databases. NOT NULL with a constant DEFAULT fills older rows automatically.
        if (version < 2)
        {
            ExecuteScript(connection, transaction, MigrationVersion2);
            SetUserVersion(connection, transaction, 2);
            version = 2;
        }

        if (version != CoreVersions.DatabaseSchemaVersion)
            throw new InvalidOperationException(
                $"Database schema version {version} is not supported; expected {CoreVersions.DatabaseSchemaVersion}.");
    }

    private const string SchemaVersion1 = """
        CREATE TABLE IF NOT EXISTS Settings(
            Id INTEGER PRIMARY KEY CHECK(Id = 1),
            PlaybackRate REAL NOT NULL,
            ShowEnglish INTEGER NOT NULL,
            ShowIpa INTEGER NOT NULL,
            Theme TEXT NOT NULL,
            WindowWidth REAL NOT NULL,
            WindowHeight REAL NOT NULL
        );
        CREATE TABLE IF NOT EXISTS LessonProgress(
            LessonId TEXT PRIMARY KEY NOT NULL,
            Status INTEGER NOT NULL,
            LastBlockIndex INTEGER NOT NULL,
            UpdatedAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS ItemProgress(
            ItemId TEXT PRIMARY KEY NOT NULL,
            Skill INTEGER NOT NULL,
            Confidence INTEGER NOT NULL,
            Repetitions INTEGER NOT NULL,
            IntervalDays INTEGER NOT NULL,
            DueAt TEXT NOT NULL,
            LastReviewedAt TEXT NULL
        );
        CREATE TABLE IF NOT EXISTS SavedVocabulary(
            VocabularyId TEXT PRIMARY KEY NOT NULL,
            SavedAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Notes(
            Id TEXT PRIMARY KEY NOT NULL,
            LessonId TEXT NOT NULL,
            BlockId TEXT NULL,
            Text TEXT NOT NULL,
            UpdatedAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Bookmarks(
            Id TEXT PRIMARY KEY NOT NULL,
            LessonId TEXT NOT NULL,
            BlockId TEXT NOT NULL,
            CreatedAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Events(
            Id TEXT PRIMARY KEY NOT NULL,
            Type TEXT NOT NULL,
            LessonId TEXT NULL,
            ItemId TEXT NULL,
            Detail TEXT NOT NULL,
            CreatedAt TEXT NOT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_ItemProgress_DueAt ON ItemProgress(DueAt);
        CREATE INDEX IF NOT EXISTS IX_Events_CreatedAt ON Events(CreatedAt);
        CREATE INDEX IF NOT EXISTS IX_Notes_LessonId ON Notes(LessonId);
        CREATE INDEX IF NOT EXISTS IX_Bookmarks_LessonId ON Bookmarks(LessonId);
        """;

    private const string MigrationVersion2 = """
        ALTER TABLE Settings ADD COLUMN PlaybackVolume REAL NOT NULL DEFAULT 0.8;
        ALTER TABLE Settings ADD COLUMN TextScale REAL NOT NULL DEFAULT 1.0;
        ALTER TABLE Settings ADD COLUMN TranscriptMode TEXT NOT NULL DEFAULT 'Full';
        ALTER TABLE Settings ADD COLUMN ReduceMotion INTEGER NOT NULL DEFAULT 0;
        """;

    private static void ExecuteScript(SqliteConnection connection, SqliteTransaction transaction, string script)
    {
        using var command = Command(connection, transaction, script);
        command.ExecuteNonQuery();
    }

    private static void SetUserVersion(SqliteConnection connection, SqliteTransaction transaction, int version)
    {
        using var command = Command(connection, transaction, $"PRAGMA user_version = {version};");
        command.ExecuteNonQuery();
    }

    private void ClearLearnerRows(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = Command(connection, transaction, """
            DELETE FROM Settings;
            DELETE FROM LessonProgress;
            DELETE FROM ItemProgress;
            DELETE FROM SavedVocabulary;
            DELETE FROM Notes;
            DELETE FROM Bookmarks;
            DELETE FROM Events;
            """);
        command.ExecuteNonQuery();
    }

    // -------------------------------------------------------------- row helpers

    private static void UpsertSettings(SqliteConnection connection, SqliteTransaction transaction, AppSettings settings)
    {
        using var command = Command(connection, transaction, """
            INSERT INTO Settings(Id, PlaybackRate, ShowEnglish, ShowIpa, Theme, WindowWidth, WindowHeight,
                                 PlaybackVolume, TextScale, TranscriptMode, ReduceMotion)
            VALUES(1, @rate, @english, @ipa, @theme, @width, @height, @volume, @scale, @mode, @motion)
            ON CONFLICT(Id) DO UPDATE SET
                PlaybackRate = excluded.PlaybackRate,
                ShowEnglish = excluded.ShowEnglish,
                ShowIpa = excluded.ShowIpa,
                Theme = excluded.Theme,
                WindowWidth = excluded.WindowWidth,
                WindowHeight = excluded.WindowHeight,
                PlaybackVolume = excluded.PlaybackVolume,
                TextScale = excluded.TextScale,
                TranscriptMode = excluded.TranscriptMode,
                ReduceMotion = excluded.ReduceMotion;
            """);
        Add(command, "@rate", settings.PlaybackRate);
        Add(command, "@english", settings.ShowEnglish ? 1L : 0L);
        Add(command, "@ipa", settings.ShowIpa ? 1L : 0L);
        Add(command, "@theme", settings.Theme);
        Add(command, "@width", settings.WindowWidth);
        Add(command, "@height", settings.WindowHeight);
        Add(command, "@volume", settings.PlaybackVolume);
        Add(command, "@scale", settings.TextScale);
        Add(command, "@mode", settings.TranscriptMode.ToString());
        Add(command, "@motion", settings.ReduceMotion ? 1L : 0L);
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Reads all ten settings columns with finite/clamped values and safe fallbacks so an
    /// unreadable stored value never prevents launch or produces an invalid backup snapshot.
    /// </summary>
    private static AppSettings ReadSettings(SqliteConnection connection, SqliteTransaction? transaction)
    {
        using var command = Command(connection, transaction,
            "SELECT PlaybackRate, ShowEnglish, ShowIpa, Theme, WindowWidth, WindowHeight, " +
            "PlaybackVolume, TextScale, TranscriptMode, ReduceMotion FROM Settings WHERE Id = 1;");
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return new AppSettings();

        var playbackRate = ReadDouble(reader, 0, MinPlaybackRate, MaxPlaybackRate, 1.0);
        if (playbackRate is not (0.75 or 1.0 or 1.25))
            playbackRate = 1.0;
        var theme = reader.IsDBNull(3) ? null : reader.GetValue(3)?.ToString();
        if (theme is not ("System" or "Light" or "Dark"))
            theme = "System";

        return new AppSettings(
            playbackRate,
            reader.GetInt64(1) != 0,
            reader.GetInt64(2) != 0,
            theme,
            ReadDouble(reader, 4, MinWindowWidth, MaxWindowWidth, 1100.0),
            ReadDouble(reader, 5, MinWindowHeight, MaxWindowHeight, 760.0),
            ReadDouble(reader, 6, 0.0, 1.0, 0.8),
            ReadDouble(reader, 7, 0.9, 1.4, 1.0),
            ParseTranscriptMode(reader.IsDBNull(8) ? null : reader.GetValue(8)?.ToString()),
            ReadBoolean(reader, 9));
    }

    private static double ReadDouble(SqliteDataReader reader, int index, double min, double max, double fallback)
    {
        if (reader.IsDBNull(index))
            return fallback;
        try
        {
            var value = Convert.ToDouble(reader.GetValue(index), CultureInfo.InvariantCulture);
            return double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
        }
        catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException)
        {
            return fallback;
        }
    }

    private static int ReadInt(SqliteDataReader reader, int index, int min, int max, int fallback)
    {
        if (reader.IsDBNull(index))
            return fallback;
        try
        {
            var value = Convert.ToInt32(reader.GetValue(index), CultureInfo.InvariantCulture);
            if (value < min)
                return fallback;
            return value > max ? max : value;
        }
        catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException)
        {
            return fallback;
        }
    }

    private static bool ReadBoolean(SqliteDataReader reader, int index)
    {
        if (reader.IsDBNull(index))
            return false;
        try
        {
            return Convert.ToInt64(reader.GetValue(index), CultureInfo.InvariantCulture) != 0;
        }
        catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException)
        {
            return false;
        }
    }

    private static TranscriptDisplayMode ParseTranscriptMode(string? value) =>
        Enum.TryParse(value, ignoreCase: true, out TranscriptDisplayMode mode) &&
        Enum.IsDefined(typeof(TranscriptDisplayMode), mode)
            ? mode
            : TranscriptDisplayMode.Full;

    private static void UpsertLessonProgress(SqliteConnection connection, SqliteTransaction transaction, LessonProgressRecord progress)
    {
        using var command = Command(connection, transaction, """
            INSERT INTO LessonProgress(LessonId, Status, LastBlockIndex, UpdatedAt)
            VALUES(@id, @status, @index, @at)
            ON CONFLICT(LessonId) DO UPDATE SET
                Status = excluded.Status, LastBlockIndex = excluded.LastBlockIndex, UpdatedAt = excluded.UpdatedAt;
            """);
        Add(command, "@id", progress.LessonId);
        Add(command, "@status", (long)(int)progress.Status);
        Add(command, "@index", progress.LastBlockIndex);
        Add(command, "@at", ToDb(progress.UpdatedAt));
        command.ExecuteNonQuery();
    }

    private static void UpsertItemProgress(SqliteConnection connection, SqliteTransaction transaction, ItemProgressRecord progress)
    {
        using var command = Command(connection, transaction, """
            INSERT INTO ItemProgress(ItemId, Skill, Confidence, Repetitions, IntervalDays, DueAt, LastReviewedAt)
            VALUES(@id, @skill, @confidence, @reps, @interval, @due, @reviewed)
            ON CONFLICT(ItemId) DO UPDATE SET
                Skill = excluded.Skill, Confidence = excluded.Confidence,
                Repetitions = excluded.Repetitions, IntervalDays = excluded.IntervalDays,
                DueAt = excluded.DueAt, LastReviewedAt = excluded.LastReviewedAt;
            """);
        Add(command, "@id", progress.ItemId);
        Add(command, "@skill", (long)(int)progress.Skill);
        Add(command, "@confidence", progress.Confidence);
        Add(command, "@reps", progress.Repetitions);
        Add(command, "@interval", progress.IntervalDays);
        Add(command, "@due", ToDb(progress.DueAt));
        Add(command, "@reviewed", progress.LastReviewedAt is null ? null : ToDb(progress.LastReviewedAt.Value));
        command.ExecuteNonQuery();
    }

    private static void UpsertVocabulary(SqliteConnection connection, SqliteTransaction transaction, SavedVocabularyRecord word)
    {
        using var command = Command(connection, transaction, """
            INSERT INTO SavedVocabulary(VocabularyId, SavedAt) VALUES(@id, @at)
            ON CONFLICT(VocabularyId) DO UPDATE SET SavedAt = excluded.SavedAt;
            """);
        Add(command, "@id", word.VocabularyId);
        Add(command, "@at", ToDb(word.SavedAt));
        command.ExecuteNonQuery();
    }

    private static void UpsertNote(SqliteConnection connection, SqliteTransaction transaction, NoteRecord note)
    {
        var id = string.IsNullOrWhiteSpace(note.Id) ? Guid.NewGuid().ToString("N") : note.Id;
        using var command = Command(connection, transaction, """
            INSERT INTO Notes(Id, LessonId, BlockId, Text, UpdatedAt)
            VALUES(@id, @lesson, @block, @text, @at)
            ON CONFLICT(Id) DO UPDATE SET
                LessonId = excluded.LessonId, BlockId = excluded.BlockId,
                Text = excluded.Text, UpdatedAt = excluded.UpdatedAt;
            """);
        Add(command, "@id", id);
        Add(command, "@lesson", note.LessonId);
        Add(command, "@block", note.BlockId);
        Add(command, "@text", note.Text);
        Add(command, "@at", ToDb(note.UpdatedAt));
        command.ExecuteNonQuery();
    }

    private static void UpsertBookmark(SqliteConnection connection, SqliteTransaction transaction, BookmarkRecord bookmark)
    {
        var id = string.IsNullOrWhiteSpace(bookmark.Id) ? Guid.NewGuid().ToString("N") : bookmark.Id;
        using var command = Command(connection, transaction, """
            INSERT INTO Bookmarks(Id, LessonId, BlockId, CreatedAt)
            VALUES(@id, @lesson, @block, @at)
            ON CONFLICT(Id) DO UPDATE SET
                LessonId = excluded.LessonId, BlockId = excluded.BlockId, CreatedAt = excluded.CreatedAt;
            """);
        Add(command, "@id", id);
        Add(command, "@lesson", bookmark.LessonId);
        Add(command, "@block", bookmark.BlockId);
        Add(command, "@at", ToDb(bookmark.CreatedAt));
        command.ExecuteNonQuery();
    }

    private static void InsertEvent(SqliteConnection connection, SqliteTransaction transaction, EventRecord reviewEvent)
    {
        var id = string.IsNullOrWhiteSpace(reviewEvent.Id) ? Guid.NewGuid().ToString("N") : reviewEvent.Id;
        using var command = Command(connection, transaction, """
            INSERT INTO Events(Id, Type, LessonId, ItemId, Detail, CreatedAt)
            VALUES(@id, @type, @lesson, @item, @detail, @at)
            ON CONFLICT(Id) DO UPDATE SET
                Type = excluded.Type, LessonId = excluded.LessonId, ItemId = excluded.ItemId,
                Detail = excluded.Detail, CreatedAt = excluded.CreatedAt;
            """);
        Add(command, "@id", id);
        Add(command, "@type", reviewEvent.Type);
        Add(command, "@lesson", reviewEvent.LessonId);
        Add(command, "@item", reviewEvent.ItemId);
        Add(command, "@detail", reviewEvent.Detail);
        Add(command, "@at", ToDb(reviewEvent.CreatedAt));
        command.ExecuteNonQuery();
    }

    private void PruneEvents(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = Command(connection, transaction,
            $"DELETE FROM Events WHERE rowid IN (SELECT rowid FROM Events ORDER BY CreatedAt DESC, rowid DESC LIMIT -1 OFFSET {EventRetentionLimit});");
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Reads item progress defensively: repetitions are bounded by the scheduler cap and
    /// confidence/skill/interval are clamped so hostile rows cannot corrupt scheduling.
    /// </summary>
    private static ItemProgressRecord ReadItemProgress(SqliteDataReader reader) => new(
        reader.GetString(0),
        (Skill)ReadInt(reader, 1, 0, (int)Skill.Production, 0),
        ReadInt(reader, 2, 0, 5, 0),
        ReadInt(reader, 3, 0, ReviewScheduler.MaxRepetitions, 0),
        ReadInt(reader, 4, 0, MaxIntervalDays, 0),
        FromDb(reader.GetString(5)),
        reader.IsDBNull(6) ? null : FromDb(reader.GetString(6)));

    // ------------------------------------------------------------- plumbing

    private SqliteConnection OpenConnection()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = _databasePath,
            Pooling = true,
            DefaultTimeout = CommandTimeoutSeconds
        };
        var connection = new SqliteConnection(builder.ToString());
        try
        {
            connection.Open();
            using var command = connection.CreateCommand();
            // Applied on every connection: WAL readers/writers coexist, writes are durable
            // without an fsync per commit, FKs are honored, and locks wait instead of failing.
            command.CommandText =
                "PRAGMA foreign_keys = ON; " +
                $"PRAGMA busy_timeout = {BusyTimeoutMilliseconds}; " +
                "PRAGMA journal_mode = WAL; " +
                "PRAGMA synchronous = NORMAL;";
            command.CommandTimeout = CommandTimeoutSeconds;
            command.ExecuteNonQuery();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static SqliteCommand Command(SqliteConnection connection, SqliteTransaction? transaction, string sql)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = CommandTimeoutSeconds;
        if (transaction is not null)
            command.Transaction = transaction;
        return command;
    }

    private static void Add(SqliteCommand command, string name, object? value) =>
        command.Parameters.AddWithValue(name, value ?? DBNull.Value);

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static string ToDb(DateTime value) => ToUtc(value).ToString("O", CultureInfo.InvariantCulture);

    private static DateTime FromDb(string value) =>
        ToUtc(DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));
}
