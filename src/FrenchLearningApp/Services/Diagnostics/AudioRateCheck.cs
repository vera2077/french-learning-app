using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;

namespace FrenchLearningApp.Services.Diagnostics;

/// <summary>
/// Opens a real MP3 through the same AudioPlaybackService/IMFMediaEngine used by the UI,
/// then measures Position progression at 0.75 and 1.25. Nonzero exit on any media failure.
/// </summary>
internal static class AudioRateCheck
{
    public static int Run(string? argument)
    {
        if (string.IsNullOrWhiteSpace(argument))
        {
            DiagnosticOutput.WriteLine("FAIL: --audio-rate-check needs an MP3 path.");
            return 2;
        }
        var path = Path.GetFullPath(argument);
        if (!File.Exists(path))
        {
            DiagnosticOutput.WriteLine($"FAIL: MP3 not found: {path}");
            return 2;
        }

        var events = new List<string>();
        var failed = false;
        string? failure = null;
        var service = new AudioPlaybackService(AppContext.BaseDirectory, allowAbsoluteFiles: true);
        EventHandler<string> onFailed = (_, message) =>
        {
            failed = true;
            failure ??= message;
            events.Add($"MediaFailed: {message}");
        };
        service.MediaFailed += onFailed;

        try
        {
            DiagnosticOutput.WriteLine($"CHECK audio-rate: {path}");
            if (!service.Open(path))
            {
                DiagnosticOutput.WriteLine($"FAIL: {failure ?? service.StatusText}");
                return 1;
            }
            PumpUntil(() => service.HasSource || failed, TimeSpan.FromSeconds(15));
            foreach (var line in events)
                DiagnosticOutput.WriteLine($"  {line}");
            if (failed || !service.HasSource)
            {
                DiagnosticOutput.WriteLine($"FAIL: MP3 did not open: {failure ?? service.StatusText}");
                return 1;
            }
            DiagnosticOutput.WriteLine("  MediaOpened: true (IMFMediaEngine LOADEDMETADATA/CANPLAY)");

            var duration = service.NaturalDuration;
            DiagnosticOutput.WriteLine($"  NaturalDuration: {(duration.HasValue ? duration.Value.ToString(@"mm\:ss\.fff") : "unavailable")}");
            if (!duration.HasValue || duration.Value < TimeSpan.FromSeconds(2))
            {
                DiagnosticOutput.WriteLine("FAIL: NaturalDuration is missing or shorter than two seconds.");
                return 1;
            }

            // Short bundled clips can reach end-of-stream quickly; keep the sample long enough
            // to measure but short enough to avoid an EOS position jump.
            var window = TimeSpan.FromMilliseconds(Math.Min(600, duration.Value.TotalMilliseconds / 4));
            var measurements = new List<(double Rate, double Measured)>();
            foreach (var rate in new[] { 0.75, 1.25 })
            {
                service.SetRate(rate);
                var priorPosition = service.Position;
                service.Replay();
                PumpUntil(() => !service.ReplaySeekPending || failed, TimeSpan.FromSeconds(6));
                if (failed)
                {
                    DiagnosticOutput.WriteLine($"FAIL: media failure during replay seek: {failure}");
                    return 1;
                }
                if (service.ReplaySeekPending)
                {
                    DiagnosticOutput.WriteLine("FAIL: Replay seek did not complete (no SEEKED event).");
                    return 1;
                }
                var resetPosition = service.Position;
                if (resetPosition > TimeSpan.FromMilliseconds(400))
                {
                    DiagnosticOutput.WriteLine($"FAIL: Replay did not reset position ({resetPosition.TotalSeconds:F3}s).");
                    return 1;
                }
                DiagnosticOutput.WriteLine($"  replay reset: prior={priorPosition.TotalSeconds:F3}s, after={resetPosition.TotalSeconds:F3}s");
                PumpUntil(() => service.Position > TimeSpan.FromMilliseconds(150) || failed, TimeSpan.FromSeconds(8));
                var start = service.Position;
                var clock = Stopwatch.StartNew();
                Pump(window);
                clock.Stop();
                var elapsed = clock.Elapsed.TotalSeconds;
                var delta = (service.Position - start).TotalSeconds;
                service.Pause();
                var measured = elapsed > 0 ? delta / elapsed : 0;
                measurements.Add((rate, measured));
                DiagnosticOutput.WriteLine($"  rate {rate:0.##}: SpeedRatio={service.SpeedRatio:0.##}, engineRate={service.EnginePlaybackRate:0.##}, {delta:F3}s in {elapsed:F3}s => {measured:F2}x");
                if (failed)
                {
                    DiagnosticOutput.WriteLine($"FAIL: media failure during playback: {failure}");
                    return 1;
                }
                if (Math.Abs(service.SpeedRatio - rate) > 0.001)
                {
                    DiagnosticOutput.WriteLine("FAIL: service did not report the requested SpeedRatio.");
                    return 1;
                }
                if (measured <= 0.25 || measured > rate * 2.0)
                {
                    DiagnosticOutput.WriteLine("FAIL: position did not progress at a plausible rate.");
                    return 1;
                }
            }

            var slow = measurements[0].Measured;
            var fast = measurements[1].Measured;
            if (fast <= slow * 1.15)
            {
                DiagnosticOutput.WriteLine("FAIL: 1.25x did not advance faster than 0.75x.");
                return 1;
            }
            DiagnosticOutput.WriteLine("PASS audio-rate: Media Foundation opened the MP3, no MediaFailed, 1.25x advanced faster than 0.75x.");
            return 0;
        }
        catch (Exception ex)
        {
            DiagnosticOutput.WriteLine($"FAIL: audio-rate check threw {ex.GetType().Name}: {ex.Message}");
            return 1;
        }
        finally
        {
            service.MediaFailed -= onFailed;
            try
            {
                service.Close();
                service.Dispose();
            }
            catch (Exception)
            {
                // Teardown must not hide the result.
            }
        }
    }

    private static void PumpUntil(Func<bool> done, TimeSpan timeout)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(25) };
        var clock = Stopwatch.StartNew();
        timer.Tick += (_, _) =>
        {
            if (done() || clock.Elapsed >= timeout)
            {
                timer.Stop();
                frame.Continue = false;
            }
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static void Pump(TimeSpan duration) => PumpUntil(() => false, duration);
}
