using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>CEFR path. Content and learner state are read on a worker, never on the dispatcher.</summary>
public sealed class PathViewModel : RouteViewModelBase
{
    private readonly IContentService _content;
    private readonly ILearnerStore _store;
    private readonly INavigationService _navigation;
    private PathItem? _selectedLesson;
    private PathItem? _resumeLesson;
    private string _selectedLevelFilter = "All";
    private bool _levelFilterInitialized;
    private int _generation;

    public PathViewModel(IContentService content, ILearnerStore store, INavigationService navigation)
    {
        _content = content;
        _store = store;
        _navigation = navigation;
        OpenLectureCommand = new RelayCommand<object>(lesson => Open("Lecture", lesson));
        StartPracticeCommand = new RelayCommand<object>(lesson => Open("Practice", lesson));
        StartPlacementCommand = new RelayCommand(() => _navigation.Navigate("Placement"));
        ResumeLessonCommand = new RelayCommand(() => Open("Lecture", ResumeLesson),
            () => ResumeLesson is not null);
        OpenLibraryCommand = new RelayCommand<object>(unit => OpenUnit("Library", unit));
        OpenTasksCommand = new RelayCommand<object>(unit => OpenUnit("Tasks", unit));
        OpenDiagnosticsCommand = new RelayCommand<object>(unit => OpenUnit("Diagnostics", unit));
        StatusText = "Choose a lesson. There is no timer and nothing to catch up on.";
    }

    public override string Title => "Path";

    /// <summary>Unit-aware primary collection for the Path page.</summary>
    public ObservableCollection<UnitPathRow> Units { get; } = new();

    /// <summary>Flattened compatibility alias used by resume and existing bindings.</summary>
    public ObservableCollection<PathItem> Items { get; } = new();

    /// <summary>All/A1-C1 filter choices for the unit list.</summary>
    public ObservableCollection<string> LevelFilters { get; } = new() { "All", "A1", "A2", "B1", "B2", "C1" };

    /// <summary>Units that match the selected CEFR level.</summary>
    public ObservableCollection<UnitPathRow> FilteredUnits { get; } = new();

    public string SelectedLevelFilter
    {
        get => _selectedLevelFilter;
        set
        {
            if (SetProperty(ref _selectedLevelFilter, value))
                ApplyLevelFilter();
        }
    }

    public PathItem? SelectedLesson
    {
        get => _selectedLesson;
        set => SetProperty(ref _selectedLesson, value);
    }

    /// <summary>Latest in-progress lesson, else the first not-started lesson in curriculum order.</summary>
    public PathItem? ResumeLesson
    {
        get => _resumeLesson;
        private set
        {
            if (SetProperty(ref _resumeLesson, value))
                ((RelayCommand)ResumeLessonCommand).RaiseCanExecuteChanged();
        }
    }

    public bool HasResumeLesson => ResumeLesson is not null;

    public ICommand OpenLectureCommand { get; }
    public ICommand StartPracticeCommand { get; }
    public ICommand StartPlacementCommand { get; }
    public ICommand ResumeLessonCommand { get; }
    public ICommand OpenLibraryCommand { get; }
    public ICommand OpenTasksCommand { get; }
    public ICommand OpenDiagnosticsCommand { get; }

    private void OpenUnit(string route, object? unit)
    {
        var unitId = unit switch
        {
            UnitPathRow row => row.UnitId,
            string text => text,
            _ => null
        };
        if (!string.IsNullOrWhiteSpace(unitId))
            _navigation.Navigate(route, unitId);
    }

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        var generation = ++_generation;
        IsBusy = true;
        StatusText = "Loading the learning path…";
        try
        {
            var (curriculum, progress) = await Task.Run(() => (_content.Load(), _store.GetLessonProgress()));
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                var records = progress.GroupBy(p => p.LessonId, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.UpdatedAt).First(),
                        StringComparer.Ordinal);
                var statuses = records.ToDictionary(p => p.Key, p => p.Value.Status, StringComparer.Ordinal);
                Items.Clear();
                Units.Clear();
                foreach (var level in curriculum.Levels)
                foreach (var unit in level.Units)
                {
                    var lessons = new List<PathItem>();
                    foreach (var lesson in unit.Lessons)
                    {
                        var item = new PathItem(
                            level.Code,
                            unit.Title,
                            lesson.Title,
                            lesson.Id,
                            statuses.TryGetValue(lesson.Id, out var status) ? status : LessonStatus.NotStarted,
                            lesson.Summary);
                        Items.Add(item);
                        lessons.Add(item);
                    }
                    Units.Add(new UnitPathRow(
                        unit.Id, level.Code.ToString(), unit.Title, unit.Description,
                        unit.CanDo ?? Array.Empty<string>(),
                        lessons.Count,
                        lessons.Count(item => item.Status == LessonStatus.Completed),
                        lessons));
                }
                ResumeLesson = Items.Where(i => i.Status == LessonStatus.InProgress)
                    .OrderByDescending(i => records[i.LessonId].UpdatedAt).FirstOrDefault()
                    ?? Items.FirstOrDefault(i => i.Status == LessonStatus.NotStarted);
                if (!_levelFilterInitialized)
                {
                    _selectedLevelFilter = ResumeLesson?.Level.ToString() ?? "All";
                    _levelFilterInitialized = true;
                    OnPropertyChanged(nameof(SelectedLevelFilter));
                }
                ApplyLevelFilter();
                OnPropertyChanged(nameof(HasResumeLesson));
                IsBusy = false;
                StatusText = Items.Count == 0
                    ? "No lessons are available in this content pack."
                    : $"{Items.Count} lesson{(Items.Count == 1 ? string.Empty : "s")} available.";
            });
        }
        catch (Exception ex)
        {
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                IsBusy = false;
                StatusText = $"The learning path could not be loaded: {ex.Message}";
            });
        }
    }

    private void ApplyLevelFilter()
    {
        FilteredUnits.Clear();
        foreach (var unit in Units)
        {
            if (string.Equals(_selectedLevelFilter, "All", StringComparison.Ordinal) ||
                string.Equals(unit.LevelCode, _selectedLevelFilter, StringComparison.Ordinal))
                FilteredUnits.Add(unit);
        }
    }

    private void Open(string route, object? lesson)
    {
        var lessonId = lesson switch
        {
            string text => text,
            PathItem item => item.LessonId,
            _ => SelectedLesson?.LessonId
        };
        if (!string.IsNullOrWhiteSpace(lessonId))
            _navigation.Navigate(route, lessonId);
        else
            StatusText = "Select a lesson first.";
    }
}
