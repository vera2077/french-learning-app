using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Thrown when content cannot be read or parsed. Wraps the underlying file, encoding, or
/// JSON error with the path that caused it so callers can show an actionable message.
/// </summary>
public sealed class ContentLoadException : Exception
{
    public ContentLoadException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>
/// Loads <c>curriculum.json</c> from a supplied content root and exposes a deterministic
/// SHA-256 <see cref="ContentVersion"/> covering the curriculum and every file beneath
/// that root. Any media change therefore changes the version and invalidates backups that
/// were made against the old content. The curriculum is read once at startup; later on-disk
/// tampering is not re-read, so the loaded snapshot and its content version (and therefore
/// backup gating) remain fixed for the lifetime of the service.
/// </summary>
public sealed class ContentService : IContentService
{
    internal const string CurriculumFileName = "curriculum.json";

    // Caps are deliberate and documented: a curriculum file up to 1 MiB, any other file
    // up to 5 MiB, and up to 128 MiB of content in total. The framing below is unchanged.
    private const long MaxCurriculumBytes = 1L * 1024 * 1024;
    private const long MaxFileBytes = 5L * 1024 * 1024;
    private const long MaxTotalBytes = 128L * 1024 * 1024;
    private const int StreamChunkBytes = 64 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _contentRoot;

    /// <summary>Creates the service and immediately loads and fingerprints the content root.</summary>
    public ContentService(string contentRoot)
    {
        if (string.IsNullOrWhiteSpace(contentRoot))
            throw new ArgumentException("A content root is required.", nameof(contentRoot));

        _contentRoot = Path.GetFullPath(contentRoot);
        EnsureNoReparsePointAncestors(_contentRoot, "content root");
        Curriculum = LoadCore();
        ContentVersion = ComputeContentVersion(_contentRoot);
    }

    /// <summary>Absolute root used for content loading and validation at startup.</summary>
    public string ContentRoot => _contentRoot;

    public Curriculum Curriculum { get; }

    public string ContentVersion { get; }

    /// <summary>
    /// Returns the startup-loaded curriculum snapshot. Later disk changes are deliberately not
    /// re-read: backup gating is fixed at startup together with <see cref="ContentVersion"/>.
    /// </summary>
    public Curriculum Load() => Curriculum;

    /// <summary>
    /// Reads, strictly UTF-8 decodes, and deserializes the curriculum manifest and its unit
    /// files. File, encoding, and JSON errors are surfaced as <see cref="ContentLoadException"/>
    /// with clear messages. Structural validation is performed separately by
    /// <see cref="ContentValidator"/>. Called only from the constructor.
    /// </summary>
    private Curriculum LoadCore()
    {
        var path = Path.Combine(_contentRoot, CurriculumFileName);
        // Guard before File.Exists/ReadAllBytes so a symlinked curriculum is never followed.
        EnsureNoReparsePointAncestors(path, "curriculum file");
        if (!File.Exists(path))
            throw new ContentLoadException($"Curriculum file not found: {path}");

        byte[] bytes;
        try
        {
            var length = new FileInfo(path).Length;
            if (length > MaxCurriculumBytes)
                throw new ContentLoadException($"Curriculum file exceeds the 1 MiB limit: {path}");
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new ContentLoadException($"Cannot read curriculum file: {path}", ex);
        }

        string json;
        try
        {
            // throwOnInvalidBytes: true makes malformed UTF-8 a hard, reported failure.
            var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            json = strictUtf8.GetString(bytes);
            if (json.Length > 0 && json[0] == '\uFEFF')
                json = json[1..]; // tolerate a UTF-8 BOM
        }
        catch (DecoderFallbackException ex)
        {
            throw new ContentLoadException($"Curriculum file is not valid UTF-8: {path}", ex);
        }

        CurriculumManifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<CurriculumManifest>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new ContentLoadException($"Curriculum file contains invalid JSON: {path}. {ex.Message}", ex);
        }

        if (manifest is null)
            throw new ContentLoadException($"Curriculum file is empty: {path}");

        if (!string.Equals(manifest.Version, CoreVersions.AppVersion, StringComparison.Ordinal))
            throw new ContentLoadException(
                $"Curriculum manifest version must be '{CoreVersions.AppVersion}' but was '{manifest.Version}'.");
        if (!string.Equals(manifest.MinimumAppVersion, CoreVersions.AppVersion, StringComparison.Ordinal))
            throw new ContentLoadException(
                $"Curriculum manifest minimumAppVersion must be '{CoreVersions.AppVersion}' but was '{manifest.MinimumAppVersion}'.");
        if (manifest.Levels is null)
            throw new ContentLoadException("Curriculum manifest levels are missing.");

        // Hydrate unit summaries into full units from content/units.
        var levels = new List<Level>(manifest.Levels.Count);
        foreach (var level in manifest.Levels)
        {
            if (level is null)
                throw new ContentLoadException("Curriculum manifest contains a null level.");
            if (level.Units is null)
                throw new ContentLoadException($"Curriculum manifest level '{level.Code}' has null units.");

            var units = new List<Unit>();
            foreach (var source in level.Units)
            {
                if (source is null)
                    throw new ContentLoadException($"Curriculum manifest level '{level.Code}' contains a null unit source.");
                var unitPath = ResolveUnitSourcePath(source.SourceFile);
                var unit = LoadUnit(unitPath);
                if (!string.Equals(source.Id, unit.Id, StringComparison.Ordinal))
                    throw new ContentLoadException(
                        $"Unit source '{source.SourceFile}' declares id '{source.Id}' but contains '{unit.Id}'.");
                units.Add(unit);
            }
            levels.Add(new Level(level.Code, level.Title, level.Description, units));
        }

        return new Curriculum(manifest.Title, manifest.SchemaVersion, levels, manifest.Version, manifest.MinimumAppVersion);
    }

    /// <summary>
    /// Resolves a manifest sourceFile to an absolute path under content/units. Rooted paths,
    /// traversal segments, empty segments, and non-JSON files are rejected; an optional
    /// leading "units/" is accepted for authoring convenience.
    /// </summary>
    private string ResolveUnitSourcePath(string? sourceFile)
    {
        if (string.IsNullOrWhiteSpace(sourceFile))
            throw new ContentLoadException("A unit sourceFile is required.");
        if (Path.IsPathRooted(sourceFile))
            throw new ContentLoadException($"Unit sourceFile must be relative: '{sourceFile}'.");

        var normalized = sourceFile.Replace('\\', '/');
        const string unitsPrefix = "units/";
        if (normalized.StartsWith(unitsPrefix, StringComparison.OrdinalIgnoreCase))
            normalized = normalized[unitsPrefix.Length..];
        foreach (var segment in normalized.Split('/'))
        {
            if (segment is ".." or "." or "")
                throw new ContentLoadException($"Unit sourceFile contains an unsafe segment: '{sourceFile}'.");
        }
        if (!string.Equals(Path.GetExtension(normalized), ".json", StringComparison.OrdinalIgnoreCase))
            throw new ContentLoadException($"Unit sourceFile must be a .json file: '{sourceFile}'.");

        var unitsRoot = Path.GetFullPath(Path.Combine(_contentRoot, "units"));
        var full = Path.GetFullPath(Path.Combine(unitsRoot, normalized));
        var relative = Path.GetRelativePath(unitsRoot, full);
        if (Path.IsPathRooted(relative) || relative.StartsWith("..", StringComparison.Ordinal))
            throw new ContentLoadException($"Unit sourceFile escapes content/units: '{sourceFile}'.");
        return full;
    }

    /// <summary>
    /// Reads one unit file with the strict UTF-8/BOM policy, a 5 MiB cap, hidden/system and
    /// reparse rejection, reparse-ancestor guard, and ContentLoadException wrapping.
    /// </summary>
    private static Unit LoadUnit(string path)
    {
        EnsureNoReparsePointAncestors(path, "unit source");
        if (!File.Exists(path))
            throw new ContentLoadException($"Unit source not found: {path}");

        FileAttributes attributes;
        try
        {
            attributes = File.GetAttributes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ContentLoadException($"Cannot read unit source: {path}", ex);
        }
        if ((attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0)
            throw new ContentLoadException($"Unit source is hidden or system and was not loaded: {path}");

        byte[] bytes;
        try
        {
            if (new FileInfo(path).Length > MaxFileBytes)
                throw new ContentLoadException($"Unit source exceeds the 5 MiB limit: {path}");
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new ContentLoadException($"Cannot read unit source: {path}", ex);
        }

        string json;
        try
        {
            var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            json = strictUtf8.GetString(bytes);
            if (json.Length > 0 && json[0] == '\uFEFF')
                json = json[1..];
        }
        catch (DecoderFallbackException ex)
        {
            throw new ContentLoadException($"Unit source is not valid UTF-8: {path}", ex);
        }

        Unit? unit;
        try
        {
            unit = JsonSerializer.Deserialize<Unit>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new ContentLoadException($"Unit source contains invalid JSON: {path}. {ex.Message}", ex);
        }
        if (unit is null)
            throw new ContentLoadException($"Unit source is empty: {path}");
        return unit;
    }

    /// <summary>
    /// Computes a deterministic hash over all files beneath <paramref name="contentRoot"/>.
    /// Files are ordered by their normalized relative path (ordinal comparison). For each
    /// file the UTF-8 relative path, a zero separator, the 8-byte little-endian file length,
    /// and the raw file bytes are appended to a SHA-256 hash. The result is a lowercase
    /// 64-character hex string. Ordering and length framing prevent ambiguous concatenations.
    /// File bytes are streamed in 64 KiB chunks; reparse points are rejected, never followed,
    /// and the documented per-file/total size caps are enforced.
    /// </summary>
    public static string ComputeContentVersion(string contentRoot)
    {
        var root = Path.GetFullPath(contentRoot);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException($"Content root not found: {root}");

        var files = CollectFiles(root);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long total = 0;

        foreach (var file in files)
        {
            try
            {
                Append(hash, Encoding.UTF8.GetBytes(file.Relative));
                Append(hash, new byte[] { 0 });
                var info = new FileInfo(file.Full);
                var limit = string.Equals(file.Relative, CurriculumFileName, StringComparison.OrdinalIgnoreCase)
                    ? MaxCurriculumBytes
                    : MaxFileBytes;
                if (info.Length > limit)
                {
                    var limitName = limit == MaxCurriculumBytes ? "1 MiB curriculum" : "5 MiB per-file";
                    throw new ContentLoadException($"Content file exceeds the {limitName} limit: {file.Relative}");
                }
                total += info.Length;
                if (total > MaxTotalBytes)
                    throw new ContentLoadException("Content root exceeds the 128 MiB total size limit.");

                Append(hash, BitConverter.GetBytes(info.Length));
                using var stream = new FileStream(file.Full, FileMode.Open, FileAccess.Read, FileShare.Read,
                    StreamChunkBytes, FileOptions.SequentialScan);
                var buffer = new byte[StreamChunkBytes];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                    hash.AppendData(buffer, 0, read);
            }
            catch (ContentLoadException)
            {
                throw;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ContentLoadException($"Cannot fingerprint content file: {file.Full}", ex);
            }
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    /// <summary>
    /// Walks the content tree without following reparse points. Hidden/system files are
    /// skipped to match the previous enumeration behavior; reparse points are always rejected.
    /// </summary>
    private static List<(string Full, string Relative)> CollectFiles(string root)
    {
        var result = new List<(string Full, string Relative)>();
        FileAttributes rootAttributes;
        try
        {
            rootAttributes = File.GetAttributes(root);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ContentLoadException($"Cannot inspect content root: {root}", ex);
        }
        if ((rootAttributes & FileAttributes.ReparsePoint) != 0)
            throw new ContentLoadException($"Reparse points are not allowed in the content root: {root}");

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = false,
            AttributesToSkip = 0,
            ReturnSpecialDirectories = false
        };
        Walk(root);
        return result.OrderBy(entry => entry.Relative, StringComparer.Ordinal).ToList();

        void Walk(string directory)
        {
            IEnumerable<FileSystemInfo> entries;
            try
            {
                entries = new DirectoryInfo(directory).EnumerateFileSystemInfos("*", options);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ContentLoadException($"Cannot enumerate content directory: {directory}", ex);
            }

            foreach (var entry in entries)
            {
                FileAttributes attributes;
                try
                {
                    attributes = entry.Attributes;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    throw new ContentLoadException($"Cannot inspect content entry: {entry.FullName}", ex);
                }

                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new ContentLoadException($"Reparse points are not allowed under the content root: {entry.FullName}");
                if ((attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0)
                    continue;

                if ((attributes & FileAttributes.Directory) != 0)
                    Walk(entry.FullName);
                else
                    result.Add((entry.FullName, Path.GetRelativePath(root, entry.FullName).Replace('\\', '/')));
            }
        }
    }

    /// <summary>
    /// Inspects the path and every existing ancestor (including the path itself) and
    /// rejects reparse points before any file/ancestor can be followed. Missing ancestors
    /// are ignored so an absent optional path is still reported by its normal error path.
    /// </summary>
    private static void EnsureNoReparsePointAncestors(string path, string label)
    {
        var full = Path.GetFullPath(path);
        for (var current = full; !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current) ?? string.Empty)
        {
            if (!Directory.Exists(current) && !File.Exists(current))
                continue;

            FileAttributes attributes;
            try
            {
                attributes = File.GetAttributes(current);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ContentLoadException($"Cannot inspect {label} path: {current}", ex);
            }
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new ContentLoadException($"Reparse points are not allowed in the {label} path: {current}");
        }
    }

    private static void Append(IncrementalHash hash, byte[] bytes) => hash.AppendData(bytes);
}
