// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.DataAccess.Abstract;

/// <summary>settings.json.</summary>
public interface ISettingsDal
{
    /// <summary>The saved settings as written, or null when there are none or the file is broken.</summary>
    AppSettings? Get();

    void Save(AppSettings settings);
}
