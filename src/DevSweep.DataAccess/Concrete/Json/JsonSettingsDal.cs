using DevSweep.DataAccess.Abstract;

namespace DevSweep.DataAccess.Concrete.Json;

public sealed class JsonSettingsDal(AppOptions options)
    : JsonFileRepositoryBase<AppSettings>(options.SettingsFile, JsonDefaults.Options), ISettingsDal
{
    public AppSettings? Get() => Read();

    public void Save(AppSettings settings) => Write(settings);
}
