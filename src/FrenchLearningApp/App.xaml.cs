using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Resources;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using FrenchLearningApp.Core.Models;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.Services;
using FrenchLearningApp.Services.Diagnostics;

namespace FrenchLearningApp;

/// <summary>Composition root entry point plus durable command-line diagnostics.</summary>
public partial class App : Application
{
    private AppServices? _services;
    private static bool _dispatcherErrorShown;

    private static readonly (string Key, double Fallback)[] TextScaleBaseSizes =
    {
        ("DisplayFontSize", 32.0), ("TitleFontSize", 22.0), ("SectionFontSize", 16.0),
        ("BodyFontSize", 14.0), ("ReadingFontSize", 20.0), ("StatValueFontSize", 28.0),
        ("CaptionFontSize", 12.0), ("MicroFontSize", 11.0)
    };

    public App()
    {
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        DispatcherUnhandledException += (_, args) =>
        {
            DiagnosticOutput.WriteLine($"UNHANDLED dispatcher: {args.Exception}");
            if (!_dispatcherErrorShown)
            {
                _dispatcherErrorShown = true;
                MessageBox.Show($"A UI update failed: {args.Exception.Message}", "French Learning",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            DiagnosticOutput.WriteLine($"UNHANDLED domain: {args.ExceptionObject}");
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (HandleDiagnostics(e.Args))
            return;

        MergeDesignerDictionaries();
        ScrollWheelBubbling.Install();

        try
        {
            // Invalid overrides and recovery failures share the existing startup failure boundary.
            var recovery = DatabaseRecovery.EnsureHealthy(LearnerDataPaths.ResolveDatabasePath());
            _services = AppServices.Create(recovery.Notice);
        }
        catch (Exception ex)
        {
            // Content/composition failures are reported clearly instead of an opaque crash.
            // Diagnostics have already short-circuited above, so --smoke stays usable.
            DiagnosticOutput.WriteLine($"FAIL startup: services could not be created: {ex}");
            MessageBox.Show($"The app could not start safely: {ex.Message}",
                "French Learning", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(3);
            return;
        }
        var startupSettings = LoadStartupSettings(_services);
        _services.Audio.Volume = startupSettings.PlaybackVolume;
        ApplyTheme(startupSettings.Theme);
        ApplyTextScale(startupSettings.TextScale);
        ApplyReduceMotion(startupSettings.ReduceMotion);
        var window = new MainWindow { DataContext = _services.Main };
        window.ApplySavedLayout(startupSettings);
        MainWindow = window;
        _services.Start();
        if (_services.Main.CurrentView is null)
        {
            DiagnosticOutput.WriteLine("FAIL startup: navigation produced no current view.");
            MessageBox.Show("The app could not load the Path page. See the diagnostic log for details.",
                "French Learning", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(2);
            return;
        }
        window.Show();
    }

    /// <summary>Reads settings once off the dispatcher while pumping WPF messages before Show.</summary>
    private static AppSettings LoadStartupSettings(AppServices services)
    {
        try
        {
            var task = Task.Run(() => services.Store.GetSettings());
            var frame = new DispatcherFrame();
            task.ContinueWith(_ => frame.Continue = false, CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.FromCurrentSynchronizationContext());
            Dispatcher.PushFrame(frame);
            return task.GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            DiagnosticOutput.WriteLine($"Startup settings could not be read: {ex.Message}");
            return new AppSettings();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        _services = null;
        base.OnExit(e);
    }

    /// <summary>
    /// Applies the optional dark token override after the light design tokens, then syncs the
    /// native title-bar colors (black/light in dark mode, system colors otherwise).
    /// </summary>
    internal static void ApplyTheme(string? theme)
    {
        var application = Current;
        if (application is null)
            return;
        foreach (var dictionary in application.Resources.MergedDictionaries
                     .Where(d => d.Source is not null &&
                                 d.Source.OriginalString.EndsWith("DarkTokens.xaml", StringComparison.OrdinalIgnoreCase))
                     .ToList())
            application.Resources.MergedDictionaries.Remove(dictionary);

        if (string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase))
        {
            var source = new Uri("Themes/DarkTokens.xaml", UriKind.Relative);
            if (Application.GetResourceStream(source) is not null)
                application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = source });
        }

        // Native caption colors follow the same theme on startup and on every live change.
        WindowTitleBar.Apply(theme);
    }

    /// <summary>
    /// Swaps a runtime font-size dictionary for both reduced and enlarged text. The static
    /// Themes/TextScale.xaml contains only base sizes and is intentionally not loaded here.
    /// </summary>
    internal static void ApplyTextScale(double scale)
    {
        var application = Current;
        if (application is null)
            return;
        foreach (var dictionary in application.Resources.MergedDictionaries
                     .Where(d => d.Keys.Cast<object>().Any(k =>
                         string.Equals(k as string, "TextScaleRuntimeDictionary", StringComparison.Ordinal)))
                     .ToList())
            application.Resources.MergedDictionaries.Remove(dictionary);

        var factor = double.IsFinite(scale) ? Math.Clamp(scale, 0.9, 1.4) : 1.0;
        application.Resources["TextScaleFactor"] = factor;
        if (Math.Abs(factor - 1.0) < 0.0001)
            return;

        var runtime = new ResourceDictionary { ["TextScaleRuntimeDictionary"] = true };
        var loaded = LoadTextScaleBaseSizes();
        foreach (var (key, fallback) in TextScaleBaseSizes)
        {
            var size = loaded.TryGetValue(key, out var value) && double.IsFinite(value) && value > 0
                ? value
                : fallback;
            runtime[key] = size * factor;
        }
        application.Resources.MergedDictionaries.Add(runtime);
    }

    /// <summary>Reads base sizes from the compiled TextScale dictionary; falls back per key.</summary>
    private static Dictionary<string, double> LoadTextScaleBaseSizes()
    {
        var sizes = new Dictionary<string, double>(StringComparer.Ordinal);
        try
        {
            var source = new Uri("Themes/TextScale.xaml", UriKind.Relative);
            if (Application.GetResourceStream(source) is null)
                return sizes;
            var dictionary = new ResourceDictionary { Source = source };
            foreach (var (key, _) in TextScaleBaseSizes)
                if (dictionary[key] is double value && double.IsFinite(value) && value > 0)
                    sizes[key] = value;
        }
        catch (Exception)
        {
            // A missing or malformed dictionary must not change scaling behaviour.
        }
        return sizes;
    }

    /// <summary>
    /// The reduced-motion preference stays persisted in AppSettings, but this app introduces no
    /// animations and never changes a Windows-wide setting, so there is nothing to apply locally.
    /// </summary>
    internal static void ApplyReduceMotion(bool reduceMotion)
    {
        _ = reduceMotion;
    }

    private static bool HandleDiagnostics(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (string.Equals(arg, "--smoke", StringComparison.OrdinalIgnoreCase))
            {
                var code = SmokeDiagnostic.Run();
                Environment.Exit(code);
                return true;
            }
            if (string.Equals(arg, "--audio-rate-check", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--audio-rate-check=", StringComparison.OrdinalIgnoreCase))
            {
                var mp3 = arg.Contains('=')
                    ? arg[(arg.IndexOf('=') + 1)..]
                    : i + 1 < args.Length ? args[i + 1] : null;
                var code = AudioRateCheck.Run(mp3);
                Environment.Exit(code);
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Merges every compiled Themes/** or Views/** dictionary into Application.Resources.
    /// Route pages are not dictionaries, so a failed load is ignored rather than breaking launch.
    /// </summary>
    private static void MergeDesignerDictionaries()
    {
        var application = Current;
        if (application is null)
            return;
        var assembly = typeof(App).Assembly;
        var merged = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var resourceName in assembly.GetManifestResourceNames()
                     .Where(n => n.EndsWith(".g.resources", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                using var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream is null)
                    continue;
                using var reader = new ResourceReader(stream);
                foreach (DictionaryEntry entry in reader)
                {
                    if (entry.Key is not string key || !key.EndsWith(".baml", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var normalized = key.Replace('\\', '/');
                    if (!normalized.StartsWith("themes/", StringComparison.OrdinalIgnoreCase) &&
                        !normalized.StartsWith("views/", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var source = normalized[..^5] + ".xaml";
                    if (source.EndsWith("DarkTokens.xaml", StringComparison.OrdinalIgnoreCase))
                        continue; // Applied only when saved settings request the dark theme.
                    if (source.EndsWith("TextScale.xaml", StringComparison.OrdinalIgnoreCase))
                        continue; // Applied only when saved settings request larger text.
                    if (!merged.Add(source))
                        continue;
                    try
                    {
                        application.Resources.MergedDictionaries.Add(
                            new ResourceDictionary { Source = new Uri(source, UriKind.Relative) });
                    }
                    catch (Exception)
                    {
                        // A compiled route page has a UserControl root and is not a dictionary.
                    }
                }
            }
            catch (Exception)
            {
                // Resource discovery is best-effort; the app must still launch.
            }
        }
    }
}
