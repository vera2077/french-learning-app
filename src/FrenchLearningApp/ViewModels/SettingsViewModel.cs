using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>Local settings plus explicit, confirmed data operations with user-chosen files.</summary>
public sealed class SettingsViewModel : RouteViewModelBase
{
    private const string BackupFilter = "French learning backup (*.json)|*.json|All files (*.*)|*.*";

    private readonly ILearnerStore _store;
    private readonly IBackupService _backup;
    private readonly IDialogService _dialogs;
    private readonly IAudioPlaybackService _audio;
    private readonly IAudioRecordingService _recordings;
    private readonly RelayCommand _saveCommand;
    private int _generation;
    private SettingsForm _settings;
    private bool _isDirty;
    private bool _suppressDirty;

    public SettingsViewModel(
        ILearnerStore store,
        IBackupService backup,
        IDialogService dialogs,
        IAudioPlaybackService audio,
        IAudioRecordingService recordings)
    {
        _store = store;
        _backup = backup;
        _dialogs = dialogs;
        _audio = audio;
        _recordings = recordings;
        _settings = new SettingsForm(new AppSettings());
        _settings.PropertyChanged += OnSettingsFormChanged;
        _saveCommand = new RelayCommand(Save, () => !IsBusy && IsDirty);
        SaveCommand = _saveCommand;
        BackupCommand = new RelayCommand(Backup, () => !IsBusy);
        RestoreCommand = new RelayCommand(Restore, () => !IsBusy);
        ResetCommand = new RelayCommand(Reset, () => !IsBusy);
        DeleteNotesCommand = new RelayCommand(DeleteNotes, () => !IsBusy);
        // RelayCommand does not participate in CommandManager requery; refresh the
        // busy-gated commands explicitly whenever IsBusy changes on the UI thread.
        PropertyChanged += OnIsBusyChanged;
        DataLocation = store.DatabasePath;
        StatusText = "Learning data is local to this device. No account or internet connection is needed.";
    }

    public override string Title => "Settings";

    /// <summary>Editable form bound TwoWay by SettingsView; maps to Core AppSettings on save.</summary>
    public SettingsForm Settings
    {
        get => _settings;
        private set
        {
            if (!SetProperty(ref _settings, value))
                return;
            _settings.PropertyChanged += OnSettingsFormChanged;
        }
    }

    public double[] PlaybackRates => AudioPlaybackService.AllowedRates;

    /// <summary>True when the editable form differs from the last loaded/saved state.</summary>
    public bool IsDirty
    {
        get => _isDirty;
        private set
        {
            if (SetProperty(ref _isDirty, value))
                _saveCommand.RaiseCanExecuteChanged();
        }
    }

    public string AppVersionText => $"Version {CoreVersions.AppVersion}";

    public string DataLocation { get; }

    public string LocalDataNote =>
        "Your settings, progress, and notes stay in a local SQLite database on this device. Speech recordings stay in a local recordings folder and are not included in content hashes or JSON backups.";

    public ICommand SaveCommand { get; }
    public ICommand BackupCommand { get; }
    public ICommand RestoreCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand DeleteNotesCommand { get; }

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        var generation = ++_generation;
        IsBusy = true;
        try
        {
            var settings = await Task.Run(() => _store.GetSettings());
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                ApplySettings(settings);
                IsBusy = false;
                if (!Settings.WasCorrected)
                    StatusText = LocalDataNote;
            });
        }
        catch (Exception ex)
        {
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                IsBusy = false;
                StatusText = $"Settings could not be loaded: {ex.Message}";
            });
        }
    }

    public override void OnNavigatedFrom() => _generation++;

    /// <summary>Requeries every command whose predicate depends on IsBusy.</summary>
    private void OnIsBusyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (!string.Equals(args.PropertyName, nameof(IsBusy), StringComparison.Ordinal))
            return;
        _saveCommand.RaiseCanExecuteChanged();
        ((RelayCommand)BackupCommand).RaiseCanExecuteChanged();
        ((RelayCommand)RestoreCommand).RaiseCanExecuteChanged();
        ((RelayCommand)ResetCommand).RaiseCanExecuteChanged();
        ((RelayCommand)DeleteNotesCommand).RaiseCanExecuteChanged();
    }

    private void OnSettingsFormChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (!_suppressDirty)
            IsDirty = true;
        switch (args.PropertyName)
        {
            case nameof(SettingsForm.PlaybackRate):
                _audio.SetRate(Settings.PlaybackRate);
                break;
            case nameof(SettingsForm.Theme):
                App.ApplyTheme(Settings.Theme);
                break;
            case nameof(SettingsForm.PlaybackVolume):
                _audio.Volume = Settings.PlaybackVolume;
                break;
            case nameof(SettingsForm.TextScale):
                App.ApplyTextScale(Settings.TextScale);
                break;
            case nameof(SettingsForm.TranscriptMode):
                break; // Lecture reads this on navigation; no live player state is needed
            case nameof(SettingsForm.ReduceMotion):
                App.ApplyReduceMotion(Settings.ReduceMotion);
                break;
        }
    }

    /// <summary>Reapply restored/reset layout live and suppress the stale close-time save.</summary>
    private static void NotifyLayoutRestored(AppSettings settings)
    {
        if (Application.Current?.MainWindow is MainWindow main)
            main.ReapplySavedLayout(settings);
    }

    private void ApplySettings(AppSettings settings)
    {
        _suppressDirty = true;
        var previous = _settings;
        if (previous is not null)
            previous.PropertyChanged -= OnSettingsFormChanged;
        var form = new SettingsForm(settings);
        Settings = form;
        _audio.SetRate(form.PlaybackRate);
        _audio.Volume = form.PlaybackVolume;
        App.ApplyTheme(form.Theme);
        App.ApplyTextScale(form.TextScale);
        App.ApplyReduceMotion(form.ReduceMotion);
        RaiseAllPropertiesChanged();
        if (form.WasCorrected)
            StatusText = "Some saved display or audio values were outside the supported range; safe values were applied.";
        _suppressDirty = false;
        IsDirty = false;
    }

    private void Save()
    {
        var snapshot = Settings.ToAppSettings();
        RunSimple(() =>
        {
            var current = _store.GetSettings();
            _store.SaveSettings(snapshot with
            {
                WindowWidth = current.WindowWidth,
                WindowHeight = current.WindowHeight
            });
            return Task.CompletedTask;
        }, "Settings saved on this device.", "Settings could not be saved: ",
            () =>
            {
                IsDirty = false;
                App.ApplyTheme(snapshot.Theme);
                App.ApplyTextScale(snapshot.TextScale);
                App.ApplyReduceMotion(snapshot.ReduceMotion);
            });
    }

    private void Backup()
    {
        var destination = _dialogs.ShowSaveFile(
            $"french-learning-backup-{DateTime.Now:yyyyMMdd-HHmmss}.json", BackupFilter);
        if (string.IsNullOrWhiteSpace(destination))
        {
            StatusText = "Backup cancelled; nothing was changed.";
            return;
        }
        var target = destination;
        RunSimple(() =>
        {
            _backup.Export(target);
            return Task.CompletedTask;
        }, $"Backup written to {target}.", "Backup could not be created: ");
    }

    private void Restore()
    {
        var source = _dialogs.ShowOpenFile(BackupFilter);
        if (string.IsNullOrWhiteSpace(source))
        {
            StatusText = "Restore cancelled; nothing was changed.";
            return;
        }
        var selected = source;
        RunWithResult(() =>
        {
            _backup.Restore(selected);
            return Task.FromResult(_store.GetSettings());
        }, $"Backup restored from {selected}.", "Backup could not be restored: ", settings =>
        {
            ApplySettings(settings);
            NotifyLayoutRestored(settings);
        });
    }

    private void DeleteNotes()
    {
        if (!_dialogs.Confirm("Delete all notes",
                "This permanently deletes your saved notes. Progress and reviews are not changed. Continue?"))
        {
            StatusText = "Notes deletion cancelled; nothing was changed.";
            return;
        }
        RunSimple(() =>
        {
            _store.DeleteAllNotes();
            return Task.CompletedTask;
        }, "Notes deleted. No review event was added.", "Notes could not be deleted: ");
    }

    private void Reset()
    {
        if (!_dialogs.Confirm("Reset local learning data",
                "This deletes local progress, saved words, notes, and settings. A safety backup is created first. Speech recordings are excluded from that JSON backup and will be moved to a retained .deleted folder instead of being permanently erased. Continue?"))
        {
            StatusText = "Reset cancelled; nothing was changed.";
            return;
        }
        var folder = Path.GetDirectoryName(_store.DatabasePath) ?? AppContext.BaseDirectory;
        var safetyPath = Path.Combine(folder, $"safety-backup-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        var retainedRecordings = new List<string>();
        RunSimple(() =>
        {
            _backup.Export(safetyPath);
            _store.ResetAll();
            // Recording state is dispatcher-affine; the native service must be touched there.
            UiDispatcher.Run(() => retainedRecordings.AddRange(_recordings.DeleteAll()));
            return Task.CompletedTask;
        }, $"Local learning data was reset. A safety copy is at {safetyPath}. " +
           $"Recordings were not backed up; retained: {(retainedRecordings.Count == 0 ? "none" : string.Join(", ", retainedRecordings.Take(3)))}.",
           "Reset could not be completed: ",
            () =>
            {
                ApplySettings(new AppSettings());
                NotifyLayoutRestored(new AppSettings());
            });
    }

    private void RunSimple(Func<Task> work, string success, string errorPrefix, Action? onSuccess = null)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        StatusText = "Working…";
        UiDispatcher.FireAndForget(work, ex =>
        {
            IsBusy = false;
            StatusText = errorPrefix + ex.Message;
        }, () =>
        {
            IsBusy = false;
            StatusText = success;
            onSuccess?.Invoke();
        });
    }

    private void RunWithResult<T>(Func<Task<T>> work, string success, string errorPrefix, Action<T> onSuccess)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        StatusText = "Working…";
        UiDispatcher.FireAndForget(async () =>
        {
            var result = await work().ConfigureAwait(false);
            UiDispatcher.Run(() => onSuccess(result));
        }, ex =>
        {
            IsBusy = false;
            StatusText = errorPrefix + ex.Message;
        }, () =>
        {
            IsBusy = false;
            StatusText = success;
        });
    }
}
