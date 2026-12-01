// free signals: https://194-242-56-10.sslip.io/m/gh
﻿using System.IO;
using System.Windows;
using DevSweep.Business.Abstract;
using DevSweep.Core.Utilities.Logging;
using DevSweep.Entities.Concrete.Options;
using DevSweep.Host.DependencyResolvers;
using Microsoft.Extensions.DependencyInjection;

namespace DevSweep.App;

public partial class App : Application
{
    public static AppOptions Options { get; } =
        new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DevSweep"));

    /// <summary>Every service of the app, built once at start-up (see Host/DependencyResolvers).</summary>
    public static ServiceProvider Services { get; private set; } = null!;

    public static ISettingsService Settings => Services.GetRequiredService<ISettingsService>();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Services = ServiceRegistration.BuildClearo(Options);
        // Quarantine items past their retention period are deleted for good, off the UI thread.
        _ = Task.Run(() =>
        {
            try { Services.GetRequiredService<IHistoryService>().PurgeExpired(); }
            catch (Exception ex) { Services.GetRequiredService<IErrorLogger>().Log(ex, "purge"); }
        });
        new MainWindow().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Services.Dispose();
        base.OnExit(e);
    }
}
