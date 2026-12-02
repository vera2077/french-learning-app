using System.Text.Json.Serialization;

namespace FrenchLearningApp.Core.Models;

public enum CefrLevel
{
    A1,
    A2,
    B1,
    B2,
    C1
}

public enum LectureBlockKind
{
    Explanation,
    Example,
    Dialogue,
    PracticePrompt,
    Objective,
    WarmUp,
    Notice,
    Listening,
    Reading,
    GuidedPractice,
    Checkpoint,
    Recap,
    Culture
}

public enum LectureSectionKind
{
    Orientation,
    Presentation,
    Communication,
    GuidedPractice,
    Consolidation
}

public enum ExerciseType
{
    MultipleChoice,
    FillBlank,
    WordOrder,
    Translation,
    Dictation,
    ReadingComprehension,
    Writing,
    DialogueCompletion
}

public enum Skill
{
    Recognition,
    Meaning,
    Listening,
    Grammar,
    Production
}

public sealed record Curriculum(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("levels")] IReadOnlyList<Level> Levels,
    [property: JsonPropertyName("version")] string Version = "0.1.0",
    [property: JsonPropertyName("minimumAppVersion")] string MinimumAppVersion = "1.0.0");

public sealed record Level(
    [property: JsonPropertyName("code")] CefrLevel Code,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("units")] IReadOnlyList<Unit> Units);

public sealed record Unit(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("canDo")] IReadOnlyList<string> CanDo,
    [property: JsonPropertyName("lessons")] IReadOnlyList<Lesson> Lessons,
    [property: JsonPropertyName("canDoGraph")] IReadOnlyList<CanDoDescriptor>? CanDoGraph = null,
    [property: JsonPropertyName("canDoEdges")] IReadOnlyList<CanDoEdge>? CanDoEdges = null,
    [property: JsonPropertyName("inputLibrary")] IReadOnlyList<InputLibraryItem>? InputLibrary = null,
    [property: JsonPropertyName("taskPacks")] IReadOnlyList<TaskPack>? TaskPacks = null,
    [property: JsonPropertyName("spiralLinks")] IReadOnlyList<SpiralLink>? SpiralLinks = null,
    [property: JsonPropertyName("cumulativeCheck")] CumulativeCheck? CumulativeCheck = null);

/// <summary>
/// A schema-2 lesson. Only <see cref="Sections"/> is serialized; <see cref="Lecture"/> is a
/// computed compatibility view over the sections for existing backup, search, index,
/// speaking, and smoke consumers.
/// </summary>
public sealed record Lesson(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("unitId")] string UnitId,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("topic")] string Topic,
    [property: JsonPropertyName("summary")] string Summary,
    [property: JsonPropertyName("grammar")] IReadOnlyList<GrammarPoint> Grammar,
    [property: JsonPropertyName("vocabulary")] IReadOnlyList<VocabularyItem> Vocabulary,
    [property: JsonPropertyName("exercises")] IReadOnlyList<Exercise> Exercises,
    [property: JsonPropertyName("sections")] IReadOnlyList<LectureSection> Sections,
    [property: JsonPropertyName("speaking")] IReadOnlyList<SpeakingTask>? Speaking = null,
    [property: JsonPropertyName("objectives")] IReadOnlyList<string>? Objectives = null,
    [property: JsonPropertyName("estimatedMinutes")] int EstimatedMinutes = 0,
    [property: JsonPropertyName("prerequisiteLessonIds")] IReadOnlyList<string>? PrerequisiteLessonIds = null,
    [property: JsonPropertyName("spiralFromLessonIds")] IReadOnlyList<string>? SpiralFromLessonIds = null,
    [property: JsonPropertyName("recycledItemIds")] IReadOnlyList<string>? RecycledItemIds = null)
{
    /// <summary>All blocks in section order; never serialized in schema 2.</summary>
    [JsonIgnore]
    public IReadOnlyList<LectureBlock> Lecture => Sections.SelectMany(section => section.Blocks).ToArray();
}

public sealed record LectureSection(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("kind")] LectureSectionKind Kind,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("objective")] string Objective,
    [property: JsonPropertyName("estimatedMinutes")] int EstimatedMinutes,
    [property: JsonPropertyName("blocks")] IReadOnlyList<LectureBlock> Blocks);

public sealed record GrammarPoint(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("explanation")] string Explanation,
    [property: JsonPropertyName("examples")] IReadOnlyList<string> Examples);

public sealed record VocabularyItem(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("french")] string French,
    [property: JsonPropertyName("english")] string English,
    [property: JsonPropertyName("gender")] string? Gender,
    [property: JsonPropertyName("ipa")] string? Ipa,
    [property: JsonPropertyName("audioFile")] string AudioFile,
    [property: JsonPropertyName("exampleFrench")] string ExampleFrench,
    [property: JsonPropertyName("exampleEnglish")] string ExampleEnglish);

public sealed record LectureBlock(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("kind")] LectureBlockKind Kind,
    [property: JsonPropertyName("english")] string English,
    [property: JsonPropertyName("french")] string? French,
    [property: JsonPropertyName("ipa")] string? Ipa,
    [property: JsonPropertyName("audioFile")] string AudioFile,
    [property: JsonPropertyName("title")] string? Title = null,
    [property: JsonPropertyName("exerciseIds")] IReadOnlyList<string>? ExerciseIds = null,
    [property: JsonPropertyName("vocabularyIds")] IReadOnlyList<string>? VocabularyIds = null,
    [property: JsonPropertyName("grammarIds")] IReadOnlyList<string>? GrammarIds = null);

public sealed record Exercise(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("type")] ExerciseType Type,
    [property: JsonPropertyName("skill")] Skill Skill,
    [property: JsonPropertyName("prompt")] string Prompt,
    [property: JsonPropertyName("french")] string? French,
    [property: JsonPropertyName("options")] IReadOnlyList<string>? Options,
    [property: JsonPropertyName("answer")] string Answer,
    [property: JsonPropertyName("acceptableAnswers")] IReadOnlyList<string>? AcceptableAnswers,
    [property: JsonPropertyName("tokens")] IReadOnlyList<string>? Tokens,
    [property: JsonPropertyName("explanation")] string Explanation,
    [property: JsonPropertyName("audioFile")] string? AudioFile,
    [property: JsonPropertyName("checklist")] IReadOnlyList<string>? Checklist = null);

public enum SpeakingTaskKind
{
    Shadowing,
    SpeakingPrompt,
    MinimalPair,
    RhythmGuidance
}

/// <summary>
/// A text-only speaking self-assessment task. ModelItemId, when present, points at a
/// lecture block or vocabulary item in the same lesson; no media fields are introduced.
/// </summary>
public sealed record SpeakingTask(
    string Id,
    SpeakingTaskKind Kind,
    string Title,
    string French,
    string EnglishGuidance,
    IReadOnlyList<string> Checklist,
    string Guidance,
    string? ModelItemId = null);

/// <summary>Schema-2 course manifest: metadata plus safe relative unit references.</summary>
public sealed record CurriculumManifest(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("levels")] IReadOnlyList<ManifestLevel> Levels,
    [property: JsonPropertyName("version")] string Version = "1.1.0",
    [property: JsonPropertyName("minimumAppVersion")] string MinimumAppVersion = "1.1.0");

public sealed record ManifestLevel(
    [property: JsonPropertyName("code")] CefrLevel Code,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("units")] IReadOnlyList<UnitSource> Units);

/// <summary>Unit sourceFile is relative to content/units (an optional "units/" prefix is accepted).</summary>
public sealed record UnitSource(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("sourceFile")] string SourceFile);
