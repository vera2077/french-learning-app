using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace FrenchLearningApp.Services;

/// <summary>
/// Reusable, app-wide mouse-wheel bubbling for nested scroll regions. Installed once at startup;
/// the ScrollViewer nearest the pointer keeps native wheel handling while it can scroll and,
/// once it reaches a vertical boundary, the wheel is redirected to the nearest ancestor
/// ScrollViewer that can still scroll. Popup-hosted scrollers (ComboBox dropdowns) live in a
/// separate visual tree and therefore have no scroll-viewer ancestor here, so their own
/// independent scrolling is left untouched.
/// </summary>
internal static class ScrollWheelBubbling
{
    private static bool _installed;

    internal static void Install()
    {
        if (_installed)
            return;
        _installed = true;
        // A class handler covers every current and future ScrollViewer, including the ones
        // inside control templates, so individual views need no extra markup or code-behind.
        EventManager.RegisterClassHandler(
            typeof(ScrollViewer),
            UIElement.PreviewMouseWheelEvent,
            new MouseWheelEventHandler(OnPreviewMouseWheel));
    }

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer inner || e.Delta == 0 || e.Handled)
            return;
        if (e.OriginalSource is not DependencyObject source)
            return;

        // Preview (tunneling) reaches outer scroll viewers first. Only the innermost one,
        // i.e. the one closest to the pointer target, decides what happens to this notch.
        if (!ReferenceEquals(FindNearestScrollViewer(source), inner))
            return;

        // While this viewer can still move in the wheel direction, native handling is correct.
        if (CanScroll(inner, e.Delta))
            return;

        // At the boundary, continue with the closest parent that can still move.
        var ancestor = FindScrollableAncestor(inner, e.Delta);
        if (ancestor is null)
            return; // No onward target: leave the event alone (bounded/popup lists included).

        var offset = Math.Clamp(ancestor.VerticalOffset - ScrollAmount(e.Delta), 0, ancestor.ScrollableHeight);
        ancestor.ScrollToVerticalOffset(offset);
        e.Handled = true; // Consume the notch so the exhausted viewer does not re-handle it.
    }

    private static ScrollViewer? FindNearestScrollViewer(DependencyObject source)
    {
        DependencyObject? current = source;
        while (current is not null)
        {
            if (current is ScrollViewer viewer)
                return viewer;
            current = GetParent(current);
        }
        return null;
    }

    private static ScrollViewer? FindScrollableAncestor(ScrollViewer inner, int delta)
    {
        var current = GetParent(inner);
        while (current is not null)
        {
            // Dropdowns and tooltips own their wheel independently, even if their popup
            // happens to be connected to the window tree rather than a separate root.
            if (current is Popup || current is ComboBox)
                return null;
            if (current is ScrollViewer viewer && CanScroll(viewer, delta))
                return viewer;
            current = GetParent(current);
        }
        return null;
    }

    private static bool CanScroll(ScrollViewer viewer, int delta)
    {
        if (!viewer.IsEnabled || viewer.Visibility != Visibility.Visible || viewer.ScrollableHeight <= 0.5)
            return false;
        return delta < 0
            ? viewer.VerticalOffset + viewer.ViewportHeight < viewer.ExtentHeight - 0.5
            : viewer.VerticalOffset > 0.5;
    }

    /// <summary>Matches one wheel notch to the familiar three 16-pixel lines per notch.</summary>
    private static double ScrollAmount(int delta)
    {
        var lines = SystemParameters.WheelScrollLines > 0 ? SystemParameters.WheelScrollLines : 3;
        return delta / 120.0 * lines * 16.0;
    }

    private static DependencyObject? GetParent(DependencyObject element)
        => element is Visual || element is Visual3D
            ? VisualTreeHelper.GetParent(element)
            : LogicalTreeHelper.GetParent(element);
}
