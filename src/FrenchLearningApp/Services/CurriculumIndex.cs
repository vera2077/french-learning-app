using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;

namespace FrenchLearningApp.Services;

/// <summary>Stable-ID lookups shared by route view models and the smoke diagnostic.</summary>
internal sealed class CurriculumIndex
{
    private static IMasteryCatalog? _masteryCatalog;

    /// <summary>Configured once at composition time so item descriptions also resolve library checks.</summary>
    public static IMasteryCatalog? MasteryCatalog => _masteryCatalog;

    /// <summary>
    /// First composition owns the catalog. Later compositions cannot cross-wire item descriptions;
    /// the app uses one fixed content pack, so the first catalog resolves the same IDs.
    /// </summary>
    public static void ConfigureMasteryCatalog(IMasteryCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        Interlocked.CompareExchange(ref _masteryCatalog, catalog, null);
    }

    private CurriculumIndex(Curriculum curriculum)
    {
        Levels = curriculum.Levels;

        var lessonById = new Dictionary<string, Lesson>(StringComparer.Ordinal);
        var levelByLesson = new Dictionary<string, Level>(StringComparer.Ordinal);
        var lessonByVocabulary = new Dictionary<string, Lesson>(StringComparer.Ordinal);
        var exerciseById = new Dictionary<string, Exercise>(StringComparer.Ordinal);
        var lessonByExercise = new Dictionary<string, Lesson>(StringComparer.Ordinal);
        var vocabularyById = new Dictionary<string, VocabularyItem>(StringComparer.Ordinal);

        foreach (var level in curriculum.Levels)
        foreach (var unit in level.Units)
        foreach (var lesson in unit.Lessons)
        {
            lessonById[lesson.Id] = lesson;
            levelByLesson[lesson.Id] = level;
            foreach (var vocabulary in lesson.Vocabulary)
            {
                lessonByVocabulary[vocabulary.Id] = lesson;
                vocabularyById[vocabulary.Id] = vocabulary;
            }
            foreach (var exercise in lesson.Exercises)
            {
                exerciseById[exercise.Id] = exercise;
                lessonByExercise[exercise.Id] = lesson;
            }
        }

        LessonById = lessonById;
        LevelByLesson = levelByLesson;
        LessonByVocabularyId = lessonByVocabulary;
        ExerciseById = exerciseById;
        LessonByExercise = lessonByExercise;
        VocabularyById = vocabularyById;
    }

    public IReadOnlyList<Level> Levels { get; }
    public IReadOnlyDictionary<string, Lesson> LessonById { get; }
    public IReadOnlyDictionary<string, Level> LevelByLesson { get; }
    public IReadOnlyDictionary<string, Exercise> ExerciseById { get; }
    public IReadOnlyDictionary<string, Lesson> LessonByExercise { get; }
    public IReadOnlyDictionary<string, VocabularyItem> VocabularyById { get; }
    public IReadOnlyDictionary<string, Lesson> LessonByVocabularyId { get; }

    /// <summary>Describes a stable item ID for mastery rows and review cards.</summary>
    public (string Prompt, CefrLevel Level, string LessonTitle, string? AudioFile) DescribeItem(string itemId)
    {
        var fallbackLevel = Levels.FirstOrDefault()?.Code ?? CefrLevel.A1;
        var libraryItem = MasteryCatalog?.ResolveExercise(itemId);
        if (libraryItem is not null &&
            LessonById.TryGetValue(libraryItem.LessonId, out var libraryLesson))
            return (libraryItem.Exercise.Prompt,
                LevelByLesson.TryGetValue(libraryLesson.Id, out var ll) ? ll.Code : fallbackLevel,
                libraryLesson.Title, libraryItem.Exercise.AudioFile);

        if (ExerciseById.TryGetValue(itemId, out var exercise) &&
            LessonByExercise.TryGetValue(itemId, out var exerciseLesson))
            return (exercise.Prompt, LevelByLesson.TryGetValue(exerciseLesson.Id, out var el) ? el.Code : fallbackLevel,
                exerciseLesson.Title, exercise.AudioFile);

        if (VocabularyById.TryGetValue(itemId, out var vocabulary) &&
            LessonByVocabularyId.TryGetValue(itemId, out var vocabLesson))
            return ($"What does “{vocabulary.French}” mean?",
                LevelByLesson.TryGetValue(vocabLesson.Id, out var vl) ? vl.Code : fallbackLevel,
                vocabLesson.Title, vocabulary.AudioFile);

        foreach (var level in Levels)
        foreach (var unit in level.Units)
        foreach (var lesson in unit.Lessons)
        {
            foreach (var grammar in lesson.Grammar)
                if (string.Equals(grammar.Id, itemId, StringComparison.Ordinal))
                    return (grammar.Title, level.Code, lesson.Title, null);
            foreach (var block in lesson.Lecture)
                if (string.Equals(block.Id, itemId, StringComparison.Ordinal))
                    return (block.English, level.Code, lesson.Title, block.AudioFile);
        }
        return ($"Review {itemId}", fallbackLevel, string.Empty, null);
    }

    public static CurriculumIndex Build(Curriculum curriculum)
        => new(curriculum ?? throw new ArgumentNullException(nameof(curriculum)));

}
