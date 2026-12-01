// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using Microsoft.Extensions.DependencyInjection;

namespace DevSweep.Tests;

/// <summary>Answers xcrun/simctl calls with canned output and remembers what was run.</summary>
internal sealed class FakeRunner : ICommandRunner
{
    public readonly Dictionary<string, string> Outputs = new();
    public readonly List<string> Calls = [];

    public CommandResult Run(string file, IReadOnlyList<string> args, TimeSpan timeout)
    {
        var key = string.Join(' ', args);
        Calls.Add(key);
        if (key == "simctl help") return new CommandResult(0, "usage", "");
        if (key.StartsWith("simctl delete ") || key.StartsWith("simctl runtime delete ")) return new CommandResult(0, "", "");
        return Outputs.TryGetValue(key, out var o) ? new CommandResult(0, o, "") : new CommandResult(1, "", "unknown");
    }
}

public class XcodeTests
{
    private const string OldIos = "A1B2C3D4-0000-0000-0000-000000000001";
    private const string NewIos = "A1B2C3D4-0000-0000-0000-000000000002";
    private const string Watch = "A1B2C3D4-0000-0000-0000-000000000003";
    private const string GoneDevice = "B1B2C3D4-0000-0000-0000-000000000001";
    private const string BootedDevice = "B1B2C3D4-0000-0000-0000-000000000002";

    private static void Write(string path, int bytes = 1000, DateTime? modified = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[bytes]);
        if (modified is { } m) File.SetLastWriteTimeUtc(path, m);
    }

    private static string Plist(string body) =>
        $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0"><dict>{body}</dict></plist>
        """;

    /// <summary>A fake ~/Library/Developer with one of everything.</summary>
    private static (string Home, FakeRunner Runner) Setup(TempDir t)
    {
        var home = t.Sub("home");
        var dev = Path.Combine(home, "Library", "Developer");
        var xcode = Path.Combine(dev, "Xcode");
        var runner = new FakeRunner();
        runner.Outputs["simctl runtime list -j"] = $$"""
            {
              "{{OldIos}}": { "build": "21C62", "deletable": true, "identifier": "{{OldIos}}", "lastUsedAt": "2024-03-01T10:00:00Z",
                "platformIdentifier": "com.apple.platform.iphonesimulator", "sizeBytes": 7300000000, "state": "Ready", "version": "17.2" },
              "{{NewIos}}": { "build": "22B83", "deletable": true, "identifier": "{{NewIos}}",
                "platformIdentifier": "com.apple.platform.iphonesimulator", "sizeBytes": 8100000000, "state": "Ready", "version": "18.1" },
              "{{Watch}}": { "build": "21S364", "deletable": false, "identifier": "{{Watch}}",
                "platformIdentifier": "com.apple.platform.watchsimulator", "sizeBytes": 4000000000, "state": "Ready", "version": "10.2" }
            }
            """;
        var gonePath = Path.Combine(dev, "CoreSimulator", "Devices", GoneDevice, "data").Replace("\\", "\\\\");
        runner.Outputs["simctl list devices -j"] = $$"""
            { "devices": {
              "com.apple.CoreSimulator.SimRuntime.iOS-17-2": [
                { "udid": "{{GoneDevice}}", "name": "iPhone 15", "state": "Shutdown", "isAvailable": false,
                  "availabilityError": "runtime profile not found", "dataPath": "{{gonePath}}", "dataPathSize": 5000 } ],
              "com.apple.CoreSimulator.SimRuntime.iOS-18-1": [
                { "udid": "{{BootedDevice}}", "name": "iPhone 16", "state": "Booted", "isAvailable": true, "dataPathSize": 9000,
                  "lastBootedAt": "2026-12-01T09:00:00Z" } ]
            } }
            """;

        Write(Path.Combine(xcode, "iOS DeviceSupport", "17.2 (21C62)", "Symbols", "a"), 3000);
        Write(Path.Combine(xcode, "iOS DeviceSupport", "iPhone16,1 18.1 (22B83)", "Symbols", "a"), 4000);

        var stale = Path.Combine(xcode, "DerivedData", "OldApp-abcdef");
        Write(Path.Combine(stale, "Build", "x"), 2000);
        File.WriteAllText(Path.Combine(stale, "info.plist"), Plist(
            $"<key>WorkspacePath</key><string>{Path.Combine(home, "gone", "OldApp.xcodeproj")}</string><key>LastAccessedDate</key><date>2026-12-10T10:00:00Z</date>"));
        var live = Path.Combine(xcode, "DerivedData", "LiveApp-123456");
        var liveProject = Path.Combine(home, "Developer", "LiveApp", "LiveApp.xcodeproj");
        Directory.CreateDirectory(liveProject);
        Write(Path.Combine(live, "Build", "x"), 2500);
        File.WriteAllText(Path.Combine(live, "info.plist"), Plist(
            $"<key>WorkspacePath</key><string>{liveProject}</string><key>LastAccessedDate</key><date>{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</date>"));
        Write(Path.Combine(xcode, "DerivedData", "ModuleCache.noindex", "m"), 1500);

        void Archive(string day, string name, string created)
        {
            var a = Path.Combine(xcode, "Archives", day, name + ".xcarchive");
            Write(Path.Combine(a, "Products", "app"), 1200);
            File.WriteAllText(Path.Combine(a, "Info.plist"), Plist(
                $"<key>Name</key><string>Shop</string><key>CreationDate</key><date>{created}</date><key>ApplicationProperties</key><dict><key>CFBundleShortVersionString</key><string>{day}</string></dict>"));
        }
        Archive("2025-01-10", "Shop 1", "2025-01-10T10:00:00Z");
        Archive("2026-06-01", "Shop 2", "2026-06-01T10:00:00Z");
        Archive("2026-12-01", "Shop 3", "2026-12-01T10:00:00Z");
        return (home, runner);
    }

    [Fact]
    public void Scan_finds_and_rates_everything()
    {
        using var t = new TempDir();
        var (home, runner) = Setup(t);
        var report = new XcodeScanner(new AppSettings(), home, runner).Scan(CancellationToken.None);
        XcodeGroup G(string key) => report.Groups.Single(g => g.Key == key);
        XcodeItem I(string key, string name) => G(key).Items.Single(i => i.Name.StartsWith(name));

        Assert.True(report.SimctlAvailable);
        Assert.True(I("runtimes", "iOS 17.2").Recommended);
        Assert.Equal(OldIos, I("runtimes", "iOS 17.2").Handle);
        Assert.False(I("runtimes", "iOS 18.1").Recommended);
        Assert.True(I("runtimes", "watchOS 10.2").IsLocked);

        Assert.True(I("devices", "iPhone 15").Recommended);
        Assert.Equal("iOS 17.2 · hiç açılmamış", I("devices", "iPhone 15").Detail);
        Assert.True(I("devices", "iPhone 16").IsLocked);

        Assert.True(I("deviceSupport", "iOS 17.2").Recommended);
        Assert.False(I("deviceSupport", "iOS iPhone16,1 18.1").Recommended);

        Assert.True(I("derivedData", "OldApp.xcodeproj").Recommended);
        Assert.False(I("derivedData", "LiveApp.xcodeproj").Recommended);
        Assert.DoesNotContain(G("derivedData").Items, i => i.Name.Contains("ModuleCache"));
        Assert.Contains(G("caches").Items, i => i.Name == "Modül önbelleği");

        var archives = G("archives").Items;
        Assert.Equal(3, archives.Count);
        Assert.Single(archives, a => a.Recommended); // the 2025 one; the newest two stay
        Assert.Contains("2025-01-10", archives.Single(a => a.Recommended).Name);
    }

    [Fact]
    public async Task Clean_deletes_folders_and_simulators_but_skips_locked()
    {
        using var t = new TempDir();
        var (home, runner) = Setup(t);
        using var app = TestApp.Create(t, new FolderAnalyzer.Folders(t.Sub("Desktop")),
            services => services.AddSingleton<IXcodeScannerFactory>(new TestXcodeScannerFactory(s => new XcodeScanner(s, home, runner))));
        var scan = await app.ScanAsync();
        var items = scan.Xcode!.Groups.SelectMany(g => g.Items).ToList();
        var stale = items.Single(i => i.Name == "OldApp.xcodeproj");
        var gone = items.Single(i => i.Name == "iPhone 15");
        var booted = items.Single(i => i.Name == "iPhone 16");
        var runtime = items.Single(i => i.Kind == "simRuntime" && i.Name.StartsWith("iOS 17.2"));

        var op = app.Cleanup.CleanXcode([stale.Id, gone.Id, booted.Id, runtime.Id], "delete").Data;

        Assert.Equal(3, op.Items.Count);
        Assert.False(Directory.Exists(stale.Path));
        Assert.Contains($"simctl delete {GoneDevice}", runner.Calls);
        Assert.Contains($"simctl runtime delete {OldIos}", runner.Calls);
        Assert.DoesNotContain(runner.Calls, c => c.Contains(BootedDevice));
        var left = app.State.LastScan!.Xcode!.Groups.SelectMany(g => g.Items).Select(i => i.Id).ToList();
        Assert.DoesNotContain(stale.Id, left);
        Assert.Contains(booted.Id, left);
        Assert.False(app.History.Undo(op.Id).Success);
    }

    [Theory]
    [InlineData("17.5 (21F79)", "17.5")]
    [InlineData("iPhone15,2 17.5.1 (21F90)", "17.5.1")]
    [InlineData("Watch6,1 10.2 (21S364)", "10.2")]
    public void Reads_device_support_versions(string folder, string version) =>
        Assert.Equal(version, XcodeScanner.VersionIn(folder));

    [Fact]
    public void Version_keys_sort_numerically() =>
        Assert.True(string.CompareOrdinal(XcodeScanner.VersionKey("17.10"), XcodeScanner.VersionKey("17.9")) > 0);
}
