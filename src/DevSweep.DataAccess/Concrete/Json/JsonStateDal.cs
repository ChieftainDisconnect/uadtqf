// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using DevSweep.DataAccess.Abstract;

namespace DevSweep.DataAccess.Concrete.Json;

public sealed class JsonStateDal(AppOptions options)
    : JsonFileRepositoryBase<SavedState>(options.StateFile, JsonDefaults.Compact), IStateDal
{
    // Bump when a saved shape changes in a way old files cannot be read into.
    // 2: the desktop report became a list of folder reports (desktop, Documents, Downloads).
    public const int CurrentVersion = 2;

    public SavedState? Get() => Read() is { Version: CurrentVersion } state ? state : null;

    public void Save(ScanResult? scan, DiskReport? disk)
    {
        try
        {
            Write(new SavedState(CurrentVersion, scan, disk));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not being able to save the cache must never break a scan or a clean-up.
        }
    }
}
