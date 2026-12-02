using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>Due-item review. An empty queue is a real empty state, never placeholder cards.</summary>
public sealed class ReviewViewModel : RouteViewModelBase
{
    private readonly IContentService _content;
    private readonly ILearnerStore _store;
    private readonly IReviewScheduler _scheduler;
    private readonly IAudioPlaybackService _audio;
    private readonly INavigationService _navigation;
    private readonly IMasteryCatalog _catalog;
    private readonly RelayCommand _againCommand;
    private readonly RelayCommand _goodCommand;
    private readonly RelayCommand _revealAnswerCommand;
    private ReviewCard? _currentItem;
    private bool _isEmpty = true;
    private bool _isAnswerRevealed;
    private int _generation;

    public ReviewViewModel(IContentService content, ILearnerStore store, IReviewScheduler scheduler,
        IAudioPlaybackService audio, INavigationService navigation, IMasteryCatalog catalog)
    {
        _content = content;
        _store = store;
        _scheduler = scheduler;
        _audio = audio;
        _navigation = navigation;
        _catalog = catalog;
        // Ratings only become available after the learner explicitly checks the answer.
        _againCommand = new RelayCommand(() => Answer(ReviewOutcome.Failed), () => CanAnswer);
        _goodCommand = new RelayCommand(() => Answer(ReviewOutcome.PassedFirstAttempt), () => CanAnswer);
        _revealAnswerCommand = new RelayCommand(RevealAnswer, () => CurrentItem is not null && !_isAnswerRevealed);
        AgainCommand = _againCommand;
        GoodCommand = _goodCommand;
        RevealAnswerCommand = _revealAnswerCommand;
        BrowseLessonsCommand = new RelayCommand(() => _navigation.Navigate("Path"));
        StartCumulativeCommand = new RelayCommand<object>(StartCumulative);
        StatusText = "Nothing is due right now.";
    }

    public override string Title => "Review";

    public ObservableCollection<ReviewCard> DueItems { get; } = new();

    public ReviewCard? CurrentItem
    {
        get => _currentItem;
        private set
        {
            if (SetProperty(ref _currentItem, value))
            {
                // Each new card starts with its answer concealed.
                IsAnswerRevealed = false;
                RefreshCommands();
            }
        }
    }

    /// <summary>True only after the learner explicitly chose to check the answer.</summary>
    public bool IsAnswerRevealed
    {
        get => _isAnswerRevealed;
        private set
        {
            if (!SetProperty(ref _isAnswerRevealed, value))
                return;
            OnPropertyChanged(nameof(VisibleAnswer));
            RefreshCommands();
        }
    }

    /// <summary>Bound by XAML to the answer text so nothing leaks before reveal.</summary>
    public string VisibleAnswer
        => IsAnswerRevealed ? CurrentItem?.Answer ?? string.Empty : string.Empty;

    public bool IsEmpty
    {
        get => _isEmpty;
        private set => SetProperty(ref _isEmpty, value);
    }

    private bool CanAnswer => CurrentItem is not null && _isAnswerRevealed;

    public ICommand AgainCommand { get; }
    public ICommand GoodCommand { get; }
    public ICommand RevealAnswerCommand { get; }

    /// <summary>Clear next action for the empty state: go back to the lesson path.</summary>
    public ICommand BrowseLessonsCommand { get; }
    public ICommand StartCumulativeCommand { get; }

    private void RefreshCommands()
    {
        _revealAnswerCommand.RaiseCanExecuteChanged();
        _againCommand.RaiseCanExecuteChanged();
        _goodCommand.RaiseCanExecuteChanged();
    }

    private void RevealAnswer()
    {
        if (CurrentItem is not null && !_isAnswerRevealed)
            IsAnswerRevealed = true;
    }

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        var generation = ++_generation;
        IsBusy = true;
        StatusText = "Checking what is due…";
        try
        {
            var now = DateTime.UtcNow;
            var cards = await Task.Run(() =>
            {
                var index = CurriculumIndex.Build(_content.Load());
                var due = _store.GetDueItems(now);
                var all = _store.GetAllItemProgress();
                var settings = _store.GetSettings();
                var averages = all.GroupBy(item => item.Skill)
                    .ToDictionary(group => group.Key, group => group.Average(item => item.Confidence));
                var ordered = due
                    .OrderBy(item => averages.TryGetValue(item.Skill, out var average) ? average : 0)
                    .ThenBy(item => item.Confidence)
                    .ThenBy(item => item.DueAt)
                    .ThenBy(item => item.ItemId, StringComparer.Ordinal)
                    .ToList();
                return (cards: ordered.Select(item => ToCard(item, index)).ToList(), settings);
            });
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                _audio.SetRate(cards.settings.PlaybackRate);
                DueItems.Clear();
                foreach (var card in cards.cards)
                    DueItems.Add(card);
                CurrentItem = DueItems.FirstOrDefault();
                IsEmpty = DueItems.Count == 0;
                IsAnswerRevealed = false;
                IsBusy = false;
                StatusText = IsEmpty
                    ? "Nothing is due right now."
                    : $"{DueItems.Count} item{(DueItems.Count == 1 ? string.Empty : "s")} ready to review. Ordered by mastery need; practice is optional.";
            });
        }
        catch (Exception ex)
        {
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                IsBusy = false;
                IsEmpty = true;
                StatusText = $"The review queue could not be loaded: {ex.Message}";
            });
        }
    }

    public override void OnNavigatedFrom()
    {
        _generation++;
        IsAnswerRevealed = false;
    }

    private void StartCumulative(object? parameter)
    {
        var unitId = parameter switch
        {
            string text => text,
            UnitPathRow row => row.UnitId,
            _ => string.Empty
        };
        if (string.IsNullOrWhiteSpace(unitId))
        {
            unitId = InferUnitId();
            if (string.IsNullOrWhiteSpace(unitId))
            {
                StatusText = "Open a unit from Path to start a cumulative check.";
                return;
            }
        }
        var unit = _catalog.FindUnit(unitId);
        var lessonId = unit?.Lessons.FirstOrDefault()?.Id ?? string.Empty;
        _navigation.Navigate("Practice", new PracticeTarget(lessonId, Array.Empty<string>(), null, false,
            UnitId: unitId, CheckId: unit?.CumulativeCheck?.Id,
            SessionKind: PracticeSessionKind.Cumulative, ReturnRoute: "Review"));
    }

    /// <summary>Infers a unit from the first due item when the button supplies no parameter.</summary>
    private string InferUnitId()
    {
        foreach (var item in DueItems)
        {
            var lessonId = _catalog.ResolveExercise(item.ItemId)?.LessonId;
            if (string.IsNullOrWhiteSpace(lessonId) &&
                CurriculumIndex.MasteryCatalog is not null)
                lessonId = CurriculumIndex.MasteryCatalog.ResolveExercise(item.ItemId)?.LessonId;
            if (string.IsNullOrWhiteSpace(lessonId))
                continue;
            var index = CurriculumIndex.Build(_content.Curriculum);
            if (index.LessonById.TryGetValue(lessonId, out var lesson) &&
                index.LevelByLesson.TryGetValue(lesson.Id, out var level))
            {
                var unit = level.Units.FirstOrDefault(u => u.Lessons.Any(l => l.Id == lesson.Id));
                if (unit is not null)
                    return unit.Id;
            }
        }
        return string.Empty;
    }

    private ReviewCard ToCard(ItemProgressRecord item, CurriculumIndex index)
    {
        var libraryExercise = _catalog.ResolveExercise(item.ItemId);
        if (libraryExercise is not null)
            return new ReviewCard(item.ItemId, item.Skill, libraryExercise.Exercise.Prompt,
                libraryExercise.Exercise.Answer, libraryExercise.Exercise.AudioFile ?? string.Empty,
                libraryExercise.Exercise.Options);
        if (index.ExerciseById.TryGetValue(item.ItemId, out var exercise))
            return new ReviewCard(item.ItemId, item.Skill, exercise.Prompt, exercise.Answer, exercise.AudioFile ?? string.Empty);
        if (index.VocabularyById.TryGetValue(item.ItemId, out var vocabulary))
            return new ReviewCard(item.ItemId, item.Skill, $"What does “{vocabulary.French}” mean?",
                vocabulary.English, vocabulary.AudioFile);
        foreach (var level in index.Levels)
        foreach (var unit in level.Units)
        foreach (var lesson in unit.Lessons)
        foreach (var grammar in lesson.Grammar)
        {
            if (!string.Equals(grammar.Id, item.ItemId, StringComparison.Ordinal))
                continue;
            return new ReviewCard(item.ItemId, item.Skill, grammar.Title, grammar.Explanation, string.Empty);
        }
        return new ReviewCard(item.ItemId, item.Skill, $"Review {item.ItemId}", string.Empty, string.Empty);
    }

    private void Answer(ReviewOutcome outcome)
    {
        var card = CurrentItem;
        if (!CanAnswer || card is null)
            return;
        var generation = _generation;
        var now = DateTime.UtcNow;
        var lessonId = FindLessonId(card.ItemId);
        var canDoIds = _catalog.CanDoIdsForItem(card.ItemId);
        UiDispatcher.FireAndForget(() =>
        {
            var current = _store.GetItemProgress(card.ItemId);
            var previousReviewedAt = current?.LastReviewedAt;
            var scheduled = _scheduler.Apply(current, card.Skill, outcome, now);
            var updated = scheduled with { ItemId = card.ItemId };
            var detail = JsonSerializer.Serialize(new
            {
                schemaVersion = 1,
                canDoIds = canDoIds.ToArray(),
                sessionKind = "review",
                outcome = outcome.ToString(),
                previousReviewedAt = previousReviewedAt?.ToUniversalTime().ToString("O")
            }, BackupJson.CreateOptions());
            var reviewEvent = new EventRecord(Guid.NewGuid().ToString("N"), "review.answer", lessonId,
                card.ItemId, detail, now);
            _store.RecordReview(updated, reviewEvent);
            return Task.CompletedTask;
        }, ex =>
        {
            if (generation == _generation)
                StatusText = $"Review could not be saved: {ex.Message}";
        }, () =>
        {
            if (generation != _generation)
                return;
            DueItems.Remove(card);
            CurrentItem = DueItems.FirstOrDefault();
            IsEmpty = DueItems.Count == 0;
            StatusText = IsEmpty
                ? "Nothing is due right now."
                : $"{DueItems.Count} item{(DueItems.Count == 1 ? string.Empty : "s")} still ready to review.";
        });
    }

    private string? FindLessonId(string itemId)
    {
        // Content lookup is in-memory; no I/O is performed here.
        try
        {
            var library = _catalog.ResolveExercise(itemId);
            if (library is not null)
                return library.LessonId;
            var index = CurriculumIndex.Build(_content.Curriculum);
            if (index.ExerciseById.TryGetValue(itemId, out var exercise))
                return index.LessonByExercise.TryGetValue(exercise.Id, out var lesson) ? lesson.Id : null;
            if (index.VocabularyById.TryGetValue(itemId, out _))
                return index.LessonByVocabularyId.TryGetValue(itemId, out var vocabLesson) ? vocabLesson.Id : null;
        }
        catch (Exception)
        {
            // Missing content must not block recording a review.
        }
        return null;
    }
}
