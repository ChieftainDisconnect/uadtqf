// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Abstract;

public interface IScanService
{
    bool IsScanning { get; }

    /// <summary>Finds projects, NuGet versions, caches, folder suggestions and (macOS) Xcode data.</summary>
    Task<IDataResult<ScanResult>> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken ct);

    /// <summary>Marks a project as protected (never selected) or clears the mark. Data: the updated scan.</summary>
    IDataResult<ScanResult> SetProtected(string projectId, bool isProtected);

    /// <summary>The file or folder behind an id, checked to still exist.</summary>
    IDataResult<string> FindPath(string id);
}
