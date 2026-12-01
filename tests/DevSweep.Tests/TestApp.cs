// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using DevSweep.Host.DependencyResolvers;
using Microsoft.Extensions.DependencyInjection;

namespace DevSweep.Tests;

/// <summary>
/// The app's real service registration on a temporary data folder, with a fixed quarantine folder and
/// the given desktop, Documents and Downloads. <paramref name="configure"/> may replace services.
/// </summary>
public sealed class TestApp : IDisposable
{
    private readonly ServiceProvider _services;

    private TestApp(ServiceProvider services) => _services = services;

    public static TestApp Create(TempDir t, FolderAnalyzer.Folders folders, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection().AddClearo(new AppOptions(t.Sub("data"), t.Sub("q", Quarantine.FolderName)), folders);
        configure?.Invoke(services);
        return new TestApp(services.BuildServiceProvider());
    }

    public ISettingsService Settings => _services.GetRequiredService<ISettingsService>();
    public IScanService Scans => _services.GetRequiredService<IScanService>();
    public ICleanupService Cleanup => _services.GetRequiredService<ICleanupService>();
    public IDiskService Disk => _services.GetRequiredService<IDiskService>();
    public IHistoryService History => _services.GetRequiredService<IHistoryService>();
    public IScanStateService State => _services.GetRequiredService<IScanStateService>();

    /// <summary>Runs a scan and returns its result; fails the test when the scan fails.</summary>
    public async Task<ScanResult> ScanAsync()
    {
        var result = await Scans.ScanAsync(null, CancellationToken.None);
        Assert.True(result.Success, result.Message);
        return result.Data;
    }

    public void Dispose() => _services.Dispose();
}

/// <summary>Gives the Xcode scanner the tests build, with a fake home folder and canned simctl output.</summary>
public sealed class TestXcodeScannerFactory(Func<AppSettings, XcodeScanner?> create) : IXcodeScannerFactory
{
    public XcodeScanner? Create(AppSettings settings) => create(settings);
}
