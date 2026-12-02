namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Stable version constants shared by content loading, persistence, and backup services.
/// Keep these in sync with the shipped content and application releases; changing a
/// constant is a deliberate compatibility decision, never an incidental edit.
/// </summary>
public static class CoreVersions
{
    /// <summary>Expected schemaVersion of the schema-3 mastery content pack.</summary>
    public const int ContentSchemaVersion = 3;

    /// <summary>Current learner database schema version stored in PRAGMA user_version.
    /// Version 2 adds four accessibility settings columns. This is separate
    /// from the backup envelope and snapshot schema versions, which remain 1.</summary>
    public const int DatabaseSchemaVersion = 2;

    /// <summary>Versioned JSON envelope format written to backup files.</summary>
    public const int BackupFormatVersion = 1;

    /// <summary>Schema version recorded inside a <see cref="Models.BackupSnapshot"/>.</summary>
    public const int BackupSnapshotSchemaVersion = 1;

    /// <summary>Application version used for backup compatibility checks.</summary>
    public const string AppVersion = "1.3.0";
}
