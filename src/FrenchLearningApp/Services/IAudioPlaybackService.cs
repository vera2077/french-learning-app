using System;
using System.Collections.Generic;

namespace FrenchLearningApp.Services;

/// <summary>
/// Desktop-owned audio boundary. One instance is created on the WPF UI dispatcher and owns a
/// native Media Foundation IMFMediaEngine; COM calls and events are marshalled to that dispatcher.
/// </summary>
public interface IAudioPlaybackService : IDisposable
{
    bool IsPlaying { get; }
    bool HasSource { get; }
    double SpeedRatio { get; set; }
    double Volume { get; set; }
    TimeSpan Position { get; }
    TimeSpan? NaturalDuration { get; }
    string StatusText { get; }
    IReadOnlyList<string> Playlist { get; }
    int CurrentTrackIndex { get; }

    event EventHandler? StateChanged;
    event EventHandler<int>? TrackChanged;
    event EventHandler<string>? MediaFailed;

    void SetPlaylist(IReadOnlyList<string> audioFiles, int startIndex = 0, bool autoPlay = false);
    bool Open(string? audioFile);
    bool OpenRecording(string pathOrName);
    void Play();
    void Pause();
    void Stop();
    void Seek(TimeSpan position);
    void Replay();
    void Previous();
    void Next();
    void SetRate(double rate);
    void Close();
}
