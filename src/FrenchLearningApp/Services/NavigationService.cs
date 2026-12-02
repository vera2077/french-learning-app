using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using FrenchLearningApp.ViewModels;

namespace FrenchLearningApp.Services;

public sealed class RouteNavigationEventArgs : EventArgs
{
    public RouteNavigationEventArgs(string route, object view)
    {
        Route = route;
        View = view;
    }

    public string Route { get; }
    public object View { get; }
}

public interface INavigationService
{
    IReadOnlyList<NavigationItem> Items { get; }
    event EventHandler<RouteNavigationEventArgs>? Navigated;
    void Register(string route, string label, RouteViewModelBase viewModel,
        bool showInNavigation = true);
    void Navigate(string route, object? parameter = null);
}

/// <summary>
/// Resolves stable route strings to view models and route views. The audio service is closed on
/// every route change so playback never follows the learner into another page.
/// </summary>
public sealed class NavigationService : INavigationService
{
    private sealed class Registration
    {
        public required string Route { get; init; }
        public required string Label { get; init; }
        public required RouteViewModelBase ViewModel { get; init; }
    }

    private readonly Dictionary<string, Registration> _registrations = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<NavigationItem> _items = new();
    private readonly IAudioPlaybackService _audio;
    private readonly IAudioRecordingService? _recordings;
    private Registration? _current;

    public NavigationService(IAudioPlaybackService audio, IAudioRecordingService? recordings = null)
    {
        _audio = audio;
        _recordings = recordings;
    }

    public IReadOnlyList<NavigationItem> Items => _items;

    public event EventHandler<RouteNavigationEventArgs>? Navigated;

    public void Register(string route, string label, RouteViewModelBase viewModel,
        bool showInNavigation = true)
    {
        if (string.IsNullOrWhiteSpace(route))
            throw new ArgumentException("A stable route string is required.", nameof(route));
        var registration = new Registration { Route = route, Label = label, ViewModel = viewModel };
        _registrations[route] = registration;
        if (showInNavigation)
            _items.Add(new NavigationItem(label, route));
    }

    public void Navigate(string route, object? parameter = null)
    {
        if (!_registrations.TryGetValue(route, out var next))
            return;

        if (_current is not null && !ReferenceEquals(_current, next))
            _current.ViewModel.OnNavigatedFrom();

        _recordings?.Stop();
        _audio.Close();
        _current = next;
        foreach (var item in _items)
            item.IsCurrent = string.Equals(item.Route, next.Route, StringComparison.OrdinalIgnoreCase);

        object view;
        try
        {
            view = ViewResolver.Resolve(next.Route);
        }
        catch (Exception ex)
        {
            view = ViewResolver.Fallback(next.Route, ex.Message);
        }
        try
        {
            ViewResolver.EnsureInitialized(view);
        }
        catch (Exception ex)
        {
            view = ViewResolver.Fallback(next.Route, ex.Message);
        }
        if (view is FrameworkElement element && element.DataContext is null)
            element.DataContext = next.ViewModel;

        // Route-load prefixes must run on the dispatcher before the VM's Task.Run I/O.
        UiDispatcher.RunLoadAsync(
            () => next.ViewModel.OnNavigatedToAsync(parameter),
            ex => next.ViewModel.StatusText = $"Could not load {next.Label}: {ex.Message}");

        Navigated?.Invoke(this, new RouteNavigationEventArgs(next.Route, view));
    }
}

/// <summary>Convention-based view resolution; designer views are never referenced at compile time.</summary>
internal static class ViewResolver
{
    internal static object Resolve(string route)
    {
        foreach (var key in Keys(route))
        {
            var resource = Application.Current?.TryFindResource(key);
            switch (resource)
            {
                case DataTemplate template:
                    var content = template.LoadContent();
                    if (content is FrameworkElement)
                        return content;
                    break;
                case FrameworkElement element:
                    var type = element.GetType();
                    if (type.GetConstructor(Type.EmptyTypes) is not null)
                        return Activator.CreateInstance(type)!;
                    break;
                case Type resourceType when resourceType.GetConstructor(Type.EmptyTypes) is not null:
                    return Activator.CreateInstance(resourceType)!;
            }
        }

        var viewType = typeof(ViewResolver).Assembly.GetTypes()
            .FirstOrDefault(t => t.IsClass && !t.IsAbstract &&
                t.Namespace is not null && t.Namespace.EndsWith(".Views", StringComparison.Ordinal) &&
                (string.Equals(t.Name, route + "View", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(t.Name, route + "Page", StringComparison.OrdinalIgnoreCase)) &&
                t.GetConstructor(Type.EmptyTypes) is not null);
        return viewType is not null
            ? Activator.CreateInstance(viewType)!
            : Fallback(route, null);
    }

    /// <summary>
    /// Designer views provide XAML without a code-behind constructor, so the generated
    /// InitializeComponent() is never called by Activator.CreateInstance. Initialize any
    /// UserControl that still has no content before it is placed in the shell.
    /// </summary>
    internal static void EnsureInitialized(object view)
    {
        if (view is not UserControl control || control.Content is not null)
            return;
        var initialize = view.GetType().GetMethod(
            "InitializeComponent",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null, Type.EmptyTypes, modifiers: null);
        if (initialize is null)
            return;
        try
        {
            initialize.Invoke(view, null);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            throw ex.InnerException;
        }
    }

    internal static object Fallback(string route, string? detail)
    {
        var text = $"{route} view is not available in this build.";
        if (!string.IsNullOrWhiteSpace(detail))
            text += $" ({detail})";
        return new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }
        };
    }

    private static IEnumerable<string> Keys(string route)
    {
        yield return route + "View";
        yield return route + "Page";
        yield return route + "Template";
        yield return route + "ViewTemplate";
        yield return route;
    }
}
