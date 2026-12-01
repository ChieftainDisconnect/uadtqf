// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Entities.Concrete.Options;

/// <summary>
/// Where the app keeps its files. Set once by the shell at start-up.
/// <paramref name="QuarantineRoot"/> fixes the quarantine folder (tests); null puts it on each item's own drive.
/// </summary>
public sealed record AppOptions(string DataDir, string? QuarantineRoot = null)
{
    public string SettingsFile => Path.Combine(DataDir, "settings.json");
    public string HistoryFile => Path.Combine(DataDir, "history.json");
    public string StateFile => Path.Combine(DataDir, "state.json");
    public string ErrorLogFile => Path.Combine(DataDir, "errors.log");
    public string SecretFile => Path.Combine(DataDir, "smtp.secret");
}
