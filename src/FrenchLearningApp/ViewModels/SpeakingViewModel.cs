using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>Text-only speaking self-assessment; recordings stay local and never affect mastery.</summary>
public sealed class SpeakingViewModel : RouteViewModelBase
{
    private readonly IContentService _content;
    private readonly ILearnerStore _store;
    private readonly IAudioPlaybackService _audio;
    private readonly IAudioRecordingService _recordings;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly RelayCommand _playRecordingCommand;
    private readonly RelayCommand _deleteRecordingCommand;
    private readonly RelayCommand _toggleCheckCommand;
    private readonly RelayCommand _startRecordingCommand;
    private readonly RelayCommand _stopRecordingCommand;
    private int _generation;
    private bool _isActive;
    private string _lessonId = string.Empty;
    private string _lessonTitle = "Speaking";
    private SpeakingTask? _selectedTask;
    private SpeakingTaskRow? _selectedTaskRow;
    private bool _isRecording;
    private TimeSpan _elapsed;
    private bool _canRecord;
    private string _taskTitle = string.Empty;
    private string _taskFrench = string.Empty;
    private string _taskGuidance = string.Empty;

    public SpeakingViewModel(
        IContentService content,
        ILearnerStore store,
        IAudioPlaybackService audio,
        IAudioRecordingService recordings,
        INavigationService navigation,
        IDialogService dialogs)
    {
        _content = content;
        _store = store;
        _audio = audio;
        _recordings = recordings;
        _navigation = navigation;
        _dialogs = dialogs;
        _recordings.StateChanged += OnRecordingStateChanged;
        _recordings.RecordingsChanged += OnRecordingsChanged;

        PlayModelCommand = new RelayCommand(PlayModel, () => SelectedTask is not null);
        _startRecordingCommand = new RelayCommand(StartRecording,
            () => CanRecord && !IsRecording && SelectedTask is not null);
        _stopRecordingCommand = new RelayCommand(() => _recordings.Stop(), () => IsRecording);
        StartRecordingCommand = _startRecordingCommand;
        StopRecordingCommand = _stopRecordingCommand;
        _playRecordingCommand = new RelayCommand(PlayRecording, row => row is not null);
        _deleteRecordingCommand = new RelayCommand(DeleteRecording, row => row is not null);
        _toggleCheckCommand = new RelayCommand(ToggleCheck, row => row is SpeakingChecklistRow);
        PlayRecordingCommand = _playRecordingCommand;
        DeleteRecordingCommand = _deleteRecordingCommand;
        ToggleCheckCommand = _toggleCheckCommand;
        SaveAssessmentCommand = new RelayCommand(SaveAssessment, () => SelectedTask is not null);
        BackCommand = new RelayCommand(Back);
        StatusText = "Optional speaking practice. Text, model audio, and checklists work without a microphone.";
    }

    public override string Title => "Speaking";

    public string LessonTitle
    {
        get => _lessonTitle;
        private set => SetProperty(ref _lessonTitle, value);
    }

    public ObservableCollection<SpeakingTaskRow> SpeakingTasks { get; } = new();

    /// <summary>Row-based selection for UIA; keeps the established SelectedTask behaviour.</summary>
    public SpeakingTaskRow? SelectedTaskRow
    {
        get => _selectedTaskRow;
        set
        {
            if (SetProperty(ref _selectedTaskRow, value))
                SelectedTask = value?.Task;
        }
    }

    private static string KindLabel(SpeakingTaskKind kind) => kind switch
    {
        SpeakingTaskKind.Shadowing => "Shadowing",
        SpeakingTaskKind.SpeakingPrompt => "Speak freely",
        SpeakingTaskKind.MinimalPair => "Sound pair",
        SpeakingTaskKind.RhythmGuidance => "Rhythm and stress",
        _ => "Speaking practice"
    };

    private string TaskTitleFor(string? taskId)
    {
        if (string.IsNullOrWhiteSpace(taskId))
            return string.Empty;
        var row = SpeakingTasks.FirstOrDefault(r =>
            string.Equals(r.Task.Id, taskId, StringComparison.Ordinal));
        return row?.Task.Title ?? taskId;
    }

    public ObservableCollection<SpeakingChecklistRow> TaskChecklist { get; } = new();

    public ObservableCollection<RecordingRow> Recordings { get; } = new();

    public SpeakingTask? SelectedTask
    {
        get => _selectedTask;
        set
        {
            if (!SetProperty(ref _selectedTask, value))
                return;
            var matchingRow = value is null
                ? null
                : SpeakingTasks.FirstOrDefault(r => ReferenceEquals(r.Task, value));
            if (!ReferenceEquals(_selectedTaskRow, matchingRow))
                SetProperty(ref _selectedTaskRow, matchingRow, nameof(SelectedTaskRow));
            TaskTitle = value?.Title ?? string.Empty;
            TaskFrench = value?.French ?? string.Empty;
            TaskGuidance = value is null
                ? string.Empty
                : $"{value.EnglishGuidance} {value.Guidance}".Trim();
            TaskChecklist.Clear();
            if (value is not null)
                foreach (var statement in value.Checklist)
                    TaskChecklist.Add(new SpeakingChecklistRow(statement, false));
            RaiseCommandState();
        }
    }

    public string TaskTitle
    {
        get => _taskTitle;
        private set => SetProperty(ref _taskTitle, value);
    }

    public string TaskFrench
    {
        get => _taskFrench;
        private set => SetProperty(ref _taskFrench, value);
    }

    public string TaskGuidance
    {
        get => _taskGuidance;
        private set => SetProperty(ref _taskGuidance, value);
    }

    public bool IsRecording
    {
        get => _isRecording;
        private set
        {
            if (SetProperty(ref _isRecording, value))
                RaiseCommandState();
        }
    }

    public TimeSpan Elapsed
    {
        get => _elapsed;
        private set => SetProperty(ref _elapsed, value);
    }

    public bool CanRecord
    {
        get => _canRecord;
        private set
        {
            if (SetProperty(ref _canRecord, value))
                RaiseCommandState();
        }
    }

    public bool CanReplay => Recordings.Count > 0;

    public ICommand PlayModelCommand { get; }
    public ICommand StartRecordingCommand { get; }
    public ICommand StopRecordingCommand { get; }
    public ICommand PlayRecordingCommand { get; }
    public ICommand DeleteRecordingCommand { get; }
    public ICommand ToggleCheckCommand { get; }
    public ICommand SaveAssessmentCommand { get; }
    public ICommand BackCommand { get; }

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        var generation = ++_generation;
        _isActive = true;
        string? blockId = null;
        switch (parameter)
        {
            case SpeakingTarget target:
                _lessonId = target.LessonId;
                blockId = target.BlockId;
                break;
            case string lessonId when !string.IsNullOrWhiteSpace(lessonId):
                _lessonId = lessonId;
                break;
        }
        if (string.IsNullOrWhiteSpace(_lessonId))
        {
            StatusText = "Open speaking practice from a lecture.";
            return;
        }

        IsBusy = true;
        try
        {
            var lessonId = _lessonId;
            var loaded = await Task.Run(() =>
            {
                var index = CurriculumIndex.Build(_content.Load());
                index.LessonById.TryGetValue(lessonId, out var lesson);
                return (lesson, settings: _store.GetSettings());
            });
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                if (loaded.lesson is null)
                {
                    IsBusy = false;
                    StatusText = $"Lesson '{lessonId}' is not in this content pack.";
                    return;
                }
                LessonTitle = loaded.lesson.Title;
                _audio.SetRate(loaded.settings.PlaybackRate);
                _audio.Volume = loaded.settings.PlaybackVolume;
                SpeakingTasks.Clear();
                foreach (var task in loaded.lesson.Speaking ?? Array.Empty<SpeakingTask>())
                    SpeakingTasks.Add(new SpeakingTaskRow(task, KindLabel(task.Kind)));
                SelectedTask = SpeakingTasks.Select(r => r.Task).FirstOrDefault(t =>
                    !string.IsNullOrWhiteSpace(blockId) &&
                    string.Equals(t.ModelItemId, blockId, StringComparison.Ordinal))
                    ?? SpeakingTasks.Select(r => r.Task).FirstOrDefault();
                RefreshRecordings();
                IsBusy = false;
                StatusText = SpeakingTasks.Count == 0
                    ? "This lesson has no speaking tasks."
                    : _recordings.CanRecord
                        ? "Optional speaking practice. No score is assigned."
                        : _recordings.StatusText;
                RaiseCommandState();
            });
        }
        catch (Exception ex)
        {
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                IsBusy = false;
                StatusText = $"Speaking practice could not load: {ex.Message}";
            });
        }
    }

    public override void OnNavigatedFrom()
    {
        _generation++;
        _isActive = false;
        _recordings.Stop();
    }

    private void OnRecordingStateChanged(object? sender, EventArgs e)
    {
        if (!_isActive)
            return;
        UiDispatcher.RunAsync(() =>
        {
            if (!_isActive)
                return;
            IsRecording = _recordings.IsRecording;
            Elapsed = _recordings.Elapsed;
            CanRecord = _recordings.CanRecord;
            if (!string.IsNullOrWhiteSpace(_recordings.StatusText))
                StatusText = _recordings.StatusText;
        });
    }

    /// <summary>Index mutations are the only signal that should repopulate the list.</summary>
    private void OnRecordingsChanged(object? sender, EventArgs e)
    {
        if (!_isActive)
            return;
        var generation = _generation;
        UiDispatcher.RunAsync(() =>
        {
            if (_isActive && generation == _generation)
                RefreshRecordings();
        });
    }

    private void RefreshRecordings()
    {
        Recordings.Clear();
        foreach (var row in _recordings.Refresh())
            Recordings.Add(string.IsNullOrWhiteSpace(row.TaskTitle)
                ? row with { TaskTitle = TaskTitleFor(row.TaskId) }
                : row);
        OnPropertyChanged(nameof(CanReplay));
        _playRecordingCommand.RaiseCanExecuteChanged();
        _deleteRecordingCommand.RaiseCanExecuteChanged();
    }

    private void RaiseCommandState()
    {
        CanRecord = _recordings.CanRecord && SelectedTask is not null; // capability, independent of active capture
        ((RelayCommand)PlayModelCommand).RaiseCanExecuteChanged();
        _startRecordingCommand.RaiseCanExecuteChanged();
        _stopRecordingCommand.RaiseCanExecuteChanged();
        ((RelayCommand)SaveAssessmentCommand).RaiseCanExecuteChanged();
    }

    private void PlayModel()
    {
        var task = SelectedTask;
        if (task is null)
            return;
        var audioFile = string.Empty;
        if (!string.IsNullOrWhiteSpace(task.ModelItemId))
        {
            var description = CurriculumIndex.Build(_content.Curriculum).DescribeItem(task.ModelItemId);
            audioFile = description.AudioFile ?? string.Empty;
        }
        if (string.IsNullOrWhiteSpace(audioFile))
        {
            StatusText = "This speaking task has no model audio; the guidance and checklist are still available.";
            return;
        }
        if (_audio.Open(audioFile))
        {
            _audio.Play();
            StatusText = _audio.StatusText;
        }
        else
        {
            StatusText = _audio.StatusText;
        }
    }

    private void StartRecording()
    {
        var task = SelectedTask;
        if (task is null)
            return;
        _recordings.Start(task.Id);
        StatusText = _recordings.StatusText;
    }

    private void PlayRecording(object? parameter)
    {
        var fileName = parameter switch
        {
            RecordingRow row => row.FileName,
            string text => text,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(fileName))
        {
            StatusText = "Select a recording first.";
            return;
        }
        if (_audio.OpenRecording(fileName))
        {
            _audio.Play();
            StatusText = _audio.StatusText;
        }
        else
        {
            StatusText = _audio.StatusText;
        }
    }

    private void DeleteRecording(object? parameter)
    {
        var id = parameter switch
        {
            RecordingRow row => row.Id,
            string text => text,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(id))
        {
            StatusText = "Select a recording first.";
            return;
        }
        if (!_dialogs.Confirm("Delete this recording",
                "Move this recording to the retained .deleted folder? It is not permanently erased, but it is removed from your list. Continue?"))
        {
            StatusText = "Recording deletion cancelled; nothing was changed.";
            return;
        }
        // The native recording service moves the file into its retained folder; no hard delete.
        StatusText = _recordings.Delete(id); // RecordingsChanged refreshes the list
    }

    private void ToggleCheck(object? parameter)
    {
        if (parameter is not SpeakingChecklistRow row)
            return;
        var index = TaskChecklist.IndexOf(row);
        if (index < 0)
            return;
        TaskChecklist[index] = new SpeakingChecklistRow(row.Text, !row.IsChecked);
    }

    private void SaveAssessment()
    {
        var task = SelectedTask;
        if (task is null || string.IsNullOrWhiteSpace(_lessonId))
            return;
        var checkedCount = TaskChecklist.Count(r => r.IsChecked);
        var detail = $"{task.Kind}: {checkedCount}/{TaskChecklist.Count} checklist items self-assessed";
        var assessmentEvent = new EventRecord(
            Guid.NewGuid().ToString("N"), "speaking.assessment", _lessonId, task.Id, detail, DateTime.UtcNow);
        UiDispatcher.FireAndForget(() =>
        {
            _store.RecordEvent(assessmentEvent);
            return Task.CompletedTask;
        }, ex => StatusText = $"Self-assessment could not be saved: {ex.Message}",
            () => StatusText = "Self-assessment saved as an event. No review or mastery state changed.");
    }

    private void Back()
    {
        if (!string.IsNullOrWhiteSpace(_lessonId))
            _navigation.Navigate("Lecture", _lessonId);
    }
}
