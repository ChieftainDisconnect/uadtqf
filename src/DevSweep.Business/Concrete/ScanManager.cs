// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using System.Diagnostics;

namespace DevSweep.Business.Concrete;

public sealed class ScanManager(
    IScanStateService state,
    ISettingsService settings,
    IXcodeScannerFactory xcodeScanners,
    FolderAnalyzer.Folders folders) : IScanService
{
    private readonly SemaphoreSlim _scanLock = new(1, 1);

    public bool IsScanning => _scanLock.CurrentCount == 0;

    public async Task<IDataResult<ScanResult>> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        if (!await _scanLock.WaitAsync(0, ct)) return new ErrorDataResult<ScanResult>(Messages.ScanAlreadyRunning);
        try
        {
            var current = settings.Current;
            var sw = Stopwatch.StartNew();
            var result = await Task.Run(async () =>
            {
                progress?.Report(new ScanProgress("projects", null, 0));
                var scanner = new ProjectScanner(current);
                var raw = scanner.FindProjects(progress, ct);
                var projects = await scanner.BuildFindingsAsync(raw, progress, ct);

                progress?.Report(new ScanProgress("nuget", NuGetScanner.DefaultCachePath(), projects.Count));
                var dotnetDirs = raw.Where(r => r.Kinds.Contains("dotnet")).Select(r => r.Path);
                var nuget = new NuGetScanner(current).Scan(dotnetDirs, ct);

                progress?.Report(new ScanProgress("caches", null, projects.Count));
                var caches = CacheScanner.Scan(ct);

                var folderReports = new FolderAnalyzer(current).AnalyzeAll(folders,
                    path => progress?.Report(new ScanProgress("desktop", path, projects.Count)), ct);

                XcodeReport? xcode = null;
                if (xcodeScanners.Create(current) is { } xs)
                {
                    progress?.Report(new ScanProgress("xcode", xs.Developer, projects.Count));
                    xcode = xs.Scan(ct);
                }

                return ScanResults.Compose(DateTimeOffset.Now, sw.Elapsed.TotalSeconds, current.ScanRoots, projects, nuget, caches, folderReports, xcode);
            }, ct);

            lock (state.Gate)
            {
                state.SetScan(result);
                state.Persist();
            }
            progress?.Report(new ScanProgress("done", null, result.Projects.Count));
            return new SuccessDataResult<ScanResult>(result);
        }
        catch (OperationCanceledException)
        {
            return new ErrorDataResult<ScanResult>(Messages.ScanCancelled);
        }
        finally
        {
            _scanLock.Release();
        }
    }

    public IDataResult<ScanResult> SetProtected(string projectId, bool isProtected)
    {
        lock (state.Gate)
        {
            if (state.LastScan is not { } scan) return new ErrorDataResult<ScanResult>(Messages.ScanRequired);
            var project = scan.Projects.FirstOrDefault(p => p.Id == projectId);
            if (project is null) return new ErrorDataResult<ScanResult>(Messages.ProjectNotFound);

            var root = PathUtil.Normalize(project.RootPath);
            var s = settings.Current;
            s.ProtectedPaths.RemoveAll(x => string.Equals(x, root, StringComparison.OrdinalIgnoreCase));
            if (isProtected) s.ProtectedPaths.Add(root);
            settings.Save(s);

            var projects = scan.Projects
                .Select(p => p.Id != projectId ? p : p with { IsProtected = isProtected, DefaultSelected = !isProtected && p.Status == ProjectStatus.Stale })
                .ToList();
            var updated = scan.With(projects: projects);
            state.SetScan(updated);
            state.Persist();
            return new SuccessDataResult<ScanResult>(updated);
        }
    }

    public IDataResult<string> FindPath(string id)
    {
        var path = state.FindPath(id);
        if (path is null) return new ErrorDataResult<string>(Messages.UnknownItem);
        if (!File.Exists(path) && !Directory.Exists(path)) return new ErrorDataResult<string>(Messages.ItemGone);
        return new SuccessDataResult<string>(path);
    }
}
