using System;
using System.IO;
using System.Runtime.InteropServices;
using FrenchLearningApp.Core.Services;

namespace FrenchLearningApp.Services.Diagnostics;

/// <summary>Console + data-root file reporter for the durable command-line diagnostics.</summary>
internal static class DiagnosticOutput
{
    private static readonly object Gate = new();

    static DiagnosticOutput()
    {
        try
        {
            AttachConsole(-1);
        }
        catch (Exception)
        {
            // A WinExe may have no parent console; the log file remains authoritative.
        }

        try
        {
            var databasePath = LearnerDataPaths.ResolveDatabasePath();
            var dataRoot = Path.GetDirectoryName(databasePath);
            if (!string.IsNullOrWhiteSpace(dataRoot) && HasNoReparseAncestor(dataRoot))
            {
                var candidate = Path.Combine(Path.GetFullPath(dataRoot), "diagnostics.log");
                if (File.Exists(candidate) &&
                    (File.GetAttributes(candidate) & FileAttributes.ReparsePoint) != 0)
                    return; // Never follow or delete an existing log link; stay console-only.
                Directory.CreateDirectory(Path.GetDirectoryName(candidate)!);
                File.WriteAllText(candidate, $"French Learning diagnostic — {DateTime.Now:O}{Environment.NewLine}");
                LogPath = candidate;
                return;
            }
        }
        catch (Exception)
        {
            // An invalid override or an unsafe folder leaves this reporter console-only.
        }
        LogPath = string.Empty;
    }

    /// <summary>Raw, unredacted path; empty when no safe data-root log could be created.</summary>
    public static string LogPath { get; } = string.Empty;

    public static void WriteLine(string line)
    {
        var text = line ?? string.Empty;
        lock (Gate)
        {
            var written = Redact(text);
            Console.WriteLine(written);
            if (string.IsNullOrEmpty(LogPath))
                return;
            try
            {
                File.AppendAllText(LogPath, written + Environment.NewLine);
            }
            catch (Exception)
            {
                // Reporting must never change the diagnostic result.
            }
        }
    }

    private static bool HasNoReparseAncestor(string path)
    {
        for (var current = Path.GetFullPath(path); current is not null; current = Directory.GetParent(current)?.FullName)
        {
            if (!Directory.Exists(current))
                continue;
            var attributes = File.GetAttributes(current);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                return false;
        }
        return true;
    }

    private static string Redact(string line)
    {
        try
        {
            var dataRoot = Path.GetDirectoryName(LearnerDataPaths.ResolveDatabasePath());
            if (!string.IsNullOrWhiteSpace(dataRoot))
                line = line.Replace(dataRoot, "<data-root>", StringComparison.OrdinalIgnoreCase);
            var contentRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "content"));
            line = line.Replace(contentRoot, "<content-root>", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            // Redaction is best effort; the original line must still be reported.
        }
        return line;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int processId);
}
