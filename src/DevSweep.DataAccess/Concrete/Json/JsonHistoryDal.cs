// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.DataAccess.Abstract;

namespace DevSweep.DataAccess.Concrete.Json;

public sealed class JsonHistoryDal(AppOptions options)
    : JsonFileRepositoryBase<List<Operation>>(options.HistoryFile, JsonDefaults.Options), IHistoryDal
{
    private readonly Lock _gate = new();

    public List<Operation> GetAll() => Read() ?? [];

    public void SaveAll(List<Operation> operations) => Write(operations);

    public void Add(Operation operation)
    {
        lock (_gate)
        {
            var all = GetAll();
            all.Add(operation);
            SaveAll(all);
        }
    }
}
