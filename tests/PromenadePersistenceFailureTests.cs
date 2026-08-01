using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace PromenadeSpeedrunMode.Tests;

public sealed class PromenadePersistenceFailureTests
{
    // @spec promenade-records::safe-persistence
    [Fact]
    public void Failed_write_keeps_the_previous_file_and_returns_false()
    {
        string directory = NewDirectory();
        string path = Path.Combine(directory, "records.txt");
        List<string> errors = new List<string>();
        try
        {
            TextPromenadeRecordStore store = new TextPromenadeRecordStore(path, _ => { }, errors.Add);
            PromenadeRecords previous = RecordsWith(time: 1f);
            Assert.True(store.TrySave(previous));
            string previousContents = File.ReadAllText(path);
            Directory.CreateDirectory(path + ".tmp");

            Assert.False(store.TrySave(RecordsWith(time: 2f)));
            Assert.Equal(previousContents, File.ReadAllText(path));
            Assert.NotEmpty(errors);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // @spec promenade-records::safe-persistence
    [Fact]
    public void Failed_read_is_logged_and_the_next_operation_retries()
    {
        string directory = NewDirectory();
        string path = Path.Combine(directory, "records.txt");
        List<string> errors = new List<string>();
        try
        {
            TextPromenadeRecordStore store = new TextPromenadeRecordStore(path, _ => { }, errors.Add);
            Assert.True(store.TrySave(RecordsWith(time: 1f)));

            using (FileStream locked = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.False(store.TryLoad(out _));

            Assert.NotEmpty(errors);
            Assert.True(store.TryLoad(out PromenadeRecords loaded));
            Assert.NotNull(loaded.Find(PromenadeCharacter.Classic));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // @spec promenade-records::safe-persistence
    [Fact]
    public void Persistence_failure_does_not_escape_the_record_command()
    {
        string directory = NewDirectory();
        string path = Path.Combine(directory, "records.txt");
        try
        {
            TextPromenadeRecordStore store = new TextPromenadeRecordStore(path, _ => { }, _ => { });
            Directory.CreateDirectory(path + ".tmp");
            RecordCompletedRun command = new RecordCompletedRun(store);

            Assert.False(command.Execute(PromenadeCharacter.Classic, CompleteRun(1f)));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string NewDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static PromenadeRecords RecordsWith(float time)
    {
        PromenadeRecords records = new PromenadeRecords();
        records.Record(PromenadeCharacter.Classic, CompleteRun(time));
        return records;
    }

    private static PromenadeRun CompleteRun(float time)
    {
        List<PromenadeSplit> splits = new List<PromenadeSplit>();
        foreach (string boss in PromenadeRun.RequiredBosses)
            splits.Add(new PromenadeSplit(boss, time, 0, 0));
        return PromenadeRun.FromSplits(splits);
    }
}
