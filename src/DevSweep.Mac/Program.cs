// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using DevSweep.Business.Abstract;
using DevSweep.Core.Utilities.IO;
using DevSweep.Core.Utilities.Logging;
using DevSweep.Entities.Concrete.Options;
using DevSweep.Host;
using DevSweep.Host.DependencyResolvers;
using Microsoft.Extensions.DependencyInjection;
using Photino.NET;

namespace DevSweep.Mac;

internal static class Program
{
    private const string Scheme = "app";
    private const string StartUrl = Scheme + "://localhost/index.html";

    [STAThread]
    private static void Main()
    {
        // Same place macOS apps keep their data; settings, results and history live here.
        var dataDir = Path.Combine(PathUtil.Home, "Library", "Application Support", "Clearo");
        using var services = ServiceRegistration.BuildClearo(new AppOptions(dataDir));

        // Quarantine items past their retention period are deleted for good, off the UI thread.
        _ = Task.Run(() =>
        {
            try { services.GetRequiredService<IHistoryService>().PurgeExpired(); }
            catch (Exception ex) { services.GetRequiredService<IErrorLogger>().Log(ex, "purge"); }
        });

        var debug = Environment.GetEnvironmentVariable("DEVSWEEP_DEBUG") == "1";
        var devUrl = Environment.GetEnvironmentVariable("DEVSWEEP_DEV_URL");
        // In the .app the UI sits in Contents/Resources; next to the program when run with "dotnet run".
        var root = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "..", "Resources", "wwwroot"),
            Path.Combine(AppContext.BaseDirectory, "wwwroot"),
        }.Select(Path.GetFullPath).FirstOrDefault(d => File.Exists(Path.Combine(d, "index.html")))
            ?? Path.Combine(AppContext.BaseDirectory, "wwwroot");

        var window = new PhotinoWindow()
            .SetTitle("Clearo")
            .SetUseOsDefaultSize(false)
            .SetSize(1360, 900)
            .SetMinSize(1000, 680)
            .Center()
            .SetDevToolsEnabled(debug)
            .SetContextMenuEnabled(debug);

        var shell = new MacShell(window);
        using var bridge = new BridgeHost(services, shell);
        window.RegisterWebMessageReceivedHandler((_, message) =>
        {
            shell.MarkPageReady();
            _ = bridge.HandleAsync(message);
        });

        if (string.IsNullOrWhiteSpace(devUrl))
        {
            if (!File.Exists(Path.Combine(root, "index.html")))
            {
                window.LoadRawString("<p style='font:14px -apple-system;padding:24px'>Arayüz dosyaları bulunamadı (wwwroot). ui klasöründe <code>npm run build</code> çalıştır.</p>");
            }
            else
            {
                window.RegisterCustomSchemeHandler(Scheme, (object _, string _, string url, out string contentType) => StaticFiles.Serve(root, url, out contentType));
                window.Load(new Uri(StartUrl));
            }
        }
        else
        {
            window.Load(new Uri(devUrl.Trim()));
        }

        window.WaitForClose();
    }
}
