using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace PromenadeSpeedrunMode;

internal sealed class TextPromenadeRecordStore : IPromenadeRecordStore
{
    private readonly string filePath;
    private readonly Action<string> logWarning;
    private readonly Action<string> logError;

    internal TextPromenadeRecordStore(string filePath, Action<string> logWarning, Action<string> logError)
    {
        this.filePath = filePath;
        this.logWarning = logWarning;
        this.logError = logError;
    }

    // @spec promenade-records::local-round-trip
    // @spec promenade-records::safe-persistence
    public bool TryLoad(out PromenadeRecords records)
    {
        records = new PromenadeRecords();
        if (!File.Exists(filePath))
            return true;

        try
        {
            string[] lines = File.ReadAllLines(filePath);
            if (!Parse(lines, records) && HasData(lines))
                throw new InvalidDataException("No recognized Promenade record section was found.");
            return true;
        }
        catch (Exception exception)
        {
            records = new PromenadeRecords();
            logError("Could not load Promenade speedrun records: " + exception);
            return false;
        }
    }

    // @spec promenade-records::local-round-trip
    // @spec promenade-records::safe-persistence
    public bool TrySave(PromenadeRecords records)
    {
        string temporaryPath = filePath + ".tmp";
        try
        {
            string? directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllLines(temporaryPath, Serialize(records));
            if (File.Exists(filePath))
                File.Replace(temporaryPath, filePath, null);
            else
                File.Move(temporaryPath, filePath);
            return true;
        }
        catch (Exception exception)
        {
            logError("Could not save Promenade speedrun records: " + exception);
            return false;
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
            catch (Exception exception)
            {
                logWarning("Could not remove temporary Promenade record file: " + exception);
            }
        }
    }

    // @spec promenade-records::corruption-isolation
    private bool Parse(string[] lines, PromenadeRecords records)
    {
        PromenadeCharacter? character = null;
        List<PromenadeSplit> splits = new List<PromenadeSplit>();
        bool recognizedSection = false;

        void StoreSection()
        {
            if (!character.HasValue)
                return;
            try
            {
                if (!records.Record(character.Value, PromenadeRun.FromSplits(splits)))
                    logWarning("Ignored incomplete Promenade record section '" + character.Value + "'.");
            }
            catch (ArgumentException exception)
            {
                logWarning("Ignored invalid Promenade record section '" + character.Value + "': " + exception.Message);
            }
        }

        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                continue;
            if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
            {
                StoreSection();
                string section = line.Substring(1, line.Length - 2);
                character = ParseCharacter(section);
                recognizedSection |= character.HasValue;
                splits = new List<PromenadeSplit>();
                if (!character.HasValue)
                    logWarning("Ignored unknown Promenade record section '" + section + "'.");
                continue;
            }
            if (!character.HasValue)
                continue;

            if (!TryParseSplit(line, out PromenadeSplit? split))
                logWarning("Ignored invalid Promenade record on line " + (index + 1) + ".");
            else
                splits.Add(split!);
        }
        StoreSection();
        return recognizedSection;
    }

    private static bool HasData(string[] lines)
    {
        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (line.Length > 0 && !line.StartsWith("#", StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    private static string[] Serialize(PromenadeRecords records)
    {
        List<string> lines = new List<string> { "# Promenade speedrun personal bests" };
        AddRecord(lines, "Classic", records.Find(PromenadeCharacter.Classic));
        AddRecord(lines, "Onnamusha", records.Find(PromenadeCharacter.Onnamusha));
        return lines.ToArray();
    }

    private static void AddRecord(List<string> lines, string section, PromenadeRun? run)
    {
        if (run == null)
            return;

        lines.Add("[" + section + "]");
        foreach (string boss in PromenadeRun.RequiredBosses)
        {
            PromenadeSplit split = run.GetSplit(boss);
            lines.Add(string.Concat(
                split.BossId, "|",
                split.Time.ToString("R", CultureInfo.InvariantCulture), "|",
                split.Hits.ToString(CultureInfo.InvariantCulture), "|",
                split.Ko.ToString(CultureInfo.InvariantCulture)));
        }
    }

    private static PromenadeCharacter? ParseCharacter(string section)
    {
        if (section == "Classic")
            return PromenadeCharacter.Classic;
        if (section == "Onnamusha")
            return PromenadeCharacter.Onnamusha;
        return null;
    }

    private static bool TryParseSplit(string line, out PromenadeSplit? split)
    {
        split = null;
        string[] parts = line.Split('|');
        if (parts.Length != 4
            || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float time)
            || float.IsNaN(time)
            || float.IsInfinity(time)
            || time <= 0f
            || !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hits)
            || hits < 0
            || !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ko)
            || ko < 0)
            return false;

        try
        {
            split = new PromenadeSplit(parts[0], time, hits, ko);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
