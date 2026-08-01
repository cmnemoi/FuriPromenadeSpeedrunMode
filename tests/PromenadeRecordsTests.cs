using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace PromenadeSpeedrunMode.Tests;

public sealed class PromenadeRecordsTests
{
    // @spec promenade-records::complete-runs-only
    [Fact]
    public void Canonical_boss_order_is_stable()
    {
        Assert.Equal(new[]
        {
            "LAW", "NEMESIS", "WISE", "SCALE", "FATHER",
            "WING", "MAZE", "CHALLENGER", "HORN", "MOTHERSHIP"
        }, PromenadeRun.RequiredBosses);
    }

    // @spec promenade-records::complete-runs-only
    [Fact]
    public void Incomplete_run_is_rejected()
    {
        PromenadeRecords records = new PromenadeRecords();
        PromenadeRun incomplete = PromenadeRun.FromSplits(new[] { new PromenadeSplit("LAW", 1f, 0, 0) });

        Assert.False(records.Record(PromenadeCharacter.Classic, incomplete));
        Assert.Null(records.Find(PromenadeCharacter.Classic));
    }

    // @spec promenade-records::best-dimensions
    [Fact]
    public void Best_time_hits_and_ko_can_come_from_different_runs()
    {
        PromenadeRecords records = new PromenadeRecords();

        records.Record(PromenadeCharacter.Classic, CompleteRun(time: 1f, hits: 10, ko: 10));
        records.Record(PromenadeCharacter.Classic, CompleteRun(time: 2f, hits: 1, ko: 8));
        records.Record(PromenadeCharacter.Classic, CompleteRun(time: 3f, hits: 5, ko: 0));

        PromenadeRun best = Assert.IsType<PromenadeRun>(records.Find(PromenadeCharacter.Classic));
        foreach (PromenadeSplit split in best.Splits)
        {
            Assert.Equal(1f, split.Time);
            Assert.Equal(1, split.Hits);
            Assert.Equal(0, split.Ko);
        }
    }

    // @spec promenade-records::best-dimensions
    [Fact]
    public void Newer_run_supplies_a_dimension_when_totals_are_equal()
    {
        PromenadeRecords records = new PromenadeRecords();
        records.Record(PromenadeCharacter.Classic, RunWithDistribution(first: 2f, others: 2f));
        records.Record(PromenadeCharacter.Classic, RunWithDistribution(first: 11f, others: 1f));

        PromenadeRun best = Assert.IsType<PromenadeRun>(records.Find(PromenadeCharacter.Classic));
        Assert.Equal(11f, best.GetSplit("LAW").Time);
        Assert.Equal(1f, best.GetSplit("NEMESIS").Time);
    }

    // @spec promenade-records::character-isolation
    [Fact]
    public void Classic_and_Onnamusha_records_are_independent()
    {
        PromenadeRecords records = new PromenadeRecords();

        records.Record(PromenadeCharacter.Classic, CompleteRun(time: 1f, hits: 2, ko: 3));
        records.Record(PromenadeCharacter.Onnamusha, CompleteRun(time: 4f, hits: 5, ko: 6));

        Assert.Equal(10f, records.Find(PromenadeCharacter.Classic)!.TotalTime);
        Assert.Equal(40f, records.Find(PromenadeCharacter.Onnamusha)!.TotalTime);
    }

    // @spec promenade-records::local-round-trip
    [Fact]
    public void Text_store_round_trip_preserves_records()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, "records.txt");
        try
        {
            TextPromenadeRecordStore store = new TextPromenadeRecordStore(path, _ => { }, _ => { });
            PromenadeRecords expected = new PromenadeRecords();
            expected.Record(PromenadeCharacter.Classic, CompleteRun(1.25f, 2, 3));
            expected.Record(PromenadeCharacter.Onnamusha, CompleteRun(4.5f, 5, 6));

            Assert.True(store.TrySave(expected));
            Assert.True(store.TryLoad(out PromenadeRecords actual));
            AssertRunsEqual(expected.Find(PromenadeCharacter.Classic)!, actual.Find(PromenadeCharacter.Classic)!);
            AssertRunsEqual(expected.Find(PromenadeCharacter.Onnamusha)!, actual.Find(PromenadeCharacter.Onnamusha)!);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    // @spec promenade-records::complete-runs-only
    [Theory]
    [InlineData("NaN|0|0")]
    [InlineData("Infinity|0|0")]
    [InlineData("0|0|0")]
    [InlineData("-1|0|0")]
    [InlineData("1|-1|0")]
    [InlineData("1|0|-1")]
    public void Invalid_persisted_splits_are_ignored(string invalidValues)
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, "records.txt");
        Directory.CreateDirectory(directory);
        List<string> lines = new List<string> { "[Classic]" };
        foreach (string boss in PromenadeRun.RequiredBosses)
            lines.Add(boss + "|" + (boss == "LAW" ? invalidValues : "1|0|0"));
        File.WriteAllLines(path, lines);
        try
        {
            TextPromenadeRecordStore store = new TextPromenadeRecordStore(path, _ => { }, _ => { });

            Assert.True(store.TryLoad(out PromenadeRecords records));
            Assert.Null(records.Find(PromenadeCharacter.Classic));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // @spec promenade-records::complete-runs-only
    [Fact]
    public void Duplicate_boss_splits_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => PromenadeRun.FromSplits(new[]
        {
            new PromenadeSplit("LAW", 1f, 0, 0),
            new PromenadeSplit("LAW", 2f, 0, 0)
        }));
    }

    // @spec promenade-records::complete-runs-only
    [Fact]
    public void Unknown_boss_prevents_a_run_from_being_complete()
    {
        List<PromenadeSplit> splits = new List<PromenadeSplit>();
        foreach (string boss in PromenadeRun.RequiredBosses)
            splits.Add(new PromenadeSplit(boss, 1f, 0, 0));
        splits.Add(new PromenadeSplit("UNKNOWN", 1f, 0, 0));
        PromenadeRecords records = new PromenadeRecords();

        Assert.False(records.Record(PromenadeCharacter.Classic, PromenadeRun.FromSplits(splits)));
    }

    private static PromenadeRun CompleteRun(float time, int hits, int ko)
    {
        List<PromenadeSplit> splits = new List<PromenadeSplit>();
        foreach (string boss in PromenadeRun.RequiredBosses)
            splits.Add(new PromenadeSplit(boss, time, hits, ko));
        return PromenadeRun.FromSplits(splits);
    }

    private static PromenadeRun RunWithDistribution(float first, float others)
    {
        List<PromenadeSplit> splits = new List<PromenadeSplit>();
        foreach (string boss in PromenadeRun.RequiredBosses)
        {
            float value = boss == "LAW" ? first : others;
            splits.Add(new PromenadeSplit(boss, value, (int)value, (int)value));
        }
        return PromenadeRun.FromSplits(splits);
    }

    private static void AssertRunsEqual(PromenadeRun expected, PromenadeRun actual)
    {
        Assert.Equal(expected.TotalTime, actual.TotalTime);
        Assert.Equal(expected.TotalHits, actual.TotalHits);
        Assert.Equal(expected.TotalKo, actual.TotalKo);
        foreach (PromenadeSplit expectedSplit in expected.Splits)
        {
            PromenadeSplit actualSplit = actual.GetSplit(expectedSplit.BossId);
            Assert.Equal(expectedSplit.Time, actualSplit.Time);
            Assert.Equal(expectedSplit.Hits, actualSplit.Hits);
            Assert.Equal(expectedSplit.Ko, actualSplit.Ko);
        }
    }
}
