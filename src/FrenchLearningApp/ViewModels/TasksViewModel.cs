using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>Hidden Tasks route: solo text/recorded artefacts recorded as events only.</summary>
public sealed class TasksViewModel : RouteViewModelBase
{
    private readonly IMasteryCatalog _catalog;
    private readonly ILearnerStore _store;
    private readonly INavigationService _navigation;
    private readonly IAudioRecordingService _recordings;
    private readonly IAudioPlaybackService _audio;
    private TaskPackRow? _selectedItem;
    private string _artefactText = string.Empty;
    private bool _isRecording;
    private TimeSpan _elapsed;

    public TasksViewModel(IMasteryCatalog catalog, ILearnerStore store, INavigationService navigation,
        IAudioRecordingService recordings, IAudioPlaybackService audio)
    {
        _catalog = catalog;
        _store = store;
        _navigation = navigation;
        _recordings = recordings;
        _audio = audio;
        _recordings.StateChanged += OnRecordingStateChanged;
        StartRecordingCommand = new RelayCommand(StartRecording, () => SelectedItem is not null && !IsRecording && _recordings.CanRecord);
        StopRecordingCommand = new RelayCommand(() => _recordings.Stop(), () => IsRecording);
        CompleteTaskCommand = new RelayCommand(CompleteTask, () => SelectedItem is not null);
        BackCommand = new RelayCommand(() => _navigation.Navigate("Path"));
        StatusText = "Solo tasks save evidence locally. Nothing is scored automatically.";
    }

    public override string Title => "Tasks";
    public string UnitTitle { get; private set; } = string.Empty;
    public ObservableCollection<TaskPackRow> Items { get; } = new();
    public ObservableCollection<RubricCriterion> Rubric { get; } = new();
    public ICommand StartRecordingCommand { get; }
    public ICommand StopRecordingCommand { get; }
    public ICommand CompleteTaskCommand { get; }
    public ICommand BackCommand { get; }

    public TaskPackRow? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (!SetProperty(ref _selectedItem, value))
                return;
            Rubric.Clear();
            if (value?.Pack.Rubric is not null)
                foreach (var criterion in value.Pack.Rubric)
                    Rubric.Add(criterion);
            ArtefactText = string.Empty;
            OnPropertyChanged(nameof(CurrentTask));
            ((RelayCommand)StartRecordingCommand).RaiseCanExecuteChanged();
            ((RelayCommand)CompleteTaskCommand).RaiseCanExecuteChanged();
        }
    }

    public TaskPack? CurrentTask => SelectedItem?.Pack;

    public string ArtefactText
    {
        get => _artefactText;
        set => SetProperty(ref _artefactText, value ?? string.Empty);
    }

    public bool IsRecording
    {
        get => _isRecording;
        private set => SetProperty(ref _isRecording, value);
    }

    public TimeSpan Elapsed
    {
        get => _elapsed;
        private set => SetProperty(ref _elapsed, value);
    }

    public override Task OnNavigatedToAsync(object? parameter)
    {
        var unitId = parameter switch
        {
            string text => text,
            UnitPathRow row => row.UnitId,
            _ => string.Empty
        };
        Items.Clear();
        SelectedItem = null;
        var unit = string.IsNullOrWhiteSpace(unitId) ? null : _catalog.FindUnit(unitId);
        UnitTitle = unit?.Title ?? "Solo tasks";
        OnPropertyChanged(nameof(UnitTitle));
        if (unit?.TaskPacks is not null)
            foreach (var pack in unit.TaskPacks)
                Items.Add(new TaskPackRow(pack.Id, pack.Title,
                    pack.ArtefactType == TaskArtefactType.Recording ? "Recording" : "Text",
                    pack.CanDoIds?.Count ?? 0, pack.Rubric?.Count ?? 0, pack));
        SelectedItem = Items.FirstOrDefault();
        StatusText = Items.Count == 0 ? "No tasks are available for this unit." : $"{Items.Count} task(s) available.";
        return Task.CompletedTask;
    }

    public override void OnNavigatedFrom() => _recordings.Stop();

    private void OnRecordingStateChanged(object? sender, EventArgs e)
    {
        UiDispatcher.RunAsync(() =>
        {
            IsRecording = _recordings.IsRecording;
            Elapsed = _recordings.Elapsed;
            if (!string.IsNullOrWhiteSpace(_recordings.StatusText))
                StatusText = _recordings.StatusText;
            ((RelayCommand)StartRecordingCommand).RaiseCanExecuteChanged();
            ((RelayCommand)StopRecordingCommand).RaiseCanExecuteChanged();
        });
    }

    private void StartRecording()
    {
        if (SelectedItem is null)
            return;
        _recordings.Start(SelectedItem.Id);
        StatusText = _recordings.StatusText;
    }

    private void CompleteTask()
    {
        var row = SelectedItem;
        if (row is null)
            return;
        string? artefactRef = null;
        if (row.Pack.ArtefactType == TaskArtefactType.Recording)
        {
            var latest = _recordings.Refresh().FirstOrDefault(r => string.Equals(r.TaskId, row.Id, StringComparison.Ordinal));
            artefactRef = latest?.Id;
            if (string.IsNullOrWhiteSpace(artefactRef))
            {
                StatusText = "Record your response before completing this task.";
                return;
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(ArtefactText))
            {
                StatusText = "Write or paste your task response before completing this task.";
                return;
            }
            var note = new NoteRecord(Guid.NewGuid().ToString("N"), row.Pack.LessonId, null,
                ArtefactText, DateTime.UtcNow);
            _store.SaveArtefactNote(note);
            artefactRef = note.Id;
        }
        var canDoIds = row.Pack.CanDoIds ?? Array.Empty<string>();
        var detail = System.Text.Json.JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            canDoIds,
            sessionKind = "task",
            outcome = "completed",
            previousReviewedAt = (string?)null,
            artefactRef,
            rubricVersion = row.Id
        }, BackupJson.CreateOptions());
        _store.RecordEvent(new EventRecord(Guid.NewGuid().ToString("N"), "task.completed",
            row.Pack.LessonId, null, detail, DateTime.UtcNow));
        StatusText = "Task evidence saved locally. No automatic score was assigned.";
    }
}
