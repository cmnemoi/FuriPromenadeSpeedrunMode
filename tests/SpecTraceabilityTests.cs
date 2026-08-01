using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace PromenadeSpeedrunMode.Tests;

public sealed class SpecTraceabilityTests
{
    [Fact]
    public void Every_spec_rule_is_linked_to_tests_and_implementation()
    {
        string root = FindRepositoryRoot();
        string spec = File.ReadAllText(Path.Combine(root, "docs/specs/promenade-records.md"));
        string tests = ReadCsFiles(Path.Combine(root, "tests"));
        string implementation = ReadCsFiles(Path.Combine(root, "src"));
        IEnumerable<string> ids = Regex.Matches(spec, @"\{#([^}]+)\}")
            .Select(match => match.Groups[1].Value);

        foreach (string id in ids)
        {
            Assert.Contains("@spec " + id, tests);
            Assert.Contains("@spec " + id, implementation);
        }
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "PromenadeSpeedrunMode.csproj")))
            directory = directory.Parent;
        return Assert.IsType<DirectoryInfo>(directory).FullName;
    }

    private static string ReadCsFiles(string directory)
    {
        return string.Join("\n", Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)
                && !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
            .Select(File.ReadAllText));
    }
}
