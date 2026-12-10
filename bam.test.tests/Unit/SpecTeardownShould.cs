using System.Reflection;
using Bam.Test.Specification;
using Bam.Test.Tests.Specification;

namespace Bam.Test.Tests.Unit;

/// <summary>
/// Pins <c>SpecTestRunner</c>'s teardown handling (bam.test#19 review): a teardown that throws after a failed spec
/// can't hide the spec's failure, and a teardown that throws after a passing spec fails it.
/// </summary>
[UnitTestMenu("SpecTeardownShould")]
public class SpecTeardownShould : UnitTestMenuContainer
{
    [UnitTest]
    public void KeepTheSpecFailureWhenTeardownAlsoThrows()
    {
        When.A<SpecTestRunner>("runs a failing spec and a passing spec whose teardown throws",
            () => new SpecTestRunner(typeof(TeardownFailureFixture).Assembly),
            (runner) =>
            {
                runner.RunTest(new SpecTestMethod(Method(nameof(TeardownFailureFixture.FailsBeforeTeardown))));
                runner.RunTest(new SpecTestMethod(Method(nameof(TeardownFailureFixture.PassesBeforeTeardown))));
                List<string> lines = runner.TestSummary.FailedTests.Select(failed => failed.SummaryLine()).ToList();
                return new TeardownOutcome(lines, runner.TestSummary.PassedTests.Count);
            })
        .TheTest
        .ShouldPass<TeardownOutcome>((because, outcome) =>
        {
            because.ItsTrue($"both specs are recorded as failed ({string.Join(" | ", outcome.FailedLines)})", outcome.FailedLines.Count == 2);
            because.ItsTrue("and neither as passed", outcome.PassedCount == 0);
            string failing = outcome.FailedLines.FirstOrDefault(line => line.Contains(nameof(TeardownFailureFixture.FailsBeforeTeardown), StringComparison.Ordinal)) ?? string.Empty;
            int spec = failing.IndexOf(TeardownFailureFixture.SpecMessage, StringComparison.Ordinal);
            int teardown = failing.IndexOf(TeardownFailureFixture.TeardownMessage, StringComparison.Ordinal);
            because.ItsTrue($"the failing spec's line names its own failure ({failing})", spec >= 0);
            because.ItsTrue("then the teardown's", teardown > spec);
            string passing = outcome.FailedLines.FirstOrDefault(line => line.Contains(nameof(TeardownFailureFixture.PassesBeforeTeardown), StringComparison.Ordinal)) ?? string.Empty;
            because.ItsTrue($"the passing spec fails with the teardown's message ({passing})", passing.Contains(TeardownFailureFixture.TeardownMessage, StringComparison.Ordinal));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    private static MethodInfo Method(string name)
    {
        return typeof(TeardownFailureFixture).GetMethod(name) ?? throw new InvalidOperationException($"No method {name}");
    }

    private sealed record TeardownOutcome(List<string> FailedLines, int PassedCount);
}
