// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Abstract;

public interface IDiskService
{
    bool IsScanning { get; }

    /// <summary>Every fixed drive that is ready (C:, D: …), not only the ones holding scan roots.</summary>
    IDataResult<List<DriveSummary>> GetDrives();

    /// <summary>Walks the given drives (all fixed drives when empty) for the biggest files and folders.</summary>
    Task<IDataResult<DiskReport>> ScanAsync(IReadOnlyList<string> drives, IProgress<DiskProgress>? progress, CancellationToken ct);

    /// <summary>Removes big files from the disk page. Mode: quarantine | trash | delete. Locked and changed files are skipped.</summary>
    IDataResult<Operation> RemoveFiles(IReadOnlyCollection<string> fileIds, string mode);
}
