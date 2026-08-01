using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Xunit;

namespace PromenadeSpeedrunMode.Tests;

public sealed class PromenadeCorruptionTests
{
    // @spec promenade-records::corruption-isolation
    [Fact]
    public void Valid_character_survives_when_the_other_section_is_corrupt()
    {
        string directory = NewDirectory();
        string path = Path.Combine(directory, "records.txt");
        try
        {
            List<string> lines = CompleteSection("Classic", 1.5f);
            lines.Add("[Onnamusha]");
            lines.Add("LAW|NaN|0|0");
            File.WriteAllLines(path, lines);
            TextPromenadeRecordStore store = Store(path);

            Assert.True(store.TryLoad(out PromenadeRecords records));
            Assert.NotNull(records.Find(PromenadeCharacter.Classic));
            Assert.Null(records.Find(PromenadeCharacter.Onnamusha));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // @spec promenade-records::corruption-isolation
    [Fact]
    public void Duplicate_sections_are_merged_as_successive_candidates()
    {
        string directory = NewDirectory();
        string path = Path.Combine(directory, "records.txt");
        try
        {
            List<string> lines = CompleteSection("Classic", 1f);
            lines.AddRange(CompleteSection("Classic", 2f));
            File.WriteAllLines(path, lines);

            Assert.True(Store(path).TryLoad(out PromenadeRecords records));
            Assert.Equal(10f, records.Find(PromenadeCharacter.Classic)!.TotalTime);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // @spec promenade-records::corruption-isolation
    // @spec promenade-records::safe-persistence
    [Fact]
    public void Unknown_only_file_is_not_overwritten()
    {
        string directory = NewDirectory();
        string path = Path.Combine(directory, "records.txt");
        const string contents = "[FutureFormat]\nLAW|1|0|0\n";
        try
        {
            File.WriteAllText(path, contents);
            TextPromenadeRecordStore store = Store(path);
            RecordCompletedRun command = new RecordCompletedRun(store);

            Assert.False(command.Execute(PromenadeCharacter.Classic, CompleteRun(2f)));
            Assert.Equal(contents, File.ReadAllText(path));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // @spec promenade-records::local-round-trip
    [Fact]
    public void Text_format_uses_invariant_culture_without_rounding()
    {
        string directory = NewDirectory();
        string path = Path.Combine(directory, "records.txt");
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            PromenadeRecords records = new PromenadeRecords();
            records.Record(PromenadeCharacter.Classic, CompleteRun(1.25f));

            Assert.True(Store(path).TrySave(records));
            Assert.Contains("LAW|1.25|0|0", File.ReadAllText(path));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            Directory.Delete(directory, recursive: true);
        }
    }

    private static TextPromenadeRecordStore Store(string path)
    {
        return new TextPromenadeRecordStore(path, _ => { }, _ => { });
    }

    private static string NewDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static List<string> CompleteSection(string section, float time)
    {
        List<string> lines = new List<string> { "[" + section + "]" };
        foreach (string boss in PromenadeRun.RequiredBosses)
            lines.Add(boss + "|" + time.ToString("R", CultureInfo.InvariantCulture) + "|0|0");
        return lines;
    }

    private static PromenadeRun CompleteRun(float time)
    {
        List<PromenadeSplit> splits = new List<PromenadeSplit>();
        foreach (string boss in PromenadeRun.RequiredBosses)
            splits.Add(new PromenadeSplit(boss, time, 0, 0));
        return PromenadeRun.FromSplits(splits);
    }
}
