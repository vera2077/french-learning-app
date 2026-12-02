using System.Globalization;
using Microsoft.Data.Sqlite;

namespace FrenchLearningApp.Core.Services;

/// <summary>Outcome of a startup database health check.</summary>
/// <param name="WasQuarantined">True only when the main database file was moved aside.</param>
/// <param name="QuarantinedPath">Path of the renamed database file, when it was moved.</param>
/// <param name="Notice">Visible status text for transient failures or quarantine details.</param>
public sealed record DatabaseRecoveryResult(bool WasQuarantined, string? QuarantinedPath, string? Notice);

/// <summary>
/// Startup database health check. Only a confirmed corruption result from
/// <c>PRAGMA quick_check</c> (or a SQLite corruption/not-a-database error) moves files aside;
/// transient lock, I/O, or permission problems never quarantine data. Quarantine is
/// all-or-nothing: sidecars are moved first, the main database last, and any partial move
/// is rolled back so a fresh database cannot inherit stale WAL/SHM files.
/// </summary>
public static class DatabaseRecovery
{
    // SQLite primary result codes for damage, unsupported format, and "not a database".
    private const int SqliteCorrupt = 11;
    private const int SqliteFormat = 24;
    private const int SqliteNotADb = 26;

    public static DatabaseRecoveryResult EnsureHealthy(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
            return new DatabaseRecoveryResult(false, null, "No learner database path was configured; nothing was checked.");

        string full;
        try
        {
            full = Path.GetFullPath(databasePath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return new DatabaseRecoveryResult(false, null, "The learner database location is not valid. No learner data was changed.");
        }

        if (!File.Exists(full))
            return new DatabaseRecoveryResult(false, null, null);

        try
        {
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = full,
                Pooling = false,
                DefaultTimeout = 5
            };
            using var connection = new SqliteConnection(builder.ToString());
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA quick_check;";
            var result = command.ExecuteScalar() as string;
            if (string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            {
                return new DatabaseRecoveryResult(false, null, null);
            }
            if (string.IsNullOrWhiteSpace(result))
                return new DatabaseRecoveryResult(false, null,
                    "The learner database could not be checked. No learner data was changed.");
            // A non-ok quick_check result confirms damage; continue to quarantine below.
        }
        catch (SqliteException ex) when (IsCorruptionCode(ex.SqliteErrorCode))
        {
            // A SQLite corruption/not-a-database error confirms damage; continue below.
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException
                                      or InvalidOperationException or ArgumentException)
        {
            // Lock contention, missing permissions, and I/O faults are transient: never move
            // user files because of them.
            return new DatabaseRecoveryResult(false, null,
                "The learner database could not be checked right now. No learner data was changed.");
        }

        // Confirmed damage only. Clear pooled handles before touching the files so no
        // connection can keep writing into a file that is about to be renamed.
        SqliteConnection.ClearAllPools();
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff'Z'", CultureInfo.InvariantCulture);
        var suffix = $".corrupt-{stamp}";
        var sidecarMoves = new List<(string Original, string Quarantined)>();

        // All-or-nothing: sidecars go first so a fresh database can never inherit a stale
        // WAL/SHM file. If any sidecar cannot move, restore the ones already moved and leave
        // the main database exactly where it was.
        foreach (var path in new[] { full + "-wal", full + "-shm" })
        {
            if (!File.Exists(path))
                continue;
            var quarantinedPath = path + suffix;
            try
            {
                File.Move(path, quarantinedPath);
                sidecarMoves.Add((path, quarantinedPath));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                var rollbackFailures = RollBackSidecars(sidecarMoves);
                var notice = "The learner database could not be opened safely, so the app will not start. " +
                             RollBackStatus(rollbackFailures);
                return new DatabaseRecoveryResult(false, null, notice);
            }
        }

        // The main database moves last; only this success marks the recovery as quarantined.
        var mainQuarantined = full + suffix;
        try
        {
            File.Move(full, mainQuarantined);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            var rollbackFailures = RollBackSidecars(sidecarMoves);
            var notice = "The learner database could not be opened safely, so the app will not start. " +
                         RollBackStatus(rollbackFailures);
            return new DatabaseRecoveryResult(false, null, notice);
        }

        var successNotice = $"The learner database was damaged. It was moved aside and retained at '{mainQuarantined}'. " +
                            "A fresh database will be created.";
        return new DatabaseRecoveryResult(true, mainQuarantined, successNotice);
    }

    private static List<string> RollBackSidecars(List<(string Original, string Quarantined)> moves)
    {
        var failures = new List<string>();
        for (var i = moves.Count - 1; i >= 0; i--)
        {
            var (original, quarantined) = moves[i];
            try
            {
                File.Move(quarantined, original);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failures.Add($"'{Path.GetFileName(original)}': {ex.Message}");
            }
        }
        return failures;
    }

    private static string RollBackStatus(List<string> failures) => failures.Count == 0
        ? "No learner data was changed."
        : "Some sidecar files may remain; no learner data was deleted.";

    private static bool IsCorruptionCode(int code) => code is SqliteCorrupt or SqliteFormat or SqliteNotADb;
}
