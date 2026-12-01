// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.DataAccess.Abstract;

/// <summary>history.json: every clean-up, newest last.</summary>
public interface IHistoryDal
{
    List<Operation> GetAll();

    void SaveAll(List<Operation> operations);

    void Add(Operation operation);
}
