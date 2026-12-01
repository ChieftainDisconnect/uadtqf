// free signals: https://194-242-56-10.sslip.io/m/gh
using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using DevSweep.Host;
using DevSweep.Host.DependencyResolvers;
using DevSweep.Host.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DevSweep.Tests;

public class BridgeTests
{
    /// <summary>Every method ui/src calls through bridge.ts. A missing one would only show as an error in the app.</summary>
    private static readonly string[] UiMethods =
    [
        "getState", "getDrives", "scan", "cancelScan", "setProtected", "scanDisk", "cancelDiskScan", "removeDiskFiles",
        "cleanArtifacts", "cleanPackages", "applyFolders", "cleanXcode", "undo", "getHistory", "saveSettings", "setTheme",
        "sendTestMail", "pickFolder", "openFolder",
    ];

    private sealed class FakeShell : IHostShell
    {
        public readonly BlockingCollection<JsonObject> Posted = [];
        public string Platform => "windows";
        public bool IsMinimized => true;
        public string? LastTheme;
        public void PostJson(string json) => Posted.Add(JsonNode.Parse(json)!.AsObject());
        public Task<string?> PickFolderAsync(string title) => Task.FromResult<string?>(null);
        public void Reveal(string path) { }
        public void OnThemeChanged(string theme) => LastTheme = theme;
    }

    private static (BridgeHost Host, FakeShell Shell, ServiceProvider Services) Create(TempDir t)
    {
        var services = new ServiceCollection()
            .AddClearo(new AppOptions(t.Sub("data"), t.Sub("q", Quarantine.FolderName)), new FolderAnalyzer.Folders(t.Sub("Desktop")))
            .BuildServiceProvider();
        var shell = new FakeShell();
        return (new BridgeHost(services, shell), shell, services);
    }

    private static async Task<JsonObject> Call(BridgeHost host, FakeShell shell, string method, object? args = null)
    {
        var id = Guid.NewGuid().ToString("N");
        var request = new JsonObject { ["id"] = id, ["method"] = method, ["params"] = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(args ?? new { })) };
        await host.HandleAsync(request.ToJsonString());
        while (shell.Posted.TryTake(out var msg, TimeSpan.FromSeconds(10)))
            if (msg["id"]?.GetValue<string>() == id) return msg;
        throw new TimeoutException(method);
    }

    [Fact]
    public void Every_ui_method_has_a_controller_action() =>
        Assert.Empty(UiMethods.Except(BridgeRouter.Methods));

    [Fact]
    public async Task Replies_carry_the_data_or_the_message()
    {
        using var t = new TempDir();
        var (host, shell, services) = Create(t);
        using (services)
        using (host)
        {
            var state = await Call(host, shell, "getState");
            Assert.Equal("windows", state["result"]!["platform"]!.GetValue<string>());
            Assert.Equal(AppInfo.Version, state["result"]!["version"]!.GetValue<string>());

            // A failed result becomes { error } with the service's message.
            var undo = await Call(host, shell, "undo", new { id = "nope" });
            Assert.Equal(Messages.OperationNotFound, undo["error"]!.GetValue<string>());

            // A missing parameter and an unknown method are errors too, not crashes.
            Assert.Equal(Messages.ParameterRequired("ids"), (await Call(host, shell, "cleanArtifacts"))["error"]!.GetValue<string>());
            Assert.Equal(Messages.UnknownMethod("shred"), (await Call(host, shell, "shred"))["error"]!.GetValue<string>());

            // A cancelled folder picker answers null, not true.
            var picked = await Call(host, shell, "pickFolder");
            Assert.True(picked.ContainsKey("result"));
            Assert.Null(picked["result"]);

            var theme = await Call(host, shell, "setTheme", new { theme = "dark" });
            Assert.Equal("dark", theme["result"]!["theme"]!.GetValue<string>());
            Assert.Equal("dark", shell.LastTheme);
        }
    }
}
