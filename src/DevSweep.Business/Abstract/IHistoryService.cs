// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Abstract;

public interface IHistoryService
{
    /// <summary>Every operation, newest first.</summary>
    IDataResult<List<Operation>> GetAll();

    /// <summary>A new, empty operation. Mode: quarantine | move | trash | delete.</summary>
    Operation Start(string kind, string title, string mode);

    /// <summary>Totals the operation and adds it to the history.</summary>
    void Record(Operation op);

    /// <summary>Puts every item of an operation back where it was, when that spot is still free.</summary>
    IDataResult<Operation> Undo(string operationId);

    /// <summary>Deletes quarantined items whose retention period has passed. Data: bytes freed.</summary>
    IDataResult<long> PurgeExpired();
}
