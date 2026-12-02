using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Produces at most five deterministic, inspectable study suggestions. Computed on demand;
/// no obligations, streaks, ranks, or learner-state writes.
/// </summary>
public sealed class StudyPlanService : IStudyPlanService
{
    private readonly IMasteryCatalog _catalog;
    private readonly ILearnerStore _store;

    public StudyPlanService(IMasteryCatalog catalog, ILearnerStore store)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public IReadOnlyList<StudySuggestion> Build(string unitId, DateTime now)
    {
        var unit = _catalog.FindUnit(unitId)
            ?? throw new ArgumentException($"Unknown unit id: '{unitId}'.", nameof(unitId));
        var suggestions = new List<StudySuggestion>();
        var lessonIds = new HashSet<string>(
            (unit.Lessons ?? Array.Empty<Lesson>()).Where(l => l is not null && !string.IsNullOrEmpty(l.Id))
                .Select(l => l!.Id), StringComparer.Ordinal);

        var due = _store.GetDueItems(now).FirstOrDefault(item =>
            item is not null && !string.IsNullOrEmpty(item.ItemId) &&
            lessonIds.Contains(_catalog.ResolveExercise(item.ItemId)?.LessonId ?? string.Empty));
        if (due is not null)
            suggestions.Add(new StudySuggestion(
                $"{unit.Id}:due-review", "review", "Review a due item",
                "This item is due for retrieval practice.", "Review", null));

        var progress = _store.GetAllItemProgress().ToDictionary(p => p?.ItemId ?? string.Empty, p => p, StringComparer.Ordinal);
        MasteryExerciseItem? weakestInput = null;
        int weakestConfidence = int.MaxValue;
        foreach (var input in unit.InputLibrary ?? Array.Empty<InputLibraryItem>())
        {
            if (input?.Checks is null)
                continue;
            foreach (var check in input.Checks)
            {
                if (check is null || string.IsNullOrEmpty(check.Id))
                    continue;
                var confidence = progress.TryGetValue(check.Id, out var row) && row is not null
                    ? row.Confidence : 0;
                if (confidence < weakestConfidence)
                {
                    weakestConfidence = confidence;
                    weakestInput = _catalog.ResolveExercise(check.Id);
                }
            }
        }
        if (weakestInput is not null)
            suggestions.Add(new StudySuggestion(
                $"{unit.Id}:library", "library", "Practise a library input",
                "An input check has the least retained confidence in this unit.", "Library", unit.Id));

        if (unit.CumulativeCheck is not null)
            suggestions.Add(new StudySuggestion(
                $"{unit.Id}:cumulative", "cumulative", "Try the unit cumulative check",
                "A short mixed session reuses items from this unit.", "Diagnostics", unit.Id));

        var task = (unit.TaskPacks ?? Array.Empty<TaskPack>()).FirstOrDefault(t => t is not null && !string.IsNullOrEmpty(t.Id));
        if (task is not null)
            suggestions.Add(new StudySuggestion(
                $"{unit.Id}:task", "task", "Complete a solo task",
                "A short practical task produces a local artefact.", "Tasks", unit.Id));

        var statuses = _store.GetLessonProgress().ToDictionary(
            p => p?.LessonId ?? string.Empty, p => p?.Status ?? LessonStatus.NotStarted, StringComparer.Ordinal);
        var nextLesson = (unit.Lessons ?? Array.Empty<Lesson>()).FirstOrDefault(l =>
            l is not null && !string.IsNullOrEmpty(l.Id) &&
            statuses.GetValueOrDefault(l.Id) != LessonStatus.Completed);
        if (nextLesson is not null)
            suggestions.Add(new StudySuggestion(
                $"{unit.Id}:lesson", "lesson", "Continue a lesson",
                "This lesson is not marked complete yet.", "Lecture", nextLesson.Id));

        return suggestions.Take(5).ToArray();
    }
}
