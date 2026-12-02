namespace FrenchLearningApp.ViewModels;

/// <summary>A left-navigation entry bound by MainWindow.</summary>
public sealed class NavigationItem : ObservableObject
{
    private bool _isCurrent;

    public NavigationItem(string label, string route)
    {
        Label = label;
        Route = route;
    }

    public string Label { get; }
    public string Route { get; }

    public bool IsCurrent
    {
        get => _isCurrent;
        internal set => SetProperty(ref _isCurrent, value);
    }
}
