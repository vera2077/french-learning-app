using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>Hidden Library route: offline input items and their comprehension checks.</summary>
public sealed class LibraryViewModel : RouteViewModelBase
{
    private readonly IMasteryCatalog _catalog;
    private readonly INavigationService _navigation;
    private readonly IAudioPlaybackService _audio;
    private InputLibraryRow? _selectedItem;

    public LibraryViewModel(IMasteryCatalog catalog, INavigationService navigation, IAudioPlaybackService audio)
    {
        _catalog = catalog;
        _navigation = navigation;
        _audio = audio;
        StartChecksCommand = new RelayCommand(StartChecks, () => SelectedItem is not null);
        BackCommand = new RelayCommand(() => _navigation.Navigate("Path"));
        StatusText = "Offline input library. Evidence shown here stays on this device.";
    }

    public override string Title => "Library";
    public string UnitTitle { get; private set; } = string.Empty;
    public ObservableCollection<InputLibraryRow> Items { get; } = new();
    public ICommand StartChecksCommand { get; }
    public ICommand BackCommand { get; }

    public InputLibraryRow? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (!SetProperty(ref _selectedItem, value))
                return;
            OnPropertyChanged(nameof(CurrentItem));
            ((RelayCommand)StartChecksCommand).RaiseCanExecuteChanged();
        }
    }

    public InputLibraryItem? CurrentItem => SelectedItem?.Item;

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
        UnitTitle = unit?.Title ?? "Input library";
        OnPropertyChanged(nameof(UnitTitle));
        if (unit?.InputLibrary is not null)
            foreach (var item in unit.InputLibrary)
                Items.Add(new InputLibraryRow(item.Id, item.Title, ModeLabel(item.Mode),
                    item.DifficultyBand, item.Checks?.Count ?? 0, item.CanDoIds?.Count ?? 0, item));
        SelectedItem = Items.FirstOrDefault();
        StatusText = Items.Count == 0
            ? "No input items are available for this unit."
            : $"{Items.Count} input item{(Items.Count == 1 ? string.Empty : "s")} available.";
        return Task.CompletedTask;
    }

    private static string ModeLabel(FrenchLearningApp.Core.Models.InputMode mode) => mode switch
    {
        FrenchLearningApp.Core.Models.InputMode.Reading => "Reading",
        FrenchLearningApp.Core.Models.InputMode.Listening => "Listening",
        FrenchLearningApp.Core.Models.InputMode.ListeningAndReading => "Listening and reading",
        _ => "Input"
    };

    private void StartChecks()
    {
        var row = SelectedItem;
        if (row is null || row.Item.Checks is null || row.Item.Checks.Count == 0)
            return;
        _audio.Close();
        var ids = row.Item.Checks.Select(check => check.Id).ToList();
        _navigation.Navigate("Practice", new PracticeTarget(
            row.Item.LessonId, ids, null, false, UnitId: UnitIdFor(row.Item.Id),
            SessionKind: PracticeSessionKind.Input, ReturnRoute: "Library"));
    }

    private string? UnitIdFor(string itemId)
    {
        var unit = _catalog.Curriculum.Levels.SelectMany(level => level.Units)
            .FirstOrDefault(u => u.InputLibrary?.Any(i => i.Id == itemId) == true);
        return unit?.Id;
    }
}
