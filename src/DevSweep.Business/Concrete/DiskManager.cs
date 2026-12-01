// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Concrete;

/// <summary>The disk page: whole-drive scans for big files and folders, and removing the files chosen there.</summary>
public sealed class DiskManager(
    IScanStateService state,
    IHistoryService history,
    ISettingsService settings,
    Quarantine quarantine) : IDiskService
{
    private readonly SemaphoreSlim _diskLock = new(1, 1);

    public bool IsScanning => _diskLock.CurrentCount == 0;

    public IDataResult<List<DriveSummary>> GetDrives() => new SuccessDataResult<List<DriveSummary>>(DiskAnalyzer.DriveSummaries());

    /// <summary>Walks the given drives (all fixed drives when empty) for the biggest files and folders.</summary>
    public async Task<IDataResult<DiskReport>> ScanAsync(IReadOnlyList<string> drives, IProgress<DiskProgress>? progress, CancellationToken ct)
    {
        if (!await _diskLock.WaitAsync(0, ct)) return new ErrorDataResult<DiskReport>(Messages.DiskScanAlreadyRunning);
        try
        {
            var roots = settings.Current.ScanRoots.ToList();
            var report = await Task.Run(() => new DiskAnalyzer(roots).Analyze(drives, progress, ct), ct);
            lock (state.Gate)
            {
                state.SetDisk(report);
                state.Persist();
            }
            return new SuccessDataResult<DiskReport>(report);
        }
        catch (OperationCanceledException)
        {
            return new ErrorDataResult<DiskReport>(Messages.DiskScanCancelled);
        }
        finally
        {
            _diskLock.Release();
        }
    }

    /// <summary>
    /// Removes big files chosen on the disk page. <paramref name="mode"/> is "quarantine" (undoable from
    /// History), "trash" (Windows Recycle Bin) or "delete" (permanent). Locked and changed files are skipped.
    /// </summary>
    public IDataResult<Operation> RemoveFiles(IReadOnlyCollection<string> fileIds, string mode)
    {
        if (mode is not ("quarantine" or "trash" or "delete")) return new ErrorDataResult<Operation>(Messages.UnknownDeleteMode(mode));
        lock (state.Gate)
        {
            if (state.LastDisk is not { } disk) return new ErrorDataResult<Operation>(Messages.DiskScanRequired);
            var byId = disk.Files.ToDictionary(f => f.Id);
            var chosen = fileIds.Distinct().Where(byId.ContainsKey).Select(id => byId[id]).ToList();
            var verb = mode switch { "trash" => Messages.VerbTrashed, "delete" => Messages.VerbDeleted, _ => Messages.VerbQuarantined };
            var op = history.Start("disk", Messages.DiskTitle(chosen.Count, verb), mode);
            var analyzer = new DiskAnalyzer(settings.Current.ScanRoots);
            var n = 0;
            foreach (var f in chosen)
            {
                var info = new FileInfo(f.Path);
                // The file must be the one that was listed: same place, same size, not a link, not locked.
                if (f.IsLocked || !info.Exists || info.Length != f.Bytes
                    || (info.Attributes & (FileAttributes.ReparsePoint | FileAttributes.System)) != 0
                    || analyzer.IsLocked(f.Path, analyzer.Classify(f.Path)))
                {
                    op.Errors.Add(Messages.SkippedLockedOrChanged(f.Path));
                    continue;
                }
                string? err;
                var target = mode switch
                {
                    "trash" => RecycleBin.Name,
                    "delete" => "",
                    _ => Path.Combine(quarantine.RootFor(f.Path), op.Id, "disk", $"{++n:D4}_{f.Name}"),
                };
                if (mode == "trash") err = RecycleBin.Send(f.Path);
                else if (mode == "delete") err = Quarantine.TryDeleteFile(f.Path);
                else err = Quarantine.Move(f.Path, target);
                if (err is null) op.Items.Add(new OperationItem { From = f.Path, To = target, Bytes = f.Bytes });
                else op.Errors.Add(err);
            }
            op.Detail = string.Join(", ", chosen.Select(c => c.Name).Take(5));
            history.Record(op);

            state.ApplyDiskChanges(op, isUndo: false, op.Items);
            state.Persist();
            return new SuccessDataResult<Operation>(op);
        }
    }
}
