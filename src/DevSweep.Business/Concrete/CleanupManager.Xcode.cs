using System.Text.RegularExpressions;

namespace DevSweep.Business.Concrete;

/// <summary>Removing Xcode data and simulators (macOS).</summary>
public sealed partial class CleanupManager
{
    private static readonly Regex Udid = new("^[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}$", RegexOptions.Compiled);

    /// <summary>
    /// Removes the chosen Xcode items. Folders go to the Trash ("trash") or are deleted for good ("delete");
    /// simulator devices and runtimes are always removed with simctl, which cannot be undone.
    /// </summary>
    public IDataResult<Operation> CleanXcode(IReadOnlyCollection<string> itemIds, string mode)
    {
        if (mode is not ("trash" or "delete")) return new ErrorDataResult<Operation>(Messages.UnknownDeleteMode(mode));
        lock (state.Gate)
        {
            if (state.LastScan is not { } scan) return new ErrorDataResult<Operation>(Messages.ScanRequired);
            if (scan.Xcode is not { } report) return new ErrorDataResult<Operation>(Messages.XcodeDataMissing);
            if (xcodeScanners.Create(settings.Current) is not { } scanner) return new ErrorDataResult<Operation>(Messages.XcodeMacOnly);
            var roots = scanner.RemovableRoots;
            var chosen = report.Groups.SelectMany(g => g.Items).Where(i => itemIds.Contains(i.Id) && !i.IsLocked).ToList();
            var verb = mode == "trash" ? Messages.VerbTrashed : Messages.VerbDeleted;
            var op = history.Start("xcode", Messages.XcodeTitle(chosen.Count, verb), mode);
            var runner = scanner.Runner;

            foreach (var item in chosen)
            {
                string? err;
                string from = item.Path ?? Messages.SimulatorLabel(item.Name);
                string to;
                switch (item.Kind)
                {
                    case "dir":
                        // Only folders inside Xcode's own data folders, never a link.
                        if (item.Path is null || !roots.Any(r => PathUtil.IsSameOrUnder(item.Path, r)) || !Directory.Exists(item.Path) || PathUtil.IsReparsePoint(item.Path))
                        {
                            op.Errors.Add(Messages.SkippedUnverified(item.Path));
                            continue;
                        }
                        to = mode == "trash" ? RecycleBin.Name : "";
                        err = mode == "trash" ? RecycleBin.Send(item.Path) : Quarantine.TryDeleteFolder(item.Path);
                        break;
                    case "simDevice":
                        if (item.Handle is null || !Udid.IsMatch(item.Handle)) { op.Errors.Add(Messages.SkippedInvalidSimulator(item.Name)); continue; }
                        to = "";
                        err = Simctl(runner, ["delete", item.Handle], item.Name);
                        break;
                    case "simRuntime":
                        if (item.Handle is null || !Udid.IsMatch(item.Handle)) { op.Errors.Add(Messages.SkippedInvalidRuntime(item.Name)); continue; }
                        to = "";
                        err = Simctl(runner, ["runtime", "delete", item.Handle], item.Name);
                        break;
                    default:
                        op.Errors.Add(Messages.SkippedUnknownKind(item.Name));
                        continue;
                }
                if (err is null) op.Items.Add(new OperationItem { From = from, To = to, Bytes = item.Bytes });
                else op.Errors.Add(err);
            }
            op.Detail = string.Join(", ", chosen.Select(c => c.Name).Take(5));
            history.Record(op);

            var done = chosen.Where(c => op.Items.Any(i => i.From == (c.Path ?? Messages.SimulatorLabel(c.Name)))).Select(c => c.Id).ToHashSet();
            var groups = report.Groups
                .Select(g => g with { Items = g.Items.Where(i => !done.Contains(i.Id)).ToList() })
                .Select(g => g with { Bytes = g.Items.Sum(i => i.Bytes) })
                .Where(g => g.Items.Count > 0)
                .ToList();
            var all = groups.SelectMany(g => g.Items).ToList();
            var xcode = report with
            {
                Groups = groups,
                TotalBytes = all.Sum(i => i.Bytes),
                RecommendedBytes = all.Where(i => i.Recommended && !i.IsLocked).Sum(i => i.Bytes),
            };
            state.SetScan(scan.With(xcode: xcode));
            state.ApplyDiskChanges(op, isUndo: false, op.Items);
            state.Persist();
            return new SuccessDataResult<Operation>(op);
        }
    }

    private static string? Simctl(ICommandRunner runner, string[] args, string name)
    {
        var r = runner.Run("/usr/bin/xcrun", ["simctl", .. args], TimeSpan.FromMinutes(5));
        if (r.Ok) return null;
        var why = (r.Error.Length > 0 ? r.Error : r.Output).Trim();
        return Messages.SimctlFailed(name, why.Length > 200 ? why[..200] : why);
    }
}
