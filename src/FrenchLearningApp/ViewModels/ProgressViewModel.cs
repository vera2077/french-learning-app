using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>Descriptive local progress by CEFR level, skill mastery, and weakest items.</summary>
public sealed class ProgressViewModel : RouteViewModelBase
{
    private readonly IContentService _content;
    private readonly ILearnerStore _store;
    private readonly IReviewScheduler _scheduler;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly RelayCommand _exportProgressCommand;
    private int _generation;
    private string? _statusAfterReload;
    private ProgressSummary _summary = new(0, 0, 0, 0, 0, 0);
    private List<ItemMasteryRow> _allItems = new();

    public ProgressViewModel(
        IContentService content,
        ILearnerStore store,
        IReviewScheduler scheduler,
        INavigationService navigation,
        IDialogService dialogs)
    {
        _content = content;
        _store = store;
        _scheduler = scheduler;
        _navigation = navigation;
        _dialogs = dialogs;
        ResetItemCommand = new RelayCommand<object>(ResetItem, row => row is ItemMasteryRow);
        ReviewWeakestCommand = new RelayCommand(() => _navigation.Navigate("Review"));
        _exportProgressCommand = new RelayCommand(ExportProgress, () => _allItems.Count > 0);
        ExportProgressCommand = _exportProgressCommand;
        OpenEventLessonCommand = new RelayCommand<object>(OpenEventLesson,
            row => row is ProgressEventRow eventRow && !string.IsNullOrWhiteSpace(eventRow.LessonId));
        OpenDiagnosticsCommand = new RelayCommand<object>(OpenDiagnostics);
        StatusText = "Progress is descriptive and stays on this device.";
    }

    public override string Title => "Progress";

    public ProgressSummary Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public ObservableCollection<LevelProgressRow> LevelProgress { get; } = new();

    public ObservableCollection<ProgressEventRow> RecentEvents { get; } = new();

    public ObservableCollection<SkillMasteryRow> SkillMastery { get; } = new();

    public ObservableCollection<ItemMasteryRow> WeakestItems { get; } = new();

    public ObservableCollection<LevelMasteryRow> LevelMastery { get; } = new();

    public ICommand ResetItemCommand { get; }
    public ICommand ReviewWeakestCommand { get; }
    public ICommand ExportProgressCommand { get; }
    public ICommand OpenEventLessonCommand { get; }
    public ICommand OpenDiagnosticsCommand { get; }

    private void OpenDiagnostics(object? parameter)
    {
        var unitId = parameter switch
        {
            UnitPathRow row => row.UnitId,
            string text => text,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(unitId))
            unitId = InferUnitId();
        if (string.IsNullOrWhiteSpace(unitId))
        {
            StatusText = "No local item evidence is available yet. Practise a lesson first.";
            return;
        }
        _navigation.Navigate("Diagnostics", unitId);
    }

    /// <summary>Infers the unit of the most relevant local item when no parameter is supplied.</summary>
    private string InferUnitId()
    {
        var index = CurriculumIndex.Build(_content.Load());
        foreach (var row in WeakestItems.Concat(_allItems))
        {
            var lessonId = CurriculumIndex.MasteryCatalog?.ResolveExercise(row.ItemId)?.LessonId;
            if (string.IsNullOrWhiteSpace(lessonId) &&
                index.LessonByExercise.TryGetValue(row.ItemId, out var exerciseLesson))
                lessonId = exerciseLesson.Id;
            if (string.IsNullOrWhiteSpace(lessonId) ||
                !index.LessonById.TryGetValue(lessonId, out var lesson) ||
                !index.LevelByLesson.TryGetValue(lesson.Id, out var level))
                continue;
            var unit = level.Units.FirstOrDefault(u => u.Lessons.Any(l => l.Id == lesson.Id));
            if (unit is not null)
                return unit.Id;
        }
        return string.Empty;
    }

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        var generation = ++_generation;
        var statusAfterReload = _statusAfterReload;
        _statusAfterReload = null;
        IsBusy = true;
        StatusText = "Reading local progress…";
        try
        {
            var now = DateTime.UtcNow;
            var result = await Task.Run(() =>
            {
                var curriculum = _content.Load();
                var index = CurriculumIndex.Build(curriculum);
                var summary = _store.GetProgressSummary(now);
                var progress = _store.GetLessonProgress();
                var events = _store.GetRecentEvents(100);
                var allItems = _store.GetAllItemProgress();

                var itemRows = allItems.Select(item =>
                {
                    var description = index.DescribeItem(item.ItemId);
                    return new ItemMasteryRow(
                        item.ItemId, item.Skill, description.Prompt, description.Level, description.LessonTitle,
                        item.Confidence, _scheduler.IsMature(item), item.DueAt <= now, item.DueAt);
                }).ToList();

                var skillRows = Enum.GetValues<Skill>().Select(skill =>
                {
                    var group = itemRows.Where(row => row.Skill == skill).ToList();
                    return new SkillMasteryRow(skill, group.Count, group.Count(r => r.IsMature),
                        group.Count(r => r.IsDue), group.Count == 0 ? 0 : group.Average(r => r.Confidence),
                        SkillDefinition(skill));
                }).ToList();
                var skillAverages = skillRows.ToDictionary(r => r.Skill, r => r.AverageConfidence);
                var weakest = itemRows
                    .OrderBy(row => skillAverages.TryGetValue(row.Skill, out var average) ? average : 0)
                    .ThenBy(row => row.Confidence)
                    .ThenBy(row => row.DueAt)
                    .ThenBy(row => row.ItemId, StringComparer.Ordinal)
                    .Take(10)
                    .ToList();

                var levelRows = curriculum.Levels.Select(level =>
                {
                    var group = itemRows.Where(row => row.Level == level.Code).ToList();
                    return new LevelMasteryRow(level.Code, group.Count, group.Count(r => r.IsMature),
                        group.Count(r => r.IsDue), group.Count == 0 ? 0 : group.Average(r => r.Confidence));
                }).ToList();
                var eventRows = events.Select(e =>
                {
                    var lessonTitle = !string.IsNullOrWhiteSpace(e.LessonId) &&
                                      index.LessonById.TryGetValue(e.LessonId, out var eventLesson)
                        ? eventLesson.Title
                        : string.Empty;
                    return new ProgressEventRow(
                        FriendlyEventType(e.Type), RelativeWhen(e.CreatedAt, now),
                        e.LessonId ?? string.Empty, lessonTitle,
                        FriendlyEventDetail(e.Type, e.Detail));
                }).ToList();
                return (curriculum, summary, progress, eventRows, skillRows, weakest, levelRows, items: itemRows);
            });
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                Summary = result.summary;
                _allItems = result.items;
                var completed = result.progress.Where(p => p.Status == LessonStatus.Completed)
                    .Select(p => p.LessonId).ToHashSet(StringComparer.Ordinal);
                LevelProgress.Clear();
                foreach (var level in result.curriculum.Levels)
                {
                    var lessons = level.Units.SelectMany(u => u.Lessons).ToList();
                    var done = lessons.Count(l => completed.Contains(l.Id));
                    LevelProgress.Add(new LevelProgressRow(level.Code, done, lessons.Count,
                        lessons.Count == 0 ? 0 : done / (double)lessons.Count));
                }
                RecentEvents.Clear();
                foreach (var row in result.eventRows)
                    RecentEvents.Add(row);
                SkillMastery.Clear();
                foreach (var row in result.skillRows)
                    SkillMastery.Add(row);
                WeakestItems.Clear();
                foreach (var row in result.weakest)
                    WeakestItems.Add(row);
                LevelMastery.Clear();
                foreach (var row in result.levelRows)
                    LevelMastery.Add(row);
                _exportProgressCommand.RaiseCanExecuteChanged();
                IsBusy = false;
                StatusText = statusAfterReload ?? "Ordering reflects mastery need, not obligation or rank.";
            });
        }
        catch (Exception ex)
        {
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                IsBusy = false;
                StatusText = $"Progress could not be loaded: {ex.Message}";
            });
        }
    }

    public override void OnNavigatedFrom()
    {
        _generation++;
        _statusAfterReload = null;
    }

    private static string FriendlyEventType(string? type) => type switch
    {
        "practice.review" => "Practice",
        "practice.writing" => "Writing practice",
        "review.answer" => "Review",
        "speaking.assessment" => "Speaking",
        _ => string.IsNullOrWhiteSpace(type) ? "Activity" : type.Replace('.', ' ')
    };

    /// <summary>Turns stored outcome/kind tokens into plain learner-facing activity text.</summary>
    private static string FriendlyEventDetail(string? type, string? detail)
    {
        if (string.IsNullOrWhiteSpace(detail))
            return $"{FriendlyEventType(type)} activity";
        switch (type)
        {
            case "practice.review":
            case "review.answer":
                return FriendlyOutcome(detail.Split(':')[0].Trim());
            case "practice.writing":
                return "Compared your writing with the model answer and checklist";
            case "speaking.assessment":
                return FriendlySpeakingDetail(detail);
            default:
                return detail;
        }
    }

    private static string FriendlyOutcome(string token) => token switch
    {
        nameof(ReviewOutcome.PassedFirstAttempt) => "Answered correctly on the first try",
        nameof(ReviewOutcome.PassedAfterRetry) => "Answered correctly after one retry",
        nameof(ReviewOutcome.Failed) => "Not quite — this item is worth another look",
        _ => "Recorded a practice answer"
    };

    private static string FriendlySpeakingDetail(string detail)
    {
        var separator = detail.IndexOf(':');
        if (separator < 0)
            return detail;
        var kind = detail[..separator].Trim() switch
        {
            nameof(SpeakingTaskKind.Shadowing) => "Shadowing",
            nameof(SpeakingTaskKind.SpeakingPrompt) => "Speak freely",
            nameof(SpeakingTaskKind.MinimalPair) => "Sound pair",
            nameof(SpeakingTaskKind.RhythmGuidance) => "Rhythm and stress",
            _ => string.Empty
        };
        var rest = detail[(separator + 1)..].Trim();
        var slash = rest.IndexOf('/');
        if (slash > 0 && int.TryParse(rest[..slash].Trim(), out var done) &&
            int.TryParse(new string(rest[(slash + 1)..].TrimStart().TakeWhile(char.IsDigit).ToArray()), out var total))
            return $"Self-assessed {done} of {total} checklist items" +
                   (kind.Length == 0 ? string.Empty : $" in {kind}");
        return kind.Length == 0 ? detail : $"Self-assessed speaking — {kind}";
    }

    /// <summary>UTC-relative, human-readable activity time; older entries show a UTC date.</summary>
    private static string RelativeWhen(DateTime value, DateTime now)
    {
        var utc = value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        var elapsed = now - utc;
        if (elapsed < TimeSpan.Zero)
            elapsed = TimeSpan.Zero;
        if (elapsed.TotalMinutes < 1)
            return "just now";
        if (elapsed.TotalHours < 1)
            return $"{(int)elapsed.TotalMinutes} min ago";
        if (elapsed.TotalDays < 1)
            return $"{(int)elapsed.TotalHours} h ago";
        if (elapsed.TotalDays < 7)
            return $"{(int)elapsed.TotalDays} d ago";
        return utc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " UTC";
    }

    private void OpenEventLesson(object? parameter)
    {
        if (parameter is not ProgressEventRow row || string.IsNullOrWhiteSpace(row.LessonId))
            return;
        _navigation.Navigate("Lecture", row.LessonId);
    }

    private static string SkillDefinition(Skill skill) => skill switch
    {
        Skill.Recognition => "Recognising French forms when you see or hear them.",
        Skill.Meaning => "Understanding what French words and sentences mean.",
        Skill.Listening => "Following spoken French from the bundled audio.",
        Skill.Grammar => "Noticing and using French grammar patterns.",
        Skill.Production => "Producing French in your own words.",
        _ => "Practising this skill."
    };

    private void ResetItem(object? parameter)
    {
        if (parameter is not ItemMasteryRow row)
            return;
        if (!_dialogs.Confirm("Reset this item",
                $"Reset progress for “{row.Prompt}”? Its review state starts fresh. Nothing else is changed."))
        {
            StatusText = "Item reset cancelled; nothing was changed.";
            return;
        }
        var itemId = row.ItemId;
        var now = DateTime.UtcNow;
        UiDispatcher.FireAndForget(() =>
        {
            _store.ResetItemProgress(itemId, now);
            return Task.CompletedTask;
        }, ex => StatusText = $"Item progress could not be reset: {ex.Message}",
            () =>
            {
                _statusAfterReload = "Item progress reset. No review event was added.";
                _ = OnNavigatedToAsync(null);
            });
    }

    private void ExportProgress()
    {
        var destination = _dialogs.ShowSaveFile(
            $"french-learning-progress-{DateTime.Now:yyyyMMdd-HHmmss}.csv",
            "Progress CSV (*.csv)|*.csv|All files (*.*)|*.*");
        if (string.IsNullOrWhiteSpace(destination))
        {
            StatusText = "Progress export cancelled.";
            return;
        }
        var items = _allItems.ToList();
        var skills = SkillMastery.ToList();
        var levels = LevelMastery.ToList();
        UiDispatcher.FireAndForget(() =>
        {
            LearnerExports.WriteProgressCsv(destination, items, skills, levels);
            return Task.CompletedTask;
        }, ex => StatusText = $"Progress could not be exported: {ex.Message}",
            () => StatusText = $"Progress exported to {destination}.");
    }
}
