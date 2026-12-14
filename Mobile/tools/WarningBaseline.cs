#:property PublishAot=false
// WarningBaseline: records a repository's existing build warnings (file + rule + count) and fails on new ones.
// Spec: specs/036-deterministic-engineering (contracts/checks.md). Run with the .NET 10 SDK as a file-based app
// (PublishAot is off so no AOT compiler package is restored):
//   dotnet run --file tools/WarningBaseline.cs -- capture <log> <baseline.json> --section <name> [--command "<build command>"]
//   dotnet run --file tools/WarningBaseline.cs -- check <log> <baseline.json> --section <name>
//   dotnet run --file tools/WarningBaseline.cs -- self-test
// The log comes from: dotnet build <target> --no-incremental -flp:"v=q;warningsonly;logfile=artifacts/warnings.log"
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

return Cli.Run(args);

record Finding(string File, int Line, int Column, string Rule, bool Outside);

record Entry(string File, string Rule, int Count);

record Baseline(string Sdk, string Generated, SortedDictionary<string, string> Commands, SortedDictionary<string, List<Entry>> Sections);

record CheckResult(List<string> Lines, int NewCount, int LowerCount)
{
    public int ExitCode => NewCount > 0 ? 1 : 0;
}

static class Warnings
{
    // path(line,col): warning RULE: message [project]   or   path : warning RULE: message   (optional "12>" node prefix)
    static readonly Regex WarningLine = new(
        @"^\s*(?:\d+>)?(?<path>.*?)(?:\((?<line>\d+)(?:,(?<col>\d+))?(?:,\d+,\d+)?\))?\s*:\s*warning\s+(?<rule>[A-Za-z][A-Za-z0-9_]*)\s*:",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    static readonly Regex DriveRooted = new(@"^[A-Za-z]:/", RegexOptions.Compiled);

    public static List<Finding> Parse(IEnumerable<string> lines, string root)
    {
        var normalizedRoot = root.Replace('\\', '/').TrimEnd('/');
        var ignoreCase = DriveRooted.IsMatch(normalizedRoot + "/");
        var seen = new HashSet<Finding>();
        var result = new List<Finding>();
        foreach (var raw in lines)
        {
            var match = WarningLine.Match(raw);
            if (!match.Success)
            {
                continue;
            }

            var (file, outside) = Relative(match.Groups["path"].Value.Trim(), normalizedRoot, ignoreCase);
            var finding = new Finding(
                file,
                match.Groups["line"].Success ? int.Parse(match.Groups["line"].Value) : 0,
                match.Groups["col"].Success ? int.Parse(match.Groups["col"].Value) : 0,
                match.Groups["rule"].Value,
                outside);
            if (seen.Add(finding))
            {
                result.Add(finding);
            }
        }

        return result;
    }

    static (string File, bool Outside) Relative(string path, string root, bool ignoreCase)
    {
        var normalized = path.Replace('\\', '/');
        var rooted = normalized.StartsWith('/') || DriveRooted.IsMatch(normalized);
        if (!rooted)
        {
            return (normalized, false);
        }

        var prefix = root + "/";
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return normalized.StartsWith(prefix, comparison) ? (normalized[prefix.Length..], false) : (normalized, true);
    }

    public static List<Entry> Group(IEnumerable<Finding> findings) =>
        findings
            .Where(f => !f.Outside)
            .GroupBy(f => (f.File, f.Rule))
            .Select(g => new Entry(g.Key.File, g.Key.Rule, g.Count()))
            .OrderBy(e => e.File, StringComparer.Ordinal)
            .ThenBy(e => e.Rule, StringComparer.Ordinal)
            .ToList();

    public static string Serialize(Baseline baseline)
    {
        var options = new JsonWriterOptions
        {
            Indented = true,
            NewLine = "\n",
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, options))
        {
            writer.WriteStartObject();
            writer.WriteString("sdk", baseline.Sdk);
            writer.WriteString("generated", baseline.Generated);
            writer.WriteStartObject("commands");
            foreach (var (section, command) in baseline.Commands)
            {
                writer.WriteString(section, command);
            }

            writer.WriteEndObject();
            writer.WriteStartObject("sections");
            foreach (var (section, entries) in baseline.Sections)
            {
                writer.WriteStartArray(section);
                foreach (var entry in Sorted(entries))
                {
                    writer.WriteStartObject();
                    writer.WriteString("file", entry.File);
                    writer.WriteString("rule", entry.Rule);
                    writer.WriteNumber("count", entry.Count);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    public static Baseline Deserialize(string json)
    {
        using var document = JsonDocument.Parse(json);
        var rootElement = document.RootElement;
        var commands = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (rootElement.TryGetProperty("commands", out var commandsElement))
        {
            foreach (var property in commandsElement.EnumerateObject())
            {
                commands[property.Name] = property.Value.GetString() ?? "";
            }
        }

        var sections = new SortedDictionary<string, List<Entry>>(StringComparer.Ordinal);
        foreach (var section in rootElement.GetProperty("sections").EnumerateObject())
        {
            sections[section.Name] = section.Value.EnumerateArray()
                .Select(e => new Entry(e.GetProperty("file").GetString()!, e.GetProperty("rule").GetString()!, e.GetProperty("count").GetInt32()))
                .ToList();
        }

        return new Baseline(
            rootElement.GetProperty("sdk").GetString() ?? "",
            rootElement.GetProperty("generated").GetString() ?? "",
            commands,
            sections);
    }

    public static Baseline Capture(Baseline? existing, string section, List<Entry> entries, string sdk, string date, string? command)
    {
        var commands = new SortedDictionary<string, string>(existing?.Commands ?? new SortedDictionary<string, string>(), StringComparer.Ordinal);
        var sections = new SortedDictionary<string, List<Entry>>(
            existing?.Sections ?? new SortedDictionary<string, List<Entry>>(), StringComparer.Ordinal);
        sections[section] = Sorted(entries).ToList();
        if (command is not null)
        {
            commands[section] = command;
        }

        return new Baseline(sdk, date, commands, sections);
    }

    public static CheckResult Check(Baseline baseline, string section, List<Finding> findings, string sdk)
    {
        var lines = new List<string>();
        if (!string.Equals(baseline.Sdk, sdk, StringComparison.Ordinal))
        {
            lines.Add($"NOTE SDK differs from baseline (baseline {baseline.Sdk}, now {sdk})");
        }

        if (!baseline.Sections.TryGetValue(section, out var baselineEntries))
        {
            lines.Add($"NOTE section '{section}' is not in the baseline: every warning counts as new");
            baselineEntries = new List<Entry>();
        }

        var expected = baselineEntries.ToDictionary(e => (e.File, e.Rule), e => e.Count);
        var current = Group(findings).ToDictionary(e => (e.File, e.Rule), e => e.Count);
        var newCount = 0;
        foreach (var ((file, rule), now) in current.OrderBy(k => k.Key.File, StringComparer.Ordinal).ThenBy(k => k.Key.Rule, StringComparer.Ordinal))
        {
            var before = expected.GetValueOrDefault((file, rule));
            if (now <= before)
            {
                continue;
            }

            newCount += now - before;
            foreach (var finding in findings.Where(f => !f.Outside && f.File == file && f.Rule == rule).OrderBy(f => f.Line).ThenBy(f => f.Column))
            {
                lines.Add($"NEW  {Position(finding)} {rule}  (baseline {before}, now {now})");
            }
        }

        var lowerCount = 0;
        foreach (var entry in Sorted(baselineEntries))
        {
            var now = current.GetValueOrDefault((entry.File, entry.Rule));
            if (now < entry.Count)
            {
                lowerCount++;
                lines.Add($"LOWER {entry.File} {entry.Rule}  (baseline {entry.Count}, now {now}): baseline can be lowered");
            }
        }

        foreach (var finding in findings.Where(f => f.Outside))
        {
            lines.Add($"OUTSIDE {Position(finding)} {finding.Rule}  (outside the repository, never baselined)");
        }

        lines.Add($"036 warnings [{section}]: {newCount} new, {lowerCount} can be lowered."
            + (newCount > 0 ? " Fix the new finding or, for a moved file, update warnings-baseline.json in the same commit." : ""));
        return new CheckResult(lines, newCount, lowerCount);
    }

    static string Position(Finding f) => f.Line > 0 ? $"{f.File}({f.Line},{f.Column})" : f.File;

    static IEnumerable<Entry> Sorted(IEnumerable<Entry> entries) =>
        entries.OrderBy(e => e.File, StringComparer.Ordinal).ThenBy(e => e.Rule, StringComparer.Ordinal);
}

static class Cli
{
    const string Usage =
        "usage: capture <log> <baseline.json> --section <name> [--command \"<build command>\"] [--root <dir>] [--sdk <version>]\n"
        + "       check <log> <baseline.json> --section <name> [--root <dir>] [--sdk <version>]\n"
        + "       self-test";

    public static int Run(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }

        if (args[0] == "self-test")
        {
            return SelfTest.Run();
        }

        if (args[0] is not ("capture" or "check") || args.Length < 3)
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }

        var options = Options(args.Skip(3).ToArray());
        if (!options.TryGetValue("section", out var section))
        {
            Console.Error.WriteLine("--section is required\n" + Usage);
            return 2;
        }

        var log = args[1];
        var baselinePath = args[2];
        if (!File.Exists(log))
        {
            Console.Error.WriteLine($"log not found: {log}");
            return 2;
        }

        var root = options.GetValueOrDefault("root") ?? Command("git", "rev-parse --show-toplevel") ?? Directory.GetCurrentDirectory();
        var sdk = options.GetValueOrDefault("sdk") ?? Command("dotnet", "--version") ?? "unknown";
        var findings = Warnings.Parse(File.ReadAllLines(log), root);

        if (args[0] == "capture")
        {
            var existing = File.Exists(baselinePath) ? Warnings.Deserialize(File.ReadAllText(baselinePath)) : null;
            var entries = Warnings.Group(findings);
            var baseline = Warnings.Capture(existing, section, entries, sdk, DateTime.Now.ToString("yyyy-MM-dd"), options.GetValueOrDefault("command"));
            File.WriteAllText(baselinePath, Warnings.Serialize(baseline), new UTF8Encoding(false));
            Console.WriteLine($"captured section '{section}': {entries.Count} entries, {entries.Sum(e => e.Count)} warnings, "
                + $"{findings.Count(f => f.Outside)} outside the repository (not baselined); SDK {sdk}");
            return 0;
        }

        if (!File.Exists(baselinePath))
        {
            Console.Error.WriteLine($"baseline not found: {baselinePath}");
            return 2;
        }

        var result = Warnings.Check(Warnings.Deserialize(File.ReadAllText(baselinePath)), section, findings, sdk);
        foreach (var line in result.Lines)
        {
            Console.WriteLine(line);
        }

        return result.ExitCode;
    }

    static Dictionary<string, string> Options(string[] rest)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i + 1 < rest.Length; i += 2)
        {
            if (rest[i].StartsWith("--", StringComparison.Ordinal))
            {
                options[rest[i][2..]] = rest[i + 1];
            }
        }

        return options;
    }

    static string? Command(string file, string arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(file, arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            });
            if (process is null)
            {
                return null;
            }

            var output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            return process.ExitCode == 0 && output.Length > 0 ? output : null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}

static class SelfTest
{
    const string WinRoot = @"C:\work\repo";
    const string LinuxRoot = "/home/runner/work/repo/repo";

    static string W(string path, int line, int col, string rule) =>
        $"{path}({line},{col}): warning {rule}: message text [{WinRoot}\\src\\App.csproj]";

    static Baseline Base(params Entry[] entries) => new(
        "10.0.401",
        "2026-12-14",
        new SortedDictionary<string, string>(StringComparer.Ordinal),
        new SortedDictionary<string, List<Entry>>(StringComparer.Ordinal) { ["build"] = entries.ToList() });

    static List<Finding> Log(params string[] lines) => Warnings.Parse(lines, WinRoot);

    public static int Run()
    {
        var cases = new List<(string Name, Func<bool> Test)>
        {
            ("new warning in a file with no baseline entry is NEW, exit 1", () =>
            {
                var r = Warnings.Check(Base(), "build", Log(W($@"{WinRoot}\src\A.cs", 3, 5, "CS8600")), "10.0.401");
                return r.ExitCode == 1 && r.NewCount == 1 && r.Lines.Any(l => l.StartsWith("NEW") && l.Contains("src/A.cs(3,5) CS8600"));
            }),
            ("count above the baseline is NEW", () =>
            {
                var r = Warnings.Check(Base(new Entry("src/A.cs", "CS8600", 1)), "build",
                    Log(W($@"{WinRoot}\src\A.cs", 3, 5, "CS8600"), W($@"{WinRoot}\src\A.cs", 9, 1, "CS8600")), "10.0.401");
                return r.ExitCode == 1 && r.Lines.Any(l => l.Contains("baseline 1, now 2"));
            }),
            ("count below the baseline says it can be lowered, exit 0", () =>
            {
                var r = Warnings.Check(Base(new Entry("src/A.cs", "CS8600", 2)), "build",
                    Log(W($@"{WinRoot}\src\A.cs", 3, 5, "CS8600")), "10.0.401");
                return r.ExitCode == 0 && r.LowerCount == 1 && r.Lines.Any(l => l.StartsWith("LOWER") && l.Contains("baseline can be lowered"));
            }),
            ("a warning MSBuild repeats is counted once", () =>
            {
                var line = W($@"{WinRoot}\src\A.cs", 3, 5, "CS8600");
                var entries = Warnings.Group(Log(line, line, line));
                return entries.Count == 1 && entries[0].Count == 1;
            }),
            ("Windows and Linux paths become repository-relative with /", () =>
            {
                var win = Warnings.Parse(new[] { W($@"{WinRoot}\src\A.cs", 1, 1, "CS0168") }, WinRoot);
                var linux = Warnings.Parse(new[] { $"{LinuxRoot}/src/A.cs(1,1): warning CS0168: text [{LinuxRoot}/src/App.csproj]" }, LinuxRoot);
                return win.Single().File == "src/A.cs" && linux.Single().File == "src/A.cs";
            }),
            ("a path outside the repository is reported but never baselined", () =>
            {
                var findings = Log(W(@"C:\Users\x\.nuget\packages\lib\1.0\Gen.cs", 1, 1, "CS1591"));
                var r = Warnings.Check(Base(), "build", findings, "10.0.401");
                return findings.Single().Outside && Warnings.Group(findings).Count == 0
                    && r.ExitCode == 0 && r.Lines.Any(l => l.StartsWith("OUTSIDE"));
            }),
            ("a moved file reports its warnings as NEW until the baseline is updated", () =>
            {
                var r = Warnings.Check(Base(new Entry("src/Old.cs", "CS8618", 1)), "build",
                    Log(W($@"{WinRoot}\src\New.cs", 4, 2, "CS8618")), "10.0.401");
                return r.ExitCode == 1 && r.Lines.Any(l => l.StartsWith("NEW") && l.Contains("src/New.cs"))
                    && r.Lines.Any(l => l.StartsWith("LOWER") && l.Contains("src/Old.cs"));
            }),
            ("capture is deterministic: same input, byte-identical JSON sorted by file then rule", () =>
            {
                var findings = Log(W($@"{WinRoot}\src\b.cs", 1, 1, "CS2"), W($@"{WinRoot}\src\B.cs", 1, 1, "CS1"),
                    W($@"{WinRoot}\src\a.cs", 1, 1, "CS9"), W($@"{WinRoot}\src\a.cs", 2, 1, "CS1"));
                var one = Warnings.Serialize(Warnings.Capture(null, "build", Warnings.Group(findings), "10.0.401", "2026-12-14", "dotnet build"));
                var two = Warnings.Serialize(Warnings.Capture(null, "build", Warnings.Group(findings.AsEnumerable().Reverse()), "10.0.401", "2026-12-14", "dotnet build"));
                var order = Warnings.Deserialize(one).Sections["build"].Select(e => $"{e.File}|{e.Rule}").ToArray();
                return one == two && !one.Contains('\r')
                    && order.SequenceEqual(new[] { "src/B.cs|CS1", "src/a.cs|CS1", "src/a.cs|CS9", "src/b.cs|CS2" });
            }),
            ("SDK mismatch prints a note and does not change the exit code", () =>
            {
                var clean = Warnings.Check(Base(), "build", new List<Finding>(), "10.0.405");
                var same = Warnings.Check(Base(), "build", new List<Finding>(), "10.0.401");
                return clean.ExitCode == 0 && clean.Lines.Any(l => l.Contains("SDK differs from baseline (baseline 10.0.401, now 10.0.405)"))
                    && !same.Lines.Any(l => l.Contains("SDK differs"));
            }),
            ("capturing one section keeps the other sections unchanged", () =>
            {
                var tests = new List<Entry> { new("Mobile/Core/A.cs", "CS8602", 2) };
                var first = Warnings.Capture(null, "tests", tests, "10.0.401", "2026-12-14", "dotnet build tests");
                var json = Warnings.Serialize(first);
                var second = Warnings.Capture(Warnings.Deserialize(json), "android", new List<Entry> { new("Mobile/App/B.cs", "CA1416", 1) },
                    "10.0.401", "2026-12-15", "dotnet build android");
                var kept = second.Sections["tests"];
                return kept.Count == 1 && kept[0] == tests[0] && second.Sections["android"].Count == 1
                    && second.Commands["tests"] == "dotnet build tests" && second.Commands["android"] == "dotnet build android";
            }),
            ("non-warning lines and project-level warnings without a position are handled", () =>
            {
                var findings = Log("Build succeeded.", "",
                    $@"{WinRoot}\src\App.csproj : warning NU1903: Package 'X' 1.0.0 has a known high severity vulnerability",
                    $"  12>{WinRoot}\\src\\A.cs(7,3): warning CA1822: Member can be static [{WinRoot}\\src\\App.csproj]");
                return findings.Count == 2
                    && findings.Any(f => f.File == "src/App.csproj" && f.Rule == "NU1903" && f.Line == 0)
                    && findings.Any(f => f.File == "src/A.cs" && f.Rule == "CA1822" && f.Line == 7);
            }),
        };

        var failed = 0;
        foreach (var (name, test) in cases)
        {
            bool ok;
            string detail = "";
            try { ok = test(); }
            catch (Exception ex) { ok = false; detail = $" ({ex.GetType().Name}: {ex.Message})"; }
            Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}{detail}");
            if (!ok) failed++;
        }

        Console.WriteLine($"self-test: {cases.Count - failed} passed, {failed} failed");
        return failed == 0 ? 0 : 1;
    }
}
