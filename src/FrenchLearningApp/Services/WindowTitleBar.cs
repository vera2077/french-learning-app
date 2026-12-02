using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace FrenchLearningApp.Services;

/// <summary>
/// Applies native Windows caption colors to the main window for the selected app theme.
/// Windows 11 uses explicit black caption / light text attributes; older builds fall back to
/// immersive dark mode. Light and System themes restore the normal system caption colors.
/// Standard window chrome and buttons are untouched.
/// </summary>
internal static class WindowTitleBar
{
    private const int DwmwaUseImmersiveDarkModeLegacy = 19;
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;
    private const int DwmwaColorDefault = unchecked((int)0xFFFFFFFF);
    private const int BlackCaption = 0x00000000;
    private const int LightCaptionText = 0x00F3F3F3;

    private static string? _theme;

    /// <summary>Remembers the requested theme and applies it if the window handle already exists.</summary>
    internal static void Apply(string? theme)
    {
        _theme = theme;
        ApplyCurrent();
    }

    /// <summary>Reapplies the remembered theme once the window's native handle is available.</summary>
    internal static void ApplyCurrent()
    {
        var window = Application.Current?.MainWindow;
        if (window is null)
            return;
        var handle = new WindowInteropHelper(window).Handle;
        if (handle != IntPtr.Zero)
            ApplyToHandle(handle, IsDark(_theme));
    }

    private static bool ApplyToHandle(IntPtr handle, bool dark)
    {
        if (handle == IntPtr.Zero)
            return false;
        try
        {
            if (dark)
            {
                var caption = BlackCaption;
                var text = LightCaptionText;
                if (SetAttribute(handle, DwmwaCaptionColor, ref caption) &&
                    SetAttribute(handle, DwmwaTextColor, ref text))
                    return true;

                // Pre-attribute builds: clear any partial override, then use the immersive flag.
                var reset = DwmwaColorDefault;
                SetAttribute(handle, DwmwaCaptionColor, ref reset);
                SetAttribute(handle, DwmwaTextColor, ref reset);
                var on = 1;
                return SetAttribute(handle, DwmwaUseImmersiveDarkMode, ref on) ||
                       SetAttribute(handle, DwmwaUseImmersiveDarkModeLegacy, ref on);
            }

            // Light/System: let Windows own the caption colors again.
            var systemDefault = DwmwaColorDefault;
            SetAttribute(handle, DwmwaCaptionColor, ref systemDefault);
            SetAttribute(handle, DwmwaTextColor, ref systemDefault);
            var off = 0;
            return SetAttribute(handle, DwmwaUseImmersiveDarkMode, ref off) ||
                   SetAttribute(handle, DwmwaUseImmersiveDarkModeLegacy, ref off);
        }
        catch (Exception)
        {
            // dwmapi is Windows-only; a missing entry point on an older build must not break the UI.
            return false;
        }
    }

    private static bool SetAttribute(IntPtr handle, int attribute, ref int value)
        => DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int)) == 0;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private static bool IsDark(string? theme) => string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase);
}
