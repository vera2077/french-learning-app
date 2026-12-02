using System.Text.Json.Serialization;
using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Core.Models;

public enum LessonStatus
{
    NotStarted,
    InProgress,
    Completed
}

public enum ReviewOutcome
{
    Failed,
    PassedFirstAttempt,
    PassedAfterRetry
}

public enum TranscriptDisplayMode
{
    Full,
    CurrentSegment
}

public sealed record AppSettings(
    [property: JsonPropertyName("playbackRate")] double PlaybackRate = 1.0,
    [property: JsonPropertyName("showEnglish")] bool ShowEnglish = true,
    [property: JsonPropertyName("showIpa")] bool ShowIpa = true,
    [property: JsonPropertyName("theme")] string Theme = "System",
    [property: JsonPropertyName("windowWidth")] double WindowWidth = 1100,
    [property: JsonPropertyName("windowHeight")] double WindowHeight = 760,
    [property: JsonPropertyName("playbackVolume")] double PlaybackVolume = 0.8,
    [property: JsonPropertyName("textScale")] double TextScale = 1.0,
    [property: JsonPropertyName("transcriptMode"), JsonConverter(typeof(JsonStringEnumConverter<TranscriptDisplayMode>))] TranscriptDisplayMode TranscriptMode = TranscriptDisplayMode.Full,
    [property: JsonPropertyName("reduceMotion")] bool ReduceMotion = false);

public sealed record LessonProgressRecord(
    [property: JsonPropertyName("lessonId")] string LessonId,
    [property: JsonPropertyName("status")] LessonStatus Status,
    [property: JsonPropertyName("lastBlockIndex")] int LastBlockIndex,
    [property: JsonPropertyName("updatedAt")] DateTime UpdatedAt);

public sealed record ItemProgressRecord(
    [property: JsonPropertyName("itemId")] string ItemId,
    [property: JsonPropertyName("skill")] Skill Skill,
    [property: JsonPropertyName("confidence")] int Confidence,
    [property: JsonPropertyName("repetitions")] int Repetitions,
    [property: JsonPropertyName("intervalDays")] int IntervalDays,
    [property: JsonPropertyName("dueAt")] DateTime DueAt,
    [property: JsonPropertyName("lastReviewedAt")] DateTime? LastReviewedAt);

public sealed record SavedVocabularyRecord(
    [property: JsonPropertyName("vocabularyId")] string VocabularyId,
    [property: JsonPropertyName("savedAt")] DateTime SavedAt);

public sealed record NoteRecord(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("lessonId")] string LessonId,
    [property: JsonPropertyName("blockId")] string? BlockId,
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("updatedAt")] DateTime UpdatedAt);

public sealed record BookmarkRecord(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("lessonId")] string LessonId,
    [property: JsonPropertyName("blockId")] string BlockId,
    [property: JsonPropertyName("createdAt")] DateTime CreatedAt);

public sealed record EventRecord(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("lessonId")] string? LessonId,
    [property: JsonPropertyName("itemId")] string? ItemId,
    [property: JsonPropertyName("detail")] string Detail,
    [property: JsonPropertyName("createdAt")] DateTime CreatedAt);

public sealed record ProgressSummary(
    int LessonsCompleted,
    int LessonsInProgress,
    int ItemsTracked,
    int ItemsDue,
    int SavedVocabulary,
    double AverageConfidence);

public sealed record BackupSnapshot(
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("appVersion")] string AppVersion,
    [property: JsonPropertyName("contentVersion")] string ContentVersion,
    [property: JsonPropertyName("exportedAt")] DateTime ExportedAt,
    [property: JsonPropertyName("settings")] AppSettings Settings,
    [property: JsonPropertyName("lessonProgress")] IReadOnlyList<LessonProgressRecord> LessonProgress,
    [property: JsonPropertyName("itemProgress")] IReadOnlyList<ItemProgressRecord> ItemProgress,
    [property: JsonPropertyName("savedVocabulary")] IReadOnlyList<SavedVocabularyRecord> SavedVocabulary,
    [property: JsonPropertyName("notes")] IReadOnlyList<NoteRecord> Notes,
    [property: JsonPropertyName("bookmarks")] IReadOnlyList<BookmarkRecord> Bookmarks,
    [property: JsonPropertyName("events")] IReadOnlyList<EventRecord> Events);

public sealed record BackupFile(
    [property: JsonPropertyName("formatVersion")] int FormatVersion,
    [property: JsonPropertyName("payloadSha256")] string PayloadSha256,
    [property: JsonPropertyName("snapshot")] BackupSnapshot Snapshot);
