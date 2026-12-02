using System.Text.Json;
using System.Text.Json.Serialization;

namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Single canonical JSON options factory for backup envelopes. Export and restore must use
/// the same options so the payload hash stays stable; WPF smoke diagnostics may call this
/// factory to deserialize backup files byte-compatibly. The settings are unchanged from
/// the original inline options, so existing backup bytes remain valid.
/// </summary>
public static class BackupJson
{
    public static JsonSerializerOptions CreateOptions() => new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };
}
