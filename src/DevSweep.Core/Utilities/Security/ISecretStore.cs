// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Security;

/// <summary>Keeps one secret out of the settings file, in a store the operating system protects.</summary>
public interface ISecretStore
{
    string? Get();

    /// <summary>Stores the value; null or empty removes it.</summary>
    void Set(string? value);
}
