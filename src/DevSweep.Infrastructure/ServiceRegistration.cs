// free signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Utilities.Logging;
using DevSweep.Entities.Concrete.Options;
using DevSweep.Infrastructure.Logging;
using DevSweep.Infrastructure.Mail;
using DevSweep.Infrastructure.Monitoring;
using DevSweep.Infrastructure.Security;
using Microsoft.Extensions.DependencyInjection;

namespace DevSweep.Infrastructure;

public static class ServiceRegistration
{
    /// <summary>The outside world: load readings, SMTP, the OS secret store and the error log.</summary>
    public static IServiceCollection AddInfrastructureRegistration(this IServiceCollection services, AppOptions options)
    {
        services.AddSingleton<ISystemMonitor>(_ => SystemMonitorFactory.Create());
        services.AddSingleton<IProcessMonitor, ProcessMonitor>();
        services.AddSingleton<IMailSender, SmtpMailSender>();
        services.AddSingleton<ISecretStore>(_ => SecretStoreFactory.Create(options.SecretFile));
        services.AddSingleton<IErrorLogger>(_ => new FileErrorLogger(options.ErrorLogFile));
        return services;
    }
}
