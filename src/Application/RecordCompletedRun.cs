namespace PromenadeSpeedrunMode;

internal sealed class RecordCompletedRun
{
    private readonly IPromenadeRecordStore store;

    internal RecordCompletedRun(IPromenadeRecordStore store)
    {
        this.store = store;
    }

    // @spec promenade-records::complete-runs-only
    // @spec promenade-records::safe-persistence
    internal bool Execute(PromenadeCharacter character, PromenadeRun run)
    {
        if (!run.IsComplete || !store.TryLoad(out PromenadeRecords records) || !records.Record(character, run))
            return false;
        return store.TrySave(records);
    }
}
