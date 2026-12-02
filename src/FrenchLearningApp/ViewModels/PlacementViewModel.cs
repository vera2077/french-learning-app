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

/// <summary>
/// Optional, session-only grammar/structure sample. No learner-store or scheduler writes and no
/// certification or full four-skill diagnosis claim.
/// </summary>
public sealed class PlacementViewModel : RouteViewModelBase
{
    private static readonly (CefrLevel Level, string ExerciseId)[] SampleIds =
    {
        (CefrLevel.A1, "a1-u1-l1-ex-fb-01"),
        (CefrLevel.A2, "a2-u1-l1-ex-fb-01"),
        (CefrLevel.B1, "b1-u1-l1-ex-fb-01"),
        (CefrLevel.B2, "b2-u1-l1-ex-fb-01"),
        (CefrLevel.C1, "c1-u1-l1-ex-fb-01")
    };

    private const string SampleCopy =
        "This optional short grammar/structure sample helps choose a starting point. It is not certification or a full four-skill diagnosis.";

    private sealed record PlacementAnswer(
        CefrLevel Level, Exercise Exercise, string GivenAnswer, bool Correct, bool Skipped);

    private readonly IContentService _content;
    private readonly INavigationService _navigation;
    private readonly RelayCommand _submitCommand;
    private readonly RelayCommand _skipCommand;
    private readonly RelayCommand _startRecommendedCommand;
    private readonly RelayCommand _overrideCommand;
    private readonly RelayCommand _previousCommand;
    private List<(CefrLevel Level, Exercise Exercise, string LessonId, string LessonTitle)> _questions = new();
    private readonly List<PlacementAnswer> _answers = new();
    private int _answeredCount;
    private int _index;
    private int _generation;
    private Exercise? _currentQuestion;
    private int _questionNumber;
    private int _questionCount;
    private string _userAnswer = string.Empty;
    private string _feedback = string.Empty;
    private string _resultText = string.Empty;
    private string _recommendedLessonId = string.Empty;
    private bool _isComplete;
    private bool _hasCurrentQuestion;

    public PlacementViewModel(IContentService content, INavigationService navigation)
    {
        _content = content;
        _navigation = navigation;
        _submitCommand = new RelayCommand(Submit, () => CurrentQuestion is not null);
        _skipCommand = new RelayCommand(Skip, () => CurrentQuestion is not null);
        SubmitCommand = _submitCommand;
        SkipCommand = _skipCommand;
        _previousCommand = new RelayCommand(Previous, () => CanGoBack);
        _startRecommendedCommand = new RelayCommand(StartRecommended, CanStart);
        _overrideCommand = new RelayCommand(Override);
        PreviousCommand = _previousCommand;
        StartRecommendedCommand = _startRecommendedCommand;
        OverrideCommand = _overrideCommand;
        StatusText = SampleCopy;
    }

    public override string Title => "Placement";

    public Exercise? CurrentQuestion
    {
        get => _currentQuestion;
        private set
        {
            if (!SetProperty(ref _currentQuestion, value))
                return;
            HasCurrentQuestion = value is not null;
            _submitCommand.RaiseCanExecuteChanged();
            _skipCommand.RaiseCanExecuteChanged();
            RefreshPreviousState();
        }
    }

    /// <summary>False on load and whenever the sample is completed.</summary>
    public bool HasCurrentQuestion
    {
        get => _hasCurrentQuestion;
        private set => SetProperty(ref _hasCurrentQuestion, value);
    }

    /// <summary>True only after the final submit or skip.</summary>
    public bool IsComplete
    {
        get => _isComplete;
        private set
        {
            if (SetProperty(ref _isComplete, value))
                RefreshPreviousState();
        }
    }

    /// <summary>Previously recorded answers, shown only after completion.</summary>
    public ObservableCollection<string> AnswerReview { get; } = new();

    public bool CanGoBack => !IsComplete && _answers.Count > 0;

    /// <summary>Notifies both the Previous style trigger and its command state.</summary>
    private void RefreshPreviousState()
    {
        OnPropertyChanged(nameof(CanGoBack));
        _previousCommand.RaiseCanExecuteChanged();
    }

    public ICommand PreviousCommand { get; }

    public int QuestionNumber
    {
        get => _questionNumber;
        private set => SetProperty(ref _questionNumber, value);
    }

    public int QuestionCount
    {
        get => _questionCount;
        private set => SetProperty(ref _questionCount, value);
    }

    public string UserAnswer
    {
        get => _userAnswer;
        set => SetProperty(ref _userAnswer, value);
    }

    public string Feedback
    {
        get => _feedback;
        private set => SetProperty(ref _feedback, value);
    }

    public string ResultText
    {
        get => _resultText;
        private set => SetProperty(ref _resultText, value);
    }

    public string RecommendedLessonId
    {
        get => _recommendedLessonId;
        private set
        {
            if (!SetProperty(ref _recommendedLessonId, value))
                return;
            _startRecommendedCommand.RaiseCanExecuteChanged();
            _overrideCommand.RaiseCanExecuteChanged();
        }
    }

    public ICommand SubmitCommand { get; }
    public ICommand SkipCommand { get; }
    public ICommand StartRecommendedCommand { get; }
    public ICommand OverrideCommand { get; }

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        var generation = ++_generation;
        IsBusy = true;
        StatusText = SampleCopy;
        try
        {
            var questions = await Task.Run(() =>
            {
                var index = CurriculumIndex.Build(_content.Load());
                return SampleIds
                    .Where(sample => index.ExerciseById.TryGetValue(sample.ExerciseId, out var exercise) &&
                                     index.LessonByExercise.TryGetValue(sample.ExerciseId, out var lesson))
                    .Select(sample =>
                    {
                        var exercise = index.ExerciseById[sample.ExerciseId];
                        var lesson = index.LessonByExercise[sample.ExerciseId];
                        return (sample.Level, exercise, lesson.Id, lesson.Title);
                    })
                    .ToList();
            });
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                _questions = questions;
                _answers.Clear();
                AnswerReview.Clear();
                _answeredCount = 0;
                _index = 0;
                QuestionCount = questions.Count;
                Feedback = string.Empty;
                ResultText = string.Empty;
                RecommendedLessonId = string.Empty;
                IsComplete = false;
                IsBusy = false;
                if (questions.Count == 0)
                {
                    StatusText = "The optional sample is not available in this content pack. You can still choose any lesson on the Path page.";
                    CurrentQuestion = null;
                    QuestionNumber = 0;
                    return;
                }
                ShowCurrent();
            });
        }
        catch (Exception ex)
        {
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                IsBusy = false;
                StatusText = $"The optional sample could not load: {ex.Message}";
            });
        }
    }

    public override void OnNavigatedFrom() => _generation++;

    private void ShowCurrent()
    {
        if (_index >= _questions.Count)
        {
            CurrentQuestion = null;
            QuestionNumber = _questions.Count;
            Complete();
            return;
        }
        var item = _questions[_index];
        CurrentQuestion = item.Exercise;
        QuestionNumber = _index + 1;
        UserAnswer = string.Empty;
    }

    private void Submit()
    {
        var question = CurrentQuestion;
        if (question is null)
            return;
        if (string.IsNullOrWhiteSpace(UserAnswer))
        {
            Feedback = "Type or choose an answer first.";
            return;
        }
        var correct = AnswerNormalizer.Matches(UserAnswer, question);
        var answer = new PlacementAnswer(_questions[_index].Level, question, UserAnswer, correct, false);
        _answers.Add(answer);
        RefreshPreviousState();
        AnswerReview.Add(DescribeAnswer(answer));
        _answeredCount++;
        Feedback = correct
            ? $"That matches the sample answer. {question.Explanation}"
            : $"Not quite. {question.Explanation}";
        _index++;
        ShowCurrent();
    }

    private void Skip()
    {
        if (CurrentQuestion is null)
            return;
        // Skipped is unproven, never passed, and never counts as an answered item.
        var answer = new PlacementAnswer(_questions[_index].Level, CurrentQuestion, string.Empty, false, true);
        _answers.Add(answer);
        RefreshPreviousState();
        AnswerReview.Add(DescribeAnswer(answer));
        Feedback = "Skipped. You can still choose any lesson on the Path page.";
        _index++;
        ShowCurrent();
    }

    /// <summary>Restores the previous question and its recorded answer, including skips.</summary>
    private void Previous()
    {
        if (!CanGoBack)
            return;
        var last = _answers[^1];
        _answers.RemoveAt(_answers.Count - 1);
        RefreshPreviousState();
        if (AnswerReview.Count > 0)
            AnswerReview.RemoveAt(AnswerReview.Count - 1);
        if (!last.Skipped)
            _answeredCount = Math.Max(0, _answeredCount - 1); // skips never affected this count
        _index = Math.Max(0, _index - 1);
        CurrentQuestion = last.Exercise;
        QuestionNumber = _index + 1;
        UserAnswer = last.GivenAnswer;
        Feedback = last.Skipped
            ? "Skipped. You can try it now or move on."
            : $"Your previous answer: {last.GivenAnswer}. You can change it before continuing.";
        RefreshPreviousState();
    }

    private static string DescribeAnswer(PlacementAnswer answer)
    {
        var outcome = answer.Skipped ? "Skipped" : answer.Correct ? "Matched" : "Not yet";
        var given = string.IsNullOrWhiteSpace(answer.GivenAnswer) ? "(no answer)" : answer.GivenAnswer;
        return $"{answer.Level} · {answer.Exercise.Prompt} · Your answer: {given} · {outcome}";
    }

    private void Complete()
    {
        IsComplete = true;
        RefreshPreviousState();
        // A skipped item is unproven, so it is treated like an incorrect answer. With no
        // answered item at all, there is no evidence for a suggestion.
        if (_answeredCount == 0)
        {
            RecommendedLessonId = string.Empty;
            ResultText = $"{SampleCopy} No level suggested; choose a level from Path.";
            StatusText = ResultText;
            return;
        }

        var targetLevel = _answers.Any(a => !a.Correct)
            ? _answers.First(a => !a.Correct).Level
            : _questions.Max(q => q.Level); // all answered correctly: highest available level
        var target = _questions.LastOrDefault(q => q.Level == targetLevel);
        RecommendedLessonId = target.LessonId ?? string.Empty;
        ResultText = RecommendedLessonId.Length == 0
            ? $"{SampleCopy} No level suggested; choose a level from Path."
            : $"{SampleCopy} Suggested starting point: {target.LessonTitle}. You can accept it or choose differently.";
        StatusText = ResultText;
    }

    private bool CanStart() => !string.IsNullOrWhiteSpace(RecommendedLessonId);

    private void StartRecommended()
    {
        if (!CanStart())
            return;
        _navigation.Navigate("Lecture", RecommendedLessonId);
    }

    private void Override()
    {
        _navigation.Navigate("Path");
    }
}
