using System;
using System.Collections.Generic;
using System.Linq;

namespace PromenadeSpeedrunMode;

internal enum PromenadeCharacter
{
    Classic,
    Onnamusha
}

internal sealed class PromenadeSplit
{
    internal PromenadeSplit(string bossId, float time, int hits, int ko)
    {
        if (string.IsNullOrWhiteSpace(bossId))
            throw new ArgumentException("A split requires a boss ID.", nameof(bossId));
        if (float.IsNaN(time) || float.IsInfinity(time) || time <= 0f)
            throw new ArgumentOutOfRangeException(nameof(time));
        if (hits < 0)
            throw new ArgumentOutOfRangeException(nameof(hits));
        if (ko < 0)
            throw new ArgumentOutOfRangeException(nameof(ko));

        BossId = bossId;
        Time = time;
        Hits = hits;
        Ko = ko;
    }

    internal string BossId { get; }
    internal float Time { get; }
    internal int Hits { get; }
    internal int Ko { get; }
}

internal sealed class PromenadeRun
{
    private static readonly string[] Bosses =
    {
        "LAW", "NEMESIS", "WISE", "SCALE", "FATHER",
        "WING", "MAZE", "CHALLENGER", "HORN", "MOTHERSHIP"
    };

    private readonly Dictionary<string, PromenadeSplit> splits;

    private PromenadeRun(Dictionary<string, PromenadeSplit> splits)
    {
        this.splits = splits;
    }

    internal static IReadOnlyList<string> RequiredBosses => Bosses;
    internal IEnumerable<PromenadeSplit> Splits => splits.Values;
    internal float TotalTime => splits.Values.Sum(split => split.Time);
    internal int TotalHits => splits.Values.Sum(split => split.Hits);
    internal int TotalKo => splits.Values.Sum(split => split.Ko);
    internal bool IsComplete => splits.Count == Bosses.Length && Bosses.All(splits.ContainsKey);

    // @spec promenade-records::complete-runs-only
    internal static PromenadeRun FromSplits(IEnumerable<PromenadeSplit> splits)
    {
        Dictionary<string, PromenadeSplit> byBoss = new Dictionary<string, PromenadeSplit>();
        foreach (PromenadeSplit split in splits)
        {
            if (byBoss.ContainsKey(split.BossId))
                throw new ArgumentException("A run cannot contain duplicate boss splits.", nameof(splits));
            byBoss.Add(split.BossId, split);
        }
        return new PromenadeRun(byBoss);
    }

    internal PromenadeSplit GetSplit(string bossId)
    {
        return splits[bossId];
    }
}
