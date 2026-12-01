// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Concrete;

/// <summary>The real Xcode scanner on macOS; nothing elsewhere.</summary>
public sealed class XcodeScannerFactory : IXcodeScannerFactory
{
    public XcodeScanner? Create(AppSettings settings) =>
        OperatingSystem.IsMacOS() ? new XcodeScanner(settings, PathUtil.Home, new ProcessCommandRunner()) : null;
}
