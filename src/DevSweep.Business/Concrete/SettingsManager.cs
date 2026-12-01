// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Concrete;

public sealed class SettingsManager : ISettingsService
{
    private readonly ISettingsDal _settingsDal;

    public SettingsManager(ISettingsDal settingsDal)
    {
        _settingsDal = settingsDal;
        // A missing or broken file falls back to the defaults; it must not stop the app.
        Current = (settingsDal.Get() ?? SettingsRules.CreateDefault()).Normalize();
    }

    public AppSettings Current { get; private set; }

    public IDataResult<AppSettings> Get() => new SuccessDataResult<AppSettings>(Current);

    public IDataResult<AppSettings> Save(AppSettings settings)
    {
        Current = settings.Normalize();
        _settingsDal.Save(Current);
        return new SuccessDataResult<AppSettings>(Current);
    }

    public IDataResult<AppSettings> SetTheme(string theme)
    {
        var s = Current;
        s.Theme = theme;
        return Save(s);
    }
}
