// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Concrete;

public sealed class HistoryManager(IHistoryDal historyDal, IScanStateService state, ISettingsService settings) : IHistoryService
{
    public IDataResult<List<Operation>> GetAll() =>
        new SuccessDataResult<List<Operation>>(historyDal.GetAll().OrderByDescending(o => o.Time).ToList());

    public Operation Start(string kind, string title, string mode) => new()
    {
        Id = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..6],
        Time = DateTimeOffset.Now,
        Kind = kind,
        Title = title,
        Mode = mode,
        ExpiresAt = mode == "quarantine" ? DateTimeOffset.Now.AddDays(settings.Current.QuarantineDays) : null,
    };

    public void Record(Operation op)
    {
        op.Bytes = op.Items.Sum(i => i.Bytes);
        if (op.Items.Count == 0) op.State = "failed";
        historyDal.Add(op);
    }

    public IDataResult<Operation> Undo(string operationId)
    {
        lock (state.Gate)
        {
            var all = historyDal.GetAll();
            var op = all.FirstOrDefault(o => o.Id == operationId);
            if (op is null) return new ErrorDataResult<Operation>(Messages.OperationNotFound);
            if (op.State is not ("active" or "partial")) return new ErrorDataResult<Operation>(Messages.OperationCannotBeUndone, op);
            if (op.Mode == "trash") return new ErrorDataResult<Operation>(Messages.TrashCannotBeUndone, op);
            if (op.Mode == "delete") return new ErrorDataResult<Operation>(Messages.DeletedCannotBeUndone, op);

            var restored = new List<OperationItem>();
            foreach (var item in op.Items.Where(i => !i.Restored))
            {
                if (File.Exists(item.From) || Directory.Exists(item.From))
                {
                    op.Errors.Add(Messages.OriginalPlaceTaken(item.From));
                    continue;
                }
                var err = Quarantine.Move(item.To, item.From);
                if (err is null)
                {
                    item.Restored = true;
                    restored.Add(item);
                }
                else op.Errors.Add(err);
            }
            op.State = op.Items.All(i => i.Restored) ? "undone" : "partial";
            historyDal.SaveAll(all);
            if (op.Mode == "quarantine") Quarantine.RemoveEmptyBatches(op);
            // Put what came back into the saved results, so no new scan is needed to see it.
            state.RestoreIntoScan(op, restored);
            state.ApplyDiskChanges(op, isUndo: true, restored);
            state.Persist();
            return new SuccessDataResult<Operation>(op);
        }
    }

    public IDataResult<long> PurgeExpired()
    {
        lock (state.Gate)
        {
            var all = historyDal.GetAll();
            long freed = 0;
            foreach (var op in all.Where(o => o.Mode == "quarantine" && o.State is "active" or "partial" && o.ExpiresAt < DateTimeOffset.Now))
            {
                foreach (var item in op.Items.Where(i => !i.Restored && Quarantine.IsInQuarantine(i.To)))
                {
                    try { Quarantine.DeleteForGood(item.To); freed += item.Bytes; }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { op.Errors.Add(ex.Message); }
                }
                op.State = "purged";
                Quarantine.RemoveEmptyBatches(op);
            }
            historyDal.SaveAll(all);
            return new SuccessDataResult<long>(freed);
        }
    }
}
