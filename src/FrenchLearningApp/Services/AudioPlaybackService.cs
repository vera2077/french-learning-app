using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using FrenchLearningApp.Core.Services;

namespace FrenchLearningApp.Services;

/// <summary>
/// One audio service instance created on the WPF UI dispatcher; it owns a native Windows Media
/// Foundation IMFMediaEngine and marshals all COM calls, public operations, and events to that
/// dispatcher (no separate MTA worker). It has no Windows Media Player dependency; SetPlaybackRate
/// provides HTML-style playback-rate semantics, while audible pitch preservation is unmeasured.
/// </summary>
public sealed class AudioPlaybackService : IAudioPlaybackService
{
    public static readonly double[] AllowedRates = { 0.75, 1.0, 1.25 };

    private readonly string _contentRoot;
    private readonly bool _allowAbsoluteFiles;
    private readonly RecordingIndexStore _recordings;
    private readonly object _gate = new();
    private List<string> _playlist = new();
    private int _trackIndex = -1;
    private double _rate = 1.0;
    private double _volume = 0.8;
    private bool _mfStarted;
    private bool _opened;
    private bool _loading;
    private bool _loadedNotified;
    private bool _pendingAutoPlay;
    private bool _playAfterSeek;
    private volatile object? _pendingSeekToken;
    private bool _isPlaying;
    private volatile int _loadGeneration;
    private string _statusText = "Audio is ready.";
    private TimeSpan? _naturalDuration;
    private MediaFoundationInterop.IMFMediaEngine? _engine;
    private MediaEngineNotify? _notify;

    public AudioPlaybackService(string? contentRoot = null)
        : this(contentRoot, allowAbsoluteFiles: false, recordingsDirectory: null)
    {
    }

    /// <summary>The absolute-path overload exists for the durable --audio-rate-check diagnostic.</summary>
    internal AudioPlaybackService(string? contentRoot, bool allowAbsoluteFiles, string? recordingsDirectory = null)
    {
        if (!UiDispatcher.CheckAccess())
            throw new InvalidOperationException("AudioPlaybackService must be created on the UI dispatcher.");

        _contentRoot = Path.GetFullPath(contentRoot ?? Path.Combine(AppContext.BaseDirectory, "content"));
        _allowAbsoluteFiles = allowAbsoluteFiles;
        var dataRoot = Path.GetDirectoryName(LearnerDataPaths.ResolveDatabasePath()) ?? AppContext.BaseDirectory;
        _recordings = new RecordingIndexStore(recordingsDirectory ?? Path.Combine(dataRoot, "recordings"));
        var hr = MediaFoundationInterop.MFStartup(MediaFoundationInterop.MF_VERSION,
            MediaFoundationInterop.MFSTARTUP_NOSOCKET);
        CheckHr(hr, "MFStartup");
        _mfStarted = true;
        EnsureEngine();
    }

    public bool IsPlaying => _isPlaying;
    public bool HasSource => _opened;
    public string StatusText => _statusText;
    public TimeSpan? NaturalDuration => _naturalDuration;
    public IReadOnlyList<string> Playlist => _playlist.AsReadOnly();
    public int CurrentTrackIndex => _trackIndex;

    public double SpeedRatio
    {
        get => _rate;
        set => SetRate(value);
    }

    public double Volume
    {
        get => _volume;
        set
        {
            _volume = double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0.8;
            if (_engine is not null)
            {
                try
                {
                    _engine.SetVolume(_volume);
                }
                catch (Exception)
                {
                    // Volume is re-applied when media opens.
                }
            }
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public TimeSpan Position
    {
        get
        {
            if (_engine is null || !_opened)
                return TimeSpan.Zero;
            var seconds = _engine.GetCurrentTime();
            return double.IsFinite(seconds) && seconds >= 0
                ? TimeSpan.FromSeconds(seconds)
                : TimeSpan.Zero;
        }
    }

    public event EventHandler? StateChanged;
    public event EventHandler<int>? TrackChanged;
    public event EventHandler<string>? MediaFailed;

    public void SetPlaylist(IReadOnlyList<string> audioFiles, int startIndex = 0, bool autoPlay = false)
    {
        OnUi(() =>
        {
            lock (_gate)
            {
                _playlist = audioFiles is null
                    ? new List<string>()
                    : audioFiles.Where(f => !string.IsNullOrWhiteSpace(f)).ToList();
                _trackIndex = _playlist.Count == 0 ? -1 : Math.Clamp(startIndex, 0, _playlist.Count - 1);
            }
            if (_trackIndex < 0)
            {
                Close();
                return;
            }
            Open(_playlist[_trackIndex]);
            if (autoPlay)
                Play(); // queued until MF_MEDIA_ENGINE_EVENT_LOADEDMETADATA/CANPLAY
            TrackChanged?.Invoke(this, _trackIndex);
        });
    }

    public bool Open(string? audioFile)
    {
        bool result = false;
        OnUi(() =>
        {
            _isPlaying = false;
            var resolved = Resolve(audioFile, out var message);
            if (resolved is null)
            {
                _loadGeneration++;
                ResetDeferredPlayback();
                try
                {
                    _engine?.Pause();
                    _engine?.SetSource(string.Empty);
                }
                catch (Exception)
                {
                    // A missing file must still produce a visible notice.
                }
                _isPlaying = false;
                _opened = false;
                _loading = false;
                _loadedNotified = true; // late CANPLAY for the old source is ignored by generation
                _naturalDuration = null;
                _statusText = message ?? "Audio is not available. The transcript is still available.";
                MediaFailed?.Invoke(this, _statusText);
                StateChanged?.Invoke(this, EventArgs.Empty);
                return;
            }

            try
            {
                EnsureEngine();
                _loadGeneration++;
                _opened = false;
                _loading = true;
                _loadedNotified = false;
                ResetDeferredPlayback();
                _naturalDuration = null;
                _statusText = "Opening audio…";
                CheckHr(_engine!.SetSource(new Uri(resolved, UriKind.Absolute).AbsoluteUri), "SetSource");
                CheckHr(_engine.Load(), "Load");
                result = true;
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                _opened = false;
                _loading = false;
                _playAfterSeek = false;
                _pendingSeekToken = null;
                _statusText = $"Audio could not be opened: {ex.Message}. The transcript is still available.";
                MediaFailed?.Invoke(this, _statusText);
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
        });
        return result;
    }

    /// <summary>
    /// Opens a local recording only when its file name is listed in the strict recordings index.
    /// This never widens Resolve or the diagnostic-only absolute-file allowance.
    /// </summary>
    public bool OpenRecording(string pathOrName)
    {
        bool result = false;
        OnUi(() =>
        {
            if (!_recordings.TryResolve(pathOrName, out var full, out _, out var error))
            {
                _loadGeneration++;
                ResetDeferredPlayback();
                _isPlaying = false;
                _opened = false;
                _loading = false;
                _loadedNotified = true;
                _naturalDuration = null;
                try
                {
                    if (_engine is not null)
                    {
                        _engine.Pause();
                        _engine.SetSource(string.Empty);
                    }
                }
                catch (Exception)
                {
                    // Failure reporting must remain visible even if teardown also fails.
                }
                _statusText = error ?? "The recording cannot be played.";
                MediaFailed?.Invoke(this, _statusText);
                StateChanged?.Invoke(this, EventArgs.Empty);
                return;
            }
            try
            {
                EnsureEngine();
                _loadGeneration++;
                _opened = false;
                _loading = true;
                _loadedNotified = false;
                ResetDeferredPlayback();
                _naturalDuration = null;
                _statusText = "Opening recording…";
                CheckHr(_engine!.SetSource(new Uri(full, UriKind.Absolute).AbsoluteUri), "SetSource(recording)");
                CheckHr(_engine.Load(), "Load(recording)");
                result = true;
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                _opened = false;
                _loading = false;
                _statusText = $"The recording could not be opened: {ex.Message}";
                MediaFailed?.Invoke(this, _statusText);
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
        });
        return result;
    }

    public void Play()
    {
        OnUi(() =>
        {
            if (_playAfterSeek)
            {
                _statusText = "Replaying from the start…";
                StateChanged?.Invoke(this, EventArgs.Empty);
                return;
            }
            if (_opened)
            {
                PlayNow();
                return;
            }
            if (_loading)
            {
                // Only a real in-flight load may queue auto-play; a missing file has none.
                _pendingAutoPlay = true;
                _statusText = "Audio will start as soon as it is ready.";
                StateChanged?.Invoke(this, EventArgs.Empty);
                return;
            }
            _statusText = "No audio is loaded.";
            StateChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    public void Pause()
    {
        OnUi(() =>
        {
            ResetDeferredPlayback();
            if (_engine is null)
                return;
            try
            {
                CheckHr(_engine.Pause(), "Pause");
                _isPlaying = false;
                _statusText = "Audio paused.";
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                _statusText = $"Audio could not be paused: {ex.Message}.";
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
        });
    }

    public void Stop()
    {
        OnUi(() =>
        {
            ResetDeferredPlayback();
            if (_engine is null)
                return;
            try
            {
                CheckHr(_engine.Pause(), "Pause");
                CheckHr(_engine.SetCurrentTime(0), "SetCurrentTime(Stop)");
            }
            catch (Exception ex)
            {
                _statusText = $"Audio could not be stopped: {ex.Message}.";
            }
            _isPlaying = false;
            _statusText = string.IsNullOrWhiteSpace(_statusText) ? "Audio stopped and reset." : "Audio stopped.";
            StateChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    public void Seek(TimeSpan position)
    {
        OnUi(() =>
        {
            _playAfterSeek = false; // an ordinary seek never auto-plays
            _pendingSeekToken = null;
            if (_engine is null || !_opened)
                return;
            try
            {
                // Ordinary seek does not register a pending playback token.
                var target = position < TimeSpan.Zero ? TimeSpan.Zero : position;
                if (_naturalDuration.HasValue && target > _naturalDuration.Value)
                    target = _naturalDuration.Value;
                CheckHr(_engine.SetCurrentTime(target.TotalSeconds), "SetCurrentTime");
            }
            catch (Exception ex)
            {
                _statusText = $"Could not seek: {ex.Message}.";
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
        });
    }

    /// <summary>
    /// IMFMediaEngine seeks are asynchronous. Pause first, request position zero, and defer
    /// playback until SEEKED so a stale position cannot be measured as the replay start.
    /// </summary>
    public void Replay()
    {
        OnUi(() =>
        {
            if (!_opened || _engine is null)
            {
                _playAfterSeek = false;
                _pendingSeekToken = null;
                Play(); // queued when the track is still loading
                return;
            }
            try
            {
                CheckHr(_engine.Pause(), "Pause(Replay)");
                _isPlaying = false;
                _playAfterSeek = Position > TimeSpan.FromMilliseconds(80);
                // The token is created before the seek so the SEEKED notification captured at
                // event time can only start playback for the seek that initiated it.
                _pendingSeekToken = _playAfterSeek ? new object() : null;
                CheckHr(_engine.SetCurrentTime(0), "SetCurrentTime(Replay)");
                _statusText = _playAfterSeek ? "Replaying from the start…" : "Replay from the start.";
                StateChanged?.Invoke(this, EventArgs.Empty);
                if (!_playAfterSeek)
                    PlayNow();
            }
            catch (Exception ex)
            {
                _playAfterSeek = false;
                _pendingSeekToken = null;
                _statusText = $"Could not seek for replay: {ex.Message}.";
                MediaFailed?.Invoke(this, _statusText);
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
        });
    }

    public void Previous() => Move(-1);

    public void Next() => Move(1);

    public void SetRate(double rate)
    {
        OnUi(() =>
        {
            _rate = NearestAllowedRate(rate);
            if (_engine is not null)
            {
                try
                {
                    CheckHr(_engine.SetPlaybackRate(_rate), "SetPlaybackRate");
                }
                catch (Exception ex)
                {
                    _statusText = $"Playback speed could not be changed: {ex.Message}.";
                }
            }
            StateChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    public void Close()
    {
        OnUi(() =>
        {
            _loadGeneration++;
            ResetDeferredPlayback();
            _isPlaying = false;
            _opened = false;
            _loading = false;
            _loadedNotified = false;
            _naturalDuration = null;
            lock (_gate)
            {
                _playlist = new List<string>();
                _trackIndex = -1;
            }
            _notify?.Detach();
            if (_engine is not null)
            {
                // Each step is independent: a failed Pause must not skip source clearing or shutdown.
                try { _engine.Pause(); } catch (Exception) { }
                try { _engine.SetSource(string.Empty); } catch (Exception) { }
                try { _engine.Shutdown(); } catch (Exception) { }
                SafeRelease(_engine);
                _engine = null;
            }
            _notify = null;
            _statusText = "Audio closed.";
            StateChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    public void Dispose()
    {
        Close();
        if (_mfStarted)
        {
            try
            {
                MediaFoundationInterop.MFShutdown();
            }
            catch (Exception)
            {
                // Final teardown must not throw from Dispose.
            }
            _mfStarted = false;
        }
    }

    public static double NearestAllowedRate(double rate)
        => AllowedRates.OrderBy(r => Math.Abs(r - rate)).First();

    /// <summary>Diagnostic readback for the durable audio spike.</summary>
    internal double EnginePlaybackRate => _engine?.GetPlaybackRate() ?? 0;

    /// <summary>True while Replay is waiting for MF_MEDIA_ENGINE_EVENT_SEEKED before playing.</summary>
    internal bool ReplaySeekPending => _playAfterSeek;

    private void PlayNow()
    {
        if (_engine is null)
            return;
        try
        {
            CheckHr(_engine.SetDefaultPlaybackRate(_rate), "SetDefaultPlaybackRate(Play)");
            CheckHr(_engine.SetVolume(_volume), "SetVolume(Play)");
            CheckHr(_engine.Play(), "Play");
            CheckHr(_engine.SetPlaybackRate(_rate), "SetPlaybackRate(Play)");
            _isPlaying = true;
            _statusText = $"Playing at {_rate:0.##}×.";
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _isPlaying = false;
            _statusText = $"Audio could not be played: {ex.Message}. The transcript is still available.";
            MediaFailed?.Invoke(this, _statusText);
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Move(int delta)
    {
        OnUi(() =>
        {
            List<string> snapshot;
            int index;
            lock (_gate)
            {
                if (_playlist.Count == 0)
                    return;
                snapshot = _playlist.ToList();
                index = Math.Clamp(_trackIndex + delta, 0, snapshot.Count - 1);
            }
            if (index == _trackIndex)
            {
                Replay();
                return;
            }
            _trackIndex = index;
            Open(snapshot[index]);
            Play(); // queued until the new track is loaded
            TrackChanged?.Invoke(this, _trackIndex);
        });
    }

    private void OnMediaEvent(uint mediaEvent, ulong param1, uint param2, int eventGeneration, object? eventSeekToken)
    {
        if (eventGeneration != _loadGeneration)
            return; // a late event from an old or failed source must never reopen or auto-play
        try
        {
            switch (mediaEvent)
            {
                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_LOADEDMETADATA:
                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_LOADEDDATA:
                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_CANPLAY:
                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_CANPLAYTHROUGH:
                    OnLoaded();
                    break;

                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_PLAY:
                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_PLAYING:
                    _isPlaying = true;
                    StateChanged?.Invoke(this, EventArgs.Empty);
                    break;

                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_PAUSE:
                    _isPlaying = false;
                    StateChanged?.Invoke(this, EventArgs.Empty);
                    break;

                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_DURATIONCHANGE:
                    UpdateDuration();
                    StateChanged?.Invoke(this, EventArgs.Empty);
                    break;

                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_SEEKED:
                    // Only the SEEKED captured for this replay's token may start playback;
                    // the near-zero position guard still protects against late notifications.
                    if (_playAfterSeek && eventSeekToken is not null &&
                        ReferenceEquals(eventSeekToken, _pendingSeekToken) &&
                        Position <= TimeSpan.FromMilliseconds(150))
                    {
                        _playAfterSeek = false;
                        _pendingSeekToken = null;
                        PlayNow();
                    }
                    break;

                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_ERROR:
                    var errorCode = (int)param1;
                    var hresult = unchecked((int)param2);
                    _opened = false;
                    _loading = false;
                    ResetDeferredPlayback();
                    _isPlaying = false;
                    _statusText = $"Audio could not be played (media error {errorCode}, HRESULT 0x{hresult:X8}). The transcript is still available.";
                    MediaFailed?.Invoke(this, _statusText);
                    StateChanged?.Invoke(this, EventArgs.Empty);
                    break;

                case MediaFoundationInterop.MF_MEDIA_ENGINE_EVENT_ENDED:
                    OnEnded();
                    break;
            }
        }
        catch (Exception ex)
        {
            _statusText = $"Audio state update failed: {ex.Message}.";
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnLoaded()
    {
        if (_loadedNotified || _engine is null)
            return;
        _loadedNotified = true;
        _opened = true;
        _loading = false;
        UpdateDuration();
        try
        {
            _engine.SetPlaybackRate(_rate);
            _engine.SetVolume(_volume);
        }
        catch (Exception)
        {
            // Rate and volume are re-applied by PlayNow.
        }
        _statusText = _naturalDuration.HasValue
            ? $"Audio ready ({_naturalDuration.Value:mm\\:ss})."
            : "Audio ready.";
        StateChanged?.Invoke(this, EventArgs.Empty);

        if (_pendingAutoPlay)
        {
            _pendingAutoPlay = false;
            PlayNow();
        }
    }

    private void OnEnded()
    {
        _isPlaying = false;
        ResetDeferredPlayback();
        List<string> snapshot;
        int index;
        lock (_gate)
        {
            snapshot = _playlist.ToList();
            index = _trackIndex;
        }
        if (snapshot.Count > 0 && index >= 0 && index < snapshot.Count - 1)
        {
            _trackIndex = index + 1;
            Open(snapshot[_trackIndex]);
            _pendingAutoPlay = true;
            _statusText = "Moving to the next audio block…";
            TrackChanged?.Invoke(this, _trackIndex);
            StateChanged?.Invoke(this, EventArgs.Empty);
            return;
        }
        _statusText = "Audio finished.";
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateDuration()
    {
        if (_engine is null)
            return;
        var seconds = _engine.GetDuration();
        _naturalDuration = seconds > 0 && double.IsFinite(seconds)
            ? TimeSpan.FromSeconds(seconds)
            : null;
    }

    private void EnsureEngine()
    {
        if (_engine is not null)
            return;
        var hr = MediaFoundationInterop.MFCreateAttributes(out var attributesPtr, 1);
        CheckHr(hr, "MFCreateAttributes");
        try
        {
            _notify = new MediaEngineNotify(this);
            var notifyPtr = Marshal.GetIUnknownForObject(_notify);
            try
            {
                CheckHr(CallSetUnknown(attributesPtr, MediaFoundationInterop.MF_MEDIA_ENGINE_CALLBACK, notifyPtr),
                    "SetUnknown(callback)");
            }
            finally
            {
                Marshal.Release(notifyPtr);
            }

            var factoryId = MediaFoundationInterop.IID_IMFMediaEngineClassFactory;
            var classId = MediaFoundationInterop.CLSID_MFMediaEngineClassFactory;
            hr = MediaFoundationInterop.CoCreateInstance(
                ref classId, IntPtr.Zero, 1, ref factoryId, out var factoryPtr);
            CheckHr(hr, "CoCreateInstance(MFMediaEngineClassFactory)");
            try
            {
                var factory = (MediaFoundationInterop.IMFMediaEngineClassFactory)
                    Marshal.GetTypedObjectForIUnknown(factoryPtr, typeof(MediaFoundationInterop.IMFMediaEngineClassFactory));
                try
                {
                    CheckHr(factory.CreateInstance(
                        MediaFoundationInterop.MF_MEDIA_ENGINE_AUDIOONLY,
                        attributesPtr, out var enginePtr), "CreateInstance(IMFMediaEngine)");
                    _engine = (MediaFoundationInterop.IMFMediaEngine)
                        Marshal.GetTypedObjectForIUnknown(enginePtr, typeof(MediaFoundationInterop.IMFMediaEngine));
                    Marshal.Release(enginePtr);
                    enginePtr = IntPtr.Zero;
                }
                finally
                {
                    SafeRelease(factory);
                }
            }
            finally
            {
                if (factoryPtr != IntPtr.Zero)
                    Marshal.Release(factoryPtr);
            }

            _engine.SetAutoPlay(0);
            _engine.SetVolume(1.0);
            _engine.SetPlaybackRate(_rate);
        }
        finally
        {
            if (attributesPtr != IntPtr.Zero)
                Marshal.Release(attributesPtr);
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetUnknownDelegate(IntPtr self, ref Guid key, IntPtr unknown);

    /// <summary>Direct IMFAttributes::SetUnknown vtable call (slot 27 in the installed SDK header).</summary>
    private static int CallSetUnknown(IntPtr attributes, Guid key, IntPtr unknown)
    {
        var table = Marshal.ReadIntPtr(attributes);
        var function = Marshal.ReadIntPtr(table, 27 * IntPtr.Size);
        var call = (SetUnknownDelegate)Marshal.GetDelegateForFunctionPointer(function, typeof(SetUnknownDelegate));
        return call(attributes, ref key, unknown);
    }

    private string? Resolve(string? audioFile, out string? message)
    {
        message = null;
        if (string.IsNullOrWhiteSpace(audioFile))
        {
            message = "This block has no audio. The transcript is still available.";
            return null;
        }

        string full;
        try
        {
            full = Path.IsPathRooted(audioFile)
                ? Path.GetFullPath(audioFile)
                : Path.GetFullPath(Path.Combine(_contentRoot, audioFile.Replace('\\', '/').TrimStart('/', '\\')));
        }
        catch (Exception)
        {
            message = $"Audio path is invalid: {audioFile}. The transcript is still available.";
            return null;
        }

        if (_allowAbsoluteFiles && Path.IsPathRooted(audioFile))
        {
            if (!File.Exists(full))
            {
                message = $"Audio file not found: {full}. The transcript is still available.";
                return null;
            }
            return full;
        }

        var prefix = _contentRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            message = $"Audio path escapes the content folder: {audioFile}.";
            return null;
        }
        if (!File.Exists(full))
        {
            message = $"Audio file not found: {audioFile}. The transcript is still available.";
            return null;
        }
        return full;
    }

    private static void CheckHr(int hr, string operation)
    {
        if (hr < 0)
            throw new InvalidOperationException($"{operation} failed (HRESULT 0x{hr:X8}).");
    }

    private static void SafeRelease(object comObject)
    {
        try
        {
            Marshal.ReleaseComObject(comObject);
        }
        catch (Exception)
        {
            // Best-effort COM teardown.
        }
    }

    /// <summary>Clears deferred auto-play/seek state without touching load generation or events.</summary>
    private void ResetDeferredPlayback()
    {
        _pendingAutoPlay = false;
        _playAfterSeek = false;
        _pendingSeekToken = null;
    }

    private static void OnUi(Action action)
    {
        if (UiDispatcher.CheckAccess())
            action();
        else
            UiDispatcher.Run(action);
    }

    /// <summary>Marshals Media Foundation worker-thread notifications onto the UI dispatcher.</summary>
    private sealed class MediaEngineNotify : MediaFoundationInterop.IMFMediaEngineNotify
    {
        private AudioPlaybackService? _owner;

        internal MediaEngineNotify(AudioPlaybackService owner) => _owner = owner;

        internal void Detach() => _owner = null;

        public int EventNotify(uint mediaEvent, UIntPtr param1, uint param2)
        {
            var owner = _owner;
            if (owner is null)
                return 0;
            var generation = owner._loadGeneration;
            var seekToken = owner._pendingSeekToken; // volatile field read
            UiDispatcher.RunAsync(() => owner.OnMediaEvent(mediaEvent, param1.ToUInt64(), param2, generation, seekToken));
            return 0;
        }
    }
}
