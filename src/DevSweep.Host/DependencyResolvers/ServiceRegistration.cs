// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Business.DependencyResolvers;
using DevSweep.Business.Utilities.Scanning;
using DevSweep.Entities.Concrete.Options;
using DevSweep.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace DevSweep.Host.DependencyResolvers;

public static class ServiceRegistration
{
    /// <summary>The whole app: options, Business (with DataAccess) and Infrastructure. Called once by each shell.</summary>
    /// <param name="folders">The folders to organise; the user's desktop, Documents and Downloads when null.</param>
    public static IServiceCollection AddClearo(this IServiceCollection services, AppOptions options, FolderAnalyzer.Folders? folders = null)
    {
        Directory.CreateDirectory(options.DataDir);
        services.AddSingleton(options);
        services.AddBusinessRegistration(folders);
        services.AddInfrastructureRegistration(options);
        return services;
    }

    /// <summary>Builds the service provider for a shell.</summary>
    public static ServiceProvider BuildClearo(AppOptions options) =>
        new ServiceCollection().AddClearo(options).BuildServiceProvider();
}
