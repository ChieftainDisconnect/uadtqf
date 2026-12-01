// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Abstract;

public interface ICleanupService
{
    /// <summary>Moves the chosen build folders to quarantine.</summary>
    IDataResult<Operation> CleanArtifacts(IReadOnlyCollection<string> artifactIds);

    /// <summary>Moves the chosen unused NuGet versions to quarantine.</summary>
    IDataResult<Operation> CleanPackages(IReadOnlyCollection<string> versionIds);

    /// <summary>
    /// Applies folder suggestions (desktop, Documents, Downloads). Mode "move" runs the chosen "move"
    /// suggestions; "quarantine", "trash" or "delete" removes the files of the chosen "delete" suggestions.
    /// </summary>
    IDataResult<Operation> ApplyFolders(IReadOnlyCollection<string> suggestionIds, string mode);

    /// <summary>Removes the chosen Xcode items (macOS). Mode: trash | delete.</summary>
    IDataResult<Operation> CleanXcode(IReadOnlyCollection<string> itemIds, string mode);
}
