using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>Personal vocabulary bookmark list with local audio and removal.</summary>
public sealed class VocabularyViewModel : RouteViewModelBase
{
    private readonly IContentService _content;
    private readonly ILearnerStore _store;
    private readonly IAudioPlaybackService _audio;
    private bool _showEnglish = true;
    private bool _showIpa = true;
    private int _generation;

    public VocabularyViewModel(IContentService content, ILearnerStore store, IAudioPlaybackService audio)
    {
        _content = content;
        _store = store;
        _audio = audio;
        RemoveCommand = new RelayCommand<object>(Remove);
        PlayAudioCommand = new RelayCommand<object>(PlayAudio);
        BrowseLessonsCommand = new RelayCommand(() => AppServices.Current?.Navigation.Navigate("Path"));
        StatusText = "Saved words are kept on this device.";
    }

    public override string Title => "Vocabulary";

    public ObservableCollection<VocabularyCard> Items { get; } = new();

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

    public ICommand RemoveCommand { get; }
    public ICommand PlayAudioCommand { get; }

    /// <summary>Clear next action for the empty state: go back to the lesson path.</summary>
    public ICommand BrowseLessonsCommand { get; }

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        var generation = ++_generation;
        IsBusy = true;
        StatusText = "Loading saved words…";
        try
        {
            var saved = await Task.Run(() =>
            {
                var index = CurriculumIndex.Build(_content.Load());
                var records = _store.GetSavedVocabulary();
                var cards = records
                    .OrderByDescending(r => r.SavedAt)
                    .Where(r => index.VocabularyById.ContainsKey(r.VocabularyId))
                    .Select(r =>
                    {
                        var item = index.VocabularyById[r.VocabularyId];
                        return new VocabularyCard(item.Id, item.French, item.English, item.Gender ?? string.Empty,
                            item.Ipa ?? string.Empty, item.AudioFile, item.ExampleFrench, item.ExampleEnglish);
                    })
                    .ToList();
                return (cards, settings: _store.GetSettings());
            });
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                _audio.SetRate(saved.settings.PlaybackRate);
                ShowEnglish = saved.settings.ShowEnglish;
                ShowIpa = saved.settings.ShowIpa;
                Items.Clear();
                foreach (var card in saved.cards)
                    Items.Add(card);
                IsBusy = false;
                StatusText = Items.Count == 0
                    ? "No saved words yet. Save words from a lecture to see them here."
                    : $"{Items.Count} saved word{(Items.Count == 1 ? string.Empty : "s")}.";
            });
        }
        catch (Exception ex)
        {
            UiDispatcher.Run(() =>
            {
                if (generation != _generation)
                    return;
                IsBusy = false;
                StatusText = $"Saved words could not be loaded: {ex.Message}";
            });
        }
    }

    public override void OnNavigatedFrom() => _generation++;

    private void Remove(object? parameter)
    {
        var vocabularyId = parameter switch
        {
            string text => text,
            VocabularyCard card => card.VocabularyId,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(vocabularyId))
            return;
        var generation = _generation;
        UiDispatcher.FireAndForget(() =>
        {
            _store.RemoveVocabulary(vocabularyId);
            return Task.CompletedTask;
        }, ex =>
        {
            if (generation == _generation)
                StatusText = $"The word could not be removed: {ex.Message}";
        }, () =>
        {
            if (generation != _generation)
                return;
            var card = Items.FirstOrDefault(i => string.Equals(i.VocabularyId, vocabularyId, StringComparison.Ordinal));
            if (card is not null)
                Items.Remove(card);
            StatusText = Items.Count == 0 ? "No saved words yet." : $"{Items.Count} saved words.";
        });
    }

    private void PlayAudio(object? parameter)
    {
        var audioFile = parameter switch
        {
            string text => text,
            VocabularyCard card => card.AudioFile,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(audioFile))
        {
            StatusText = "This word has no audio.";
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
}
