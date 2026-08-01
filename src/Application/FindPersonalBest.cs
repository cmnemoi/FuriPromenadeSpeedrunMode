namespace PromenadeSpeedrunMode;

internal sealed class FindPersonalBest
{
    private readonly IPromenadeRecordStore store;

    internal FindPersonalBest(IPromenadeRecordStore store)
    {
        this.store = store;
    }

    internal PromenadeRun? Execute(PromenadeCharacter character)
    {
        return store.TryLoad(out PromenadeRecords records) ? records.Find(character) : null;
    }
}
