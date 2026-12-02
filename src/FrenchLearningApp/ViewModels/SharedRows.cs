using System;
using System.Collections.Generic;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>Small read-only UI rows shared by the route views (see docs/UI_CONTRACT.md).</summary>
public sealed record PathItem(
    CefrLevel Level,
    string UnitTitle,
    string LessonTitle,
    string LessonId,
    LessonStatus Status,
    string Summary);

public sealed record VocabularyCard(
    string VocabularyId,
    string French,
    string English,
    string Gender,
    string Ipa,
    string AudioFile,
    string ExampleFrench,
    string ExampleEnglish);

public sealed record ReviewCard(
    string ItemId,
    Skill Skill,
    string Prompt,
    string Answer,
    string AudioFile,
    IReadOnlyList<string>? Options = null);

public enum PracticeSessionKind
{
    Lesson,
    Checkpoint,
    Input,
    Cumulative
}

/// <summary>Speaking task paired with its human-readable kind label.</summary>
public sealed record SpeakingTaskRow(SpeakingTask Task, string KindLabel);

/// <summary>Readable recent activity for the Progress page.</summary>
public sealed record ProgressEventRow(
    string Type,
    string WhenText,
    string LessonId,
    string LessonTitle,
    string Detail);

public sealed record LevelProgressRow(
    CefrLevel Level,
    int LessonsCompleted,
    int LessonsTotal,
    double CompletionRatio);

public sealed record SearchResult(
    string LessonId,
    string LessonTitle,
    string UnitTitle,
    CefrLevel Level,
    string MatchText);

/// <summary>Identifies a lecture and optional segment for cross-route navigation.</summary>
public sealed record LectureTarget(string LessonId, string? BlockId, bool AdvanceAfterReturn = false);

/// <summary>One lecture section in the lesson outline.</summary>
public sealed record LectureSectionRow(
    LectureSection Section,
    int Index,
    string Title,
    string KindLabel,
    int BlockCount,
    int EstimatedMinutes,
    bool IsCurrent,
    bool IsComplete);

/// <summary>Unit-aware Path card with its lesson rows.</summary>
public sealed record UnitPathRow(
    string UnitId,
    string LevelCode,
    string Title,
    string Description,
    IReadOnlyList<string> CanDo,
    int LessonCount,
    int CompletedCount,
    IReadOnlyList<PathItem> Lessons);

/// <summary>Checkpoint practice subset with the lecture block to return to.</summary>
public sealed record PracticeTarget(
    string LessonId,
    IReadOnlyList<string> ExerciseIds,
    string? ReturnBlockId,
    bool IsCheckpoint,
    string? UnitId = null,
    string? CheckId = null,
    PracticeSessionKind SessionKind = PracticeSessionKind.Lesson,
    string? ReturnRoute = null);

public sealed record NoteRow(
    string Id,
    string LessonId,
    string? BlockId,
    string Text,
    DateTime UpdatedAt,
    string LessonTitle,
    string BlockLabel,
    int BlockIndex);

public sealed record BookmarkRow(
    string Id,
    string LessonId,
    string BlockId,
    DateTime CreatedAt,
    string LessonTitle,
    string BlockLabel,
    int BlockIndex);

public enum PhraseLookupKind
{
    Vocabulary,
    Grammar,
    Lecture,
    Exercise
}

public sealed record PhraseLookupResult(
    string Key,
    PhraseLookupKind Kind,
    string? LessonId,
    string? BlockId,
    string LessonTitle,
    string French,
    string English,
    string Ipa,
    string AudioFile,
    string Detail,
    string RelatedText);

public sealed record SkillMasteryRow(
    Skill Skill,
    int Tracked,
    int Mature,
    int Due,
    double AverageConfidence,
    string Definition);

public sealed record ItemMasteryRow(
    string ItemId,
    Skill Skill,
    string Prompt,
    CefrLevel Level,
    string LessonTitle,
    int Confidence,
    bool IsMature,
    bool IsDue,
    DateTime DueAt);

public sealed record LevelMasteryRow(
    CefrLevel Level,
    int Tracked,
    int Mature,
    int Due,
    double AverageConfidence);

/// <summary>Cross-route target for speaking practice.</summary>
public sealed record SpeakingTarget(string LessonId, string? BlockId);

public sealed record SpeakingChecklistRow(string Text, bool IsChecked);

public sealed record RecordingRow(
    string Id,
    DateTime CreatedAt,
    TimeSpan Duration,
    string TaskId,
    string FileName,
    string TaskTitle = "");

public sealed record InputLibraryRow(
    string Id,
    string Title,
    string ModeLabel,
    string DifficultyBand,
    int CheckCount,
    int CanDoCount,
    InputLibraryItem Item);

public sealed record TaskPackRow(
    string Id,
    string Title,
    string ArtefactLabel,
    int CanDoCount,
    int RubricCount,
    TaskPack Pack);

public sealed record CanDoEvidenceRow(
    string CanDoId,
    string Text,
    string ModeLabel,
    string StatusLabel,
    bool NeedsRefresh,
    string CountsText,
    CanDoEvidence Evidence);

public sealed record StudySuggestionRow(
    string Id,
    string Kind,
    string Title,
    string Reason,
    string Route,
    StudySuggestion Suggestion);
