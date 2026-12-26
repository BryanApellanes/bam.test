using System.Text.Json;

namespace Bam.Test.Tests.Unit;

/// <summary>
/// Pins the <c>bam-test-run/1</c> record (bamtest#10): a new record names its schema and never holds a null list, and a
/// record survives a JSON round trip through its init-only properties, which is how an admin page reads one back.
/// </summary>
[UnitTestMenu("TestRunRecordShould")]
public class TestRunRecordShould : UnitTestMenuContainer
{
    [UnitTest]
    public void NameItsSchemaAndStartWithEmptyLists()
    {
        When.A<TestRunRecord>("is created with no values",
            new TestRunRecord(),
            (record) => new DefaultsOutcome(record.Schema, record.Projects, record.Failures, record.Coverage, (record with { Repo = "BryanApellanes/bam.test" }).Schema))
        .TheTest
        .ShouldPass<DefaultsOutcome>((because, _, outcome) =>
        {
            because.ItsTrue("the schema is bam-test-run/1", outcome.Schema == "bam-test-run/1");
            because.ItsTrue("the schema is the SchemaName constant", outcome.Schema == TestRunRecord.SchemaName);
            because.ItsTrue("Projects is empty, not null", outcome.Projects is not null && outcome.Projects.Count == 0);
            because.ItsTrue("Failures is empty, not null", outcome.Failures is not null && outcome.Failures.Count == 0);
            because.ItsTrue("Coverage is empty, not null", outcome.Coverage is not null && outcome.Coverage.Count == 0);
            because.ItsTrue("a copy made with 'with' keeps the schema", outcome.SchemaAfterWith == TestRunRecord.SchemaName);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void SurviveAJsonRoundTrip()
    {
        TestRunRecord written = new TestRunRecord
        {
            Repo = "BryanApellanes/bamtk",
            Commit = "9170b0e6f7a1c2d3e4f5a6b7c8d9e0f1a2b3c4d5",
            FrameworkCommit = null,
            CompletedAt = new DateTimeOffset(2026, 12, 23, 17, 30, 0, TimeSpan.FromHours(-6)),
            Projects = new[]
            {
                new TestProjectRun { Name = "bam.data.tests", Kind = TestRunKind.Integration, Passed = 40, Failed = 1, Skipped = 2, ExitCode = 1, DurationMilliseconds = 1234 },
                new TestProjectRun { Name = "bam.data.tests", Kind = TestRunKind.Unit, Passed = 12, Failed = 1, ExitCode = 1, DurationMilliseconds = 400 },
                new TestProjectRun { Name = "bam.base.tests", Kind = TestRunKind.Unit, Passed = 0, Failed = 0, ExitCode = 134, Explanation = "exit code 134; no Test Summary line" },
            },
            Failures = new[]
            {
                new TestRunFailure { Project = "bam.data.tests", Kind = TestRunKind.Integration, Test = "Bam.Data.Tests.QueryFilterShould.IncludeBothBounds", Message = "System.Exception: 9 is NOT 10" },
                new TestRunFailure { Project = "bam.data.tests", Kind = TestRunKind.Unit, Test = "Bam.Data.Tests.DaoShould.Save", Message = "System.Exception: not saved" },
            },
            Coverage = new[] { "coverage/bam.data.tests.cobertura.xml" },
        };

        When.A<TestRunRecord>("is written to JSON and read back",
            written,
            (record) =>
            {
                string json = JsonSerializer.Serialize(record);
                TestRunRecord read = JsonSerializer.Deserialize<TestRunRecord>(json)!;
                TestProjectRun noKind = JsonSerializer.Deserialize<TestProjectRun>("{\"Name\":\"x\"}")!;
                return new RoundTripOutcome(json, read, noKind.Kind, Refused("{}"), Refused("{\"schema\":\"bam-test-run/2\",\"failures\":[{\"test\":\"x\"}]}"));
            })
        .TheTest
        .ShouldPass<RoundTripOutcome>((because, _, outcome) =>
        {
            TestRunRecord read = outcome.Read;
            because.ItsTrue("the schema comes back", read.Schema == TestRunRecord.SchemaName);
            because.ItsTrue("repo, commit and a null framework commit come back", read.Repo == written.Repo && read.Commit == written.Commit && read.FrameworkCommit is null);
            because.ItsTrue("each project's kind is written as its name with default options", outcome.Json.Contains("\"Kind\":\"Integration\"") && outcome.Json.Contains("\"Kind\":\"Unit\""));
            because.ItsTrue("each project's kind comes back", read.Projects[0].Kind == TestRunKind.Integration && read.Projects[1].Kind == TestRunKind.Unit);
            because.ItsTrue("a project missing its kind reads back as Unknown, not Unit", outcome.MissingKind == TestRunKind.Unknown);
            because.ItsTrue("the completion time comes back with its offset", read.CompletedAt == written.CompletedAt && read.CompletedAt.Offset == TimeSpan.FromHours(-6) && outcome.Json.Contains("2026-12-23T17:30:00-06:00"));
            because.ItsTrue("each project comes back equal, in order", read.Projects.SequenceEqual(written.Projects));
            because.ItsTrue("a project's explanation comes back", read.Projects[2].Explanation == "exit code 134; no Test Summary line");
            because.ItsTrue("each failure matches exactly one project entry by project and kind, with one project under two kinds",
                read.Failures.All(f => read.Projects.Count(p => p.Name == f.Project && p.Kind == f.Kind) == 1));
            because.ItsTrue("an object with no Schema field is refused, not read as an empty passing run", outcome.EmptyObjectRefused);
            because.ItsTrue("a record whose fields are cased differently (no Schema) is refused", outcome.CamelCaseRefused);
            because.ItsTrue("the failing test and its message come back", read.Failures.SequenceEqual(written.Failures));
            because.ItsTrue("the coverage files come back", read.Coverage.SequenceEqual(written.Coverage));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void TellPassFromFailForEveryProject()
    {
        When.A<TestRunRecord>("holds projects that passed, failed, and exited 0 without a summary, written before and after Succeeded (bam.test#36)",
            new TestRunRecord(),
            (_) =>
            {
                TestProjectRun Read(string json) => JsonSerializer.Deserialize<TestProjectRun>(json)!;
                TestProjectRun written = new TestProjectRun { Name = "bam.base.tests", ExitCode = 0, Failed = 0, Succeeded = false, Explanation = "no Test Summary line" };
                string json = JsonSerializer.Serialize(written);
                return new PassOutcome(
                    Read("{\"Name\":\"a\",\"ExitCode\":0,\"Failed\":0,\"Explanation\":\"no Test Summary line; exit code 0\"}"),
                    Read("{\"Name\":\"b\",\"ExitCode\":0,\"Failed\":0,\"Passed\":3}"),
                    Read("{\"Name\":\"c\",\"ExitCode\":1,\"Failed\":0,\"Passed\":3}"),
                    Read("{\"Name\":\"d\",\"ExitCode\":0,\"Failed\":2}"),
                    Read("{\"Name\":\"e\",\"ExitCode\":0,\"Failed\":0,\"Succeeded\":false}"),
                    Read("{\"Name\":\"f\",\"ExitCode\":0,\"Failed\":0,\"Succeeded\":true}"),
                    json,
                    Read(json),
                    Read("{\"Name\":\"g\",\"ExitCode\":1,\"Failed\":0,\"Succeeded\":true}"),
                    Read("{\"Name\":\"h\",\"ExitCode\":0,\"Failed\":3,\"Succeeded\":true}"),
                    JsonSerializer.Serialize(new TestProjectRun { Name = "i", ExitCode = 0 }),
                    Read("{\"Name\":\"j\",\"ExitCode\":0,\"Failed\":0,\"Succeeded\":true,\"Explanation\":\"no Test Summary line\"}"));
            })
        .TheTest
        .ShouldPass<PassOutcome>((because, _, outcome) =>
        {
            because.ItsTrue("an older record's project that exited 0 without a summary fails", outcome.OldNoSummary.Succeeded is null && !outcome.OldNoSummary.Passes);
            because.ItsTrue("an older record's clean project passes", outcome.OldClean.Succeeded is null && outcome.OldClean.Passes);
            because.ItsTrue("an older record's non-zero exit fails", !outcome.OldExitCode.Passes);
            because.ItsTrue("an older record's failed tests fail", !outcome.OldFailures.Passes);
            because.ItsTrue("Succeeded false wins over clean counts", !outcome.SaysFailed.Passes);
            because.ItsTrue("Succeeded true passes", outcome.SaysPassed.Passes);
            because.ItsTrue($"Succeeded is written and Passes isn't ({outcome.Json})", outcome.Json.Contains("\"Succeeded\":false") && !outcome.Json.Contains("Passes"));
            because.ItsTrue("Succeeded comes back", outcome.RoundTripped.Succeeded == false && !outcome.RoundTripped.Passes);
            because.ItsTrue("Succeeded true with a non-zero exit fails: a record that contradicts itself fails closed", !outcome.SaysPassedButExited.Passes);
            because.ItsTrue("Succeeded true with failed tests fails", !outcome.SaysPassedButFailed.Passes);
            because.ItsTrue("Succeeded true with an explanation of a failure fails", !outcome.SaysPassedButExplained.Passes);
            because.ItsTrue($"a null Succeeded isn't written, so a writer that doesn't set it writes what it did before ({outcome.NullJson})", !outcome.NullJson.Contains("Succeeded"));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    private sealed record PassOutcome(TestProjectRun OldNoSummary, TestProjectRun OldClean, TestProjectRun OldExitCode, TestProjectRun OldFailures, TestProjectRun SaysFailed, TestProjectRun SaysPassed, string Json, TestProjectRun RoundTripped, TestProjectRun SaysPassedButExited, TestProjectRun SaysPassedButFailed, string NullJson, TestProjectRun SaysPassedButExplained);

    private sealed record DefaultsOutcome(string Schema, IReadOnlyList<TestProjectRun> Projects, IReadOnlyList<TestRunFailure> Failures, IReadOnlyList<string> Coverage, string SchemaAfterWith);

    private static bool Refused(string json)
    {
        try
        {
            JsonSerializer.Deserialize<TestRunRecord>(json);
            return false;
        }
        catch (JsonException)
        {
            return true;
        }
    }

    private sealed record RoundTripOutcome(string Json, TestRunRecord Read, TestRunKind MissingKind, bool EmptyObjectRefused, bool CamelCaseRefused);
}
