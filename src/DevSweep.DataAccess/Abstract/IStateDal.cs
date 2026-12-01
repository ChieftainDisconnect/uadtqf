namespace DevSweep.DataAccess.Abstract;

/// <summary>state.json: the last scan and disk report, so the app opens with them.</summary>
public interface IStateDal
{
    /// <summary>The saved state, or null when there is none or it was written in an older shape.</summary>
    SavedState? Get();

    /// <summary>Saves both reports. Never throws: not being able to save must not break a scan or a clean-up.</summary>
    void Save(ScanResult? scan, DiskReport? disk);
}
