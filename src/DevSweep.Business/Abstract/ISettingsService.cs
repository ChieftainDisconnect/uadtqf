// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Abstract;

public interface ISettingsService
{
    /// <summary>The settings in use, for other services. Change them only through <see cref="Save"/>.</summary>
    AppSettings Current { get; }

    IDataResult<AppSettings> Get();

    /// <summary>Clamps and saves the settings. Scan roots that no longer exist are dropped.</summary>
    IDataResult<AppSettings> Save(AppSettings settings);

    /// <summary>light | dark | system.</summary>
    IDataResult<AppSettings> SetTheme(string theme);
}
