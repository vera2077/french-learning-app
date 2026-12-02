using System;
using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.ViewModels;

/// <summary>
/// Editable mirror of the immutable Core AppSettings record. Designer XAML binds TwoWay to
/// Settings.<property>, so the bound object must have real setters and change notification.
/// Unreadable or out-of-range stored values are clamped and reported, never fatal.
/// </summary>
public sealed class SettingsForm : ObservableObject
{
    private double _playbackRate = 1.0;
    private bool _showEnglish = true;
    private bool _showIpa = true;
    private string _theme = "System";
    private double _windowWidth = 1100;
    private double _windowHeight = 760;
    private double _playbackVolume = 0.8;
    private double _textScale = 1.0;
    private TranscriptDisplayMode _transcriptMode = TranscriptDisplayMode.Full;
    private bool _reduceMotion;

    public SettingsForm(AppSettings settings) => CopyFrom(settings);

    /// <summary>True when the stored settings needed a safe fallback on load/restore.</summary>
    public bool WasCorrected { get; private set; }

    public double PlaybackRate
    {
        get => _playbackRate;
        set => SetProperty(ref _playbackRate, value);
    }

    public bool ShowEnglish
    {
        get => _showEnglish;
        set => SetProperty(ref _showEnglish, value);
    }

    public bool ShowIpa
    {
        get => _showIpa;
        set => SetProperty(ref _showIpa, value);
    }

    public string Theme
    {
        get => _theme;
        set => SetProperty(ref _theme, value ?? "System");
    }

    public double WindowWidth
    {
        get => _windowWidth;
        set => SetProperty(ref _windowWidth, value);
    }

    public double WindowHeight
    {
        get => _windowHeight;
        set => SetProperty(ref _windowHeight, value);
    }

    public double PlaybackVolume
    {
        get => _playbackVolume;
        set => SetProperty(ref _playbackVolume, Clamp(value, 0, 1, 0.8));
    }

    public double TextScale
    {
        get => _textScale;
        set => SetProperty(ref _textScale, Clamp(value, 0.9, 1.4, 1.0));
    }

    public TranscriptDisplayMode TranscriptMode
    {
        get => _transcriptMode;
        set => SetProperty(ref _transcriptMode,
            Enum.IsDefined(typeof(TranscriptDisplayMode), value) ? value : TranscriptDisplayMode.Full);
    }

    public bool ReduceMotion
    {
        get => _reduceMotion;
        set => SetProperty(ref _reduceMotion, value);
    }

    public AppSettings ToAppSettings()
        => new(PlaybackRate, ShowEnglish, ShowIpa, Theme, WindowWidth, WindowHeight,
            PlaybackVolume, TextScale, TranscriptMode, ReduceMotion);

    public void CopyFrom(AppSettings settings)
    {
        WasCorrected = false;
        PlaybackRate = Correct(settings.PlaybackRate, 0.75, 1.25, 1.0);
        ShowEnglish = settings.ShowEnglish;
        ShowIpa = settings.ShowIpa;
        Theme = string.IsNullOrWhiteSpace(settings.Theme) ? "System" : settings.Theme;
        if (string.IsNullOrWhiteSpace(settings.Theme))
            WasCorrected = true;
        WindowWidth = Correct(settings.WindowWidth, 1, 10000, 1100);
        WindowHeight = Correct(settings.WindowHeight, 1, 10000, 760);
        PlaybackVolume = Correct(settings.PlaybackVolume, 0, 1, 0.8);
        TextScale = Correct(settings.TextScale, 0.9, 1.4, 1.0);
        TranscriptMode = Enum.IsDefined(typeof(TranscriptDisplayMode), settings.TranscriptMode)
            ? settings.TranscriptMode
            : TranscriptDisplayMode.Full;
        if (!Enum.IsDefined(typeof(TranscriptDisplayMode), settings.TranscriptMode))
            WasCorrected = true;
        ReduceMotion = settings.ReduceMotion;
    }

    private double Correct(double value, double min, double max, double fallback)
    {
        if (!double.IsFinite(value))
        {
            WasCorrected = true;
            return fallback;
        }
        var clamped = Math.Clamp(value, min, max);
        if (Math.Abs(clamped - value) > 0.000001)
            WasCorrected = true;
        return clamped;
    }

    private static double Clamp(double value, double min, double max, double fallback)
        => double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}
