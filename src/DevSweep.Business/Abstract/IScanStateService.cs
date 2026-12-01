// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Abstract;

/// <summary>
/// The last scan and disk report, shared by every service. Change them only inside <c>lock (Gate)</c>;
/// the clean-up services resolve every id from them, so the UI can never name an arbitrary path.
/// </summary>
public interface IScanStateService
{
    Lock Gate { get; }
    ScanResult? LastScan { get; }
    DiskReport? LastDisk { get; }

    void SetScan(ScanResult scan);
    void SetDisk(DiskReport disk);

    /// <summary>Saves both reports so the app opens with them.</summary>
    void Persist();

    /// <summary>Updates the disk report for what an operation (or its undo) moved.</summary>
    void ApplyDiskChanges(Operation op, bool isUndo, IEnumerable<OperationItem> items);

    /// <summary>Puts items an undo brought back into the scan result they were removed from.</summary>
    void RestoreIntoScan(Operation op, List<OperationItem> restored);

    /// <summary>The path behind an id from the last scan or disk report, or null.</summary>
    string? FindPath(string id);
}
