// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevSweep.Core.Utilities.Serialization;

/// <summary>The JSON settings for every file the app writes and every message to the UI.</summary>
public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Same as <see cref="Options"/> without indentation, for larger files such as the saved state.</summary>
    public static readonly JsonSerializerOptions Compact = new(Options) { WriteIndented = false };
}
