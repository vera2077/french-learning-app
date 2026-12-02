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

/// <summary>Local lesson search plus phrase lookup over vocabulary, grammar, lecture, and exercises.</summary>
public sealed class SearchViewModel : RouteViewModelBase
{
    private const int MaxPhraseMatches = 80;

    private readonly IContentService _content;
    private readonly ILearnerStore _store;
    private readonly INavigationService _navigation;
    private readonly IAudioPlaybackService _audio;
    private readonly RelayCommand _searchCommand;
    private readonly RelayCommand _savePhraseCommand;
    private readonly RelayCommand _openPhraseCommand;
    private readonly RelayCommand _playPhraseCommand;
    private readonly RelayCommand _clearCommand;
    private Curriculum? _cachedCurriculum;
    private string _searchText = string.Empty;
    private PhraseLookupResult? _selectedPhrase;
    private int _generation;
    private bool _isActive;
    private bool _hasSearched;

    public SearchViewModel(
        IContentService content,
        ILearnerStore store,
        INavigationService navigation,
        IAudioPlaybackService audio)
    {
        _content = content;
        _store = store;
        _navigation = navigation;
        _audio = audio;
        _audio.StateChanged += OnAudioStateChanged;
        _audio.MediaFailed += OnAudioMediaFailed;
        _searchCommand = new RelayCommand(Search, () => !string.IsNullOrWhiteSpace(SearchText));
        _savePhraseCommand = new RelayCommand(SavePhrase, CanSavePhrase);
        _openPhraseCommand = new RelayCommand(OpenPhrase, CanOpenPhrase);
        _playPhraseCommand = new RelayCommand(PlayPhrase, CanPlayPhrase);
        _clearCommand = new RelayCommand(Clear,
            () => !string.IsNullOrWhiteSpace(SearchText) || HasSearched || RecentSearches.Count > 0);
        SearchCommand = _searchCommand;
        SavePhraseCommand = _savePhraseCommand;
        OpenPhraseCommand = _openPhraseCommand;
        PlayPhraseCommand = _playPhraseCommand;
        OpenLessonCommand = new RelayCommand<object>(OpenLesson);
        RunExampleCommand = new RelayCommand<string>(RunSuggested);
        RunRecentCommand = new RelayCommand<string>(RunSuggested);
        ClearCommand = _clearCommand;
        StatusText = "Search runs locally over the bundled lessons.";
    }

    public override string Title => "Search";

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                _searchCommand.RaiseCanExecuteChanged();
                _clearCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Fixed, offline search suggestions.</summary>
    public IReadOnlyList<string> SearchExamples { get; } =
        new[] { "bonjour", "passé composé", "se reposer" };

    /// <summary>Session-only recent queries, newest first, at most five.</summary>
    public ObservableCollection<string> RecentSearches { get; } = new();

    public bool HasSearched
    {
        get => _hasSearched;
        private set => SetProperty(ref _hasSearched, value);
    }

    public bool HasResults => Results.Count > 0 || PhraseMatches.Count > 0;

    public string ResultCountText => !HasSearched
        ? string.Empty
        : HasResults
            ? $"{Results.Count} lesson match{(Results.Count == 1 ? string.Empty : "es")}, " +
              $"{PhraseMatches.Count} phrase match{(PhraseMatches.Count == 1 ? string.Empty : "es")}"
            : "No matches in the bundled lessons.";

    public ObservableCollection<SearchResult> Results { get; } = new();

    public ObservableCollection<PhraseLookupResult> PhraseMatches { get; } = new();

    public PhraseLookupResult? SelectedPhrase
    {
        get => _selectedPhrase;
        set
        {
            if (!SetProperty(ref _selectedPhrase, value))
                return;
            _savePhraseCommand.RaiseCanExecuteChanged();
            _openPhraseCommand.RaiseCanExecuteChanged();
            _playPhraseCommand.RaiseCanExecuteChanged();
        }
    }

    public ICommand SearchCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand RunExampleCommand { get; }
    public ICommand RunRecentCommand { get; }
    public ICommand OpenLessonCommand { get; }
    public ICommand SavePhraseCommand { get; }
    public ICommand OpenPhraseCommand { get; }
    public ICommand PlayPhraseCommand { get; }

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        var generation = ++_generation;
        _isActive = true;
        IsBusy = true;
        try
        {
            var curriculum = await Task.Run(() => _content.Load());
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                _cachedCurriculum = curriculum;
                IsBusy = false;
                StatusText = "Search runs locally over the bundled lessons.";
                if (!string.IsNullOrWhiteSpace(SearchText))
                    Search();
            });
        }
        catch (Exception ex)
        {
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                IsBusy = false;
                StatusText = $"Search could not load content: {ex.Message}";
            });
        }
    }

    public override void OnNavigatedFrom()
    {
        _generation++;
        _isActive = false;
    }

    private void OnAudioStateChanged(object? sender, EventArgs e)
    {
        if (!_isActive)
            return;
        UiDispatcher.RunAsync(() =>
        {
            if (_isActive && !string.IsNullOrWhiteSpace(_audio.StatusText))
                StatusText = _audio.StatusText;
        });
    }

    private void OnAudioMediaFailed(object? sender, string message)
    {
        if (!_isActive)
            return;
        UiDispatcher.RunAsync(() =>
        {
            if (_isActive)
                StatusText = message;
        });
    }

    private void Search()
    {
        var raw = SearchText.Trim();
        if (raw.Length > 0)
        {
            var duplicate = RecentSearches.FirstOrDefault(s =>
                string.Equals(s, raw, StringComparison.OrdinalIgnoreCase));
            if (duplicate is not null)
                RecentSearches.Remove(duplicate);
            RecentSearches.Insert(0, raw);
            while (RecentSearches.Count > 5)
                RecentSearches.RemoveAt(RecentSearches.Count - 1);
        }
        _clearCommand.RaiseCanExecuteChanged();

        var query = AnswerNormalizer.Normalize(SearchText);
        HasSearched = true;
        if (query.Length == 0 || _cachedCurriculum is null)
        {
            Results.Clear();
            PhraseMatches.Clear();
            SelectedPhrase = null;
            StatusText = "Type a word or phrase to search.";
            OnPropertyChanged(nameof(HasResults));
            OnPropertyChanged(nameof(ResultCountText));
            return;
        }

        var curriculum = _cachedCurriculum;
        var matches = Find(curriculum, query);
        var phrases = FindPhrases(curriculum, query);
        Results.Clear();
        foreach (var match in matches)
            Results.Add(match);
        PhraseMatches.Clear();
        foreach (var phrase in phrases)
            PhraseMatches.Add(phrase);
        SelectedPhrase = null;
        StatusText = matches.Count == 0 && phrases.Count == 0
            ? "No matches in the bundled lessons."
            : $"{matches.Count} lesson match{(matches.Count == 1 ? string.Empty : "es")}, {phrases.Count} phrase match{(phrases.Count == 1 ? string.Empty : "es")}.";
        OnPropertyChanged(nameof(HasResults));
        OnPropertyChanged(nameof(ResultCountText));
    }

    private void Clear()
    {
        SearchText = string.Empty;
        Results.Clear();
        PhraseMatches.Clear();
        SelectedPhrase = null;
        HasSearched = false;
        StatusText = "Search runs locally over the bundled lessons.";
        OnPropertyChanged(nameof(HasResults));
        OnPropertyChanged(nameof(ResultCountText));
        _clearCommand.RaiseCanExecuteChanged();
    }

    /// <summary>Runs an example or recent query; recording of recents happens in Search().</summary>
    private void RunSuggested(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return;
        SearchText = query;
        Search();
    }

    private static List<SearchResult> Find(Curriculum curriculum, string query)
    {
        var results = new List<SearchResult>();
        foreach (var level in curriculum.Levels)
        foreach (var unit in level.Units)
        foreach (var lesson in unit.Lessons)
        {
            var snippets = new List<string>();
            AddMatch(snippets, "Title", lesson.Title, query);
            AddMatch(snippets, "Topic", lesson.Topic, query);
            AddMatch(snippets, "Summary", lesson.Summary, query);
            AddMatch(snippets, "Unit", unit.Title, query);
            foreach (var canDo in unit.CanDo)
                AddMatch(snippets, "Can do", canDo, query);
            foreach (var grammar in lesson.Grammar)
            {
                AddMatch(snippets, "Grammar", grammar.Title, query);
                AddMatch(snippets, "Grammar", grammar.Explanation, query);
                foreach (var example in grammar.Examples)
                    AddMatch(snippets, "Example", example, query);
            }
            foreach (var vocabulary in lesson.Vocabulary)
            {
                AddMatch(snippets, "Vocabulary", $"{vocabulary.French} — {vocabulary.English}", query);
                AddMatch(snippets, "Example", $"{vocabulary.ExampleFrench} — {vocabulary.ExampleEnglish}", query);
            }
            foreach (var block in lesson.Lecture)
            {
                AddMatch(snippets, "Lecture", block.English, query);
                AddMatch(snippets, "French", block.French, query);
                AddMatch(snippets, "IPA", block.Ipa, query);
            }
            foreach (var exercise in lesson.Exercises)
            {
                AddMatch(snippets, "Exercise", exercise.Prompt, query);
                AddMatch(snippets, "Answer", exercise.Answer, query);
            }
            if (snippets.Count > 0)
                results.Add(new SearchResult(lesson.Id, lesson.Title, unit.Title, level.Code, string.Join(" · ", snippets)));
        }
        return results;
    }

    private static void AddMatch(List<string> snippets, string label, string? text, string query)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;
        var normalized = AnswerNormalizer.Normalize(text);
        if (!normalized.Contains(query, StringComparison.Ordinal))
            return;
        var snippet = text.Length > 180 ? text.Substring(0, 180) + "…" : text;
        var candidate = $"{label}: {snippet}";
        if (!snippets.Contains(candidate, StringComparer.Ordinal))
            snippets.Add(candidate);
    }

    private static List<PhraseLookupResult> FindPhrases(Curriculum curriculum, string query)
    {
        var results = new List<PhraseLookupResult>();
        void Add(PhraseLookupResult candidate)
        {
            if (results.Count < MaxPhraseMatches &&
                !results.Any(r => r.Kind == candidate.Kind && string.Equals(r.Key, candidate.Key, StringComparison.Ordinal)))
                results.Add(candidate);
        }
        bool Matches(params string?[] fields)
            => fields.Any(f => !string.IsNullOrWhiteSpace(f) &&
                               AnswerNormalizer.Normalize(f).Contains(query, StringComparison.Ordinal));

        foreach (var level in curriculum.Levels)
        foreach (var unit in level.Units)
        foreach (var lesson in unit.Lessons)
        {
            foreach (var vocabulary in lesson.Vocabulary)
            {
                if (!Matches(vocabulary.French, vocabulary.English, vocabulary.Ipa,
                        vocabulary.ExampleFrench, vocabulary.ExampleEnglish))
                    continue;
                Add(new PhraseLookupResult(vocabulary.Id, PhraseLookupKind.Vocabulary, lesson.Id, null,
                    lesson.Title, vocabulary.French, vocabulary.English, vocabulary.Ipa ?? string.Empty,
                    vocabulary.AudioFile, $"Vocabulary: {vocabulary.French}",
                    $"{vocabulary.ExampleFrench} — {vocabulary.ExampleEnglish}"));
            }
            foreach (var grammar in lesson.Grammar)
            {
                if (!Matches(grammar.Title, grammar.Explanation) &&
                    !grammar.Examples.Any(e => Matches(e)))
                    continue;
                Add(new PhraseLookupResult(grammar.Id, PhraseLookupKind.Grammar, lesson.Id, null,
                    lesson.Title, grammar.Examples.FirstOrDefault() ?? string.Empty, grammar.Explanation,
                    string.Empty, string.Empty, $"Grammar: {grammar.Title}",
                    string.Join(" · ", grammar.Examples)));
            }
            foreach (var block in lesson.Lecture)
            {
                if (!Matches(block.French, block.English, block.Ipa))
                    continue;
                Add(new PhraseLookupResult(block.Id, PhraseLookupKind.Lecture, lesson.Id, block.Id,
                    lesson.Title, block.French ?? string.Empty, block.English, block.Ipa ?? string.Empty,
                    block.AudioFile, $"Lecture: {block.Kind}", block.English));
            }
            foreach (var exercise in lesson.Exercises)
            {
                if (!Matches(exercise.Prompt, exercise.French, exercise.Answer, exercise.Explanation))
                    continue;
                Add(new PhraseLookupResult(exercise.Id, PhraseLookupKind.Exercise, lesson.Id, null,
                    lesson.Title, exercise.French ?? string.Empty, exercise.Answer, string.Empty,
                    exercise.AudioFile ?? string.Empty, $"Exercise: {exercise.Type}", exercise.Explanation));
            }
        }
        return results;
    }

    private bool CanSavePhrase()
        => SelectedPhrase is { } phrase &&
           (phrase.Kind == PhraseLookupKind.Vocabulary || phrase.Kind == PhraseLookupKind.Lecture) &&
           !string.IsNullOrWhiteSpace(phrase.Key) && !string.IsNullOrWhiteSpace(phrase.LessonId) &&
           (phrase.Kind == PhraseLookupKind.Vocabulary || !string.IsNullOrWhiteSpace(phrase.BlockId));

    private bool CanOpenPhrase()
        => !string.IsNullOrWhiteSpace(SelectedPhrase?.LessonId);

    private bool CanPlayPhrase()
        => !string.IsNullOrWhiteSpace(SelectedPhrase?.AudioFile);

    private void SavePhrase()
    {
        var phrase = SelectedPhrase;
        if (phrase is null || !CanSavePhrase())
            return;
        if (phrase.Kind == PhraseLookupKind.Vocabulary)
        {
            var vocabularyId = phrase.Key;
            UiDispatcher.FireAndForget(() =>
            {
                _store.SaveVocabulary(vocabularyId);
                return Task.CompletedTask;
            }, ex => StatusText = $"The word could not be saved: {ex.Message}",
                () => StatusText = $"Saved '{phrase.French}' to your vocabulary.");
            return;
        }
        var record = new BookmarkRecord(Guid.NewGuid().ToString("N"), phrase.LessonId!, phrase.BlockId!, DateTime.UtcNow);
        UiDispatcher.FireAndForget(() =>
        {
            _store.SaveBookmark(record);
            return Task.CompletedTask;
        }, ex => StatusText = $"The lecture point could not be saved: {ex.Message}",
            () => StatusText = $"Saved '{phrase.French}' as a lecture bookmark.");
    }

    private void OpenPhrase()
    {
        var phrase = SelectedPhrase;
        if (phrase is null || !CanOpenPhrase())
            return;
        _navigation.Navigate("Lecture", new LectureTarget(phrase.LessonId!, phrase.BlockId));
    }

    private void PlayPhrase()
    {
        var phrase = SelectedPhrase;
        if (phrase is null || !CanPlayPhrase())
            return;
        if (_audio.Open(phrase.AudioFile))
        {
            _audio.Play();
            StatusText = _audio.StatusText;
        }
        else
        {
            StatusText = _audio.StatusText;
        }
    }

    private void OpenLesson(object? parameter)
    {
        var lessonId = parameter switch
        {
            string text => text,
            SearchResult result => result.LessonId,
            _ => null
        };
        if (!string.IsNullOrWhiteSpace(lessonId))
            _navigation.Navigate("Lecture", lessonId);
        else
            StatusText = "Select a search result first.";
    }
}
