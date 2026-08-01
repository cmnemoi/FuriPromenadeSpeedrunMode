namespace PromenadeSpeedrunMode;

internal interface IPromenadeRecordStore
{
    bool TryLoad(out PromenadeRecords records);
    bool TrySave(PromenadeRecords records);
}
