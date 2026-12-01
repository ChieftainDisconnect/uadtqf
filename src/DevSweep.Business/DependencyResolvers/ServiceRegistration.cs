// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using DevSweep.Business.Concrete;
using DevSweep.DataAccess.Concrete.Json;
using Microsoft.Extensions.DependencyInjection;

namespace DevSweep.Business.DependencyResolvers;

public static class ServiceRegistration
{
    /// <summary>
    /// Every manager and data access class. All are singletons: there is one window and one set of results,
    /// and <see cref="IScanStateService"/> holds the shared state behind one lock.
    /// </summary>
    /// <param name="folders">The desktop, Documents and Downloads to organise; the user's own folders when null.</param>
    public static IServiceCollection AddBusinessRegistration(this IServiceCollection services, FolderAnalyzer.Folders? folders = null)
    {
        // DataAccess
        services.AddSingleton<ISettingsDal, JsonSettingsDal>();
        services.AddSingleton<IHistoryDal, JsonHistoryDal>();
        services.AddSingleton<IStateDal, JsonStateDal>();

        // Business
        services.AddSingleton<ISettingsService, SettingsManager>();
        services.AddSingleton<IScanStateService, ScanStateManager>();
        services.AddSingleton<IHistoryService, HistoryManager>();
        services.AddSingleton<IScanService, ScanManager>();
        services.AddSingleton<ICleanupService, CleanupManager>();
        services.AddSingleton<IDiskService, DiskManager>();
        services.AddSingleton<IAlertService, AlertManager>();
        services.AddSingleton<IMetricsService, MetricsManager>();
        services.AddSingleton<IXcodeScannerFactory, XcodeScannerFactory>();

        // Helpers without an interface
        services.AddSingleton<Quarantine>();
        services.AddSingleton(folders ?? FolderAnalyzer.Folders.FromSystem());
        return services;
    }
}
