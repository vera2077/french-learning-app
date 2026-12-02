using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>
/// Eight exercise types, normalized checking, locked answers, retry that is never counted as a
/// first-attempt success, and transactional review/lesson-progress recording.
/// </summary>
public sealed class PracticeViewModel : RouteViewModelBase
{
    private readonly IContentService _content;
    private readonly ILearnerStore _store;
    private readonly IReviewScheduler _scheduler;
    private readonly IAudioPlaybackService _audio;
    private readonly INavigationService _navigation;
    private readonly IMasteryCatalog _catalog;
    private readonly ICumulativeSessionSelector _cumulativeSelector;
    private readonly RelayCommand _submitCommand;
    private readonly RelayCommand _nextCommand;
    private readonly RelayCommand _retryCommand;
    private readonly RelayCommand _replayAudioCommand;
    private readonly RelayCommand _returnToLectureCommand;
    private readonly List<Exercise> _questions = new();
    private PracticeTarget? _currentTarget;
    private bool _isCheckpoint;
    private PracticeSessionKind _sessionKind = PracticeSessionKind.Lesson;
    private string? _returnRoute;
    private string[] _canDoIds = Array.Empty<string>();
    private readonly Dictionary<string, (string LessonId, string[] CanDoIds)> _itemContext =
        new(StringComparer.Ordinal);
    private Task _writeQueue = Task.CompletedTask;
    private int _index;
    private int _attempts;
    private bool _retried;
    private bool _complete;
    private int _generation;
    private string _lessonId = string.Empty;
    private string _prompt = "Open a lesson from the Path page to practise.";
    private string _french = string.Empty;
    private bool _isDictation;
    private string _userAnswer = string.Empty;
    private string _feedback = string.Empty;
    private bool _isSelfAssessed;
    private string _modelAnswer = string.Empty;
    private bool? _isCorrect;
    private bool _isSubmitted;
    private bool _canRetry;

    public PracticeViewModel(
        IContentService content,
        ILearnerStore store,
        IReviewScheduler scheduler,
        IAudioPlaybackService audio,
        INavigationService navigation,
        IMasteryCatalog catalog,
        ICumulativeSessionSelector cumulativeSelector)
    {
        _content = content;
        _store = store;
        _scheduler = scheduler;
        _audio = audio;
        _navigation = navigation;
        _catalog = catalog;
        _cumulativeSelector = cumulativeSelector;
        _submitCommand = new RelayCommand(Submit, () => !IsSubmitted && !_complete && _questions.Count > 0);
        _nextCommand = new RelayCommand(Next, () => IsSubmitted || (_questions.Count > 0 && !_complete));
        SubmitCommand = _submitCommand;
        NextCommand = _nextCommand;
        _retryCommand = new RelayCommand(Retry, () => CanRetry);
        RetryCommand = _retryCommand;
        _replayAudioCommand = new RelayCommand(ReplayAudio, () => HasAudio);
        ReplayAudioCommand = _replayAudioCommand;
        AddTokenCommand = new RelayCommand<object>(AddToken);
        ClearAnswerCommand = new RelayCommand(() => UserAnswer = string.Empty);
        _returnToLectureCommand = new RelayCommand(ReturnToLecture,
            () => IsCheckpoint && _currentTarget is not null &&
                  !string.IsNullOrWhiteSpace(_currentTarget.LessonId) &&
                  !string.IsNullOrWhiteSpace(_currentTarget.ReturnBlockId));
        ReturnToLectureCommand = _returnToLectureCommand;
        BackCommand = new RelayCommand(Back);
        SaveRevisionCommand = new RelayCommand(SaveRevision, () => !string.IsNullOrWhiteSpace(RevisionText) && !IsBusy);
        StatusText = "Practice is optional. You can stop at any point.";
    }

    public override string Title => "Practice";

    public string Prompt
    {
        get => _prompt;
        private set => SetProperty(ref _prompt, value);
    }

    public string French
    {
        get => _french;
        private set => SetProperty(ref _french, value);
    }

    /// <summary>True only while a dictation question is active; XAML uses it to conceal the transcript.</summary>
    public bool IsDictation
    {
        get => _isDictation;
        private set => SetProperty(ref _isDictation, value);
    }

    public bool IsSelfAssessed
    {
        get => _isSelfAssessed;
        private set => SetProperty(ref _isSelfAssessed, value);
    }

    public string ModelAnswer
    {
        get => _modelAnswer;
        private set => SetProperty(ref _modelAnswer, value);
    }

    public ObservableCollection<string> Checklist { get; } = new();

    public ObservableCollection<string> Options { get; } = new();

    public string? SelectedOption
    {
        get => _selectedOption;
        set
        {
            if (IsSubmitted)
            {
                OnPropertyChanged(); // submitted answers stay locked until Next or Retry
                return;
            }
            SetProperty(ref _selectedOption, value);
        }
    }
    private string? _selectedOption;

    public ObservableCollection<string> Tokens { get; } = new();

    public string UserAnswer
    {
        get => _userAnswer;
        set
        {
            if (IsSubmitted)
            {
                OnPropertyChanged(); // submitted answers stay locked until Next or Retry
                return;
            }
            SetProperty(ref _userAnswer, value);
        }
    }

    public string Feedback
    {
        get => _feedback;
        private set => SetProperty(ref _feedback, value);
    }

    public bool? IsCorrect
    {
        get => _isCorrect;
        private set => SetProperty(ref _isCorrect, value);
    }

    public bool IsSubmitted
    {
        get => _isSubmitted;
        private set
        {
            if (SetProperty(ref _isSubmitted, value))
            {
                _submitCommand.RaiseCanExecuteChanged();
                _nextCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool CanRetry
    {
        get => _canRetry;
        private set
        {
            if (SetProperty(ref _canRetry, value))
                _retryCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsComplete
    {
        get => _complete;
        private set
        {
            if (SetProperty(ref _complete, value))
                RefreshQuestionState();
        }
    }

    /// <summary>True only for a checkpoint subset opened from a lecture block.</summary>
    public bool IsCheckpoint
    {
        get => _isCheckpoint;
        private set
        {
            if (SetProperty(ref _isCheckpoint, value))
                _returnToLectureCommand.RaiseCanExecuteChanged();
        }
    }

    public PracticeTarget? CurrentTarget
    {
        get => _currentTarget;
        private set
        {
            if (!SetProperty(ref _currentTarget, value))
                return;
            _returnToLectureCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>False on the no-lesson state and after the final question.</summary>
    public bool HasQuestion => !_complete && _index >= 0 && _index < _questions.Count;

    /// <summary>True only while a question with bundled audio is active.</summary>
    public bool HasAudio
        => HasQuestion && !string.IsNullOrWhiteSpace(_questions[_index].AudioFile);

    private void RefreshQuestionState()
    {
        OnPropertyChanged(nameof(HasQuestion));
        OnPropertyChanged(nameof(HasAudio));
        _replayAudioCommand.RaiseCanExecuteChanged();
    }

    public int QuestionNumber => _questions.Count == 0 ? 0 : Math.Min(_index + 1, _questions.Count);

    public int QuestionCount => _questions.Count;

    public ICommand SubmitCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand RetryCommand { get; }
    public ICommand ReplayAudioCommand { get; }
    public ICommand AddTokenCommand { get; }
    public ICommand ClearAnswerCommand { get; }
    public ICommand ReturnToLectureCommand { get; }
    public ICommand BackCommand { get; }
    public ICommand SaveRevisionCommand { get; }

    /// <summary>Optional writing revision text; saved as a note artefact plus revision.saved.</summary>
    public string RevisionText
    {
        get => _revisionText;
        set
        {
            if (SetProperty(ref _revisionText, value ?? string.Empty))
                ((RelayCommand)SaveRevisionCommand).RaiseCanExecuteChanged();
        }
    }
    private string _revisionText = string.Empty;

    public bool IsInputSession => _sessionKind == PracticeSessionKind.Input;
    public bool IsCumulativeSession => _sessionKind == PracticeSessionKind.Cumulative;

    private static string MasteryDetail(
        string sessionKind, string outcome, IReadOnlyList<string>? canDoIds,
        DateTime? previousReviewedAt, string? artefactRef, string? rubricVersion = null)
        => JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            canDoIds = canDoIds ?? Array.Empty<string>(),
            sessionKind,
            outcome,
            previousReviewedAt = previousReviewedAt?.ToUniversalTime().ToString("O"),
            artefactRef,
            rubricVersion
        }, BackupJson.CreateOptions());

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        var generation = ++_generation;
        // Every arrival starts from a clean lesson/target/completion state.
        _lessonId = string.Empty;
        _questions.Clear();
        _index = 0;
        _attempts = 0;
        _retried = false;
        _writeQueue = Task.CompletedTask;
        CurrentTarget = null;
        _sessionKind = PracticeSessionKind.Lesson;
        _returnRoute = null;
        _canDoIds = Array.Empty<string>();
        _itemContext.Clear();
        _revisionText = string.Empty;
        IsCheckpoint = false;
        IsComplete = false;
        IsSubmitted = false;
        IsCorrect = null;
        CanRetry = false;
        Feedback = string.Empty;
        ModelAnswer = string.Empty;
        Checklist.Clear();
        Options.Clear();
        Tokens.Clear();
        RefreshQuestionState();
        switch (parameter)
        {
            case PracticeTarget target:
                _lessonId = target.LessonId;
                CurrentTarget = target;
                IsCheckpoint = target.IsCheckpoint;
                _sessionKind = target.SessionKind;
                _returnRoute = target.ReturnRoute;
                break;
            case LectureTarget lectureTarget:
                _lessonId = lectureTarget.LessonId;
                break;
            case string id when !string.IsNullOrWhiteSpace(id):
                _lessonId = id;
                break;
        }
        if (string.IsNullOrWhiteSpace(_lessonId))
        {
            UiDispatcher.Run(() =>
            {
                Prompt = "Choose a lesson on the Path page to start practice.";
                _questions.Clear();
                _index = 0;
                IsComplete = false;
                IsDictation = false;
                IsSelfAssessed = false;
                ModelAnswer = string.Empty;
                Checklist.Clear();
                Options.Clear();
                Tokens.Clear();
                IsCorrect = null;
                IsSubmitted = false;
                RefreshQuestionState();
                StatusText = "No lesson is selected.";
            });
            return;
        }

        IsBusy = true;
        StatusText = "Loading practice…";
        try
        {
            var lessonId = _lessonId;
            var kind = _sessionKind;
            var target = CurrentTarget;
            var loaded = await Task.Run(() =>
            {
                var curriculum = _content.Load();
                var index = CurriculumIndex.Build(curriculum);
                index.LessonById.TryGetValue(lessonId, out var lesson);
                MasteryExerciseItem[] inputs = Array.Empty<MasteryExerciseItem>();
                CumulativeSession? cumulative = null;
                if (kind == PracticeSessionKind.Input && target?.ExerciseIds is { Count: > 0 } ids)
                    inputs = _catalog.ResolveExerciseItems(ids).ToArray();
                else if (kind == PracticeSessionKind.Cumulative && !string.IsNullOrWhiteSpace(target?.UnitId))
                    cumulative = _cumulativeSelector.Build(target!.UnitId!, target.CheckId, DateTime.UtcNow);
                return (lesson, settings: _store.GetSettings(), inputs, cumulative);
            });
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                _questions.Clear();
                if (_sessionKind == PracticeSessionKind.Input)
                {
                    _questions.AddRange(loaded.inputs.Select(item => item.Exercise));
                    _canDoIds = loaded.inputs.SelectMany(item => item.CanDoIds)
                        .Distinct(StringComparer.Ordinal).ToArray();
                    foreach (var item in loaded.inputs)
                        _itemContext[item.Exercise.Id] = (item.LessonId, item.CanDoIds.ToArray());
                    if (_questions.Count == 0 && loaded.lesson is not null)
                    {
                        // No resolvable library checks: fall back to lesson exercises with lesson/can-do attribution.
                        _questions.AddRange(loaded.lesson.Exercises);
                        foreach (var exercise in loaded.lesson.Exercises)
                            _itemContext[exercise.Id] =
                                (loaded.lesson.Id, _catalog.CanDoIdsForItem(exercise.Id).ToArray());
                        _canDoIds = _itemContext.Values.SelectMany(context => context.CanDoIds)
                            .Distinct(StringComparer.Ordinal).ToArray();
                    }
                }
                else if (_sessionKind == PracticeSessionKind.Cumulative && loaded.cumulative is not null)
                {
                    _questions.AddRange(loaded.cumulative.Items.Select(item => item.Exercise));
                    _canDoIds = loaded.cumulative.Items.SelectMany(item => item.CanDoIds)
                        .Distinct(StringComparer.Ordinal).ToArray();
                    foreach (var item in loaded.cumulative.Items)
                        _itemContext[item.Exercise.Id] = (item.LessonId, item.CanDoIds.ToArray());
                    if (string.IsNullOrWhiteSpace(_lessonId) && loaded.cumulative.Items.Count > 0)
                        _lessonId = loaded.cumulative.Items[0].LessonId;
                }
                else if (loaded.lesson is null)
                {
                    _questions.Clear();
                    _index = 0;
                    RefreshQuestionState();
                    IsBusy = false;
                    StatusText = $"Lesson '{lessonId}' is not in this content pack.";
                    return;
                }
                else if (IsCheckpoint && CurrentTarget?.ExerciseIds is { Count: > 0 } requested)
                {
                    // Checkpoint subsets follow the lesson's exercise order, not the ID order.
                    var wanted = requested.ToHashSet(StringComparer.Ordinal);
                    _questions.AddRange(loaded.lesson.Exercises.Where(e => wanted.Contains(e.Id)));
                }
                else
                    _questions.AddRange(loaded.lesson.Exercises);
                _audio.SetRate(loaded.settings.PlaybackRate);
                _index = 0;
                IsComplete = false;
                IsBusy = false;
                OnPropertyChanged(nameof(QuestionNumber));
                OnPropertyChanged(nameof(QuestionCount));
                RefreshQuestionState();
                if (_questions.Count == 0)
                {
                    Prompt = "This lesson has no exercises yet.";
                    StatusText = "No exercises are available for this lesson.";
                    return;
                }
                ShowQuestion();
                StatusText = _sessionKind switch
                {
                    PracticeSessionKind.Checkpoint => $"Checkpoint: {_questions.Count} question{(QuestionCount == 1 ? string.Empty : "s")}. This does not complete the lesson.",
                    PracticeSessionKind.Input => $"Input check: {_questions.Count} question{(QuestionCount == 1 ? string.Empty : "s")}. This does not complete a lesson.",
                    PracticeSessionKind.Cumulative => $"Cumulative check: {_questions.Count} question{(QuestionCount == 1 ? string.Empty : "s")}. This does not complete a lesson.",
                    _ => $"{_questions.Count} question{(QuestionCount == 1 ? string.Empty : "s")} in this lesson."
                };
                _submitCommand.RaiseCanExecuteChanged();
                _nextCommand.RaiseCanExecuteChanged();
            });
        }
        catch (Exception ex)
        {
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                IsBusy = false;
                StatusText = $"Practice could not be loaded: {ex.Message}";
            });
        }
    }

    public override void OnNavigatedFrom() => _generation++;

    private void ShowQuestion()
    {
        IsSubmitted = false; // unlock before clearing: setters reject edits while submitted
        var question = _questions[_index];
        Prompt = question.Prompt;
        French = question.French ?? string.Empty;
        IsDictation = question.Type == ExerciseType.Dictation;
        IsSelfAssessed = question.Type == ExerciseType.Writing;
        ModelAnswer = string.Empty;
        Checklist.Clear();
        Options.Clear();
        Tokens.Clear();
        if (question.Options is not null)
            foreach (var option in question.Options)
                Options.Add(option);
        if (question.Type == ExerciseType.WordOrder && question.Tokens is not null)
            foreach (var token in Shuffle(question.Tokens, question.Id))
                Tokens.Add(token);
        SelectedOption = null;
        UserAnswer = string.Empty;
        Feedback = string.Empty;
        IsCorrect = null;
        CanRetry = false;
        _attempts = 0;
        _retried = false;
        OnPropertyChanged(nameof(QuestionNumber));
        OnPropertyChanged(nameof(QuestionCount));
        RefreshQuestionState();
        if (!string.IsNullOrWhiteSpace(question.AudioFile))
            _audio.Open(question.AudioFile);
    }

    private static System.Collections.Generic.IEnumerable<string> Shuffle(System.Collections.Generic.IReadOnlyList<string> tokens, string seed)
    {
        if (tokens.Count < 2)
            return tokens;
        var hash = (uint)seed.Aggregate(0, (acc, c) => unchecked(acc * 31 + c));
        var rotated = (int)(hash % (uint)tokens.Count);
        return Enumerable.Range(0, tokens.Count).Select(i => tokens[(i + rotated) % tokens.Count]);
    }

    private string CurrentAnswer()
    {
        var question = _questions[_index];
        return question.Options is not null ? SelectedOption ?? string.Empty : UserAnswer;
    }

    private void Submit()
    {
        if (IsSubmitted || _complete || _questions.Count == 0 || _index >= _questions.Count)
            return;
        var question = _questions[_index];
        var answer = CurrentAnswer();
        if (question.Type == ExerciseType.Writing)
        {
            if (string.IsNullOrWhiteSpace(answer))
            {
                Feedback = "Write a short response first.";
                return;
            }
            SubmitWriting(question);
            return;
        }
        if (AnswerNormalizer.Normalize(answer).Length == 0)
        {
            Feedback = "Choose or type an answer first.";
            return;
        }

        var correct = AnswerNormalizer.Matches(answer, question);
        _attempts++;
        IsCorrect = correct;
        IsSubmitted = true;

        if (correct)
        {
            Feedback = $"Correct. {question.Explanation}";
            CanRetry = false;
        }
        else
        {
            CanRetry = !_retried;
            Feedback = CanRetry
                ? $"Not quite — take a look at “{question.Answer}”. {question.Explanation} You can try once more when you are ready."
                : $"Not quite — the answer is “{question.Answer}”. {question.Explanation}";
        }

        // A retry is never a first-attempt success; every wrong submission is recorded as Failed.
        var outcome = correct
            ? (_retried ? ReviewOutcome.PassedAfterRetry : ReviewOutcome.PassedFirstAttempt)
            : ReviewOutcome.Failed;
        // A wrong first attempt still has a retry pending, so completion waits until the
        // answer is final. All UI state is captured before the background write.
        var completesLesson = !IsCheckpoint && _index >= _questions.Count - 1 && !CanRetry;
        RecordReview(question, outcome, completesLesson);
    }

    /// <summary>
    /// Writing is self-assessed: no normalizer, scheduler, review, item progress, or due state.
    /// Only a writing history event is recorded under the store's serialized writer.
    /// </summary>
    private void SubmitWriting(Exercise question)
    {
        IsSelfAssessed = true;
        IsCorrect = null;
        IsSubmitted = true;
        CanRetry = false;
        ModelAnswer = question.Answer;
        Checklist.Clear();
        if (question.Checklist is not null)
            foreach (var statement in question.Checklist)
                Checklist.Add(statement);
        Feedback = "Compare your response with the model answer and checklist. No score is assigned.";

        var lessonId = _lessonId;
        if (string.IsNullOrWhiteSpace(lessonId))
        {
            StatusText = "Writing was shown, but no lesson ID is available for its history event.";
            return;
        }
        var writingEvent = new EventRecord(
            Guid.NewGuid().ToString("N"), "practice.writing", lessonId, question.Id,
            "Self-assessed writing response", DateTime.UtcNow);
        EnqueueWrite(() => _store.RecordEvent(writingEvent),
            ex => StatusText = $"Writing response could not be recorded: {ex.Message}");
    }

    private void Next()
    {
        if (_questions.Count == 0 || _complete)
            return;
        if (!IsSubmitted)
        {
            StatusText = "Submit an answer, or move on when you are ready.";
            return;
        }
        var wasFinalSubmission = _index >= _questions.Count - 1;
        CanRetry = false;
        _retried = false;
        if (wasFinalSubmission && !IsCheckpoint && _sessionKind == PracticeSessionKind.Lesson)
            PersistLessonCompletion();
        _index++;
        if (_index >= _questions.Count)
        {
            if (_sessionKind == PracticeSessionKind.Input)
            {
                var lessonIdAtCompletion = _lessonId;
                var canDoIdsAtCompletion = _canDoIds;
                var completedAt = DateTime.UtcNow;
                EnqueueWrite(() => _store.RecordEvent(new EventRecord(
                    Guid.NewGuid().ToString("N"), "input.completed", lessonIdAtCompletion, null,
                    MasteryDetail("input", "completed", canDoIdsAtCompletion, null, null), completedAt)));
            }
            IsComplete = true;
            IsCorrect = null; // neutral final summary, not a retained Correct heading
            IsSubmitted = false;
            CanRetry = false;
            IsDictation = false;
            IsSelfAssessed = false;
            ModelAnswer = string.Empty;
            Checklist.Clear();
            Prompt = _sessionKind switch
            {
                PracticeSessionKind.Checkpoint => "Checkpoint complete.",
                PracticeSessionKind.Input => "Input check complete.",
                PracticeSessionKind.Cumulative => "Cumulative check complete.",
                _ => "Practice complete."
            };
            French = string.Empty;
            Options.Clear();
            Tokens.Clear();
            Feedback = _sessionKind switch
            {
                PracticeSessionKind.Checkpoint => "You have finished this checkpoint. Return to the lecture when you are ready.",
                PracticeSessionKind.Input => "You have finished this input check. Your response stays on this device.",
                PracticeSessionKind.Cumulative => "You have finished this cumulative check. No lesson was marked complete.",
                _ => "You have worked through every question in this lesson."
            };
            StatusText = _sessionKind switch
            {
                PracticeSessionKind.Checkpoint => "Checkpoint complete. Return to the lecture to continue.",
                PracticeSessionKind.Input => "Input check complete. Return to the library when you are ready.",
                PracticeSessionKind.Cumulative => "Cumulative check complete. Return to diagnostics when you are ready.",
                _ => "Practice complete. Review is available when items are due."
            };
            OnPropertyChanged(nameof(QuestionNumber));
            RefreshQuestionState();
            _nextCommand.RaiseCanExecuteChanged();
            _submitCommand.RaiseCanExecuteChanged();
            return;
        }
        ShowQuestion();
    }

    /// <summary>Exactly one retry after an incorrect first submission; the exercise is unchanged.</summary>
    private void Retry()
    {
        if (!CanRetry || _complete || _questions.Count == 0)
            return;
        IsSubmitted = false; // unlock before clearing: setters reject edits while submitted
        SelectedOption = null;
        UserAnswer = string.Empty;
        Feedback = string.Empty;
        IsCorrect = null;
        CanRetry = false;
        _retried = true;
        StatusText = "Try this one again. One retry is available.";
        _submitCommand.RaiseCanExecuteChanged();
        _nextCommand.RaiseCanExecuteChanged();
    }

    private void AddToken(object? parameter)
    {
        if (IsSubmitted || _complete)
            return;
        if (parameter is not string token || string.IsNullOrWhiteSpace(token))
            return;
        UserAnswer = string.IsNullOrWhiteSpace(UserAnswer) ? token : $"{UserAnswer} {token}";
    }

    private void ReplayAudio()
    {
        if (_questions.Count == 0 || _index >= _questions.Count)
            return;
        var audioFile = _questions[_index].AudioFile;
        if (string.IsNullOrWhiteSpace(audioFile))
        {
            StatusText = "This question has no audio.";
            return;
        }
        _audio.Open(audioFile);
        _audio.Replay();
    }

    /// <summary>Returns from a checkpoint to its lecture block with advance-after-return.</summary>
    private void ReturnToLecture()
    {
        if (!IsCheckpoint || CurrentTarget is not { } target ||
            string.IsNullOrWhiteSpace(target.LessonId) ||
            string.IsNullOrWhiteSpace(target.ReturnBlockId))
            return;
        _navigation.Navigate("Lecture",
            new LectureTarget(target.LessonId, target.ReturnBlockId, AdvanceAfterReturn: true));
    }

    /// <summary>
    /// Next past the final submitted question always persists completion for full practice,
    /// including when the learner declines the offered retry. LastBlockIndex is read from the
    /// store on the worker, never from UI state.
    /// </summary>
    /// <summary>Returns to the launching hidden route, or Path for ordinary practice.</summary>
    private void Back()
    {
        var route = string.IsNullOrWhiteSpace(_returnRoute) ? "Path" : _returnRoute!;
        _navigation.Navigate(route, CurrentTarget?.UnitId);
    }

    /// <summary>
    /// Saves a writing revision as a note artefact plus one event-only revision.saved record.
    /// The original practice.writing event is never written twice.
    /// </summary>
    private void SaveRevision()
    {
        var text = RevisionText;
        if (string.IsNullOrWhiteSpace(text))
            return;
        var note = new NoteRecord(Guid.NewGuid().ToString("N"), _lessonId,
            CurrentTarget?.ReturnBlockId, text, DateTime.UtcNow);
        var lessonId = _lessonId;
        var canDoIds = _canDoIds;
        if (_sessionKind == PracticeSessionKind.Lesson &&
            _index >= 0 && _index < _questions.Count)
        {
            // Lesson sessions carry no subset can-dos; ask the catalog for the active
            // Writing exercise so the revision artefact attributes to the right descriptor.
            var exerciseCanDos = _catalog.CanDoIdsForItem(_questions[_index].Id);
            if (exerciseCanDos.Count > 0)
                canDoIds = exerciseCanDos.ToArray();
        }
        var savedAt = note.UpdatedAt;
        RevisionText = string.Empty;
        EnqueueWrite(() =>
        {
            _store.SaveArtefactNote(note);
            _store.RecordEvent(new EventRecord(
                Guid.NewGuid().ToString("N"), "revision.saved", lessonId, null,
                MasteryDetail("writing", "completed", canDoIds, null, note.Id), savedAt));
        }, ex => StatusText = $"Revision could not be saved: {ex.Message}");
        StatusText = $"Revision is being saved locally…";
    }

    private void PersistLessonCompletion()
    {
        var lessonId = _lessonId;
        var now = DateTime.UtcNow;
        EnqueueWrite(() =>
        {
            var existing = _store.GetLessonProgress(lessonId);
            var record = new LessonProgressRecord(
                lessonId, LessonStatus.Completed, existing?.LastBlockIndex ?? 0, now);
            _store.SaveLessonProgress(record);
        }, ex => StatusText = $"Lesson completion could not be saved: {ex.Message}");
    }

    /// <summary>
    /// Keeps review writes and the final completion write in UI submission order, so a slower
    /// review transaction cannot overwrite a later Completed status.
    /// </summary>
    private void EnqueueWrite(Action work, Action<Exception>? onError = null)
    {
        _writeQueue = _writeQueue.ContinueWith(_ =>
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

    private static string MasteryOutcome(ReviewOutcome outcome) => outcome switch
    {
        ReviewOutcome.PassedFirstAttempt => "passed-first",
        ReviewOutcome.PassedAfterRetry => "passed-retry",
        _ => "failed"
    };

    private void RecordReview(Exercise question, ReviewOutcome outcome, bool completesLesson)
    {
        var generation = _generation;
        var lessonId = _lessonId;
        var now = DateTime.UtcNow;
        var detail = $"{outcome}: {question.Id} (attempt {_attempts})";
        var attempt = _attempts; // snapshot: the queued write must not see a later answer
        var sessionKind = _sessionKind;
        var canDoIds = _canDoIds;
        var eventLessonId = lessonId;
        if (sessionKind != PracticeSessionKind.Lesson &&
            _itemContext.TryGetValue(question.Id, out var itemContext))
        {
            eventLessonId = itemContext.LessonId;
            canDoIds = itemContext.CanDoIds;
        }
        var lastBlockIndex = 0;
        EnqueueWrite(() =>
        {
            var current = _store.GetItemProgress(question.Id);
            // Capture the prior review time before the scheduler advances the row.
            var previousReviewedAt = current?.LastReviewedAt;
            var scheduled = _scheduler.Apply(current, question.Skill, outcome, now);
            var updated = scheduled with { ItemId = question.Id };
            if (sessionKind != PracticeSessionKind.Lesson)
            {
                var eventType = sessionKind switch
                {
                    PracticeSessionKind.Input => "input.check",
                    PracticeSessionKind.Cumulative => "cumulative.review",
                    _ => "practice.checkpoint"
                };
                var sessionLabel = sessionKind.ToString().ToLowerInvariant();
                var masteryEvent = new EventRecord(
                    Guid.NewGuid().ToString("N"), eventType, eventLessonId, question.Id,
                    MasteryDetail(sessionLabel, MasteryOutcome(outcome), canDoIds, previousReviewedAt, null), now);
                _store.RecordReview(updated, masteryEvent);
                return;
            }
            if (IsCheckpoint)
            {
                // A checkpoint writes item progress and an event only; lesson status is untouched.
                var checkpointEvent = new EventRecord(
                    Guid.NewGuid().ToString("N"), "practice.checkpoint", lessonId, question.Id,
                    $"{outcome}: {question.Id} (checkpoint attempt {attempt})", now);
                _store.RecordReview(updated, checkpointEvent);
                return;
            }
            var lessonProgress = _store.GetLessonProgress(lessonId);
            // Completion is monotonic: re-entering a finished lesson never reopens it.
            var lessonStatus = lessonProgress?.Status == LessonStatus.Completed
                ? LessonStatus.Completed
                : completesLesson ? LessonStatus.Completed : LessonStatus.InProgress;
            var lessonRecord = new LessonProgressRecord(
                lessonId,
                lessonStatus,
                lessonProgress?.LastBlockIndex ?? lastBlockIndex,
                now);
            var reviewEvent = new EventRecord(
                Guid.NewGuid().ToString("N"), "practice.review", lessonId, question.Id, detail, now);
            _store.RecordReview(updated, reviewEvent, lessonRecord);
        }, ex =>
        {
            if (generation == _generation)
                StatusText = $"Answer recorded on screen, but progress was not saved: {ex.Message}";
        });
    }
}
