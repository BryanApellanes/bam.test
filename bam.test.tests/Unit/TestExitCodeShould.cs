using System.Diagnostics;
using System.Reflection;
using Bam.Test.Specification;
using Bam.Test.Tests.Integration;
using Bam.Test.Tests.Specification;

namespace Bam.Test.Tests.Unit;

/// <summary>
/// Pins bam.test#5: a test executable exits non-zero when any executed test fails, and 0 when none does.
/// </summary>
[UnitTestMenu("TestExitCodeShould")]
public class TestExitCodeShould : UnitTestMenuContainer
{
    private static readonly TimeSpan ChildTimeout = TimeSpan.FromMinutes(2);

    [UnitTest]
    public void NameTheTestInFlightWhenTheProcessDies()
    {
        When.A<TestSwitchExecutor>("runs a test executable whose test kills the process (bam.test#32)",
            () => new TestSwitchExecutor(),
            (executor) => RunFixture(ExitCodeFixture.CrashMode))
        .TheTest
        .ShouldPass<ChildRunOutcome>((because, outcome) =>
        {
            string expected = TestStartLine.Prefix + typeof(ExitCodeFixture).FullName + "." + nameof(ExitCodeFixture.FailOnlyWhenAsked);
            List<string> lines = outcome.Output.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
            because.ItsTrue("the child finished in time", outcome.Finished);
            because.ItsTrue($"the child died with the fixture's code (was {outcome.ExitCode})", outcome.ExitCode == ExitCodeFixture.CrashExitCode);
            because.ItsTrue($"the start line names the test in flight, at the start of a line ({expected})", lines.Contains(expected));
            because.ItsTrue("and there's no summary, so the start line is the only trace", !outcome.Output.Contains("Test Summary", StringComparison.Ordinal));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void NameTheTestBeingSetUpWhenSetupKillsTheProcess()
    {
        When.A<TestSwitchExecutor>("runs a test executable whose before-each setup kills the process (bam.test#33 review)",
            () => new TestSwitchExecutor(),
            (executor) => RunFixture(ExitCodeFixture.SetupCrashMode))
        .TheTest
        .ShouldPass<ChildRunOutcome>((because, outcome) =>
        {
            string expected = TestStartLine.Prefix + typeof(ExitCodeFixture).FullName + "." + nameof(ExitCodeFixture.FailOnlyWhenAsked);
            List<string> lines = outcome.Output.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
            because.ItsTrue($"the child died in setup (exit {outcome.ExitCode})", outcome.Finished && outcome.ExitCode == ExitCodeFixture.SetupCrashExitCode);
            because.ItsTrue($"the start line names the test being set up ({expected})", lines.Contains(expected));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void KeepEachSpecsOutputAfterItsStartLine()
    {
        When.A<TestSwitchExecutor>("runs the spec tests in a child and reads where each spec's start line falls (bam.test#33 review)",
            () => new TestSwitchExecutor(),
            (executor) => RunFixture(ExitCodeFixture.PassMode, "--spec"))
        .TheTest
        .ShouldPass<ChildRunOutcome>((because, outcome) =>
        {
            List<string> lines = outcome.Output.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
            string prefix = TestStartLine.Prefix + typeof(SpecFailureFixture).FullName + ".";
            int specs = typeof(SpecFailureFixture).GetMethods().Count(method => method.GetCustomAttributes(typeof(SpecTestAttribute), true).Length > 0);
            int started = lines.IndexOf(prefix + nameof(SpecFailureFixture.BPassesOnItsOwn));
            int next = lines.FindIndex(started + 1, line => line.StartsWith(TestStartLine.Prefix, StringComparison.Ordinal));
            int scenario = lines.FindIndex(line => line.Contains("B1 passes", StringComparison.Ordinal));
            because.ItsTrue($"one start line per spec in the fixture ({specs})", specs > 0 && lines.Count(line => line.StartsWith(prefix, StringComparison.Ordinal)) == specs);
            because.ItsTrue($"a spec's reported lines come after its start line and before the next one (start {started}, scenario {scenario}, next {next})",
                started >= 0 && scenario > started && (next < 0 || scenario < next));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void PrintTheStartLineBeforeTheTestsResult()
    {
        When.A<TestSwitchExecutor>("runs a test executable whose test fails, and reads the order of its lines",
            () => new TestSwitchExecutor(),
            (executor) => RunFixture(ExitCodeFixture.FailMode))
        .TheTest
        .ShouldPass<ChildRunOutcome>((because, outcome) =>
        {
            string name = typeof(ExitCodeFixture).FullName + "." + nameof(ExitCodeFixture.FailOnlyWhenAsked);
            List<string> lines = outcome.Output.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
            int started = lines.IndexOf(TestStartLine.Prefix + name);
            int counts = lines.FindIndex(line => line.Contains("Test Summary", StringComparison.Ordinal));
            int failed = lines.FindIndex(line => line.StartsWith(FailedTest.SummaryPrefix + name, StringComparison.Ordinal));
            because.ItsTrue($"the start line comes before the summary and the failure (start {started}, summary {counts}, failure {failed})", started >= 0 && started < counts && started < failed);
            because.ItsTrue("once", lines.Count(line => line.StartsWith(TestStartLine.Prefix, StringComparison.Ordinal)) == 1);
            because.ItsTrue("and it never looks like a line the parsers read", !TestStartLine.Prefix.StartsWith("Testing ") && !TestStartLine.Prefix.StartsWith(FailedTest.SummaryPrefix) && !TestStartLine.Prefix.Contains("Test Summary"));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void ExitNonZeroWhenATestFails()
    {
        When.A<TestSwitchExecutor>("runs a test executable whose test fails",
            () => new TestSwitchExecutor(),
            (executor) => RunFixture(ExitCodeFixture.FailMode))
        .TheTest
        .ShouldPass<ChildRunOutcome>((because, outcome) =>
        {
            because.ItsTrue("the child finished in time", outcome.Finished);
            because.ItsTrue("the child reported the failure", outcome.Output.Contains("0 passed, 1 failed"));
            string expected = FailedTest.SummaryPrefix + typeof(ExitCodeFixture).FullName + "." + nameof(ExitCodeFixture.FailOnlyWhenAsked)
                + ": " + typeof(InvalidOperationException).FullName + ": " + ExitCodeFixture.FailureMessage;
            List<string> lines = outcome.Output.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
            int named = lines.IndexOf(expected);
            int counts = lines.FindIndex(line => line.Contains("Test Summary: 0 passed, 1 failed", StringComparison.Ordinal));
            because.ItsTrue("the child named the throwing test at the start of a line (bam.test#16)", named >= 0);
            because.ItsTrue("exactly once, not once per output channel (bam.test#17 review)", lines.Count(line => line.Contains(FailedTest.SummaryPrefix, StringComparison.Ordinal)) == 1);
            because.ItsTrue($"after the counts (counts at line {counts}, name at line {named})", counts >= 0 && named > counts);
            because.ItsTrue($"the child exited {TestSwitchExecutor.FailedTestsExitCode} (was {outcome.ExitCode})", outcome.ExitCode == TestSwitchExecutor.FailedTestsExitCode);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void CountNameAndExitNonZeroWhenASpecTestFails()
    {
        When.A<TestSwitchExecutor>("runs a test executable whose spec test fails",
            () => new TestSwitchExecutor(),
            (executor) => RunFixture(SpecFailureFixture.SpecFailMode, "--spec"))
        .TheTest
        .ShouldPass<ChildRunOutcome>((because, outcome) =>
        {
            because.ItsTrue("the child finished in time", outcome.Finished);
            string expected = FailedTest.SummaryPrefix + typeof(SpecFailureFixture).FullName + "." + nameof(SpecFailureFixture.FailOnlyWhenAsked)
                + ": " + typeof(InvalidOperationException).FullName + ": " + SpecFailureFixture.FailureMessage;
            List<string> failed = FailedLines(outcome.Output);
            because.ItsTrue($"the child named exactly the failing spec test (bam.test#18) ({string.Join(" | ", failed)})", failed.Count == 1 && failed[0] == expected);
            because.ItsTrue("and counted it", outcome.Output.Contains(", 1 failed", StringComparison.Ordinal));
            because.ItsTrue("the failure didn't escape as an unhandled exception", !outcome.Output.Contains("Unhandled exception", StringComparison.Ordinal));
            because.ItsTrue($"the child exited {TestSwitchExecutor.FailedTestsExitCode} (was {outcome.ExitCode})", outcome.ExitCode == TestSwitchExecutor.FailedTestsExitCode);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void NotRunAFailedSpecsLeftoverScenariosInTheNextSpec()
    {
        When.A<TestSwitchExecutor>("runs a test executable whose spec test fails its first scenario",
            () => new TestSwitchExecutor(),
            (executor) => RunFixture(SpecFailureFixture.ScenarioFailMode, "--spec"))
        .TheTest
        .ShouldPass<ChildRunOutcome>((because, outcome) =>
        {
            because.ItsTrue("the child finished in time", outcome.Finished);
            string expected = FailedTest.SummaryPrefix + typeof(SpecFailureFixture).FullName + "." + nameof(SpecFailureFixture.AFailsThroughAScenario)
                + ": " + typeof(SpecTestFailedException).FullName + ": ";
            List<string> failed = FailedLines(outcome.Output);
            because.ItsTrue($"only the spec whose scenario failed is named ({string.Join(" | ", failed)})",
                failed.Count == 1 && failed[0].StartsWith(expected, StringComparison.Ordinal) && failed[0].Contains(SpecFailureFixture.FailingScenario, StringComparison.Ordinal));
            because.ItsTrue("and the line carries the failing Then's own message (bam.test#21)",
                failed.Count == 1 && failed[0].Contains(SpecFailureFixture.FailureMessage, StringComparison.Ordinal));
            because.ItsTrue("the next spec in the same container didn't run the leftover scenario",
                !outcome.Output.Contains(SpecFailureFixture.LeftoverMessage, StringComparison.Ordinal));
            because.ItsTrue($"the child exited {TestSwitchExecutor.FailedTestsExitCode} (was {outcome.ExitCode})", outcome.ExitCode == TestSwitchExecutor.FailedTestsExitCode);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void FailASpecWhoseItAssertionFails()
    {
        When.A<TestSwitchExecutor>("runs a test executable whose spec test asserts it(4).IsEqualTo(3)",
            () => new TestSwitchExecutor(),
            (executor) => RunFixture(SpecFailureFixture.ItFailMode, "--spec"))
        .TheTest
        .ShouldPass<ChildRunOutcome>((because, outcome) =>
        {
            because.ItsTrue("the child finished in time", outcome.Finished);
            string expected = FailedTest.SummaryPrefix + typeof(SpecFailureFixture).FullName + "." + nameof(SpecFailureFixture.CFailsThroughAnItAssertion)
                + ": " + typeof(SpecTestFailedException).FullName + ": ";
            List<string> failed = FailedLines(outcome.Output);
            because.ItsTrue($"only the spec with the failed it assertion is named ({string.Join(" | ", failed)})",
                failed.Count == 1 && failed[0].StartsWith(expected, StringComparison.Ordinal) && failed[0].Contains(SpecFailureFixture.ItFailingScenario, StringComparison.Ordinal));
            because.ItsTrue("and the line names the expectation that didn't hold (bam.test#23)",
                failed.Count == 1 && failed[0].Contains(nameof(SpecAssertionFailedException), StringComparison.Ordinal) && failed[0].Contains("4 did not equal 3", StringComparison.Ordinal));
            because.ItsTrue($"the child exited {TestSwitchExecutor.FailedTestsExitCode} (was {outcome.ExitCode})", outcome.ExitCode == TestSwitchExecutor.FailedTestsExitCode);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void PassSpecTestsThatDoNotFail()
    {
        When.A<TestSwitchExecutor>("runs a test executable whose spec tests pass",
            () => new TestSwitchExecutor(),
            (executor) => RunFixture(ExitCodeFixture.PassMode, "--spec"))
        .TheTest
        .ShouldPass<ChildRunOutcome>((because, outcome) =>
        {
            because.ItsTrue("the child finished in time", outcome.Finished);
            because.ItsTrue("the child counted no failure", outcome.Output.Contains(", 0 failed", StringComparison.Ordinal));
            because.ItsTrue("and named none", FailedLines(outcome.Output).Count == 0);
            because.ItsTrue($"the child exited 0 (was {outcome.ExitCode})", outcome.ExitCode == 0);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void ExitZeroWhenEveryTestPasses()
    {
        When.A<TestSwitchExecutor>("runs a test executable whose test passes",
            () => new TestSwitchExecutor(),
            (executor) => RunFixture(ExitCodeFixture.PassMode))
        .TheTest
        .ShouldPass<ChildRunOutcome>((because, outcome) =>
        {
            because.ItsTrue("the child finished in time", outcome.Finished);
            because.ItsTrue("the child reported the pass", outcome.Output.Contains("1 passed, 0 failed"));
            because.ItsTrue("and named no failure", !outcome.Output.Split('\n').Any(line => line.StartsWith(FailedTest.SummaryPrefix, StringComparison.Ordinal)));
            because.ItsTrue($"the child exited 0 (was {outcome.ExitCode})", outcome.ExitCode == 0);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void NameAFailureOnOneBoundedLine()
    {
        When.A<FailedTest>("describes a failure with a two-line message, and one with no test",
            () => new FailedTest(),
            (_) =>
            {
                FailedTest named = new FailedTest
                {
                    Test = new Bam.Console.ConsoleMethod { Method = typeof(ExitCodeFixture).GetMethod(nameof(ExitCodeFixture.FailOnlyWhenAsked))! },
                    Exception = new InvalidOperationException("first line\r\nsecond line"),
                };
                FailedTest unnamed = new FailedTest { Exception = new InvalidOperationException("bad") };
                FailedTest leadingNewline = new FailedTest { Exception = new InvalidOperationException("\r\n  Expected 3 but was 4\nmore") };
                FailedTest longMessage = new FailedTest { Exception = new InvalidOperationException(new string('x', FailedTest.MaxMessageLength + 50)) };
                // An emoji (a surrogate pair) straddling the cut: its high surrogate is the last character kept.
                FailedTest splitPair = new FailedTest { Exception = new InvalidOperationException(new string('x', FailedTest.MaxMessageLength - 1) + "\U0001F600" + "tail") };
                return new SummaryLineOutcome(named.SummaryLine(), unnamed.SummaryLine(), leadingNewline.SummaryLine(), longMessage.SummaryLine(), splitPair.SummaryLine());
            })
        .TheTest
        .ShouldPass<SummaryLineOutcome>((because, outcome) =>
        {
            because.ItsTrue($"the line names the type, method, exception and the message's first line ({outcome.Named})",
                outcome.Named == "Failed: " + typeof(ExitCodeFixture).FullName + ".FailOnlyWhenAsked: System.InvalidOperationException: first line");
            because.ItsTrue($"a failure with no test still gets a line ({outcome.Unnamed})", outcome.Unnamed == "Failed: <unknown test>: System.InvalidOperationException: bad");
            because.ItsTrue($"a message that starts with a newline keeps its first non-empty line ({outcome.LeadingNewline})",
                outcome.LeadingNewline == "Failed: <unknown test>: System.InvalidOperationException: Expected 3 but was 4");
            because.ItsTrue($"a long message is cut to {FailedTest.MaxMessageLength} characters and marked",
                outcome.Long == "Failed: <unknown test>: System.InvalidOperationException: " + new string('x', FailedTest.MaxMessageLength) + FailedTest.TruncationMarker);
            because.ItsTrue("the marker is ASCII", FailedTest.TruncationMarker.All(c => c < 128));
            because.ItsTrue("a cut that would split a surrogate pair keeps neither half",
                outcome.SplitPair == "Failed: <unknown test>: System.InvalidOperationException: " + new string('x', FailedTest.MaxMessageLength - 1) + FailedTest.TruncationMarker);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void ComputeTheExitCodeFromEverySummary()
    {
        When.A<TestSwitchExecutor>("computes exit codes for passed, skipped, failed and empty runs",
            () => new TestSwitchExecutor(),
            (executor) =>
            {
                TestRunnerSummary passed = new TestRunnerSummary();
                passed.PassedTests.Add(new Bam.Console.ConsoleMethod());
                TestRunnerSummary skipped = new TestRunnerSummary();
                skipped.SkippedTests.Add(new SkippedTest { Reason = "skipped" });
                TestRunnerSummary failed = new TestRunnerSummary();
                failed.FailedTests.Add(new FailedTest { Exception = new InvalidOperationException("failed") });
                return new ExitCodeOutcome(
                    TestSwitchExecutor.ExitCodeFor(new List<TestRunnerSummary>()),
                    TestSwitchExecutor.ExitCodeFor(new List<TestRunnerSummary> { passed, skipped }),
                    TestSwitchExecutor.ExitCodeFor(new List<TestRunnerSummary> { passed, failed, skipped }));
            })
        .TheTest
        .ShouldPass<ExitCodeOutcome>((because, outcome) =>
        {
            because.ItsTrue("no runs is 0", outcome.NoRuns == 0);
            because.ItsTrue("passed and skipped runs are 0", outcome.PassedAndSkipped == 0);
            because.ItsTrue("one failed test in any run fails the process", outcome.OneFailed == TestSwitchExecutor.FailedTestsExitCode);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    /// <summary>
    /// Runs this test executable again in a child process with only the exit code fixture selected, or with
    /// <paramref name="testSwitch"/> instead.
    /// </summary>
    private static ChildRunOutcome RunFixture(string mode, string? testSwitch = null)
    {
        string processPath = Environment.ProcessPath ?? throw new InvalidOperationException("Unable to determine the current process path");
        ProcessStartInfo startInfo = new ProcessStartInfo(processPath)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        // Under `dotnet <dll>` (how bamtest runs assemblies) the process is the dotnet host, so pass the test assembly.
        if (Path.GetFileNameWithoutExtension(processPath).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            string entryAssembly = Assembly.GetEntryAssembly()?.Location ?? throw new InvalidOperationException("Unable to determine the entry assembly");
            startInfo.ArgumentList.Add(entryAssembly);
        }

        startInfo.ArgumentList.Add(testSwitch ?? $"--it={ExitCodeFixture.Selector}");
        startInfo.Environment["BAM_ARG_STYLE"] = "Posix";
        startInfo.Environment[ExitCodeFixture.ModeVariable] = mode;

        using Process process = new Process { StartInfo = startInfo };
        process.Start();
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        bool finished = process.WaitForExit(ChildTimeout);
        if (!finished)
        {
            process.Kill(true);
            process.WaitForExit();
        }

        string output = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
        return new ChildRunOutcome(finished, finished ? process.ExitCode : -1, output);
    }

    private static List<string> FailedLines(string output)
    {
        return output.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.StartsWith(FailedTest.SummaryPrefix, StringComparison.Ordinal)).ToList();
    }

    private sealed record ChildRunOutcome(bool Finished, int ExitCode, string Output);

    private sealed record ExitCodeOutcome(int NoRuns, int PassedAndSkipped, int OneFailed);

    private sealed record SummaryLineOutcome(string Named, string Unnamed, string LeadingNewline, string Long, string SplitPair);
}
