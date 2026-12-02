using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Builds optional cumulative sessions from authored content. Purely read-only: it never
/// writes learner state and uses the existing catalog resolution for every item.
/// </summary>
public sealed class CumulativeSessionSelector : ICumulativeSessionSelector
{
    private const int AutoSessionLimit = 12;
    private readonly IMasteryCatalog _catalog;

    public CumulativeSessionSelector(IMasteryCatalog catalog)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    public CumulativeSession Build(string unitId, string? checkId, DateTime now)
    {
        var unit = _catalog.FindUnit(unitId)
            ?? throw new ArgumentException($"Unknown unit id: '{unitId}'.", nameof(unitId));

        if (!string.IsNullOrWhiteSpace(checkId))
        {
            var authored = unit.CumulativeCheck
                ?? throw new ArgumentException($"Unit '{unitId}' has no cumulative check.", nameof(checkId));
            if (!string.Equals(authored.Id, checkId, StringComparison.Ordinal))
                throw new ArgumentException(
                    $"Unknown cumulative check '{checkId}' for unit '{unitId}'.", nameof(checkId));
            return new CumulativeSession(
                unit.Id, authored.Id, authored.Title, _catalog.ResolveExerciseItems(authored.ItemIds));
        }

        // Deterministic fallback: only items linked by Practises/Evidences edges between
        // a descriptor in this unit and an auto-graded item are eligible.
        var descriptorIds = new HashSet<string>(
            (unit.CanDoGraph ?? Array.Empty<CanDoDescriptor>())
                .Where(d => d is not null && !string.IsNullOrEmpty(d.Id)).Select(d => d!.Id),
            StringComparer.Ordinal);
        var autoGradedIds = new HashSet<string>(
            (unit.Lessons ?? Array.Empty<Lesson>())
                .SelectMany(l => l?.Exercises ?? Array.Empty<Exercise>())
                .Where(e => e is not null && e.Type != ExerciseType.Writing && !string.IsNullOrEmpty(e.Id))
                .Select(e => e!.Id), StringComparer.Ordinal);
        var inputCheckIds = new HashSet<string>(
            (unit.InputLibrary ?? Array.Empty<InputLibraryItem>())
                .SelectMany(i => i?.Checks ?? Array.Empty<InputCheck>())
                .Where(c => c is not null && !string.IsNullOrEmpty(c.Id))
                .Select(c => c!.Id), StringComparer.Ordinal);
        var eligible = new HashSet<string>(StringComparer.Ordinal);
        foreach (var edge in unit.CanDoEdges ?? Array.Empty<CanDoEdge>())
        {
            if (edge is null || edge.Kind is not (CanDoEdgeKind.Practises or CanDoEdgeKind.Evidences))
                continue;
            var fromIsDescriptor = descriptorIds.Contains(edge.FromId);
            var toIsDescriptor = descriptorIds.Contains(edge.ToId);
            if (fromIsDescriptor == toIsDescriptor)
                continue; // exactly one endpoint must be a descriptor in this unit
            var itemId = fromIsDescriptor ? edge.ToId : edge.FromId;
            if (autoGradedIds.Contains(itemId) || inputCheckIds.Contains(itemId))
                eligible.Add(itemId);
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var ordered = new List<string>();
        foreach (var lesson in unit.Lessons ?? Array.Empty<Lesson>())
        {
            if (lesson?.Exercises is null)
                continue;
            foreach (var exercise in lesson.Exercises)
            {
                if (exercise is null || exercise.Type == ExerciseType.Writing || string.IsNullOrEmpty(exercise.Id))
                    continue;
                if (eligible.Contains(exercise.Id) && seen.Add(exercise.Id))
                    ordered.Add(exercise.Id);
            }
        }
        foreach (var input in unit.InputLibrary ?? Array.Empty<InputLibraryItem>())
        {
            if (input?.Checks is null)
                continue;
            foreach (var check in input.Checks)
            {
                if (check is null || string.IsNullOrEmpty(check.Id))
                    continue;
                if (eligible.Contains(check.Id) && seen.Add(check.Id))
                    ordered.Add(check.Id);
            }
        }

        var selected = ordered.Take(AutoSessionLimit).ToArray();
        return new CumulativeSession(unit.Id, null, "Cumulative practice", _catalog.ResolveExerciseItems(selected));
    }
}
