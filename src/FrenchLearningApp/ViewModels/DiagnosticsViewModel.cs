using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>Hidden Diagnostics route: read-only local evidence and study suggestions.</summary>
public sealed class DiagnosticsViewModel : RouteViewModelBase
{
    private readonly IMasteryEvidenceService _evidenceService;
    private readonly IStudyPlanService _studyPlan;
    private readonly IAudioRecordingService _recordings;
    private readonly INavigationService _navigation;
    private readonly IMasteryCatalog _catalog;

    public DiagnosticsViewModel(IMasteryCatalog catalog, IMasteryEvidenceService evidenceService,
        IStudyPlanService studyPlan, IAudioRecordingService recordings, INavigationService navigation)
    {
        _catalog = catalog;
        _evidenceService = evidenceService;
        _studyPlan = studyPlan;
        _recordings = recordings;
        _navigation = navigation;
        StartCumulativeCommand = new RelayCommand(StartCumulative, () => !string.IsNullOrWhiteSpace(UnitId));
        OpenSuggestionCommand = new RelayCommand<object>(OpenSuggestion, row => row is StudySuggestionRow);
        BackCommand = new RelayCommand(() => _navigation.Navigate("Path"));
        StatusText = "Evidence is based on retained local activity on this device.";
    }

    public override string Title => "Diagnostics";
    public string UnitTitle { get; private set; } = "Local diagnostics";
    public string UnitId { get; private set; } = string.Empty;
    public ObservableCollection<CanDoEvidenceRow> Evidence { get; } = new();
    public ObservableCollection<StudySuggestionRow> Suggestions { get; } = new();
    public ICommand StartCumulativeCommand { get; }
    public ICommand OpenSuggestionCommand { get; }
    public ICommand BackCommand { get; }

    public override Task OnNavigatedToAsync(object? parameter)
    {
        UnitId = parameter switch
        {
            string text => text,
            UnitPathRow row => row.UnitId,
            _ => string.Empty
        };
        Evidence.Clear();
        Suggestions.Clear();
        if (string.IsNullOrWhiteSpace(UnitId))
        {
            StatusText = "Open diagnostics from a unit to see its local evidence.";
            return Task.CompletedTask;
        }
        var unit = _catalog.FindUnit(UnitId);
        UnitTitle = unit?.Title ?? UnitId;
        OnPropertyChanged(nameof(UnitTitle));
        var now = DateTime.UtcNow;
        var recordingEvidence = _recordings.Refresh()
            .Select(r => new RecordingEvidence(r.Id, r.TaskId, r.CreatedAt)).ToList();
        var report = _evidenceService.Evaluate(UnitId, now, recordingEvidence);
        foreach (var descriptor in report.Descriptors)
            Evidence.Add(new CanDoEvidenceRow(descriptor.CanDoId, descriptor.Text,
                descriptor.Mode.ToString(), StatusLabel(descriptor.Status), descriptor.NeedsRefresh,
                $"{descriptor.Counts.FirstAttempt}/{descriptor.Counts.Delayed}/{descriptor.Counts.Cumulative}/{descriptor.Counts.Artefacts}",
                descriptor));
        foreach (var suggestion in _studyPlan.Build(UnitId, now))
            Suggestions.Add(new StudySuggestionRow(suggestion.Id, suggestion.Kind, suggestion.Title,
                suggestion.Reason, suggestion.Route, suggestion));
        StatusText = Evidence.Count == 0
            ? "No can-do descriptors are available for this unit."
            : $"{Evidence.Count} descriptor(s), based on retained local evidence.";
        ((RelayCommand)StartCumulativeCommand).RaiseCanExecuteChanged();
        return Task.CompletedTask;
    }

    private static string StatusLabel(MasteryEvidenceStatus status) => status switch
    {
        MasteryEvidenceStatus.NeedsEvidence => "Needs evidence",
        MasteryEvidenceStatus.Developing => "Developing",
        MasteryEvidenceStatus.SecureInThisApp => "Secure in this app",
        _ => "Needs evidence"
    };

    private void StartCumulative()
    {
        if (string.IsNullOrWhiteSpace(UnitId))
            return;
        var unit = _catalog.FindUnit(UnitId);
        var lessonId = unit?.Lessons.FirstOrDefault()?.Id ?? string.Empty;
        _navigation.Navigate("Practice", new PracticeTarget(lessonId, Array.Empty<string>(), null, false,
            UnitId: UnitId, CheckId: unit?.CumulativeCheck?.Id,
            SessionKind: PracticeSessionKind.Cumulative, ReturnRoute: "Diagnostics"));
    }

    private void OpenSuggestion(object? parameter)
    {
        if (parameter is not StudySuggestionRow row)
            return;
        _navigation.Navigate(row.Route, row.Suggestion.Parameter);
    }
}
