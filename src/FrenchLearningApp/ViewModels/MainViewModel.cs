using System;
using System.Collections.Generic;
using System.Windows.Input;
using FrenchLearningApp.Services;

namespace FrenchLearningApp.ViewModels;

/// <summary>Shell view model: left navigation plus the active route view.</summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private object? _currentView;
    private string _statusText = "Choose a lesson and learn at your own pace.";
    private bool _isBusy;

    public MainViewModel(INavigationService navigation, string? startupNotice = null)
    {
        _navigation = navigation;
        StartupNotice = startupNotice ?? string.Empty;
        _navigation.Navigated += (_, args) =>
        {
            CurrentView = args.View;
            // After a route changes, hand keyboard focus to the content region.
            RequestContentFocus();
        };
        SkipToContentCommand = new RelayCommand(RequestContentFocus);
        NavigateCommand = new RelayCommand<object>(parameter =>
        {
            var route = parameter switch
            {
                string text => text,
                NavigationItem item => item.Route,
                _ => null
            };
            if (!string.IsNullOrWhiteSpace(route))
                _navigation.Navigate(route!);
        });
    }

    public string Title => "French Learning";

    public string StartupNotice
    {
        get => _startupNotice;
        private set => SetProperty(ref _startupNotice, value);
    }
    private string _startupNotice = string.Empty;

    public IReadOnlyList<NavigationItem> NavigationItems => _navigation.Items;

    public ICommand NavigateCommand { get; }

    /// <summary>Moves keyboard focus from navigation into the active route content.</summary>
    public ICommand SkipToContentCommand { get; }

    /// <summary>Raised after navigation or SkipToContent; the shell performs the actual focus.</summary>
    public event EventHandler? FocusContentRequested;

    internal void RequestContentFocus() => FocusContentRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Fallback used only when the XAML content-region banner is unavailable: keep the recovery
    /// notice in the single polite live status region instead of overlaying navigation.
    /// </summary>
    internal void ShowStartupNoticeInStatus()
    {
        if (!string.IsNullOrWhiteSpace(StartupNotice))
            StatusText = StartupNotice;
    }

    public object? CurrentView
    {
        get => _currentView;
        private set => SetProperty(ref _currentView, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public void Navigate(string route, object? parameter = null) => _navigation.Navigate(route, parameter);

    public void Start() => Navigate("Path");
}
