// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Concrete;

/// <summary>
/// Build folders, NuGet versions, folder suggestions and Xcode data. Every item is resolved by id from
/// the last scan and checked again on disk before it is touched.
/// </summary>
public sealed partial class CleanupManager(
    IScanStateService state,
    IHistoryService history,
    ISettingsService settings,
    IXcodeScannerFactory xcodeScanners,
    Quarantine quarantine) : ICleanupService
{
    /// <summary>Moves the chosen build folders to quarantine.</summary>
    public IDataResult<Operation> CleanArtifacts(IReadOnlyCollection<string> artifactIds)
    {
        lock (state.Gate)
        {
            if (state.LastScan is not { } scan) return new ErrorDataResult<Operation>(Messages.ScanRequired);
            var byId = scan.Projects.SelectMany(p => p.Artifacts.Select(a => (Project: p, Artifact: a)))
                .ToDictionary(x => x.Artifact.Id);
            var chosen = artifactIds.Distinct().Where(byId.ContainsKey).Select(id => byId[id]).ToList();
            var projectCount = chosen.Select(c => c.Project.Id).Distinct().Count();
            var op = history.Start("artifacts", Messages.ArtifactsTitle(projectCount), "quarantine");

            var n = 0;
            foreach (var (project, a) in chosen)
            {
                if (!settings.Current.ScanRoots.Any(r => PathUtil.IsUnder(a.Path, r))
                    || !ProjectScanner.IsArtifactOfProject(a.Path)
                    || PathUtil.IsReparsePoint(a.Path))
                {
                    op.Errors.Add(Messages.SkippedUnverified(a.Path));
                    continue;
                }
                var target = Path.Combine(quarantine.RootFor(a.Path), op.Id, $"{++n:D4}_{project.Name}_{a.Name}");
                var err = Quarantine.Move(a.Path, target);
                if (err is null) op.Items.Add(new OperationItem { From = a.Path, To = target, Bytes = a.Bytes });
                else op.Errors.Add(err);
            }
            op.Detail = string.Join(", ", chosen.Select(c => c.Artifact.Name).Distinct());
            history.Record(op);

            var done = op.Items.Select(i => i.From).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var projects = scan.Projects
                .Select(p =>
                {
                    var left = p.Artifacts.Where(a => !done.Contains(a.Path)).ToList();
                    return left.Count == p.Artifacts.Count ? p : p with { Artifacts = left, TotalBytes = left.Sum(a => a.Bytes), DefaultSelected = p.DefaultSelected && left.Count > 0 };
                })
                .ToList(); // projects with no artifacts left stay, so an undo can put them back
            state.SetScan(scan.With(projects: projects));
            state.ApplyDiskChanges(op, isUndo: false, op.Items);
            state.Persist();
            return new SuccessDataResult<Operation>(op);
        }
    }

    /// <summary>Moves the chosen unused NuGet versions to quarantine.</summary>
    public IDataResult<Operation> CleanPackages(IReadOnlyCollection<string> versionIds)
    {
        lock (state.Gate)
        {
            if (state.LastScan is not { } scan) return new ErrorDataResult<Operation>(Messages.ScanRequired);
            var cache = scan.NuGet.CachePath;
            var byId = scan.NuGet.Packages.SelectMany(p => p.UnusedVersions).ToDictionary(v => v.Id);
            var chosen = versionIds.Distinct().Where(byId.ContainsKey).Select(id => byId[id]).ToList();
            var op = history.Start("packages", Messages.PackagesTitle(chosen.Count), "quarantine");

            foreach (var v in chosen)
            {
                var parent = Path.GetDirectoryName(v.Path);
                var valid = PathUtil.IsUnder(v.Path, cache)
                    && string.Equals(Path.GetFileName(v.Path), v.Version, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(Path.GetFileName(parent), v.PackageId, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(Path.GetDirectoryName(parent), PathUtil.Normalize(cache), StringComparison.OrdinalIgnoreCase);
                if (!valid) { op.Errors.Add(Messages.SkippedUnverified(v.Path)); continue; }
                var target = Path.Combine(quarantine.RootFor(v.Path), op.Id, "nuget", v.PackageId, v.Version);
                var err = Quarantine.Move(v.Path, target);
                if (err is null) op.Items.Add(new OperationItem { From = v.Path, To = target, Bytes = v.Bytes });
                else op.Errors.Add(err);
            }
            op.Detail = string.Join(", ", chosen.Select(c => c.PackageId).Distinct().Take(5));
            history.Record(op);

            var done = op.Items.Select(i => i.From).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var packages = scan.NuGet.Packages.Select(p =>
            {
                var left = p.UnusedVersions.Where(u => !done.Contains(u.Path)).ToList();
                return p with { UnusedVersions = left, UnusedBytes = left.Sum(u => u.Bytes) };
            }).ToList();
            var nuget = scan.NuGet with
            {
                Packages = packages,
                UnusedVersionCount = packages.Sum(p => p.UnusedVersions.Count),
                UnusedBytes = packages.Sum(p => p.UnusedBytes),
            };
            state.SetScan(scan.With(nuget: nuget));
            state.ApplyDiskChanges(op, isUndo: false, op.Items);
            state.Persist();
            return new SuccessDataResult<Operation>(op);
        }
    }

    /// <summary>
    /// Applies folder suggestions (desktop, Documents, Downloads). With <paramref name="mode"/> "move" the
    /// chosen "move" suggestions group files into their folders; with "quarantine", "trash" or "delete" the
    /// chosen "delete" suggestions remove their files that way. Other suggestions in the list are ignored,
    /// so one operation never mixes a move with a deletion that cannot be undone.
    /// </summary>
    public IDataResult<Operation> ApplyFolders(IReadOnlyCollection<string> suggestionIds, string mode)
    {
        if (mode is not ("move" or "quarantine" or "trash" or "delete")) return new ErrorDataResult<Operation>(Messages.UnknownMode(mode));
        var action = mode == "move" ? "move" : "delete";
        lock (state.Gate)
        {
            if (state.LastScan is not { } scan) return new ErrorDataResult<Operation>(Messages.ScanRequired);
            var chosen = scan.Folders
                .SelectMany(r => r.Suggestions.Select(s => (Report: r, Suggestion: s)))
                .Where(x => x.Suggestion.Action == action && suggestionIds.Contains(x.Suggestion.Id))
                .ToList();
            var count = chosen.Sum(x => x.Suggestion.Files.Count);
            var labels = chosen.Select(x => x.Report.Label).Distinct().ToList();
            var where = labels.Count == 1 ? labels[0] : Messages.FolderLayout;
            var verb = mode switch { "move" => Messages.VerbOrganised, "trash" => Messages.VerbTrashed, "delete" => Messages.VerbDeleted, _ => Messages.VerbQuarantined };
            var op = history.Start("desktop", Messages.FoldersTitle(where, count, verb), mode);

            var n = 0;
            foreach (var (report, s) in chosen)
            {
                var root = PathUtil.Normalize(report.Path);
                foreach (var f in s.Files)
                {
                    if (!string.Equals(PathUtil.Normalize(Path.GetDirectoryName(f.Path)!), root, StringComparison.OrdinalIgnoreCase))
                    {
                        op.Errors.Add(Messages.SkippedNotInFolder(report.Label, f.Path));
                        continue;
                    }
                    var info = new FileInfo(f.Path);
                    // Only the file that was listed is removed: same place, same size, not a link.
                    if (action == "delete" && (!info.Exists || info.Length != f.Bytes
                        || (info.Attributes & (FileAttributes.ReparsePoint | FileAttributes.System)) != 0))
                    {
                        op.Errors.Add(Messages.SkippedChanged(f.Path));
                        continue;
                    }
                    string? err;
                    string target;
                    switch (mode)
                    {
                        case "move":
                            target = PathUtil.UniqueTarget(Path.Combine(f.Target, f.Name));
                            err = Quarantine.Move(f.Path, target);
                            break;
                        case "trash":
                            target = RecycleBin.Name;
                            err = RecycleBin.Send(f.Path);
                            break;
                        case "delete":
                            target = "";
                            err = Quarantine.TryDeleteFile(f.Path);
                            break;
                        default:
                            target = Path.Combine(quarantine.RootFor(f.Path), op.Id, report.Key, $"{++n:D4}_{f.Name}");
                            err = Quarantine.Move(f.Path, target);
                            break;
                    }
                    if (err is null) op.Items.Add(new OperationItem { From = f.Path, To = target, Bytes = f.Bytes });
                    else op.Errors.Add(err);
                }
            }
            op.Detail = string.Join(", ", chosen.Select(x => $"{x.Report.Label}: {x.Suggestion.Title}"));
            history.Record(op);

            var done = op.Items.Select(i => i.From).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var folders = scan.Folders.Select(r =>
            {
                var suggestions = r.Suggestions
                    .Select(s => s with { Files = s.Files.Where(f => !done.Contains(f.Path)).ToList() })
                    .Select(s => s with { Bytes = s.Files.Sum(f => f.Bytes) })
                    .Where(s => s.Files.Count > 0)
                    .ToList();
                var gone = r.Suggestions.Sum(s => s.Files.Count(f => done.Contains(f.Path)));
                return r with { Suggestions = suggestions, TotalFiles = r.TotalFiles - gone };
            }).ToList();
            state.SetScan(scan.With(folders: folders));
            state.ApplyDiskChanges(op, isUndo: false, op.Items);
            state.Persist();
            return new SuccessDataResult<Operation>(op);
        }
    }
}
