// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Tests;

public sealed class TempDir : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "devsweep-test-" + Guid.NewGuid().ToString("N")[..8]);
    public TempDir() => Directory.CreateDirectory(Path);
    public string Sub(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);
    public void Dispose() { try { Directory.Delete(Path, true); } catch (IOException) { } }
}

public class SemVerTests
{
    [Theory]
    [InlineData("1.0.0", "1.0.1", -1)]
    [InlineData("13.0.3", "12.0.3", 1)]
    [InlineData("8.0.0-rc.1", "8.0.0", -1)]
    [InlineData("8.0.0-preview.10", "8.0.0-preview.9", 1)]
    [InlineData("1.2.3.4", "1.2.3", 1)]
    public void Orders_versions(string a, string b, int expected) =>
        Assert.Equal(expected, Math.Sign(SemVer.Compare(a, b)));
}

public class PathUtilTests
{
    [Fact]
    public void IsUnder_requires_separator_boundary()
    {
        Assert.True(PathUtil.IsUnder(@"C:\repos\app\bin", @"C:\repos"));
        Assert.False(PathUtil.IsUnder(@"C:\repos-old\app", @"C:\repos"));
        Assert.False(PathUtil.IsUnder(@"C:\repos", @"C:\repos"));
    }
}

public class EngineTests
{
    private static void WriteFile(string path, int bytes)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[bytes]);
    }

    private static (TestApp App, FolderAnalyzer.Folders Folders) Create(TempDir t)
    {
        var folders = new FolderAnalyzer.Folders(t.Sub("Desktop"), t.Sub("Documents"), t.Sub("Downloads"));
        Directory.CreateDirectory(folders.Desktop);
        Directory.CreateDirectory(folders.Documents!);
        Directory.CreateDirectory(folders.Downloads!);
        var app = TestApp.Create(t, folders);
        var s = app.Settings.Current;
        s.ScanRoots = [t.Sub("repos")];
        app.Settings.Save(s);
        return (app, folders);
    }

    [Fact]
    public async Task Finds_dotnet_and_node_artifacts_and_skips_unrelated_bin()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        WriteFile(t.Sub("repos", "api", "Api.csproj"), 10);
        WriteFile(t.Sub("repos", "api", "bin", "Debug", "Api.dll"), 1000);
        WriteFile(t.Sub("repos", "api", "obj", "x.cache"), 500);
        WriteFile(t.Sub("repos", "web", "package.json"), 10);
        WriteFile(t.Sub("repos", "web", "node_modules", "lib", "index.js"), 2000);
        WriteFile(t.Sub("repos", "tools", "bin", "keep.exe"), 3000); // no project file next to it

        var scan = await app.ScanAsync();

        Assert.Equal(2, scan.Projects.Count);
        var api = scan.Projects.Single(p => p.Name == "api");
        Assert.Equal(1500, api.TotalBytes);
        Assert.Contains("dotnet", api.Kinds);
        Assert.Equal(2000, scan.Projects.Single(p => p.Name == "web").TotalBytes);
        Assert.DoesNotContain(scan.Projects, p => p.Name == "tools");
    }

    [Fact]
    public async Task Clean_moves_to_quarantine_and_undo_restores()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        WriteFile(t.Sub("repos", "api", "Api.csproj"), 10);
        WriteFile(t.Sub("repos", "api", "bin", "Api.dll"), 1000);

        var scan = await app.ScanAsync();
        var bin = scan.Projects.Single().Artifacts.Single();

        var op = app.Cleanup.CleanArtifacts([bin.Id]).Data;
        Assert.Empty(op.Errors);
        Assert.False(Directory.Exists(bin.Path));
        Assert.True(Directory.Exists(op.Items.Single().To));
        // The project stays (with nothing left to clean) so an undo can put its folder back.
        Assert.Empty(app.State.LastScan!.Projects.Single().Artifacts);

        var undone = app.History.Undo(op.Id).Data;
        Assert.Equal("undone", undone.State);
        Assert.True(File.Exists(System.IO.Path.Combine(bin.Path, "Api.dll")));
    }

    [Fact]
    public async Task Clean_ignores_unknown_ids()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        WriteFile(t.Sub("repos", "api", "Api.csproj"), 10);
        WriteFile(t.Sub("repos", "api", "bin", "Api.dll"), 1000);
        await app.ScanAsync();

        var op = app.Cleanup.CleanArtifacts(["a_doesnotexist"]).Data;
        Assert.Empty(op.Items);
        Assert.True(Directory.Exists(t.Sub("repos", "api", "bin")));
    }

    [Fact]
    public async Task Desktop_suggests_screenshots_and_finds_duplicates()
    {
        using var t = new TempDir();
        var (app, folders) = Create(t);
        var old = DateTime.Now.AddDays(-40);
        void Old(string name, byte fill, int size = 100)
        {
            var p = System.IO.Path.Combine(folders.Desktop, name);
            File.WriteAllBytes(p, Enumerable.Repeat(fill, size).ToArray());
            File.SetLastWriteTime(p, old);
        }
        Old("Ekran görüntüsü 2026-10-01 101010.png", 1);
        Old("rapor.xlsx", 7);
        Old("rapor (1).xlsx", 7);
        Old("kurulum.msi", 3);
        Old("Proje.lnk", 4);
        Old("notlar.txt", 5);
        Old("appsettings.json", 6);
        Old("deploy.ps1", 8);
        Old("desktop.ini", 9);
        File.WriteAllBytes(System.IO.Path.Combine(folders.Desktop, "Yeni.lnk"), [1, 2]); // recent, still grouped

        var scan = await app.ScanAsync();
        var desktop = scan.Folders.Single(r => r.Key == "desktop");
        var ids = desktop.Suggestions.Select(s => s.Id).ToList();
        DesktopSuggestion S(string id) => desktop.Suggestions.Single(s => s.Id == "desktop:" + id);

        Assert.Equal(3, scan.Folders.Count);
        Assert.Contains("desktop:screenshots", ids);
        Assert.Contains("desktop:installers", ids);
        Assert.Equal("delete", S("duplicates").Action);
        Assert.Single(S("duplicates").Files);
        Assert.Equal(1, desktop.KeptFiles); // desktop.ini
        Assert.Equal(2, S("shortcuts").Files.Count);
        Assert.Single(S("text").Files);
        Assert.Equal(2, S("dev").Files.Count);

        // A move run ignores delete suggestions in the same list.
        var op = app.Cleanup.ApplyFolders(["desktop:screenshots", "desktop:duplicates"], "move").Data;
        Assert.Single(op.Items);
        Assert.StartsWith(System.IO.Path.Combine(folders.Desktop, FolderAnalyzer.ScreenshotsFolder), op.Items[0].To);
        Assert.True(app.History.Undo(op.Id).Success);
        Assert.True(File.Exists(System.IO.Path.Combine(folders.Desktop, "Ekran görüntüsü 2026-10-01 101010.png")));
        Assert.Contains(app.State.LastScan!.Folders.Single(r => r.Key == "desktop").Suggestions, s => s.Id == "desktop:screenshots");
    }

    [Fact]
    public async Task Downloads_suggests_deletions_and_documents_get_their_own_office_folder()
    {
        using var t = new TempDir();
        var (app, folders) = Create(t);
        var downloads = folders.Downloads!;
        // Every file gets its own size: same-size files are all zeros and would count as copies.
        void Old(string dir, string name, int days, long size = 100)
        {
            var p = System.IO.Path.Combine(dir, name);
            using (var fs = File.Create(p)) fs.SetLength(size);
            File.SetLastWriteTimeUtc(p, DateTime.UtcNow.AddDays(-days));
        }
        Old(downloads, "film.mp4.crdownload", 2);           // half download, older than a day
        Old(downloads, "yeni.zip.crdownload", 0);           // may still be downloading: kept
        Old(downloads, "kaynak.zip", 40, 101);
        Directory.CreateDirectory(System.IO.Path.Combine(downloads, "kaynak"));  // already unpacked
        Old(downloads, "setup-eski.exe", 60, 102);
        Old(downloads, "iso-yedek.iso", 200, FolderAnalyzer.LargeDownloadBytes + 1);
        Old(downloads, "fatura.pdf", 40, 103);
        Old(folders.Documents!, "sunum.pptx", 40);

        var scan = await app.ScanAsync();
        var dl = scan.Folders.Single(r => r.Key == "downloads");
        DesktopSuggestion S(string id) => dl.Suggestions.Single(s => s.Id == "downloads:" + id);

        Assert.Equal("film.mp4.crdownload", S("partial").Files.Single().Name);
        Assert.Equal("kaynak.zip", S("unpacked").Files.Single().Name);
        Assert.Equal("setup-eski.exe", S("oldInstallers").Files.Single().Name);
        Assert.Equal("iso-yedek.iso", S("largeOld").Files.Single().Name);
        Assert.Equal("move", S("documents").Action);
        Assert.Equal(1, dl.KeptFiles);
        var docs = scan.Folders.Single(r => r.Key == "documents");
        Assert.Equal(System.IO.Path.Combine(folders.Documents!, FolderAnalyzer.OfficeFolder), docs.Suggestions.Single().Files.Single().Target);

        // Quarantine is undoable; a delete run ignores move suggestions in the same list.
        var op = app.Cleanup.ApplyFolders(["downloads:partial", "downloads:unpacked", "downloads:documents"], "quarantine").Data;
        Assert.Equal(2, op.Items.Count);
        Assert.False(File.Exists(System.IO.Path.Combine(downloads, "kaynak.zip")));
        Assert.True(File.Exists(System.IO.Path.Combine(downloads, "fatura.pdf")));
        Assert.DoesNotContain(app.State.LastScan!.Folders.Single(r => r.Key == "downloads").Suggestions, s => s.Id == "downloads:partial");
        Assert.True(app.History.Undo(op.Id).Success);
        Assert.True(File.Exists(System.IO.Path.Combine(downloads, "kaynak.zip")));
        Assert.Contains(app.State.LastScan!.Folders.Single(r => r.Key == "downloads").Suggestions, s => s.Id == "downloads:unpacked");

        // Permanent delete removes the file and cannot be undone.
        var del = app.Cleanup.ApplyFolders(["downloads:oldInstallers"], "delete").Data;
        Assert.Single(del.Items);
        Assert.False(File.Exists(System.IO.Path.Combine(downloads, "setup-eski.exe")));
        Assert.False(app.History.Undo(del.Id).Success);
    }

    [Fact]
    public void Drives_lists_every_fixed_drive_including_system()
    {
        var drives = DiskAnalyzer.DriveSummaries();
        var system = System.IO.Path.GetPathRoot(Environment.SystemDirectory)!;
        Assert.Contains(drives, d => d.IsSystem && string.Equals(d.Name, system, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(DiskAnalyzer.FixedDrives().Count, drives.Count);
    }

    [Fact]
    public async Task Recent_build_makes_old_project_active()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        var old = DateTime.Now.AddDays(-90);
        WriteFile(t.Sub("repos", "used", "Used.csproj"), 10);
        WriteFile(t.Sub("repos", "used", "Program.cs"), 10);
        WriteFile(t.Sub("repos", "used", "bin", "Debug", "Used.dll"), 1000); // built just now
        WriteFile(t.Sub("repos", "idle", "Idle.csproj"), 10);
        WriteFile(t.Sub("repos", "idle", "bin", "Debug", "Idle.dll"), 1000);
        foreach (var p in new[] { t.Sub("repos", "used", "Used.csproj"), t.Sub("repos", "used", "Program.cs"), t.Sub("repos", "idle", "Idle.csproj"), t.Sub("repos", "idle", "bin", "Debug", "Idle.dll") })
            File.SetLastWriteTime(p, old);
        foreach (var d in new[] { t.Sub("repos", "idle", "bin", "Debug"), t.Sub("repos", "idle", "bin") })
            Directory.SetLastWriteTime(d, old);

        var scan = await app.ScanAsync();

        var used = scan.Projects.Single(p => p.Name == "used");
        Assert.Equal(ProjectStatus.Active, used.Status);
        Assert.Equal("build", used.ActivitySource);
        Assert.False(used.DefaultSelected);
        var idle = scan.Projects.Single(p => p.Name == "idle");
        Assert.Equal(ProjectStatus.Stale, idle.Status);
        Assert.True(idle.DefaultSelected);
    }

    [Fact]
    public async Task Protected_project_is_never_selected_and_survives_rescan()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        var old = DateTime.Now.AddDays(-90);
        WriteFile(t.Sub("repos", "keep", "Keep.csproj"), 10);
        WriteFile(t.Sub("repos", "keep", "bin", "Keep.dll"), 1000);
        File.SetLastWriteTime(t.Sub("repos", "keep", "Keep.csproj"), old);
        File.SetLastWriteTime(t.Sub("repos", "keep", "bin", "Keep.dll"), old);
        Directory.SetLastWriteTime(t.Sub("repos", "keep", "bin"), old);

        var scan = await app.ScanAsync();
        var p = scan.Projects.Single();
        Assert.True(p.DefaultSelected);

        var after = app.Scans.SetProtected(p.Id, true).Data;
        Assert.True(after.Projects.Single().IsProtected);
        Assert.False(after.Projects.Single().DefaultSelected);

        var rescan = await app.ScanAsync();
        Assert.True(rescan.Projects.Single().IsProtected);
        Assert.False(rescan.Projects.Single().DefaultSelected);

        Assert.True(app.Scans.SetProtected(p.Id, false).Data.Projects.Single().DefaultSelected);
    }

    [Theory]
    [InlineData(@"D:\SteamLibrary\steamapps\common\Game\data.pak", "games")]
    [InlineData(@"C:\Users\x\.nuget\packages\a\1.0.0\a.nupkg", "dev")]
    [InlineData(@"C:\Users\x\AppData\Local\Docker\wsl\disk\docker_data.vhdx", "dev")]
    [InlineData(@"D:\Videolar\film.mp4", "video")]
    [InlineData(@"D:\Yedek\db.bak", "archive")]
    [InlineData(@"D:\Resimler\a.jpg", "photo")]
    [InlineData(@"C:\Users\x\Documents\Outlook\arsiv.pst", "docs")]
    [InlineData(@"C:\pagefile.sys", "system")]
    [InlineData(@"D:\misc\unknown.xyz", "other")]
    public void Disk_classifies_by_location_then_extension(string path, string expected) =>
        Assert.Equal(expected, new DiskAnalyzer([]).Classify(path));

    [Fact]
    public void Disk_locks_system_and_program_files()
    {
        var a = new DiskAnalyzer([]);
        var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        Assert.True(a.IsLocked(@"C:\pagefile.sys", "system"));
        Assert.True(a.IsLocked(System.IO.Path.Combine(pf, "App", "big.dat"), "apps"));
        Assert.False(a.IsLocked(@"D:\Videolar\film.mp4", "video"));
    }

    [Fact]
    public void Disk_quarantines_listed_file_and_undo_restores()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        WriteFile(t.Sub("big", "film.mp4"), 5000);
        WriteFile(t.Sub("big", "notes.txt"), 10);

        var report = new DiskAnalyzer([]).AnalyzeFolder(t.Sub("big"), CancellationToken.None);
        Assert.Equal("film.mp4", report.Files[0].Name);
        Assert.Equal(5000, report.Drives[0].Categories.Single(c => c.Key == "video").Bytes);
        app.State.SetDisk(report);

        var film = report.Files[0];
        var op = app.Disk.RemoveFiles([film.Id, "f_unknown"], "quarantine").Data;
        Assert.Single(op.Items);
        Assert.False(File.Exists(film.Path));
        Assert.DoesNotContain(app.State.LastDisk!.Files, f => f.Id == film.Id);

        Assert.True(app.History.Undo(op.Id).Success);
        Assert.True(File.Exists(film.Path));
    }

    [Fact]
    public async Task Results_survive_a_restart()
    {
        using var t = new TempDir();
        var (app, folders) = Create(t);
        WriteFile(t.Sub("repos", "api", "Api.csproj"), 10);
        WriteFile(t.Sub("repos", "api", "bin", "Api.dll"), 1000);
        WriteFile(t.Sub("big", "film.mp4"), 5000);
        await app.ScanAsync();
        app.State.SetDisk(new DiskAnalyzer([]).AnalyzeFolder(t.Sub("big"), CancellationToken.None));
        app.Scans.SetProtected(app.State.LastScan!.Projects[0].Id, true); // any change saves the state

        using var reopenedApp = TestApp.Create(t, folders);
        var reopened = reopenedApp.State;

        Assert.NotNull(reopened.LastScan);
        var api = Assert.Single(reopened.LastScan!.Projects);
        Assert.Equal(1000, api.TotalBytes);
        Assert.True(api.IsProtected);
        Assert.Equal("film.mp4", Assert.Single(reopened.LastDisk!.Files).Name);
    }

    [Fact]
    public async Task Undo_puts_cleaned_artifacts_back_into_the_scan()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        WriteFile(t.Sub("repos", "api", "Api.csproj"), 10);
        WriteFile(t.Sub("repos", "api", "bin", "Api.dll"), 1000);
        var scan = await app.ScanAsync();
        var bin = scan.Projects[0].Artifacts.Single();

        var op = app.Cleanup.CleanArtifacts([bin.Id]).Data;
        Assert.Empty(app.State.LastScan!.Projects.Single().Artifacts);

        Assert.True(app.History.Undo(op.Id).Success);
        var back = Assert.Single(app.State.LastScan!.Projects.Single().Artifacts);
        Assert.Equal(bin.Id, back.Id);
        Assert.Equal(1000, app.State.LastScan.Projects[0].TotalBytes);
    }

    [Fact]
    public void Disk_report_follows_quarantine_and_undo_without_rescan()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        WriteFile(t.Sub("big", "film.mp4"), 5000);
        WriteFile(t.Sub("big", "other.mp4"), 3000);
        var report = new DiskAnalyzer([]).AnalyzeFolder(t.Sub("big"), CancellationToken.None);
        app.State.SetDisk(report);
        long Video() => app.State.LastDisk!.Drives[0].Categories.Single(c => c.Key == "video").Bytes;
        var film = report.Files.Single(f => f.Name == "film.mp4");

        var op = app.Disk.RemoveFiles([film.Id], "quarantine").Data;
        Assert.Equal(3000, Video());
        Assert.Equal(3000, app.State.LastDisk!.Drives[0].ScannedBytes);

        Assert.True(app.History.Undo(op.Id).Success);
        Assert.Equal(8000, Video());
        Assert.Equal(1, app.State.LastDisk!.Files.Count(f => f.Id == film.Id));
    }

    [Fact]
    public void Disk_permanent_delete_removes_several_files_and_cannot_be_undone()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        WriteFile(t.Sub("big", "a.iso"), 4000);
        WriteFile(t.Sub("big", "b.zip"), 3000);
        WriteFile(t.Sub("big", "keep.mp4"), 2000);
        var report = new DiskAnalyzer([]).AnalyzeFolder(t.Sub("big"), CancellationToken.None);
        app.State.SetDisk(report);
        var ids = report.Files.Where(f => f.Name != "keep.mp4").Select(f => f.Id).ToList();

        var op = app.Disk.RemoveFiles(ids, "delete").Data;

        Assert.Equal(2, op.Items.Count);
        Assert.Equal("delete", op.Mode);
        Assert.Null(op.ExpiresAt);
        Assert.False(File.Exists(t.Sub("big", "a.iso")));
        Assert.False(File.Exists(t.Sub("big", "b.zip")));
        Assert.True(File.Exists(t.Sub("big", "keep.mp4")));
        Assert.Single(app.State.LastDisk!.Files);
        Assert.False(app.History.Undo(op.Id).Success);
    }

    [Fact]
    public void Disk_rejects_unknown_remove_mode()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        Assert.False(app.Disk.RemoveFiles(["x"], "shred").Success);
    }

    // Puts a small temp file in the real Recycle Bin, so it runs only when asked:
    // set DEVSWEEP_TEST_RECYCLE=1 to run it.
    [Fact]
    public void Disk_trash_sends_file_to_recycle_bin()
    {
        if (Environment.GetEnvironmentVariable("DEVSWEEP_TEST_RECYCLE") != "1") return;
        using var t = new TempDir();
        var (app, _) = Create(t);
        WriteFile(t.Sub("big", "devsweep-recycle-test.iso"), 2000);
        var report = new DiskAnalyzer([]).AnalyzeFolder(t.Sub("big"), CancellationToken.None);
        app.State.SetDisk(report);

        var op = app.Disk.RemoveFiles([report.Files[0].Id], "trash").Data;

        Assert.Empty(op.Errors);
        Assert.Single(op.Items);
        Assert.False(File.Exists(t.Sub("big", "devsweep-recycle-test.iso")));
        Assert.False(app.History.Undo(op.Id).Success);
    }

    [Fact]
    public void Disk_skips_file_that_changed_since_scan()
    {
        using var t = new TempDir();
        var (app, _) = Create(t);
        WriteFile(t.Sub("big", "a.iso"), 3000);
        var report = new DiskAnalyzer([]).AnalyzeFolder(t.Sub("big"), CancellationToken.None);
        app.State.SetDisk(report);
        File.WriteAllBytes(t.Sub("big", "a.iso"), new byte[10]); // replaced after the scan

        var op = app.Disk.RemoveFiles([report.Files[0].Id], "quarantine").Data;
        Assert.Empty(op.Items);
        Assert.True(File.Exists(t.Sub("big", "a.iso")));
    }

    [Fact]
    public void NuGet_usage_is_read_from_assets_file()
    {
        using var t = new TempDir();
        WriteFile(t.Sub("p", "obj", "project.assets.json"), 0);
        File.WriteAllText(t.Sub("p", "obj", "project.assets.json"),
            """{"libraries":{"Newtonsoft.Json/13.0.3":{"type":"package"},"MyLib/1.0.0":{"type":"project"}}}""");
        var (uses, with, without) = NuGetScanner.ReadUsage([t.Sub("p"), t.Sub("missing")]);
        Assert.Equal(1, uses["newtonsoft.json/13.0.3"]);
        Assert.False(uses.ContainsKey("mylib/1.0.0"));
        Assert.Equal(1, with);
        Assert.Equal(1, without);
    }
}
