using System.Threading.Tasks;
using System.Windows.Input;

namespace FrenchLearningApp.ViewModels;

/// <summary>Common surface required of every route view model by docs/UI_CONTRACT.md.</summary>
public abstract class RouteViewModelBase : ObservableObject
{
    private string _statusText = string.Empty;
    private bool _isBusy;

    public abstract string Title { get; }

    public string StatusText
    {
        get => _statusText;
        internal set => SetProperty(ref _statusText, value ?? string.Empty);
    }

    public bool IsBusy
    {
        get => _isBusy;
        internal set
        {
            if (SetProperty(ref _isBusy, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    public virtual Task OnNavigatedToAsync(object? parameter) => Task.CompletedTask;

    public virtual void OnNavigatedFrom() { }
}
