// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Abstract;

/// <summary>Builds the Xcode scanner. Null where Xcode cannot exist (anything but macOS). Tests give their own.</summary>
public interface IXcodeScannerFactory
{
    XcodeScanner? Create(AppSettings settings);
}
