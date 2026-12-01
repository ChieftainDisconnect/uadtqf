// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using System.Text.Json;
using System.Text.Json.Nodes;
using DevSweep.Core.Utilities.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace DevSweep.Host;

/// <summary>
/// JSON message bridge between the React UI and the services, shared by the Windows and macOS shells.
/// Request: { id, method, params }. Reply: { id, result } or { id, error }. Event: { event, data }.
/// The UI sends ids from the last scan, never paths, except pickFolder which uses a native dialog.
/// Methods are answered by the controllers in Controllers/ (see <see cref="BridgeRouter"/>).
/// </summary>
public sealed class BridgeHost : IBridgeClient, IDisposable
{
    private readonly IHostShell _shell;
    private readonly IMetricsService _metrics;
    private readonly IDiskService _disk;
    private readonly IAlertService _alerts;
    private readonly IErrorLogger _log;
    private readonly BridgeRouter _router;
    private readonly Timer _metricsTimer;
    private int _ticking;

    public BridgeHost(IServiceProvider services, IHostShell shell)
    {
        _shell = shell;
        _metrics = services.GetRequiredService<IMetricsService>();
        _disk = services.GetRequiredService<IDiskService>();
        _alerts = services.GetRequiredService<IAlertService>();
        _log = services.GetRequiredService<IErrorLogger>();
        _router = new BridgeRouter(services, shell, this);
        _alerts.StatusChanged += OnAlertStatus;
        // Live load once a second: it feeds the e-mail alerts always and the dashboard while the window is shown.
        _metricsTimer = new Timer(_ => Tick(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    private void OnAlertStatus(DevSweep.Entities.Concrete.Alerts.AlertStatus status) => PostEvent("alertStatus", status);

    private void Tick()
    {
        // A slow reading must not overlap the next one.
        if (Interlocked.Exchange(ref _ticking, 1) == 1) return;
        try
        {
            var sample = _metrics.Sample();
            if (_shell.IsMinimized) return;
            PostEvent("metrics", new { system = sample, drives = _disk.GetDrives().Data });
        }
        catch (Exception ex)
        {
            _log.Log(ex);
        }
        finally
        {
            Volatile.Write(ref _ticking, 0);
        }
    }

    /// <summary>Handles one message from the page and posts the reply.</summary>
    public async Task HandleAsync(string json)
    {
        string? id = null;
        try
        {
            var msg = JsonNode.Parse(json)?.AsObject();
            id = msg?["id"]?.GetValue<string>();
            var method = msg?["method"]?.GetValue<string>() ?? "";
            var p = msg?["params"] as JsonObject ?? [];
            // Off the UI thread: big results (a whole scan) are built and serialised in the background,
            // so the window never stalls while the page waits for an answer.
            await Task.Run(async () =>
            {
                var result = await _router.InvokeAsync(method, p);
                if (result.Success) Post(new { id, result = BridgeRouter.DataOf(result) });
                else Post(new { id, error = result.Message });
            });
        }
        catch (Exception ex)
        {
            _log.Log(ex);
            Post(new { id, error = ex is InvalidOperationException or ArgumentException ? ex.Message : Messages.Unexpected(ex.Message) });
        }
    }

    public void PostEvent(string name, object data) => Post(new { @event = name, data });

    private void Post(object payload) => _shell.PostJson(JsonSerializer.Serialize(payload, JsonDefaults.Options));

    public void Dispose()
    {
        _alerts.StatusChanged -= OnAlertStatus;
        _metricsTimer.Dispose();
    }
}
