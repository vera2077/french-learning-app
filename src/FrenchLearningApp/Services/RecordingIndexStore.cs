using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FrenchLearningApp.Core.Services;

namespace FrenchLearningApp.Services;

internal sealed record RecordingEntry(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("createdAt")] DateTime CreatedAt,
    [property: JsonPropertyName("durationSeconds")] double DurationSeconds,
    [property: JsonPropertyName("taskId")] string TaskId,
    [property: JsonPropertyName("fileName")] string FileName);

internal sealed record RecordingIndexFile(
    [property: JsonPropertyName("formatVersion")] int FormatVersion,
    [property: JsonPropertyName("entries")] IReadOnlyList<RecordingEntry> Entries);

/// <summary>
/// Strict allowlist for local speech recordings. Recordings live under the learner data root and
/// are deliberately absent from content hashes and JSON backups.
/// </summary>
internal sealed class RecordingIndexStore
{
    internal const int MaxFileBytes = 5 * 1024 * 1024;
    internal const int MaxFileNameLength = 120;
    internal const int MaxDurationSeconds = 60;

    private const int FormatVersion = 1;
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _directory;

    internal RecordingIndexStore(string recordingsDirectory)
    {
        _directory = Path.GetFullPath(recordingsDirectory);
        IndexPath = Path.Combine(_directory, "index.json");
    }

    internal string Directory => _directory;
    internal string IndexPath { get; }

    internal IReadOnlyList<RecordingEntry> Load(out string? notice)
    {
        notice = null;
        System.IO.Directory.CreateDirectory(_directory);
        if (!File.Exists(IndexPath))
            return Array.Empty<RecordingEntry>();
        try
        {
            var file = JsonSerializer.Deserialize<RecordingIndexFile>(
                StrictUtf8.GetString(File.ReadAllBytes(IndexPath)), JsonOptions);
            if (file is null || file.FormatVersion != FormatVersion || file.Entries is null)
            {
                notice = "The recording index is unreadable; no saved recordings are available.";
                return Array.Empty<RecordingEntry>();
            }
            var valid = new List<RecordingEntry>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var utcNow = DateTime.UtcNow;
            foreach (var entry in file.Entries)
            {
                if (entry is null || string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.TaskId) ||
                    string.IsNullOrWhiteSpace(entry.FileName) || entry.FileName.Length > MaxFileNameLength ||
                    !double.IsFinite(entry.DurationSeconds) || entry.DurationSeconds < 0 ||
                    entry.DurationSeconds > MaxDurationSeconds ||
                    entry.CreatedAt.Year < 2000 || entry.CreatedAt > utcNow.AddDays(1) ||
                    !ids.Add(entry.Id) || !names.Add(entry.FileName) ||
                    !IsValidFileName(entry.FileName, out _) || !IsValidWav(entry.FileName, out _))
                {
                    AddNotice(ref notice, "The recording index contained invalid or duplicate entries; those entries were ignored.");
                    continue;
                }
                valid.Add(entry with { CreatedAt = NormalizeUtc(entry.CreatedAt) });
            }
            return valid;
        }
        catch (Exception)
        {
            notice = "The recording index is unreadable; no saved recordings are available.";
            return Array.Empty<RecordingEntry>();
        }
    }

    internal IReadOnlyList<RecordingEntry> Load() => Load(out _);

    internal void Save(IReadOnlyList<RecordingEntry> entries)
    {
        System.IO.Directory.CreateDirectory(_directory);
        var file = new RecordingIndexFile(FormatVersion, entries.ToList());
        WriteAtomic(IndexPath, JsonSerializer.Serialize(file, JsonOptions) + Environment.NewLine);
    }

    internal RecordingEntry Add(string taskId, TimeSpan duration, string fullPath)
    {
        var fileName = Path.GetFileName(fullPath);
        if (!IsValidFileName(fileName, out var error))
            throw new InvalidOperationException(error ?? "Invalid recording file name.");
        var entries = Load().ToList();
        var entry = new RecordingEntry(
            Guid.NewGuid().ToString("N"), DateTime.UtcNow, duration.TotalSeconds, taskId, fileName);
        entries.Add(entry);
        Save(entries);
        return entry;
    }

    internal string Delete(string id)
    {
        var entries = Load().ToList();
        var entry = entries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.Ordinal));
        entries.RemoveAll(e => string.Equals(e.Id, id, StringComparison.Ordinal));
        Save(entries);
        return entry is null ? string.Empty : MoveToDeleted(entry.FileName);
    }

    internal IReadOnlyList<string> DeleteAll()
    {
        var entries = Load().ToList();
        Save(Array.Empty<RecordingEntry>());
        return entries.Select(e => MoveToDeleted(e.FileName)).Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
    }

    /// <summary>
    /// Accepts an index-listed relative WAV name or the resolved absolute path of such a file.
    /// Never accepts traversal, root/UNC paths, symlinks, malformed, oversized, or overlong names.
    /// </summary>
    internal bool TryResolve(string pathOrName, out string fullPath, out string fileName, out string? error)
    {
        fullPath = string.Empty;
        fileName = string.Empty;
        error = null;
        if (string.IsNullOrWhiteSpace(pathOrName))
        {
            error = "No recording was selected.";
            return false;
        }

        var candidate = pathOrName.Trim();
        if (Path.IsPathRooted(candidate) || candidate.Contains('/') || candidate.Contains('\\'))
        {
            string resolved;
            try
            {
                resolved = Path.GetFullPath(candidate);
            }
            catch (Exception)
            {
                error = "The recording path is invalid.";
                return false;
            }
            var prefix = _directory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!resolved.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                error = "The recording is outside the local recordings folder.";
                return false;
            }
            fileName = Path.GetFileName(resolved);
        }
        else
        {
            fileName = candidate;
        }

        if (!IsValidFileName(fileName, out error))
            return false;
        var selectedName = fileName;
        if (!Load().Any(e => string.Equals(e.FileName, selectedName, StringComparison.OrdinalIgnoreCase)))
        {
            error = "The recording is not listed in the local index.";
            return false;
        }
        fullPath = Path.Combine(_directory, fileName);
        return true;
    }

    internal bool IsValidFileName(string? fileName, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > MaxFileNameLength)
        {
            error = "The recording name is missing or too long.";
            return false;
        }
        if (Path.IsPathRooted(fileName) || fileName.Contains(':') ||
            fileName.StartsWith("\\\\", StringComparison.Ordinal) || fileName.StartsWith("//", StringComparison.Ordinal))
        {
            error = "Recording paths must be relative file names.";
            return false;
        }
        var parts = fileName.Split('/', '\\');
        if (parts.Length != 1 || parts[0] is "." or ".." ||
            !fileName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
        {
            error = "Only simple relative .wav file names are accepted.";
            return false;
        }
        string full;
        try
        {
            full = Path.GetFullPath(Path.Combine(_directory, fileName));
        }
        catch (Exception)
        {
            error = "The recording path is invalid.";
            return false;
        }
        var prefix = _directory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            error = "The recording is outside the local recordings folder.";
            return false;
        }
        if (!File.Exists(full))
        {
            error = "The recording file is missing.";
            return false;
        }
        var info = new FileInfo(full);
        if (info.Length > MaxFileBytes)
        {
            error = "The recording is too large.";
            return false;
        }
        for (var node = new DirectoryInfo(_directory); node is not null; node = node.Parent)
        {
            if ((node.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                error = "The recordings folder contains a symbolic link.";
                return false;
            }
            if (string.Equals(node.FullName.TrimEnd(Path.DirectorySeparatorChar),
                    Path.GetPathRoot(full)?.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                break;
        }
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            error = "The recording file is a symbolic link.";
            return false;
        }
        return true;
    }

    internal static void WriteWav(string path, System.IO.Stream pcm, TimeSpan duration)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 8192, FileOptions.WriteThrough);
        using var writer = new BinaryWriter(file, Encoding.ASCII, leaveOpen: true);
        var dataBytes = checked((int)pcm.Length);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + dataBytes);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1); // PCM
        writer.Write((short)1); // mono
        writer.Write(16000);
        writer.Write(32000); // byte rate
        writer.Write((short)2); // block align
        writer.Write((short)16); // bits per sample
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(dataBytes);
        pcm.Position = 0;
        pcm.CopyTo(file);
        writer.Flush();
        file.Flush(flushToDisk: true);
        _ = duration;
    }

    private string MoveToDeleted(string fileName)
    {
        if (!IsValidFileName(fileName, out _))
            return string.Empty;
        var folder = Path.Combine(_directory, $".deleted-{DateTime.UtcNow:yyyyMMdd-HHmmss}");
        System.IO.Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, fileName);
        try
        {
            File.Move(Path.Combine(_directory, fileName), target, overwrite: true);
        }
        catch (Exception)
        {
            return folder; // still report the retained folder even if the file was already gone
        }
        return target;
    }

    private static void AddNotice(ref string? notice, string message)
        => notice = string.IsNullOrWhiteSpace(notice) ? message : $"{notice} {message}";

    /// <summary>Verifies RIFF/WAVE PCM, 16 kHz, 16-bit mono, and a bounded data duration.</summary>
    private bool IsValidWav(string fileName, out string? error)
    {
        error = null;
        var full = Path.Combine(_directory, fileName);
        try
        {
            using var stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
            var header = new byte[44];
            if (stream.Read(header, 0, header.Length) != header.Length ||
                Encoding.ASCII.GetString(header, 0, 4) != "RIFF" ||
                Encoding.ASCII.GetString(header, 8, 4) != "WAVE" ||
                Encoding.ASCII.GetString(header, 12, 4) != "fmt " ||
                Encoding.ASCII.GetString(header, 36, 4) != "data")
            {
                error = "The recording is not a valid WAV file.";
                return false;
            }
            var format = BitConverter.ToUInt16(header, 20);
            var channels = BitConverter.ToUInt16(header, 22);
            var sampleRate = BitConverter.ToUInt32(header, 24);
            var bits = BitConverter.ToUInt16(header, 34);
            var dataLength = BitConverter.ToUInt32(header, 40);
            if (format != 1 || channels != 1 || sampleRate != 16000 || bits != 16 || dataLength == 0)
            {
                error = "The recording must be 16 kHz, 16-bit mono PCM WAV.";
                return false;
            }
            if (dataLength > MaxFileBytes || stream.Length > MaxFileBytes ||
                dataLength / (double)(16000 * 2) > MaxDurationSeconds)
            {
                error = "The recording data is too large or too long.";
                return false;
            }
            return true;
        }
        catch (Exception)
        {
            error = "The recording could not be inspected as WAV audio.";
            return false;
        }
    }

    private static DateTime NormalizeUtc(DateTime value)
        => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

    private void WriteAtomic(string path, string content)
        => AtomicFile.WriteAllTextUtf8NoBom(path, content);
}
