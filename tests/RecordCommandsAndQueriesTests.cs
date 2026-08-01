using System.Collections.Generic;
using Xunit;

namespace PromenadeSpeedrunMode.Tests;

public sealed class RecordCommandsAndQueriesTests
{
    // @spec promenade-records::complete-runs-only
    [Fact]
    public void Record_command_does_not_save_an_incomplete_run()
    {
        InMemoryRecordStore store = new InMemoryRecordStore();
        RecordCompletedRun command = new RecordCompletedRun(store);
        PromenadeRun incomplete = PromenadeRun.FromSplits(new[] { new PromenadeSplit("LAW", 1f, 0, 0) });

        Assert.False(command.Execute(PromenadeCharacter.Classic, incomplete));
        Assert.Equal(0, store.SaveCount);
    }

    // @spec promenade-records::character-isolation
    [Fact]
    public void Recorded_run_is_returned_by_the_personal_best_query()
    {
        InMemoryRecordStore store = new InMemoryRecordStore();
        RecordCompletedRun command = new RecordCompletedRun(store);
        FindPersonalBest query = new FindPersonalBest(store);
        List<PromenadeSplit> splits = new List<PromenadeSplit>();
        foreach (string boss in PromenadeRun.RequiredBosses)
            splits.Add(new PromenadeSplit(boss, 1f, 2, 3));

        Assert.True(command.Execute(PromenadeCharacter.Classic, PromenadeRun.FromSplits(splits)));
        Assert.NotNull(query.Execute(PromenadeCharacter.Classic));
        Assert.Null(query.Execute(PromenadeCharacter.Onnamusha));
    }

    private sealed class InMemoryRecordStore : IPromenadeRecordStore
    {
        private PromenadeRecords records = new PromenadeRecords();

        internal int SaveCount { get; private set; }

        public bool TryLoad(out PromenadeRecords loaded)
        {
            loaded = records;
            return true;
        }

        public bool TrySave(PromenadeRecords saved)
        {
            records = saved;
            SaveCount++;
            return true;
        }
    }
}
