using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using FrenchLearningApp.ViewModels;
using static FrenchLearningApp.Services.WaveInterop;

namespace FrenchLearningApp.Services;

/// <summary>
/// Native winmm PCM WAV capture. The winmm callback copies samples and queues buffer requeue work
/// on the thread pool; no P/Invoke, dispatcher posting, waiting, or file I/O happens in the
/// callback itself. Teardown never frees headers or closes the device while callbacks or their
/// requeue workers are in flight.
/// </summary>
public sealed class AudioRecordingService : IAudioRecordingService
{
    private const int SampleRate = 16000;
    private const int BitsPerSample = 16;
    private const int BufferBytes = 8192;
    private const int BufferCount = 3;
    private static readonly TimeSpan CallbackDrainTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan CallbackDisposeTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan SaveExitTimeout = TimeSpan.FromSeconds(3);

    private sealed class CaptureBuffer
    {
        internal byte[] Data = Array.Empty<byte>();
        internal GCHandle Pin;
        internal IntPtr Header;
        internal bool Prepared;
    }

    private sealed class PendingTeardown
    {
        internal IntPtr Device;
        internal List<string> Warnings = new();
    }

    private readonly RecordingIndexStore _index;
    private readonly ConcurrentQueue<byte[]> _samples = new();
    private readonly object _captureGate = new();
    private readonly ManualResetEventSlim _callbacksDrained = new(initialState: true);
    private readonly List<CaptureBuffer> _buffers = new();
    private readonly WaveInProc _waveCallback;
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = new();

    private MemoryStream _pcm = new();
    private IntPtr _device;
    private PendingTeardown? _pendingTeardown;
    private string _currentTaskId = string.Empty;
    private bool _canRecord;
    private bool _isRecording;
    private bool _stopping;
    private bool _acceptingCallbacks;
    private bool _collectTail;
    private bool _disposed;
    private bool _teardownDone;
    private int _callbacksInFlight;
    private uint _captureError;
    private Task<RecordingEntry>? _saveTask;
    private string _statusText;
    private IReadOnlyList<RecordingRow> _rows = Array.Empty<RecordingRow>();

    public AudioRecordingService(string recordingsDirectory)
    {
        if (!UiDispatcher.CheckAccess())
            throw new InvalidOperationException("AudioRecordingService must be created on the UI dispatcher.");
        _index = new RecordingIndexStore(recordingsDirectory);
        _waveCallback = OnWaveInMessage;
        _timer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(50) };
        _timer.Tick += (_, _) => OnTick();
        _rows = BuildRows();
        _canRecord = waveInGetNumDevs() != 0;
        _statusText = _canRecord
            ? "Microphone is available. Recording stays on this device."
            : "No microphone is available. Model audio, guidance, and checklists still work.";
    }

    public bool CanRecord
    {
        get
        {
            lock (_captureGate)
                return _canRecord && !_isRecording && _pendingTeardown is null && _callbacksInFlight == 0;
        }
    }
    public bool IsRecording => _isRecording;
    public TimeSpan Elapsed => _isRecording ? _clock.Elapsed : TimeSpan.Zero;
    public string StatusText => _statusText;
    public IReadOnlyList<RecordingRow> Recordings => _rows;

    public event EventHandler? StateChanged;
    public event EventHandler? RecordingsChanged;

    public IReadOnlyList<RecordingRow> Refresh()
    {
        _rows = BuildRows();
        return _rows;
    }

    public bool Start(string taskId)
    {
        var blockedBeforeOpen = false;
        lock (_captureGate)
            blockedBeforeOpen = _pendingTeardown is not null || _callbacksInFlight != 0;
        if (_disposed || _isRecording || !_canRecord || blockedBeforeOpen || string.IsNullOrWhiteSpace(taskId))
        {
            _statusText = "Recording is not available right now.";
            StateChanged?.Invoke(this, EventArgs.Empty);
            return false;
        }

        var format = new WAVEFORMATEX
        {
            FormatTag = (ushort)WAVE_FORMAT_PCM,
            Channels = 1,
            SamplesPerSecond = SampleRate,
            AverageBytesPerSecond = (uint)(SampleRate * BitsPerSample / 8),
            BlockAlign = (ushort)(BitsPerSample / 8),
            BitsPerSample = BitsPerSample,
            Size = 0
        };
        var result = waveInOpen(out var device, 0, ref format, _waveCallback, IntPtr.Zero, CALLBACK_FUNCTION);
        if (result != MMSYSERR_NOERROR)
        {
            _canRecord = false;
            _statusText = $"The microphone could not be opened: {Describe(result)}. Guidance and model audio still work.";
            StateChanged?.Invoke(this, EventArgs.Empty);
            return false;
        }

        var blockedAfterOpen = false;
        lock (_captureGate)
        {
            blockedAfterOpen = _disposed || _isRecording || !_canRecord ||
                               _pendingTeardown is not null || _callbacksInFlight != 0;
            if (!blockedAfterOpen)
            {
                // Commit the new session only now; old pending teardown is left untouched otherwise.
                _device = device;
                _samples.Clear();
                _captureError = MMSYSERR_NOERROR;
                _collectTail = false;
                _stopping = false;
                _acceptingCallbacks = false;
                _teardownDone = false;
                _pendingTeardown = null;
            }
        }
        if (blockedAfterOpen)
        {
            var closeResult = waveInClose(device); // only the newly opened handle
            _statusText = $"Recording is not available right now. The unused device handle was closed ({Describe(closeResult)}).";
            StateChanged?.Invoke(this, EventArgs.Empty);
            return false;
        }
        _currentTaskId = taskId;
        var previous = _pcm;
        _pcm = new MemoryStream();
        previous.Dispose();
        _clock.Restart();
        _isRecording = true;

        try
        {
            for (var i = 0; i < BufferCount; i++)
            {
                var data = new byte[BufferBytes];
                var pin = GCHandle.Alloc(data, GCHandleType.Pinned);
                var headerPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WAVEHDR>());
                var header = new WAVEHDR
                {
                    Data = pin.AddrOfPinnedObject(),
                    BufferLength = BufferBytes,
                    BytesRecorded = 0,
                    User = IntPtr.Zero,
                    Flags = 0,
                    Loops = 0,
                    Next = IntPtr.Zero,
                    Reserved = IntPtr.Zero
                };
                Marshal.StructureToPtr(header, headerPtr, false);
                var buffer = new CaptureBuffer { Data = data, Pin = pin, Header = headerPtr };
                lock (_captureGate)
                    _buffers.Add(buffer);
                Check(waveInPrepareHeader(device, headerPtr, (uint)Marshal.SizeOf<WAVEHDR>()), "prepare header");
                buffer.Prepared = true;
                Check(waveInAddBuffer(device, headerPtr, (uint)Marshal.SizeOf<WAVEHDR>()), "add buffer");
            }
            lock (_captureGate)
                _acceptingCallbacks = true;
            Check(waveInStart(device), "start capture");
            _statusText = "Recording… Speak at your own pace.";
        }
        catch (Exception ex)
        {
            _isRecording = false;
            var pending = new PendingTeardown { Device = device };
            pending.Warnings.Add($"start: {ex.Message}");
            TryFinishTeardown(pending, waitForCallbacks: true);
            _statusText = $"Recording could not start: {string.Join("; ", pending.Warnings)}";
        }
        _timer.Start();
        StateChanged?.Invoke(this, EventArgs.Empty);
        return _isRecording;
    }

    public void Stop()
    {
        if (!_isRecording || _stopping)
            return;
        IntPtr device;
        lock (_captureGate)
        {
            _stopping = true;
            _acceptingCallbacks = false;
            _collectTail = true;
            _isRecording = false;
            device = _device;
        }
        _timer.Stop();

        var pending = new PendingTeardown { Device = device };
        if (device != IntPtr.Zero)
        {
            RecordWarning(waveInStop(device), "stop", pending.Warnings);
            RecordWarning(waveInReset(device), "reset", pending.Warnings); // delivers pending WIM_DATA
        }
        if (TryFinishTeardown(pending, waitForCallbacks: true))
            return;

        // Callbacks are still in flight: retain the device and buffers; never close/free them here.
        lock (_captureGate)
        {
            _pendingTeardown = pending;
            _canRecord = false; // UI must not start a new session over retained native state
        }
        _statusText = $"Recording stopped. Native callback drain timed out; audio and device were retained and will be retried. {string.Join("; ", pending.Warnings)}".Trim();
        StateChanged?.Invoke(this, EventArgs.Empty);
        Task.Run(() =>
        {
            if (!WaitForCallbacks(CallbackDisposeTimeout))
            {
                UiDispatcher.Run(() =>
                {
                    _statusText = $"{_statusText} Unresolved native callbacks remain; native resources are retained.";
                    StateChanged?.Invoke(this, EventArgs.Empty);
                });
                return;
            }
            UiDispatcher.Run(() =>
            {
                if (ReferenceEquals(_pendingTeardown, pending))
                    TryFinishTeardown(pending, waitForCallbacks: false);
            });
        });
    }

    private bool TryFinishTeardown(PendingTeardown pending, bool waitForCallbacks)
    {
        if (waitForCallbacks && !WaitForCallbacks(CallbackDrainTimeout))
            return false;

        List<CaptureBuffer> buffers;
        lock (_captureGate)
        {
            if (_teardownDone)
                return true;
            // Authoritative check: a callback can begin between the fast wait above and this
            // lock. Never commit teardown, clear buffers, or take the device with work in flight.
            if (_callbacksInFlight != 0)
                return false;
            _teardownDone = true;
            buffers = _buffers.ToList();
            _buffers.Clear();
            _acceptingCallbacks = false;
            _collectTail = false;
            if (pending.Device == IntPtr.Zero)
                pending.Device = _device;
            _device = IntPtr.Zero;
        }

        // All tail WIM_DATA callbacks have finished, so the PCM buffer is complete.
        DrainQueue();
        ReleaseBuffers(buffers, pending.Device, pending.Warnings);
        var closeResult = MMSYSERR_NOERROR;
        if (pending.Device != IntPtr.Zero)
            closeResult = waveInClose(pending.Device);
        RecordWarning(closeResult, "close", pending.Warnings);

        var warningText = pending.Warnings.Count == 0
            ? string.Empty
            : $" Device warnings: {string.Join("; ", pending.Warnings)}.";
        var duration = TimeSpan.FromSeconds(Math.Min(_clock.Elapsed.TotalSeconds, RecordingIndexStore.MaxDurationSeconds));
        _clock.Stop();
        var previous = _pcm;
        var bytes = previous.ToArray();
        previous.Dispose();
        _pcm = new MemoryStream();
        var taskId = _currentTaskId;
        _currentTaskId = string.Empty;
        lock (_captureGate)
        {
            if (ReferenceEquals(_pendingTeardown, pending))
                _pendingTeardown = null;
            _canRecord = !_disposed && closeResult == MMSYSERR_NOERROR && waveInGetNumDevs() != 0;
        }
        if (bytes.Length == 0)
        {
            _statusText = $"No audio was captured. Guidance and checklists remain available.{warningText}";
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            StartSave(taskId, bytes, duration, warningText);
        }
        return true;
    }

    private void StartSave(string taskId, byte[] bytes, TimeSpan duration, string warningText)
    {
        var fileName = $"rec-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.wav";
        var full = Path.Combine(_index.Directory, fileName);
        var temporary = full + ".tmp";
        var save = Task.Run(() =>
        {
            using var pcm = new MemoryStream(bytes, writable: false);
            RecordingIndexStore.WriteWav(temporary, pcm, duration);
            File.Move(temporary, full, overwrite: true);
            return _index.Add(taskId, duration, full);
        });
        _saveTask = save;
        save.ContinueWith(task =>
        {
            UiDispatcher.Run(() =>
            {
                if (ReferenceEquals(_saveTask, task))
                    _saveTask = null;
                if (task.IsFaulted)
                {
                    TryDelete(temporary);
                    _statusText = $"Recording could not be saved: {task.Exception?.InnerException?.Message ?? "unknown save error"}.{warningText}";
                    StateChanged?.Invoke(this, EventArgs.Empty);
                    return;
                }
                Refresh();
                _statusText = $"Recording saved locally ({duration:mm\\:ss}).{warningText}";
                RecordingsChanged?.Invoke(this, EventArgs.Empty);
                StateChanged?.Invoke(this, EventArgs.Empty);
            });
        }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }

    public string Delete(string id)
    {
        var retained = _index.Delete(id);
        Refresh();
        _statusText = string.IsNullOrWhiteSpace(retained)
            ? "Recording entry removed; no file was present."
            : $"Recording moved to {retained}. It was not permanently deleted.";
        RecordingsChanged?.Invoke(this, EventArgs.Empty);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return retained;
    }

    public IReadOnlyList<string> DeleteAll()
    {
        var retained = _index.DeleteAll();
        Refresh();
        _statusText = retained.Count == 0
            ? "No recordings were present."
            : $"{retained.Count} recording(s) moved to a retained folder. They were not permanently deleted.";
        RecordingsChanged?.Invoke(this, EventArgs.Empty);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return retained;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        Stop();
        _disposed = true;
        _timer.Stop();
        lock (_captureGate)
            _acceptingCallbacks = false;

        var pending = _pendingTeardown;
        if (!WaitForCallbacks(CallbackDisposeTimeout))
        {
            _statusText = $"{_statusText} Unresolved native callbacks remain; native handles and buffers were intentionally retained.";
            UiDispatcher.Run(() => StateChanged?.Invoke(this, EventArgs.Empty));
            return; // never free/close with callbacks still running
        }
        if (pending is not null)
            TryFinishTeardown(pending, waitForCallbacks: false);

        var save = _saveTask;
        if (save is not null)
        {
            try
            {
                if (!save.Wait(SaveExitTimeout))
                {
                    _statusText = $"{_statusText} Recording save did not finish before exit; partial files were retained.";
                    UiDispatcher.Run(() => StateChanged?.Invoke(this, EventArgs.Empty));
                }
            }
            catch (AggregateException ex)
            {
                _statusText = $"{_statusText} Recording save failed: {ex.InnerException?.Message ?? ex.Message}";
                UiDispatcher.Run(() => StateChanged?.Invoke(this, EventArgs.Empty));
            }
        }
    }

    private IReadOnlyList<RecordingRow> BuildRows()
        => _index.Load(out _)
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new RecordingRow(e.Id, e.CreatedAt,
                TimeSpan.FromSeconds(Math.Min(e.DurationSeconds, RecordingIndexStore.MaxDurationSeconds)),
                e.TaskId, e.FileName))
            .ToList();

    private void OnTick()
    {
        DrainQueue();
        if (!_isRecording)
            return;
        var error = Volatile.Read(ref _captureError);
        if (error != MMSYSERR_NOERROR)
        {
            _statusText = $"Capture stopped after a device error: {Describe(error)}";
            Stop();
            return;
        }
        if (_clock.Elapsed.TotalSeconds >= RecordingIndexStore.MaxDurationSeconds ||
            _pcm.Length >= RecordingIndexStore.MaxFileBytes)
        {
            _statusText = "Recording reached its local time/size limit and was saved.";
            Stop();
            return;
        }
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void DrainQueue()
    {
        while (_samples.TryDequeue(out var bytes))
        {
            if (_pcm.Length + bytes.Length > RecordingIndexStore.MaxFileBytes)
                break;
            _pcm.Write(bytes, 0, bytes.Length);
        }
    }

    private void OnWaveInMessage(IntPtr device, uint message, IntPtr instance, IntPtr param1, IntPtr param2)
    {
        if (message != WIM_DATA)
        {
            UiDispatcher.RunAsync(() => StateChanged?.Invoke(this, EventArgs.Empty));
            return;
        }

        bool requeue;
        bool collect;
        lock (_captureGate)
        {
            if (_disposed || _teardownDone)
                return;
            BeginCallbackLocked();
            requeue = _acceptingCallbacks && !_stopping;
            collect = _acceptingCallbacks || _collectTail; // reset-returned tail is still usable
        }
        try
        {
            var header = Marshal.PtrToStructure<WAVEHDR>(param1);
            if (collect && header.BytesRecorded > 0)
            {
                var bytes = new byte[header.BytesRecorded];
                Marshal.Copy(header.Data, bytes, 0, bytes.Length); // trivial copy on winmm thread
                _samples.Enqueue(bytes);
            }
            if (requeue)
            {
                // Non-trivial P/Invoke runs on the thread pool; the callback stays short and the
                // in-flight count remains active until this worker completes.
                Task.Run(() =>
                {
                    try
                    {
                        RequeueBuffer(device, param1);
                    }
                    catch (Exception ex)
                    {
                        Interlocked.Exchange(ref _captureError, 1);
                        _statusText = $"Capture buffer could not be requeued: {ex.Message}";
                    }
                    finally
                    {
                        CompleteCallback();
                    }
                });
            }
            else
            {
                CompleteCallback(); // tail copied; Stop will unprepare/release the header
            }
        }
        catch (Exception ex)
        {
            Interlocked.Exchange(ref _captureError, 1);
            _statusText = $"Capture callback failed: {ex.Message}";
            CompleteCallback();
        }
        UiDispatcher.RunAsync(() => StateChanged?.Invoke(this, EventArgs.Empty));
    }

    private void RequeueBuffer(IntPtr device, IntPtr headerPtr)
    {
        var size = (uint)Marshal.SizeOf<WAVEHDR>();
        RecordHresult(waveInUnprepareHeader(device, headerPtr, size), "unprepare");
        var header = Marshal.PtrToStructure<WAVEHDR>(headerPtr);
        header.BytesRecorded = 0;
        header.Flags = 0;
        Marshal.StructureToPtr(header, headerPtr, false);
        RecordHresult(waveInPrepareHeader(device, headerPtr, size), "prepare");
        RecordHresult(waveInAddBuffer(device, headerPtr, size), "add");
    }

    private void RecordHresult(uint result, string operation)
    {
        if (result == MMSYSERR_NOERROR)
            return;
        Interlocked.Exchange(ref _captureError, result);
        _statusText = $"Capture {operation} failed: {Describe(result)}";
    }

    private static void RecordWarning(uint result, string operation, List<string> warnings)
    {
        if (result != MMSYSERR_NOERROR)
            warnings.Add($"{operation}: {Describe(result)}");
    }

    private void BeginCallbackLocked()
    {
        if (_callbacksInFlight++ == 0)
            _callbacksDrained.Reset();
    }

    private void CompleteCallback()
    {
        lock (_captureGate)
        {
            // Late/duplicate completions must be harmless; never drive the counter below zero.
            if (_callbacksInFlight > 0)
                _callbacksInFlight--;
            if (_callbacksInFlight == 0)
                _callbacksDrained.Set();
        }
    }

    private bool WaitForCallbacks(TimeSpan timeout)
    {
        if (Volatile.Read(ref _callbacksInFlight) == 0)
            return true;
        return _callbacksDrained.Wait(timeout) && Volatile.Read(ref _callbacksInFlight) == 0;
    }

    private void ReleaseBuffers(List<CaptureBuffer> buffers, IntPtr device, List<string> warnings)
    {
        if (Volatile.Read(ref _callbacksInFlight) != 0)
        {
            warnings.Add("buffers retained: callbacks still in flight");
            return;
        }
        var size = (uint)Marshal.SizeOf<WAVEHDR>();
        foreach (var buffer in buffers)
        {
            if (device != IntPtr.Zero && buffer.Prepared)
                RecordWarning(waveInUnprepareHeader(device, buffer.Header, size), "unprepare", warnings);
            if (buffer.Header != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(buffer.Header);
                buffer.Header = IntPtr.Zero;
            }
            if (buffer.Pin.IsAllocated)
                buffer.Pin.Free();
            buffer.Prepared = false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception)
        {
            // Best-effort partial-file cleanup.
        }
    }

    private static void Check(uint result, string operation)
    {
        if (result != MMSYSERR_NOERROR)
            throw new InvalidOperationException($"winmm {operation} failed: {Describe(result)}");
    }
}
