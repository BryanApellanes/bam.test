using System.Reflection;
using Bam.Console;
using Bam.Test.Specification;

namespace Bam.Test.Tests.Unit;

/// <summary>
/// Pins bam.test#20: the spec DSL runs with no registered <see cref="TestReporter"/> and no <see cref="SpecTestContainer.Logger"/>,
/// and a failing feature setup reports <see cref="FeatureSetupFailedException"/>. Pins bam.test#21: a failed scenario's
/// exception is the <see cref="SpecTestFailedException"/>'s inner exception, and its message reaches the <c>Failed:</c> line.
/// </summary>
[UnitTestMenu("SpecDefaultsShould")]
public class SpecDefaultsShould : UnitTestMenuContainer
{
    public const string ThenMessage = "Expected 3 but was 4";
    public const string WhenMessage = "the When step broke";
    public const string GivenMessage = "the Given step broke";
    public const string FeatureMessage = "the feature setup broke";
    public const string SkipReason = "not on this machine";

    [UnitTest]
    public void RunASpecWithNoReporterOrLoggerRegistered()
    {
        When.A<BareSpecContainer>("runs a passing scenario in a container that registers no reporter and sets no logger",
            () => new BareSpecContainer(),
            (container) =>
            {
                Exception? thrown = Run(container, nameof(BareSpecContainer.Passes));
                return new DefaultsOutcome(thrown, container.Ran, container.GetReporter(), new BareSpecContainer().GetReporter(), container.Logger);
            })
        .TheTest
        .ShouldPass<DefaultsOutcome>((because, outcome) =>
        {
            because.ItsTrue($"the spec ran without throwing ({outcome.Thrown?.GetType().Name}: {outcome.Thrown?.Message})", outcome.Thrown is null);
            because.ItsTrue("its When and Then both ran", outcome.Ran == 2);
            because.ItsTrue($"the default reporter is a ConsoleTestReporter ({outcome.FirstReporter?.GetType().Name})", outcome.FirstReporter is ConsoleTestReporter);
            because.ItsTrue("every container shares the one default reporter", ReferenceEquals(outcome.FirstReporter, outcome.SecondReporter));
            because.ItsTrue($"the default logger is a ConsoleLogger ({outcome.Logger?.GetType().Name})", outcome.Logger is ConsoleLogger);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void UseARegisteredReporterOverTheDefault()
    {
        When.A<BareSpecContainer>("runs a passing scenario in a container that registers its own reporter",
            () => new BareSpecContainer(),
            (container) =>
            {
                ConsoleTestReporter registered = new ConsoleTestReporter();
                container.SpecTestRegistry.For<TestReporter>().Use(registered);
                Exception? thrown = Run(container, nameof(BareSpecContainer.Passes));
                return new RegisteredOutcome(thrown, ReferenceEquals(container.GetReporter(), registered));
            })
        .TheTest
        .ShouldPass<RegisteredOutcome>((because, outcome) =>
        {
            because.ItsTrue($"the spec ran without throwing ({outcome.Thrown?.Message})", outcome.Thrown is null);
            because.ItsTrue("the registered reporter is the one used", outcome.UsesRegistered);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void ReportAFailedFeatureSetupAsFeatureSetupFailed()
    {
        When.A<BareSpecContainer>("runs a spec whose feature setup throws, with no logger set",
            () => new BareSpecContainer(),
            (container) => Failure(Run(container, nameof(BareSpecContainer.FeatureFails))))
        .TheTest
        .ShouldPass<FailureOutcome>((because, outcome) =>
        {
            because.ItsTrue($"it throws FeatureSetupFailedException, not a NullReferenceException ({outcome.Type})", outcome.Type == nameof(FeatureSetupFailedException));
            because.ItsTrue($"the setup's exception is the inner exception ({outcome.InnerMessage})", outcome.InnerMessage == FeatureMessage);
            because.ItsTrue($"the message names the feature, with its parenthesis closed ({outcome.Line})", outcome.Line.Contains("(Feature (a feature whose setup throws))", StringComparison.Ordinal));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void PutTheScenarioFailureOnTheFailedLine()
    {
        When.A<BareSpecContainer>("runs scenarios whose Then, When and Given throw",
            () => new BareSpecContainer(),
            (container) => new FailedLinesOutcome(
                Failure(Run(container, nameof(BareSpecContainer.ThenFails))),
                Failure(Run(new BareSpecContainer(), nameof(BareSpecContainer.WhenFails))),
                Failure(Run(new BareSpecContainer(), nameof(BareSpecContainer.GivenFails))),
                Failure(Run(new BareSpecContainer(), nameof(BareSpecContainer.MultiLineThenFails)))))
        .TheTest
        .ShouldPass<FailedLinesOutcome>((because, outcome) =>
        {
            AssertScenarioFailure(because, "Then", outcome.Then, ThenMessage);
            AssertScenarioFailure(because, "When", outcome.When, WhenMessage);
            AssertScenarioFailure(because, "Given", outcome.Given, GivenMessage);
            because.ItsTrue($"a cause whose message starts with a newline still shows its first line ({outcome.MultiLine.Line})",
                outcome.MultiLine.Line.EndsWith(": InvalidOperationException: " + ThenMessage, StringComparison.Ordinal));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void SkipASpecWhoseStepOrFeatureSetupSkips()
    {
        // bam.test#22 review: a SkipTestException inside a scenario step or a feature setup now reaches the runner's skip
        // filter through the spec failure's InnerException, so the spec is recorded as skipped, as a skip in its body is.
        When.A<SpecTestRunner>("runs specs whose Given and whose feature setup call Skip.When(true, ...)",
            () => new SpecTestRunner(typeof(BareSpecContainer).Assembly),
            (runner) =>
            {
                runner.RunTest(new SpecTestMethod(typeof(BareSpecContainer).GetMethod(nameof(BareSpecContainer.GivenSkips))!));
                runner.RunTest(new SpecTestMethod(typeof(BareSpecContainer).GetMethod(nameof(BareSpecContainer.FeatureSkips))!));
                return new SkipOutcome(runner.TestSummary.SkippedTests.Select(skipped => skipped.Reason).ToList(), runner.TestSummary.FailedTests.Count);
            })
        .TheTest
        .ShouldPass<SkipOutcome>((because, outcome) =>
        {
            because.ItsTrue($"both are recorded as skipped ({string.Join(" | ", outcome.SkipReasons)})",
                outcome.SkipReasons.Count == 2 && outcome.SkipReasons.All(reason => reason == SkipReason));
            because.ItsTrue($"and neither as failed ({outcome.FailedCount})", outcome.FailedCount == 0);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void ReportASpecFailureRatherThanItsCause()
    {
        When.A<BareSpecContainer>("works out what the runner reports for a wrapped spec failure, a wrapped plain failure, a lone failure and a spec failure with a teardown failure",
            () => new BareSpecContainer(),
            (_) =>
            {
                SpecTestFailedException spec = new SpecTestFailedException(BareSpecContainer.ScenarioName, new InvalidOperationException(ThenMessage));
                InvalidOperationException plain = new InvalidOperationException("outer", new ArgumentException("inner"));
                return new ReportedOutcome(
                    FailedTest.ReportedException(new TargetInvocationException(spec)),
                    FailedTest.ReportedException(new TargetInvocationException(plain)),
                    FailedTest.ReportedException(new TargetInvocationException(new InvalidOperationException("alone"))),
                    FailedTest.ReportedException(new AggregateException(spec, new InvalidOperationException("teardown"))));
            })
        .TheTest
        .ShouldPass<ReportedOutcome>((because, outcome) =>
        {
            because.ItsTrue($"a wrapped spec failure is reported as itself ({outcome.Spec.GetType().Name})", outcome.Spec is SpecTestFailedException);
            because.ItsTrue($"a wrapped plain failure is still reported by its base exception, as before ({outcome.Plain.Message})", outcome.Plain is ArgumentException);
            because.ItsTrue($"a lone failure is reported as itself ({outcome.Alone.Message})", outcome.Alone.Message == "alone");
            because.ItsTrue($"a spec failure with a teardown failure stays one AggregateException of both ({outcome.WithTeardown.GetType().Name})",
                outcome.WithTeardown is AggregateException aggregate && aggregate.InnerExceptions.Count == 2 && aggregate.InnerExceptions[0] is SpecTestFailedException);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    private static void AssertScenarioFailure(Because because, string step, FailureOutcome outcome, string message)
    {
        because.ItsTrue($"a failing {step} throws SpecTestFailedException ({outcome.Type})", outcome.Type == nameof(SpecTestFailedException));
        because.ItsTrue($"the {step}'s exception is the inner exception ({outcome.InnerMessage})", outcome.InnerMessage == message);
        because.ItsTrue($"the Failed: line says why the {step} failed ({outcome.Line})",
            outcome.Line.StartsWith(FailedTest.SummaryPrefix, StringComparison.Ordinal) && outcome.Line.Contains(message, StringComparison.Ordinal)
            && outcome.Line.Contains(BareSpecContainer.ScenarioName, StringComparison.Ordinal));
    }

    private static Exception? Run(BareSpecContainer container, string methodName)
    {
        MethodInfo method = typeof(BareSpecContainer).GetMethod(methodName)!;
        try
        {
            container.RunSpecTest(container, new SpecTestMethod(method));
            return null;
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            return ex.InnerException;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    private static FailureOutcome Failure(Exception? thrown)
    {
        FailedTest failed = new FailedTest
        {
            Test = new ConsoleMethod { Method = typeof(BareSpecContainer).GetMethod(nameof(BareSpecContainer.ThenFails))! },
            // Through the runner's own reporting path, as a reflected invocation would throw it.
            Exception = FailedTest.ReportedException(new TargetInvocationException(thrown)),
        };
        return new FailureOutcome(thrown?.GetType().Name ?? "<none>", thrown?.InnerException?.Message ?? "<none>", thrown is null ? "<none>" : failed.SummaryLine());
    }

    /// <summary>
    /// A spec container that registers no reporter and sets no logger. Its methods carry no <see cref="SpecTestAttribute"/>,
    /// so the <c>--spec</c> runner never picks them up; the tests above run them directly.
    /// </summary>
    public class BareSpecContainer : SpecTestContainer
    {
        public const string ScenarioName = "a scenario in a bare container";

        public int Ran { get; private set; }

        public void Passes()
        {
            Feature("a feature in a bare container", () =>
            {
                Scenario(ScenarioName, () => { })
                    .Given("nothing", () => { })
                    .When("it runs", () => Ran++)
                    .Then("it passes", (it) => Ran++);
            });
        }

        public void FeatureFails()
        {
            Feature("a feature whose setup throws", () => throw new InvalidOperationException(FeatureMessage));
        }

        public void ThenFails()
        {
            Feature("a feature whose Then throws", () =>
            {
                Scenario(ScenarioName, () => { })
                    .Given("nothing", () => { })
                    .When("it runs", () => { })
                    .Then("it counts to three", (it) => throw new InvalidOperationException(ThenMessage));
            });
        }

        public void WhenFails()
        {
            Feature("a feature whose When throws", () =>
            {
                Scenario(ScenarioName, () => { })
                    .Given("nothing", () => { })
                    .When("it runs", () => throw new InvalidOperationException(WhenMessage))
                    .Then("it never gets here", (it) => { });
            });
        }

        public void MultiLineThenFails()
        {
            Feature("a feature whose Then throws a message starting with a newline", () =>
            {
                Scenario(ScenarioName, () => { })
                    .Given("nothing", () => { })
                    .When("it runs", () => { })
                    .Then("it counts to three", (it) => throw new InvalidOperationException("\r\n  " + ThenMessage + "\nmore"));
            });
        }

        public void GivenSkips()
        {
            Feature("a feature whose Given skips", () =>
            {
                Scenario(ScenarioName, () => { })
                    .Given("a machine it can run on", () => Skip.When(true, SkipReason))
                    .When("it runs", () => { })
                    .Then("it never gets here", (it) => { });
            });
        }

        public void FeatureSkips()
        {
            Feature("a feature whose setup skips", () => Skip.When(true, SkipReason));
        }

        public void GivenFails()
        {
            Feature("a feature whose Given throws", () =>
            {
                Scenario(ScenarioName, () => { })
                    .Given("it sets up", () => throw new InvalidOperationException(GivenMessage))
                    .When("it runs", () => { })
                    .Then("it never gets here", (it) => { });
            });
        }
    }

    private sealed record DefaultsOutcome(Exception? Thrown, int Ran, TestReporter? FirstReporter, TestReporter? SecondReporter, Bam.Logging.ILogger? Logger);

    private sealed record RegisteredOutcome(Exception? Thrown, bool UsesRegistered);

    private sealed record ReportedOutcome(Exception Spec, Exception Plain, Exception Alone, Exception WithTeardown);

    private sealed record SkipOutcome(List<string> SkipReasons, int FailedCount);

    private sealed record FailureOutcome(string Type, string InnerMessage, string Line);

    private sealed record FailedLinesOutcome(FailureOutcome Then, FailureOutcome When, FailureOutcome Given, FailureOutcome MultiLine);
}
