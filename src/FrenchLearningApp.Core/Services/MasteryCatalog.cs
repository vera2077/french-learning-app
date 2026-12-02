using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Read-only lookup layer over the cached schema-3 curriculum. All maps are built once;
/// nothing here writes learner state.
/// </summary>
public sealed class MasteryCatalog : IMasteryCatalog
{
    private readonly Dictionary<string, Unit> _units = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (Lesson Lesson, Unit Unit)> _lessons = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CanDoDescriptor> _descriptors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (InputLibraryItem Item, InputCheck Check)> _checks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (TaskPack Pack, Unit Unit)> _tasks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (Exercise Exercise, string LessonId)> _exercises = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _itemCanDos = new(StringComparer.Ordinal);

    public MasteryCatalog(IContentService contentService)
    {
        if (contentService is null)
            throw new ArgumentNullException(nameof(contentService));

        Curriculum = contentService.Curriculum;
        foreach (var level in Curriculum?.Levels ?? Array.Empty<Level>())
        {
            if (level?.Units is null)
                continue;
            foreach (var unit in level.Units)
            {
                if (unit is null)
                    continue;
                if (!string.IsNullOrEmpty(unit.Id))
                    _units[unit.Id] = unit;

                foreach (var descriptor in unit.CanDoGraph ?? Array.Empty<CanDoDescriptor>())
                    if (!string.IsNullOrEmpty(descriptor?.Id))
                        _descriptors[descriptor.Id] = descriptor;

                foreach (var item in unit.InputLibrary ?? Array.Empty<InputLibraryItem>())
                {
                    if (item?.Checks is null)
                        continue;
                    foreach (var check in item.Checks)
                        if (!string.IsNullOrEmpty(check?.Id))
                            _checks[check.Id] = (item, check);
                }

                foreach (var pack in unit.TaskPacks ?? Array.Empty<TaskPack>())
                    if (!string.IsNullOrEmpty(pack?.Id))
                        _tasks[pack.Id] = (pack, unit);

                foreach (var lesson in unit.Lessons ?? Array.Empty<Lesson>())
                {
                    if (string.IsNullOrEmpty(lesson?.Id))
                        continue;
                    _lessons[lesson.Id] = (lesson, unit);
                    foreach (var exercise in lesson.Exercises ?? Array.Empty<Exercise>())
                        if (!string.IsNullOrEmpty(exercise?.Id))
                            _exercises[exercise.Id] = (exercise, lesson.Id);
                }
            }
        }

        BuildCanDoLinks();
    }

    public Curriculum Curriculum { get; } = null!;

    public Unit? FindUnit(string unitId) =>
        !string.IsNullOrWhiteSpace(unitId) && _units.TryGetValue(unitId, out var unit) ? unit : null;

    public CanDoDescriptor? FindDescriptor(string canDoId) =>
        !string.IsNullOrWhiteSpace(canDoId) && _descriptors.TryGetValue(canDoId, out var descriptor) ? descriptor : null;

    public IReadOnlyList<string> CanDoIdsForItem(string itemId) =>
        string.IsNullOrWhiteSpace(itemId) || !_itemCanDos.TryGetValue(itemId, out var ids)
            ? Array.Empty<string>()
            : ids.ToArray();

    public MasteryExerciseItem? ResolveExercise(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return null;
        if (_exercises.TryGetValue(itemId, out var lessonExercise))
            return new MasteryExerciseItem(
                lessonExercise.Exercise, lessonExercise.LessonId, "lesson-exercise", CanDoIdsForItem(itemId));
        if (_checks.TryGetValue(itemId, out var input))
            return new MasteryExerciseItem(
                ToExercise(input.Item, input.Check), input.Item.LessonId, "input-check", CanDoIdsForItem(itemId));
        return null;
    }

    public IReadOnlyList<MasteryExerciseItem> ResolveExerciseItems(IReadOnlyList<string> itemIds)
    {
        if (itemIds is null)
            throw new ArgumentNullException(nameof(itemIds));
        var result = new List<MasteryExerciseItem>(itemIds.Count);
        foreach (var id in itemIds)
        {
            var item = ResolveExercise(id);
            if (item is null)
                throw new ArgumentException($"Unknown mastery exercise or input-check id: '{id}'.", nameof(itemIds));
            result.Add(item);
        }
        return result;
    }

    /// <summary>
    /// Adapts a library check to the existing MultipleChoice exercise shape, carrying the
    /// parent input item's audio so Practice playback keeps working.
    /// </summary>
    public Exercise ToExercise(InputLibraryItem item, InputCheck check)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        if (check is null) throw new ArgumentNullException(nameof(check));

        return new Exercise(
            Id: check.Id,
            Type: ExerciseType.MultipleChoice,
            Skill: check.Skill,
            Prompt: check.Prompt,
            French: item.French,
            Options: check.Options,
            Answer: check.Answer,
            AcceptableAnswers: null,
            Tokens: null,
            Explanation: check.Explanation,
            AudioFile: item.AudioFile,
            Checklist: null);
    }

    private void BuildCanDoLinks()
    {
        void Add(string? itemId, string? descriptorId)
        {
            if (string.IsNullOrWhiteSpace(itemId) || string.IsNullOrWhiteSpace(descriptorId) ||
                !_descriptors.ContainsKey(descriptorId))
                return;
            if (!_itemCanDos.TryGetValue(itemId, out var ids))
                _itemCanDos[itemId] = ids = new List<string>();
            if (!ids.Contains(descriptorId, StringComparer.Ordinal))
                ids.Add(descriptorId);
        }

        foreach (var level in Curriculum?.Levels ?? Array.Empty<Level>())
        {
            if (level?.Units is null)
                continue;
            foreach (var unit in level.Units)
            {
                if (unit is null)
                    continue;

                foreach (var item in unit.InputLibrary ?? Array.Empty<InputLibraryItem>())
                {
                    if (item?.Checks is null)
                        continue;
                    foreach (var checkId in item.CanDoIds ?? Array.Empty<string>())
                    {
                        Add(item.Id, checkId);
                        foreach (var check in item.Checks)
                            Add(check?.Id, checkId);
                    }
                }

                foreach (var pack in unit.TaskPacks ?? Array.Empty<TaskPack>())
                    if (pack?.CanDoIds is not null)
                        foreach (var id in pack.CanDoIds)
                            Add(pack.Id, id);

                foreach (var edge in unit.CanDoEdges ?? Array.Empty<CanDoEdge>())
                {
                    if (edge is null)
                        continue;
                    Add(edge.FromId, edge.ToId);
                    Add(edge.ToId, edge.FromId);
                }
            }
        }

        foreach (var descriptor in _descriptors.Values)
            if (descriptor.ParentIds is not null && !string.IsNullOrEmpty(descriptor.Id))
                foreach (var parentId in descriptor.ParentIds)
                    Add(descriptor.Id, parentId);

    }
}
