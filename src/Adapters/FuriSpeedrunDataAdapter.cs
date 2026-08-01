using System.Collections.Generic;

namespace PromenadeSpeedrunMode;

internal static class FuriSpeedrunDataAdapter
{
    internal static PromenadeCharacter ToCharacter(bool onnamusha)
    {
        return onnamusha ? PromenadeCharacter.Onnamusha : PromenadeCharacter.Classic;
    }

    internal static PromenadeRun FromFuri(GlobalSpeedrunData data)
    {
        List<PromenadeSplit> splits = new List<PromenadeSplit>();
        foreach (KeyValuePair<string, Statistics> entry in (Dictionary<string, Statistics>)data.data)
        {
            splits.Add(new PromenadeSplit(entry.Key, entry.Value._time, entry.Value._hits, entry.Value._KO));
        }
        return PromenadeRun.FromSplits(splits);
    }

    internal static GlobalSpeedrunData ToFuri(PromenadeRun run)
    {
        GlobalSpeedrunData data = new GlobalSpeedrunData();
        foreach (PromenadeSplit split in run.Splits)
        {
            data.ReplaceStatistics(split.BossId, new Statistics
            {
                _time = split.Time,
                _hits = split.Hits,
                _KO = split.Ko
            });
        }
        return data;
    }
}
