using System.Text;

namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Strict UTF-8 (no BOM) text writes with a unique temporary file, write-through flush,
/// atomic replacement, and temp cleanup. Shared by Core text exports; WAV writing and the
/// backup safety-copy hashing/copy behavior are intentionally out of scope.
/// </summary>
public static class AtomicFile
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Atomically writes <paramref name="content"/> as UTF-8 without a BOM.</summary>
    public static void WriteAllTextUtf8NoBom(string destinationPath, string content)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("A destination path is required.", nameof(destinationPath));
        ArgumentNullException.ThrowIfNull(content);

        var destination = Path.GetFullPath(destinationPath);
        var directory = Path.GetDirectoryName(destination);
        if (string.IsNullOrEmpty(directory))
            throw new ArgumentException("Destination path has no parent directory.", nameof(destinationPath));
        Directory.CreateDirectory(directory);

        var temporary = Path.Combine(directory, $".{Path.GetFileName(destination)}.{Guid.NewGuid():N}.tmp");
        try
        {
            var bytes = StrictUtf8.GetBytes(content);
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                       8192, FileOptions.WriteThrough))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
            }

            // On Windows this is an atomic replace, so readers never see a partial file.
            File.Move(temporary, destination, overwrite: true);
        }
        catch
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); } catch { /* best effort */ }
            throw;
        }
    }
}
