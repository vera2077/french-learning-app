using System;
using System.Collections.Generic;
using FrenchLearningApp.ViewModels;

namespace FrenchLearningApp.Services;

/// <summary>Local PCM WAV capture with a strict index; never writes to content or backups.</summary>
public interface IAudioRecordingService : IDisposable
{
    bool CanRecord { get; }
    bool IsRecording { get; }
    TimeSpan Elapsed { get; }
    string StatusText { get; }
    IReadOnlyList<RecordingRow> Recordings { get; }

    event EventHandler? StateChanged;

    /// <summary>Raised only after the recording index actually changes (save/delete).</summary>
    event EventHandler? RecordingsChanged;

    IReadOnlyList<RecordingRow> Refresh();
    bool Start(string taskId);
    void Stop();
    string Delete(string id);
    IReadOnlyList<string> DeleteAll();
}
