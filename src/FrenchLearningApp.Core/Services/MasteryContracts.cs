using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Core.Services;

/// <summary>Read-only queries over the cached mastery curriculum.</summary>
public interface IMasteryCatalog
{
    Curriculum Curriculum { get; }
    Unit? FindUnit(string unitId);
    CanDoDescriptor? FindDescriptor(string canDoId);
    IReadOnlyList<string> CanDoIdsForItem(string itemId);
    MasteryExerciseItem? ResolveExercise(string itemId);
    IReadOnlyList<MasteryExerciseItem> ResolveExerciseItems(IReadOnlyList<string> itemIds);
    Exercise ToExercise(InputLibraryItem item, InputCheck check);
}

public interface IMasteryEvidenceService
{
    UnitMasteryEvidence Evaluate(string unitId, DateTime now, IReadOnlyList<RecordingEvidence> recordings);
}

public interface ICumulativeSessionSelector
{
    CumulativeSession Build(string unitId, string? checkId, DateTime now);
}

public interface IStudyPlanService
{
    IReadOnlyList<StudySuggestion> Build(string unitId, DateTime now);
}

public sealed record RecordingEvidence(string Id, string TaskId, DateTime CreatedAt);

public sealed record MasteryExerciseItem(
    Exercise Exercise, string LessonId, string SourceKind, IReadOnlyList<string> CanDoIds);

public sealed record EvidenceCounts(int FirstAttempt, int Delayed, int Cumulative, int Artefacts);

public enum MasteryEvidenceStatus
{
    NeedsEvidence,
    Developing,
    SecureInThisApp
}

public sealed record CanDoEvidence(
    string CanDoId,
    string Text,
    CanDoActivityMode Mode,
    IReadOnlyList<Skill> Skills,
    EvidenceCounts Counts,
    EvidenceRule Rule,
    MasteryEvidenceStatus Status,
    bool NeedsRefresh,
    string Explanation);

public sealed record UnitMasteryEvidence(string UnitId, IReadOnlyList<CanDoEvidence> Descriptors);

public sealed record CumulativeSession(
    string UnitId, string? CheckId, string Title, IReadOnlyList<MasteryExerciseItem> Items);

public sealed record StudySuggestion(
    string Id, string Kind, string Title, string Reason, string Route, object? Parameter);
