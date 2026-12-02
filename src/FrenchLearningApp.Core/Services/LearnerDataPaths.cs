namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Single source of truth for the learner database location. Used by the default
/// <see cref="SqliteLearnerStore"/> constructor and by startup recovery so both agree
/// on which file to check.
/// </summary>
public static class LearnerDataPaths
{
    /// <summary>Environment variable that redirects all learner data to a portable folder.</summary>
    public const string DataDirectoryOverrideVariable = "FRENCH_LEARNING_DATA_DIR";

    public const string DatabaseFileName = "learner.db";

    /// <summary>
    /// Returns the absolute database path: <c>$FRENCH_LEARNING_DATA_DIR/learner.db</c> when
    /// that override is set, otherwise <c>%LOCALAPPDATA%/FrenchLearningApp/learner.db</c>.
    /// </summary>
    public static string ResolveDatabasePath()
    {
        var overrideDirectory = Environment.GetEnvironmentVariable(DataDirectoryOverrideVariable);
        if (!string.IsNullOrWhiteSpace(overrideDirectory))
        {
            ValidateOverride(overrideDirectory);
            return Path.GetFullPath(Path.Combine(overrideDirectory, DatabaseFileName));
        }

        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(local))
            local = Path.GetTempPath();
        return Path.GetFullPath(Path.Combine(local, "FrenchLearningApp", DatabaseFileName));
    }

    private static void ValidateOverride(string directory)
    {
        if (!Path.IsPathFullyQualified(directory))
            throw new InvalidOperationException(
                $"{DataDirectoryOverrideVariable} must be an absolute local path, not a relative path: '{directory}'.");

        var full = Path.GetFullPath(directory);
        if (full.StartsWith("\\\\", StringComparison.Ordinal) || full.StartsWith("//", StringComparison.Ordinal) ||
            (Uri.TryCreate(full, UriKind.Absolute, out var uri) && uri.IsUnc))
            throw new InvalidOperationException(
                $"{DataDirectoryOverrideVariable} must be a local path; UNC paths are not supported: '{directory}'.");

        // A reparse point anywhere in the path chain could redirect learner data outside
        // the chosen folder; reject the whole override rather than following it.
        for (var current = full; current is not null; current = Directory.GetParent(current)?.FullName)
        {
            if (!Directory.Exists(current))
                continue;
            FileAttributes attributes;
            try
            {
                attributes = File.GetAttributes(current);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException(
                    $"{DataDirectoryOverrideVariable} could not be verified: '{current}'. {ex.Message}", ex);
            }
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException(
                    $"{DataDirectoryOverrideVariable} must not contain a reparse point: '{current}'.");
        }
    }
}
