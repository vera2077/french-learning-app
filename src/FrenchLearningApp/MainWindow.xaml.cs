using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Threading;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Services;
using FrenchLearningApp.Services.Diagnostics;
using FrenchLearningApp.ViewModels;

namespace FrenchLearningApp;

/// <summary>Navigation shell, keyboard shortcuts, startup layout, and close-time persistence.</summary>
public partial class MainWindow : Window
{
    private AppSettings _layout = new();
    private bool _suppressNextLayoutSave;

    public MainWindow()
    {
        InitializeComponent();
        // App.ApplyTheme runs before this window has a native handle at startup; reapply the
        // remembered theme as soon as the handle exists so dark mode reaches the caption too.
        SourceInitialized += (_, _) => WindowTitleBar.ApplyCurrent();
        Closing += MainWindow_Closing;
        DataContextChanged += (_, args) =>
        {
            if (args.OldValue is MainViewModel previous)
                previous.FocusContentRequested -= OnFocusContentRequested;
            if (args.NewValue is MainViewModel main)
            {
                main.FocusContentRequested += OnFocusContentRequested;
                ApplyStartupNotice();
            }
        };
    }

    /// <summary>
    /// Recovery notices belong to the named content-region banner supplied by the XAML lane.
    /// No overlay is added over navigation; if that banner is unavailable the notice falls back
    /// to the single polite live status region.
    /// </summary>
    private void ApplyStartupNotice()
    {
        if (DataContext is not MainViewModel main || string.IsNullOrWhiteSpace(main.StartupNotice))
            return;
        if (FindName("StartupNoticeText") is TextBlock named)
        {
            named.Text = main.StartupNotice;
            named.Visibility = Visibility.Visible;
            return;
        }
        // The XAML lane's named banner binds StartupNotice directly; do not clobber status then.
        if (FindName("StartupNoticeBanner") is not null)
            return;
        main.ShowStartupNoticeInStatus();
    }

    private void OnFocusContentRequested(object? sender, EventArgs e) => FocusContentRegion();

    /// <summary>Moves keyboard focus into the active route after the visual tree updates.</summary>
    private void FocusContentRegion()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            // Prefer a UIA-identifiable control inside the route; a nameless element can
            // take keyboard focus while assistive tech still reports the window.
            if (FindName("MainContent") is ContentControl region)
            {
                var first = FirstFocusable(region);
                if (first is not null && first.Focus())
                    return;
            }

            // Only fall back to the named border when it actually takes focus.
            if (FindName("RouteFocusTarget") is UIElement target &&
                target.IsVisible && target.IsEnabled)
            {
                if (!target.Focusable)
                    target.Focusable = true;
                if (target.Focus())
                    return;
            }

            // Last-resort best effort: nothing here claims success if focus cannot move.
            if (FindName("MainContent") is ContentControl fallback)
            {
                fallback.Focusable = true;
                fallback.Focus();
            }
        }), DispatcherPriority.Input);
    }

    private static UIElement? FirstFocusable(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            // A nameless ContentControl can take keyboard focus but has no UIA identity,
            // so assistive tech still sees the window. Prefer named (UIA-visible) controls.
            if (child is UIElement element && element.Focusable && element.IsVisible && element.IsEnabled &&
                (!string.IsNullOrWhiteSpace(element.GetValue(NameProperty) as string) ||
                 !string.IsNullOrWhiteSpace(AutomationProperties.GetName(element))))
                return element;
            var nested = FirstFocusable(child);
            if (nested is not null)
                return nested;
        }
        return null;
    }

    /// <summary>Applies saved finite, clamped dimensions once before the window is shown.</summary>
    internal void ApplySavedLayout(AppSettings settings)
    {
        _layout = settings;
        var area = SystemParameters.WorkArea;
        var minWidth = double.IsFinite(MinWidth) && MinWidth > 0 ? MinWidth : 900;
        var minHeight = double.IsFinite(MinHeight) && MinHeight > 0 ? MinHeight : 650;
        var width = FiniteOr(settings.WindowWidth, 1100);
        var height = FiniteOr(settings.WindowHeight, 760);
        Width = Math.Min(Math.Max(width, minWidth), Math.Max(minWidth, area.Width));
        Height = Math.Min(Math.Max(height, minHeight), Math.Max(minHeight, area.Height));
        Left = area.Left + Math.Max(0, (area.Width - Width) / 2);
        Top = area.Top + Math.Max(0, (area.Height - Height) / 2);
        _layout = settings with { WindowWidth = Width, WindowHeight = Height };
    }

    /// <summary>A successful restore/reset reapplies live layout; suppress the stale close save.</summary>
    internal void ReapplySavedLayout(AppSettings settings)
    {
        ApplySavedLayout(settings);
        _suppressNextLayoutSave = true;
    }

    private static double FiniteOr(double value, double fallback)
        => double.IsFinite(value) && value > 0 ? value : fallback;

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        var bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0 || !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height))
            return;
        if (_suppressNextLayoutSave)
        {
            _suppressNextLayoutSave = false;
            if (NearlyEqual(bounds.Width, _layout.WindowWidth) && NearlyEqual(bounds.Height, _layout.WindowHeight))
                return;
        }
        var store = AppServices.Current?.Store;
        if (store is null)
            return;
        try
        {
            var settings = store.GetSettings() with { WindowWidth = bounds.Width, WindowHeight = bounds.Height };
            _layout = settings;
            Task.Run(() => store.SaveSettings(settings)).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            DiagnosticOutput.WriteLine($"Window layout save failed: {ex.Message}");
        }
    }

    private static bool NearlyEqual(double left, double right) => Math.Abs(left - right) <= 0.5;

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            foreach (var owned in Application.Current.Windows.OfType<Window>()
                         .Where(w => !ReferenceEquals(w, this) && w.Owner == this).ToList())
                owned.Close();
            return;
        }
        // Global Enter must not hijack a native button activation; only text entry in
        // Search/Practice submits or advances.
        if (e.Key != Key.Enter || e.OriginalSource is not TextBoxBase ||
            DataContext is not MainViewModel main)
            return;

        // CurrentView is the route view UserControl; the route VM is its DataContext.
        var route = (main.CurrentView as FrameworkElement)?.DataContext;
        switch (route)
        {
            case SearchViewModel search when search.SearchCommand.CanExecute(null):
                search.SearchCommand.Execute(null);
                e.Handled = true;
                break;
            case PracticeViewModel practice when !practice.IsSubmitted && practice.SubmitCommand.CanExecute(null):
                practice.SubmitCommand.Execute(null);
                e.Handled = true;
                break;
            case PracticeViewModel practice when practice.IsSubmitted && practice.NextCommand.CanExecute(null):
                practice.NextCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }
}
