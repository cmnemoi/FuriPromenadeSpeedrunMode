using System.Collections.Generic;

namespace PromenadeSpeedrunMode;

internal sealed class PromenadeRecords
{
    private readonly Dictionary<PromenadeCharacter, PromenadeRun> records = new Dictionary<PromenadeCharacter, PromenadeRun>();

    internal PromenadeRun? Find(PromenadeCharacter character)
    {
        return records.TryGetValue(character, out PromenadeRun? run) ? run : null;
    }

    // @spec promenade-records::complete-runs-only
    // @spec promenade-records::character-isolation
    internal bool Record(PromenadeCharacter character, PromenadeRun run)
    {
        if (!run.IsComplete)
            return false;

        records[character] = records.TryGetValue(character, out PromenadeRun? previous)
            ? BestOf(previous!, run)
            : run;
        return true;
    }

    // @spec promenade-records::best-dimensions
    private static PromenadeRun BestOf(PromenadeRun previous, PromenadeRun candidate)
    {
        PromenadeRun timeSource = previous.TotalTime < candidate.TotalTime ? previous : candidate;
        PromenadeRun hitsSource = previous.TotalHits < candidate.TotalHits ? previous : candidate;
        PromenadeRun koSource = previous.TotalKo < candidate.TotalKo ? previous : candidate;
        List<PromenadeSplit> best = new List<PromenadeSplit>();

        foreach (string boss in PromenadeRun.RequiredBosses)
        {
            best.Add(new PromenadeSplit(
                boss,
                timeSource.GetSplit(boss).Time,
                hitsSource.GetSplit(boss).Hits,
                koSource.GetSplit(boss).Ko));
        }
        return PromenadeRun.FromSplits(best);
    }
}
