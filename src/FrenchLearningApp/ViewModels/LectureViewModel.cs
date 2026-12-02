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

/// <summary>Lecture player: transcript, audio, vocabulary saves, notes, and bookmarks.</summary>
public sealed class LectureViewModel : RouteViewModelBase
{
    private readonly IContentService _content;
    private readonly ILearnerStore _store;
    private readonly IAudioPlaybackService _audio;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;
    private readonly List<string> _blockAudio = new();
    private readonly List<int> _blockToPlaylist = new();
    private readonly List<LectureSection> _sectionSource = new();
    // Serializes every lecture position write; never reset on navigation.
    private Task _progressWriteQueue = Task.CompletedTask;
    private readonly Dictionary<(string LessonId, string? BlockId), NoteRow> _noteByPair = new();
    private readonly Dictionary<(string LessonId, string BlockId), BookmarkRow> _bookmarkByPair = new();
    private readonly RelayCommand _saveNoteCommand;
    private readonly RelayCommand _toggleBookmarkCommand;
    private readonly RelayCommand _exportNotesCommand;
    private readonly RelayCommand _playCommand;
    private readonly RelayCommand _pauseCommand;
    private readonly RelayCommand _stopCommand;
    private readonly RelayCommand _previousCommand;
    private readonly RelayCommand _nextCommand;
    private readonly RelayCommand _replayCommand;
    private readonly RelayCommand _openSpeakingCommand;
    private readonly RelayCommand _previousSectionCommand;
    private readonly RelayCommand _nextSectionCommand;
    private readonly RelayCommand _openCheckpointCommand;
    private int _generation;
    private bool _returnFromCheckpoint;
    private LectureSectionRow? _currentSection;
    private string _lessonId = string.Empty;
    private string _unitId = string.Empty;
    private string _lessonTitle = "Lecture";
    private IReadOnlyList<string> _lessonObjectives = Array.Empty<string>();
    private int _lessonEstimatedMinutes;
    private LectureBlock? _currentBlock;
    private int _currentBlockIndex = -1;
    private bool _isPlaying;
    private double _playbackRate = 1.0;
    private bool _showEnglish = true;
    private bool _showIpa = true;
    private TranscriptDisplayMode _transcriptMode = TranscriptDisplayMode.Full;
    private string _noteText = string.Empty;
    private NoteRow? _selectedNote;
    private BookmarkRow? _selectedBookmark;

    public LectureViewModel(
        IContentService content,
        ILearnerStore store,
        IAudioPlaybackService audio,
        IDialogService dialogs,
        INavigationService navigation)
    {
        _content = content;
        _store = store;
        _audio = audio;
        _dialogs = dialogs;
        _navigation = navigation;
        _audio.StateChanged += OnAudioStateChanged;
        _audio.TrackChanged += OnAudioTrackChanged;
        _audio.MediaFailed += OnAudioMediaFailed;

        _playCommand = new RelayCommand(Play, () => CanControlAudio);
        _pauseCommand = new RelayCommand(Pause, () => CanControlAudio);
        _stopCommand = new RelayCommand(Stop, () => CanControlAudio);
        _previousCommand = new RelayCommand(Previous, () => CanControlAudio);
        _nextCommand = new RelayCommand(Next, () => CanControlAudio);
        _replayCommand = new RelayCommand(Replay, () => CanControlAudio);
        PlayCommand = _playCommand;
        PauseCommand = _pauseCommand;
        StopCommand = _stopCommand;
        PreviousCommand = _previousCommand;
        NextCommand = _nextCommand;
        ReplayCommand = _replayCommand;
        SaveVocabularyCommand = new RelayCommand<object>(SaveVocabulary);
        _saveNoteCommand = new RelayCommand(SaveNote, () =>
            CanEditCurrentBlock && !string.IsNullOrWhiteSpace(NoteText));
        SaveNoteCommand = _saveNoteCommand;
        DeleteNoteCommand = new RelayCommand<object>(DeleteNote);
        _toggleBookmarkCommand = new RelayCommand(ToggleBookmark, () => CanEditCurrentBlock);
        ToggleBookmarkCommand = _toggleBookmarkCommand;
        JumpToBookmarkCommand = new RelayCommand<object>(JumpToBookmark);
        _exportNotesCommand = new RelayCommand(ExportNotes, () => Notes.Count > 0);
        ExportNotesCommand = _exportNotesCommand;
        _openSpeakingCommand = new RelayCommand(OpenSpeaking, () => HasLesson);
        OpenSpeakingCommand = _openSpeakingCommand;
        _previousSectionCommand = new RelayCommand(PreviousSection, () => CanGoToPreviousSection);
        _nextSectionCommand = new RelayCommand(NextSection, () => CanGoToNextSection);
        _openCheckpointCommand = new RelayCommand(OpenCheckpoint, () => CanOpenCheckpoint);
        PreviousSectionCommand = _previousSectionCommand;
        NextSectionCommand = _nextSectionCommand;
        OpenCheckpointCommand = _openCheckpointCommand;
        OpenDiagnosticsCommand = new RelayCommand(() =>
        {
            if (!string.IsNullOrWhiteSpace(_unitId))
                _navigation.Navigate("Diagnostics", _unitId);
        }, () => !string.IsNullOrWhiteSpace(_unitId));
        StatusText = "Open a lesson from the Path page to begin.";
    }

    public override string Title => "Lecture";

    /// <summary>False until a lesson target is supplied; drives the no-lesson state.</summary>
    public bool HasLesson => !string.IsNullOrWhiteSpace(_lessonId);

    /// <summary>True only when a lesson with a playable block playlist is loaded.</summary>
    public bool CanControlAudio => HasLesson && Blocks.Count > 0;

    private void RefreshLessonCommands()
    {
        OnPropertyChanged(nameof(HasLesson));
        OnPropertyChanged(nameof(CanControlAudio));
        _playCommand.RaiseCanExecuteChanged();
        _pauseCommand.RaiseCanExecuteChanged();
        _stopCommand.RaiseCanExecuteChanged();
        _previousCommand.RaiseCanExecuteChanged();
        _nextCommand.RaiseCanExecuteChanged();
        _replayCommand.RaiseCanExecuteChanged();
        _openSpeakingCommand.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(HasCurrentBlockAudio));
        RefreshSectionCommands();
        RefreshEditCommands();
        _exportNotesCommand.RaiseCanExecuteChanged();
    }

    public string LessonTitle
    {
        get => _lessonTitle;
        private set => SetProperty(ref _lessonTitle, value);
    }

    /// <summary>Learner-facing objectives from the loaded lesson header.</summary>
    public IReadOnlyList<string> LessonObjectives
    {
        get => _lessonObjectives;
        private set => SetProperty(ref _lessonObjectives, value ?? Array.Empty<string>());
    }

    /// <summary>Estimated lesson duration in minutes; zero until a lesson is loaded.</summary>
    public int LessonEstimatedMinutes
    {
        get => _lessonEstimatedMinutes;
        private set => SetProperty(ref _lessonEstimatedMinutes, value);
    }

    private void ClearLessonHeader()
    {
        LessonObjectives = Array.Empty<string>();
        LessonEstimatedMinutes = 0;
    }

    /// <summary>Section outline for the loaded lesson.</summary>
    public ObservableCollection<LectureSectionRow> Sections { get; } = new();

    public LectureSectionRow? CurrentSection
    {
        get => _currentSection;
        private set => SetProperty(ref _currentSection, value);
    }

    /// <summary>False for non-spoken blocks so the XAML exposes no dead audio controls.</summary>
    public bool HasCurrentBlockAudio => !string.IsNullOrWhiteSpace(CurrentBlock?.AudioFile);

    public ObservableCollection<LectureBlock> Blocks { get; } = new();

    public ObservableCollection<VocabularyCard> Vocabulary { get; } = new();

    public ObservableCollection<NoteRow> Notes { get; } = new();

    public ObservableCollection<BookmarkRow> Bookmarks { get; } = new();

    public LectureBlock? CurrentBlock
    {
        get => _currentBlock;
        private set => SetProperty(ref _currentBlock, value);
    }

    public int CurrentBlockIndex
    {
        get => _currentBlockIndex;
        private set => SetProperty(ref _currentBlockIndex, value);
    }

    public bool IsPlaying
    {
        get => _isPlaying;
        private set => SetProperty(ref _isPlaying, value);
    }

    public double PlaybackRate
    {
        get => _playbackRate;
        set
        {
            SetProperty(ref _playbackRate, value);
            // Always reapply: another route may have changed the shared audio rate while
            // this view model kept the same numeric value. One call per load/change.
            _audio.SetRate(value);
        }
    }

    public bool ShowEnglish
    {
        get => _showEnglish;
        set => SetProperty(ref _showEnglish, value);
    }

    public bool ShowIpa
    {
        get => _showIpa;
        set => SetProperty(ref _showIpa, value);
    }

    /// <summary>Display mode persisted in settings; changing it refreshes the visible transcript.</summary>
    public TranscriptDisplayMode TranscriptMode
    {
        get => _transcriptMode;
        set
        {
            var mode = Enum.IsDefined(typeof(TranscriptDisplayMode), value)
                ? value
                : TranscriptDisplayMode.Full;
            if (!SetProperty(ref _transcriptMode, mode))
                return;
            OnPropertyChanged(nameof(IsFullTranscript));
            OnPropertyChanged(nameof(IsCurrentSegmentTranscript));
            RefreshVisibleTranscript();
        }
    }

    /// <summary>True when the full synchronized transcript should be visible.</summary>
    public bool IsFullTranscript => _transcriptMode == TranscriptDisplayMode.Full;

    /// <summary>True when only the current segment should be visible.</summary>
    public bool IsCurrentSegmentTranscript => _transcriptMode == TranscriptDisplayMode.CurrentSegment;

    /// <summary>The transcript actually shown: every block, or only the current segment.</summary>
    public ObservableCollection<LectureBlock> VisibleTranscriptBlocks { get; } = new();

    private void RefreshVisibleTranscript()
    {
        VisibleTranscriptBlocks.Clear();
        if (_transcriptMode == TranscriptDisplayMode.Full)
        {
            foreach (var block in Blocks)
                VisibleTranscriptBlocks.Add(block);
        }
        else if (CurrentBlock is not null)
        {
            VisibleTranscriptBlocks.Add(CurrentBlock);
        }
    }

    public string NoteText
    {
        get => _noteText;
        set
        {
            if (SetProperty(ref _noteText, value))
                _saveNoteCommand.RaiseCanExecuteChanged();
        }
    }

    public NoteRow? SelectedNote
    {
        get => _selectedNote;
        set => SetProperty(ref _selectedNote, value);
    }

    public BookmarkRow? SelectedBookmark
    {
        get => _selectedBookmark;
        set => SetProperty(ref _selectedBookmark, value);
    }

    private bool CanEditCurrentBlock => !string.IsNullOrWhiteSpace(_lessonId) && CurrentBlock is not null;

    public ICommand PlayCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand PreviousCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand ReplayCommand { get; }
    public ICommand SaveVocabularyCommand { get; }
    public ICommand SaveNoteCommand { get; }
    public ICommand DeleteNoteCommand { get; }
    public ICommand ToggleBookmarkCommand { get; }
    public ICommand JumpToBookmarkCommand { get; }
    public ICommand ExportNotesCommand { get; }
    public ICommand OpenSpeakingCommand { get; }
    public ICommand PreviousSectionCommand { get; }
    public ICommand NextSectionCommand { get; }
    public ICommand OpenCheckpointCommand { get; }
    public ICommand OpenDiagnosticsCommand { get; }

    private bool CanGoToPreviousSection => CurrentSection is not null && CurrentSection.Index > 0;
    private bool CanGoToNextSection => CurrentSection is not null && Sections.Count > 0 &&
                                       CurrentSection.Index < Sections.Count - 1;
    private bool CanOpenCheckpoint => HasLesson && CurrentBlock is not null &&
                                      CurrentBlock.ExerciseIds is { Count: > 0 };

    private void RefreshSectionCommands()
    {
        OnPropertyChanged(nameof(HasCurrentBlockAudio));
        _previousSectionCommand.RaiseCanExecuteChanged();
        _nextSectionCommand.RaiseCanExecuteChanged();
        _openCheckpointCommand.RaiseCanExecuteChanged();
    }

    public SpeakingTarget? CurrentSpeakingTarget
    {
        get => _currentSpeakingTarget;
        private set => SetProperty(ref _currentSpeakingTarget, value);
    }
    private SpeakingTarget? _currentSpeakingTarget;

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        var generation = ++_generation;
        string? targetBlockId = null;
        _returnFromCheckpoint = false;
        switch (parameter)
        {
            case PracticeTarget checkpoint:
                _lessonId = checkpoint.LessonId;
                targetBlockId = checkpoint.ReturnBlockId;
                _returnFromCheckpoint = true;
                break;
            case LectureTarget target:
                _lessonId = target.LessonId;
                targetBlockId = target.BlockId;
                _returnFromCheckpoint = target.AdvanceAfterReturn;
                break;
            case string id when !string.IsNullOrWhiteSpace(id):
                _lessonId = id;
                break;
        }
        if (string.IsNullOrWhiteSpace(_lessonId))
        {
            UiDispatcher.Run(() =>
            {
                Blocks.Clear();
                _blockAudio.Clear();
                _blockToPlaylist.Clear();
                _sectionSource.Clear();
                Sections.Clear();
                CurrentSection = null;
                _returnFromCheckpoint = false;
                VisibleTranscriptBlocks.Clear();
                Vocabulary.Clear();
                Notes.Clear();
                Bookmarks.Clear();
                CurrentBlock = null;
                CurrentBlockIndex = -1;
                CurrentSpeakingTarget = null;
                _lessonId = string.Empty;
                _unitId = string.Empty;
                ClearLessonHeader();
                RefreshLessonCommands();
                StatusText = "Choose a lesson on the Path page to open its lecture.";
            });
            return;
        }

        IsBusy = true;
        StatusText = "Loading lecture…";
        try
        {
            var lessonId = _lessonId;
            var loaded = await Task.Run(() =>
            {
                var index = CurriculumIndex.Build(_content.Load());
                index.LessonById.TryGetValue(lessonId, out var lesson);
                var notes = index.LessonById.ContainsKey(lessonId) ? _store.GetNotes() : Array.Empty<NoteRecord>();
                var bookmarks = index.LessonById.ContainsKey(lessonId)
                    ? _store.GetBookmarks()
                    : Array.Empty<BookmarkRecord>();
                return (lesson, settings: _store.GetSettings(), progress: _store.GetLessonProgress(lessonId),
                    rows: BuildRows(index, lesson, notes, bookmarks));
            });
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                if (loaded.lesson is null)
                {
                    ClearLessonHeader();
                    IsBusy = false;
                    StatusText = $"Lesson '{lessonId}' is not in this content pack.";
                    return;
                }

                LessonTitle = loaded.lesson.Title;
                _unitId = loaded.lesson.UnitId ?? string.Empty;
                ((RelayCommand)OpenDiagnosticsCommand).RaiseCanExecuteChanged();
                LessonObjectives = loaded.lesson.Objectives ?? Array.Empty<string>();
                LessonEstimatedMinutes = loaded.lesson.EstimatedMinutes;
                Blocks.Clear();
                foreach (var block in loaded.lesson.Lecture)
                    Blocks.Add(block);
                Vocabulary.Clear();
                foreach (var item in loaded.lesson.Vocabulary)
                {
                    Vocabulary.Add(new VocabularyCard(
                        item.Id, item.French, item.English, item.Gender ?? string.Empty,
                        item.Ipa ?? string.Empty, item.AudioFile, item.ExampleFrench, item.ExampleEnglish));
                }
                // One playlist slot per spoken block; -1 keeps non-spoken blocks out of playback.
                _blockAudio.Clear();
                _blockToPlaylist.Clear();
                foreach (var block in Blocks)
                {
                    if (!string.IsNullOrWhiteSpace(block.AudioFile))
                    {
                        _blockToPlaylist.Add(_blockAudio.Count);
                        _blockAudio.Add(block.AudioFile);
                    }
                    else
                        _blockToPlaylist.Add(-1);
                }
                _sectionSource.Clear();
                _sectionSource.AddRange(loaded.lesson.Sections ?? Array.Empty<LectureSection>());

                Notes.Clear();
                _noteByPair.Clear();
                foreach (var note in loaded.rows.Notes)
                {
                    Notes.Add(note);
                    _noteByPair[(note.LessonId, note.BlockId)] = note;
                }
                Bookmarks.Clear();
                _bookmarkByPair.Clear();
                foreach (var bookmark in loaded.rows.Bookmarks)
                {
                    Bookmarks.Add(bookmark);
                    _bookmarkByPair[(bookmark.LessonId, bookmark.BlockId)] = bookmark;
                }
                _exportNotesCommand.RaiseCanExecuteChanged();
                SelectedNote = null;
                SelectedBookmark = null;
                NoteText = string.Empty;

                ShowEnglish = loaded.settings.ShowEnglish;
                ShowIpa = loaded.settings.ShowIpa;
                TranscriptMode = loaded.settings.TranscriptMode;
                PlaybackRate = loaded.settings.PlaybackRate; // the setter applies the rate once
                _audio.Volume = loaded.settings.PlaybackVolume;

                var start = loaded.progress?.LastBlockIndex ?? 0;
                if (!string.IsNullOrWhiteSpace(targetBlockId))
                {
                    var target = Blocks.ToList().FindIndex(b => string.Equals(b.Id, targetBlockId, StringComparison.Ordinal));
                    if (target >= 0)
                    {
                        start = target;
                        if (_returnFromCheckpoint && target < Blocks.Count - 1)
                            start = target + 1;
                    }
                }
                if (Blocks.Count == 0)
                    SetBlockIndex(-1, fromAudio: true, saveProgress: false);
                else
                {
                    SetBlockIndex(Math.Clamp(start, 0, Blocks.Count - 1), fromAudio: true, saveProgress: false);
                    var playlistIndex = PlaylistIndex(CurrentBlockIndex);
                    if (playlistIndex >= 0)
                        _audio.SetPlaylist(_blockAudio, playlistIndex);
                    if (_returnFromCheckpoint && CurrentBlockIndex >= 0)
                        SaveProgressPreservingStatus(CurrentBlockIndex);
                    _returnFromCheckpoint = false;
                }
                IsBusy = false;
                StatusText = Blocks.Count == 0
                    ? "This lesson has no lecture blocks."
                    : $"Lecture ready. {Blocks.Count} block{(Blocks.Count == 1 ? string.Empty : "s")} available.";
                RefreshLessonCommands();
            });
        }
        catch (Exception ex)
        {
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                ClearLessonHeader();
                IsBusy = false;
                StatusText = $"The lecture could not be loaded: {ex.Message}";
            });
        }
    }

    public override void OnNavigatedFrom()
    {
        _generation++;
        IsPlaying = false;
        // The navigation service already closed the shared audio service.
    }

    private static (List<NoteRow> Notes, List<BookmarkRow> Bookmarks) BuildRows(
        CurriculumIndex index, Lesson? lesson, IReadOnlyList<NoteRecord> notes, IReadOnlyList<BookmarkRecord> bookmarks)
    {
        var noteRows = new List<NoteRow>();
        var bookmarkRows = new List<BookmarkRow>();
        if (lesson is null)
            return (noteRows, bookmarkRows);

        string Label(string? blockId, int fallback)
        {
            var block = lesson.Lecture.FirstOrDefault(b => string.Equals(b.Id, blockId, StringComparison.Ordinal));
            return block is null ? $"Lesson {fallback}" : $"{block.Kind} {fallback}";
        }
        int IndexOf(string? blockId)
        {
            var list = lesson.Lecture.ToList();
            var found = list.FindIndex(b => string.Equals(b.Id, blockId, StringComparison.Ordinal));
            return found < 0 ? -1 : found;
        }

        foreach (var note in notes.Where(n => string.Equals(n.LessonId, lesson.Id, StringComparison.Ordinal)))
            noteRows.Add(new NoteRow(note.Id, note.LessonId, note.BlockId, note.Text, note.UpdatedAt,
                lesson.Title, Label(note.BlockId, IndexOf(note.BlockId) + 1), IndexOf(note.BlockId)));
        foreach (var bookmark in bookmarks.Where(b => string.Equals(b.LessonId, lesson.Id, StringComparison.Ordinal)))
            bookmarkRows.Add(new BookmarkRow(bookmark.Id, bookmark.LessonId, bookmark.BlockId, bookmark.CreatedAt,
                lesson.Title, Label(bookmark.BlockId, IndexOf(bookmark.BlockId) + 1), IndexOf(bookmark.BlockId)));
        return (noteRows, bookmarkRows);
    }

    private void Play() { if (CanControlAudio) _audio.Play(); }
    private void Pause() { if (CanControlAudio) _audio.Pause(); }
    private void Stop() { if (CanControlAudio) _audio.Stop(); }
    private void Replay() { if (CanControlAudio) _audio.Replay(); }

    private int PlaylistIndex(int blockIndex)
        => blockIndex >= 0 && blockIndex < _blockToPlaylist.Count ? _blockToPlaylist[blockIndex] : -1;

    private int BlockIndexFromPlaylist(int playlistIndex)
        => _blockToPlaylist.FindIndex(i => i == playlistIndex);

    private void PreviousSection()
    {
        var target = Sections.Where(s => s.Index < (CurrentSection?.Index ?? 0))
            .OrderByDescending(s => s.Index).FirstOrDefault();
        if (target is null)
            return;
        var first = SectionStartBlock(target.Index);
        if (first >= 0)
            SetBlockIndex(first);
    }

    private void NextSection()
    {
        var target = Sections.FirstOrDefault(s => s.Index > (CurrentSection?.Index ?? -1));
        if (target is null)
            return;
        var first = SectionStartBlock(target.Index);
        if (first >= 0)
            SetBlockIndex(first);
    }

    private int SectionStartBlock(int sectionIndex)
    {
        var start = 0;
        for (var i = 0; i < sectionIndex && i < _sectionSource.Count; i++)
            start += _sectionSource[i].Blocks?.Count ?? 0;
        return start < Blocks.Count ? start : -1;
    }

    private void OpenCheckpoint()
    {
        var block = CurrentBlock;
        if (string.IsNullOrWhiteSpace(_lessonId) || block?.ExerciseIds is not { Count: > 0 })
            return;
        _navigation.Navigate("Practice",
            new PracticeTarget(_lessonId, block.ExerciseIds.ToList(), block.Id, IsCheckpoint: true));
    }

    private void Previous()
    {
        if (!CanControlAudio)
            return;
        if (PlaylistIndex(CurrentBlockIndex) < 0 || _blockAudio.Count == 0)
        {
            if (CurrentBlockIndex > 0)
                SetBlockIndex(CurrentBlockIndex - 1);
            return;
        }
        _audio.Previous();
    }

    private void Next()
    {
        if (!CanControlAudio)
            return;
        var playlistIndex = PlaylistIndex(CurrentBlockIndex);
        if (playlistIndex < 0 || _blockAudio.Count == 0)
        {
            if (CurrentBlockIndex >= 0 && CurrentBlockIndex < Blocks.Count - 1)
                SetBlockIndex(CurrentBlockIndex + 1);
            return;
        }

        // After the last spoken block, a following non-spoken block is a visual advance,
        // not an audio-track change (which would replay or stop the previous track).
        if (playlistIndex == _blockAudio.Count - 1 &&
            CurrentBlockIndex + 1 < Blocks.Count &&
            PlaylistIndex(CurrentBlockIndex + 1) < 0)
        {
            SetBlockIndex(CurrentBlockIndex + 1);
            return;
        }
        _audio.Next();
    }

    private void OnAudioTrackChanged(object? sender, int index)
        => UiDispatcher.RunAsync(() =>
        {
            var blockIndex = BlockIndexFromPlaylist(index);
            if (blockIndex >= 0)
                SetBlockIndex(blockIndex, fromAudio: true);
        });

    private void OnAudioStateChanged(object? sender, EventArgs e)
        => UiDispatcher.RunAsync(() =>
        {
            IsPlaying = _audio.IsPlaying;
            if (!string.IsNullOrWhiteSpace(_audio.StatusText))
                StatusText = _audio.StatusText;
            if (Math.Abs(_audio.SpeedRatio - _playbackRate) > 0.0001)
                SetProperty(ref _playbackRate, _audio.SpeedRatio, nameof(PlaybackRate));
        });

    private void OnAudioMediaFailed(object? sender, string message)
        => UiDispatcher.RunAsync(() => StatusText = message);

    private void SetBlockIndex(int index, bool fromAudio = false, bool saveProgress = true)
    {
        if (Blocks.Count == 0)
        {
            if (_audio.IsPlaying || _audio.HasSource)
                _audio.Stop(); // never leave a track playing with no block selected
            CurrentBlockIndex = -1;
            CurrentBlock = null;
            RefreshVisibleTranscript();
            RefreshEditCommands();
            return;
        }
        var bounded = Math.Clamp(index, 0, Blocks.Count - 1);
        var playlistIndex = PlaylistIndex(bounded);
        // A non-spoken block has no playlist slot; stop any track still playing from a
        // previous spoken block before the visual selection changes.
        if (playlistIndex < 0 && (_audio.IsPlaying || _audio.HasSource))
            _audio.Stop();
        CurrentBlockIndex = bounded;
        CurrentBlock = Blocks[bounded];
        RefreshVisibleTranscript();
        if (!fromAudio && playlistIndex >= 0 && _blockAudio.Count > 0)
            _audio.SetPlaylist(_blockAudio, playlistIndex);
        if (saveProgress && !string.IsNullOrWhiteSpace(_lessonId))
            SaveProgress(bounded);
        RefreshSectionRows();
        OnPropertyChanged(nameof(HasCurrentBlockAudio));
        RefreshEditCommands();
    }

    private static string SectionKindLabel(LectureSectionKind kind) => kind switch
    {
        LectureSectionKind.Orientation => "Orientation",
        LectureSectionKind.Presentation => "Presentation",
        LectureSectionKind.Communication => "Communication",
        LectureSectionKind.GuidedPractice => "Guided practice",
        LectureSectionKind.Consolidation => "Consolidation",
        _ => kind.ToString()
    };

    private void RefreshSectionRows()
    {
        Sections.Clear();
        var offset = 0;
        for (var i = 0; i < _sectionSource.Count; i++)
        {
            var section = _sectionSource[i];
            var count = section.Blocks?.Count ?? 0;
            var end = offset + count - 1;
            Sections.Add(new LectureSectionRow(section, i, section.Title ?? string.Empty,
                SectionKindLabel(section.Kind), count, section.EstimatedMinutes,
                CurrentBlockIndex >= offset && CurrentBlockIndex <= end,
                count > 0 && CurrentBlockIndex > end));
            offset += count;
        }
        CurrentSection = Sections.FirstOrDefault(s => s.IsCurrent)
                         ?? (CurrentBlockIndex < 0 ? null : Sections.LastOrDefault());
        RefreshSectionCommands();
    }

    private void RefreshEditCommands()
    {
        _saveNoteCommand.RaiseCanExecuteChanged();
        _toggleBookmarkCommand.RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Queues one position write on the lecture's private serial queue. All values are captured
    /// at enqueue time; generation checks live only in the UI/error callback.
    /// </summary>
    private void EnqueueWrite(Action work, Action<Exception>? onError = null)
    {
        _progressWriteQueue = _progressWriteQueue.ContinueWith(_ =>
        {
            try
            {
                work();
            }
            catch (Exception ex)
            {
                if (onError is not null)
                    UiDispatcher.Run(() => onError(ex));
            }
        }, default, TaskContinuationOptions.None, TaskScheduler.Default);
    }

    private void QueueProgressSave(int index, LessonStatus requestedStatus)
    {
        var lessonId = _lessonId;
        var generation = _generation;
        var now = DateTime.UtcNow;
        EnqueueWrite(
            () => _store.SaveLessonProgressPosition(lessonId, index, requestedStatus, now),
            ex =>
            {
                if (generation == _generation)
                    StatusText = $"Progress was not saved: {ex.Message}";
            });
    }

    /// <summary>
    /// Checkpoint return requests InProgress; the store keeps an existing Completed status and
    /// creates a progress row when the learner has none yet.
    /// </summary>
    private void SaveProgressPreservingStatus(int index)
        => QueueProgressSave(index, LessonStatus.InProgress);

    /// <summary>
    /// Ordinary exploration requests Completed only at the final block, InProgress elsewhere.
    /// A previously Completed lesson is never downgraded by the store.
    /// </summary>
    private void SaveProgress(int index)
    {
        var requested = Blocks.Count > 0 && index >= Blocks.Count - 1
            ? LessonStatus.Completed
            : LessonStatus.InProgress;
        QueueProgressSave(index, requested);
    }

    private void SaveVocabulary(object? parameter)
    {
        var vocabularyId = parameter switch
        {
            string text => text,
            VocabularyCard card => card.VocabularyId,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(vocabularyId))
            return;
        var label = Vocabulary.FirstOrDefault(v => v.VocabularyId == vocabularyId)?.French ?? vocabularyId;
        var generation = _generation;
        UiDispatcher.FireAndForget(() =>
        {
            _store.SaveVocabulary(vocabularyId);
            return Task.CompletedTask;
        }, ex =>
        {
            if (generation == _generation)
                StatusText = $"Could not save '{label}': {ex.Message}";
        }, () =>
        {
            if (generation == _generation)
                StatusText = $"Saved '{label}' to your vocabulary.";
        });
    }

    private void SaveNote()
    {
        if (!CanEditCurrentBlock)
            return;
        var lessonId = _lessonId;
        var block = CurrentBlock!;
        var lessonTitle = LessonTitle;
        var blockIndex = CurrentBlockIndex;
        var text = NoteText;
        var now = DateTime.UtcNow;
        var existingId = _noteByPair.TryGetValue((lessonId, block.Id), out var existing) ? existing.Id : Guid.NewGuid().ToString("N");
        var record = new NoteRecord(existingId, lessonId, block.Id, text, now);
        var generation = _generation;
        UiDispatcher.FireAndForget(() =>
        {
            _store.SaveNote(record);
            return Task.CompletedTask;
        }, ex =>
        {
            if (generation == _generation)
                StatusText = $"Note could not be saved: {ex.Message}";
        }, () =>
        {
            if (generation != _generation)
                return;
            var row = new NoteRow(record.Id, lessonId, block.Id, text, now, lessonTitle,
                $"{block.Kind} {blockIndex + 1}", blockIndex);
            var old = Notes.FirstOrDefault(n => string.Equals(n.Id, record.Id, StringComparison.Ordinal));
            if (old is not null)
                Notes.Remove(old);
            Notes.Add(row);
            _noteByPair[(lessonId, block.Id)] = row;
            _exportNotesCommand.RaiseCanExecuteChanged();
            NoteText = string.Empty;
            StatusText = "Note saved locally.";
        });
    }

    private void DeleteNote(object? parameter)
    {
        var row = parameter as NoteRow ?? SelectedNote;
        if (row is null)
            return;
        var label = string.IsNullOrWhiteSpace(row.BlockLabel)
            ? row.LessonTitle
            : $"{row.LessonTitle} — {row.BlockLabel}";
        if (!_dialogs.Confirm("Delete this note",
                $"Delete the note for “{label}”? This cannot be undone. Progress and reviews are not changed. Continue?"))
        {
            StatusText = "Note deletion cancelled; nothing was changed.";
            return;
        }
        var generation = _generation;
        UiDispatcher.FireAndForget(() =>
        {
            _store.DeleteNote(row.Id);
            return Task.CompletedTask;
        }, ex =>
        {
            if (generation == _generation)
                StatusText = $"Note could not be deleted: {ex.Message}";
        }, () =>
        {
            if (generation != _generation)
                return;
            Notes.Remove(row);
            _noteByPair.Remove((row.LessonId, row.BlockId));
            _exportNotesCommand.RaiseCanExecuteChanged();
            if (ReferenceEquals(SelectedNote, row))
                SelectedNote = null;
            StatusText = "Note removed.";
        });
    }

    private void ToggleBookmark()
    {
        if (!CanEditCurrentBlock)
            return;
        var lessonId = _lessonId;
        var block = CurrentBlock!;
        var lessonTitle = LessonTitle;
        var blockIndex = CurrentBlockIndex;
        var now = DateTime.UtcNow;
        var key = (lessonId, block.Id);
        if (_bookmarkByPair.TryGetValue(key, out var existing))
        {
            var id = existing.Id;
            var generation = _generation;
            UiDispatcher.FireAndForget(() =>
            {
                _store.DeleteBookmark(id);
                return Task.CompletedTask;
            }, ex =>
            {
                if (generation == _generation)
                    StatusText = $"Bookmark could not be removed: {ex.Message}";
            }, () =>
            {
                if (generation != _generation)
                    return;
                Bookmarks.Remove(existing);
                _bookmarkByPair.Remove(key);
                if (ReferenceEquals(SelectedBookmark, existing))
                    SelectedBookmark = null;
                StatusText = "Bookmark removed.";
            });
            return;
        }

        var record = new BookmarkRecord(Guid.NewGuid().ToString("N"), lessonId, block.Id, now);
        var addGeneration = _generation;
        UiDispatcher.FireAndForget(() =>
        {
            _store.SaveBookmark(record);
            return Task.CompletedTask;
        }, ex =>
        {
            if (addGeneration == _generation)
                StatusText = $"Bookmark could not be saved: {ex.Message}";
        }, () =>
        {
            if (addGeneration != _generation)
                return;
            var added = new BookmarkRow(record.Id, lessonId, block.Id, now, lessonTitle,
                $"{block.Kind} {blockIndex + 1}", blockIndex);
            Bookmarks.Add(added);
            _bookmarkByPair[key] = added;
            StatusText = "Bookmark saved locally.";
        });
    }

    private void JumpToBookmark(object? parameter)
    {
        var row = parameter as BookmarkRow ?? SelectedBookmark;
        if (row is null)
            return;
        if (string.Equals(row.LessonId, _lessonId, StringComparison.Ordinal))
        {
            var index = row.BlockIndex >= 0
                ? row.BlockIndex
                : Blocks.ToList().FindIndex(b => string.Equals(b.Id, row.BlockId, StringComparison.Ordinal));
            if (index >= 0)
                SetBlockIndex(index);
            return;
        }
        if (!string.IsNullOrWhiteSpace(row.LessonId))
            _navigation.Navigate("Lecture", new LectureTarget(row.LessonId, row.BlockId));
        else
            StatusText = "This bookmark has no lesson target.";
    }

    private void OpenSpeaking()
    {
        if (!HasLesson)
        {
            StatusText = "Choose a lesson before opening speaking practice.";
            return;
        }
        CurrentSpeakingTarget = new SpeakingTarget(_lessonId, CurrentBlock?.Id);
        _navigation.Navigate("Speaking", CurrentSpeakingTarget);
    }

    private void ExportNotes()
    {
        var snapshot = Notes.ToList();
        if (snapshot.Count == 0)
        {
            StatusText = "There are no notes to export.";
            return;
        }
        var destination = _dialogs.ShowSaveFile(
            $"french-learning-notes-{DateTime.Now:yyyyMMdd-HHmmss}.md",
            "Markdown notes (*.md)|*.md|All files (*.*)|*.*");
        if (string.IsNullOrWhiteSpace(destination))
        {
            StatusText = "Notes export cancelled.";
            return;
        }
        var generation = _generation;
        UiDispatcher.FireAndForget(() =>
        {
            LearnerExports.WriteNotesMarkdown(destination, snapshot);
            return Task.CompletedTask;
        }, ex =>
        {
            if (generation == _generation)
                StatusText = $"Notes could not be exported: {ex.Message}";
        }, () =>
        {
            if (generation == _generation)
                StatusText = $"Notes exported to {destination}.";
        });
    }
}
