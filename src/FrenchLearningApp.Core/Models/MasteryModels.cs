using System.Text.Json.Serialization;

namespace FrenchLearningApp.Core.Models;

public enum CanDoActivityMode
{
    Reception,
    Production,
    Interaction,
    OnlineInteraction,
    Mediation
}

public enum CanDoEdgeKind
{
    Teaches,
    Practises,
    Evidences,
    Reviews
}

public enum InputMode
{
    Reading,
    Listening,
    ListeningAndReading
}

public enum TaskArtefactType
{
    Text,
    Recording
}

/// <summary>Explicit local minima for can-do evidence. Defaults apply when omitted.</summary>
public sealed record EvidenceRule(
    [property: JsonPropertyName("minFirstAttemptSuccesses")] int MinFirstAttemptSuccesses = 2,
    [property: JsonPropertyName("minDelayedSuccesses")] int MinDelayedSuccesses = 1,
    [property: JsonPropertyName("minCumulativeSuccesses")] int MinCumulativeSuccesses = 1,
    [property: JsonPropertyName("minArtefacts")] int MinArtefacts = 1,
    [property: JsonPropertyName("recencyDays")] int RecencyDays = 90);

public sealed record CanDoDescriptor(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("level")] CefrLevel Level,
    [property: JsonPropertyName("mode")] CanDoActivityMode Mode,
    [property: JsonPropertyName("skills")] IReadOnlyList<Skill> Skills,
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("provenance")] string Provenance,
    [property: JsonPropertyName("parentIds")] IReadOnlyList<string>? ParentIds = null,
    [property: JsonPropertyName("evidenceRule")] EvidenceRule? EvidenceRule = null);

public sealed record CanDoEdge(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("fromId")] string FromId,
    [property: JsonPropertyName("toId")] string ToId,
    [property: JsonPropertyName("kind")] CanDoEdgeKind Kind);

/// <summary>A library-owned comprehension check; converted to a MultipleChoice Exercise at runtime.</summary>
public sealed record InputCheck(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("prompt")] string Prompt,
    [property: JsonPropertyName("options")] IReadOnlyList<string> Options,
    [property: JsonPropertyName("answer")] string Answer,
    [property: JsonPropertyName("explanation")] string Explanation,
    [property: JsonPropertyName("skill")] Skill Skill);

public sealed record InputLibraryItem(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("lessonId")] string LessonId,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("mode")] InputMode Mode,
    [property: JsonPropertyName("french")] string French,
    [property: JsonPropertyName("english")] string English,
    [property: JsonPropertyName("audioFile")] string? AudioFile = null,
    [property: JsonPropertyName("vocabularyIds")] IReadOnlyList<string>? VocabularyIds = null,
    [property: JsonPropertyName("grammarIds")] IReadOnlyList<string>? GrammarIds = null,
    [property: JsonPropertyName("canDoIds")] IReadOnlyList<string>? CanDoIds = null,
    [property: JsonPropertyName("checks")] IReadOnlyList<InputCheck>? Checks = null,
    [property: JsonPropertyName("mediationPrompt")] string? MediationPrompt = null,
    [property: JsonPropertyName("provenance")] string Provenance = "",
    [property: JsonPropertyName("licenceNote")] string LicenceNote = "",
    [property: JsonPropertyName("difficultyBand")] string DifficultyBand = "");

public sealed record RubricCriterion(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("guidance")] string Guidance);

public sealed record TaskPack(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("lessonId")] string LessonId,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("scenarioEnglish")] string ScenarioEnglish,
    [property: JsonPropertyName("inputIds")] IReadOnlyList<string>? InputIds = null,
    [property: JsonPropertyName("artefactType")] TaskArtefactType ArtefactType = TaskArtefactType.Text,
    [property: JsonPropertyName("frenchPrompt")] string? FrenchPrompt = null,
    [property: JsonPropertyName("modelText")] string? ModelText = null,
    [property: JsonPropertyName("rubric")] IReadOnlyList<RubricCriterion>? Rubric = null,
    [property: JsonPropertyName("canDoIds")] IReadOnlyList<string>? CanDoIds = null,
    [property: JsonPropertyName("reflectionPrompt")] string? ReflectionPrompt = null);

public sealed record CumulativeCheck(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("itemIds")] IReadOnlyList<string> ItemIds,
    [property: JsonPropertyName("canDoIds")] IReadOnlyList<string>? CanDoIds = null);

public sealed record SpiralLink(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("fromLessonId")] string FromLessonId,
    [property: JsonPropertyName("toLessonId")] string ToLessonId,
    [property: JsonPropertyName("itemIds")] IReadOnlyList<string>? ItemIds = null,
    [property: JsonPropertyName("note")] string Note = "");
