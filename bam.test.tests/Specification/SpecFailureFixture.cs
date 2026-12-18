using Bam.Test.Specification;
using Bam.Test.Tests.Integration;

namespace Bam.Test.Tests.Specification;

/// <summary>
/// A spec fixture that TestExitCodeShould runs in a child process with <c>--spec</c> (bam.test#18). Its tests fail only
/// when the child's <see cref="ExitCodeFixture.ModeVariable"/> asks: <see cref="SpecFailMode"/> makes
/// <see cref="FailOnlyWhenAsked"/> throw from its body, and <see cref="ScenarioFailMode"/> makes the first scenario of
/// <see cref="AFailsThroughAScenario"/> fail its <c>Then</c>. A normal <c>--spec</c> run passes them all.
/// </summary>
/// <remarks>
/// The runner keeps one container per type and runs spec tests in ordinal order of their description (for a bare
/// <c>[SpecTest]</c>, the method name split into words), so <see cref="BPassesOnItsOwn"/> runs
/// right after <see cref="AFailsThroughAScenario"/> in the same container. It fails if A's unrun scenario leaks into it.
/// </remarks>
public class SpecFailureFixture : SpecTestContainer
{
    public const string SpecFailMode = "spec-fail";
    public const string ScenarioFailMode = "spec-scenario-fail";
    public const string ItFailMode = "spec-it-fail";
    public const string ItFailingScenario = "C1 fails an it assertion when asked";
    public const string FailureMessage = "deliberate spec fixture failure";
    public const string FailingScenario = "A1 fails its Then when asked";
    public const string LeftoverScenario = "A2 never runs once A1 fails";
    public const string LeftoverMessage = "A2 ran outside its own spec test";

    private static bool Asked(string mode)
    {
        return mode.Equals(Environment.GetEnvironmentVariable(ExitCodeFixture.ModeVariable), StringComparison.Ordinal);
    }

    public override void Setup()
    {
        SpecTestRegistry.For<TestReporter>().Use(new ConsoleTestReporter());
    }

    [SpecTest]
    public void AFailsThroughAScenario()
    {
        Feature("a spec whose first scenario fails", () =>
        {
            Scenario(FailingScenario, () => { })
                .Given("nothing", () => { })
                .When("nothing happens", () => { })
                .Then("it fails when asked", (it) =>
                {
                    if (Asked(ScenarioFailMode))
                    {
                        throw new InvalidOperationException(FailureMessage);
                    }
                });
            Scenario(LeftoverScenario, () => { })
                .Given("A1 failed", () => { })
                .When("the runner moves on", () => { })
                .Then("this scenario must not run in B", (it) =>
                {
                    if (Asked(ScenarioFailMode))
                    {
                        throw new InvalidOperationException(LeftoverMessage);
                    }
                });
        });
    }

    [SpecTest]
    public void BPassesOnItsOwn()
    {
        Feature("a spec that passes", () =>
        {
            Scenario("B1 passes", () => { })
                .Given("nothing", () => { })
                .When("nothing happens", () => { })
                .Then("it passes", (it) => { });
        });
    }

    /// <summary>
    /// Asserts <c>it(3).IsEqualTo(3)</c>, which holds, and under <see cref="ItFailMode"/> also <c>it(4).IsEqualTo(3)</c>,
    /// which doesn't: an <c>it(...)</c> assertion fails the scenario without the <c>Then</c> throwing (bam.test#23).
    /// </summary>
    [SpecTest]
    public void CFailsThroughAnItAssertion()
    {
        Feature("a spec whose it assertion fails", () =>
        {
            Scenario(ItFailingScenario, () => { })
                .Given("nothing", () => { })
                .When("nothing happens", () => { })
                .Then("three equals three, and four equals three when asked", (it) =>
                {
                    // Every passing form records a passed assertion, so none of them fails the scenario (bam.test#23 review).
                    it(3).IsEqualTo(3);
                    it(3).Is(3);
                    it(null!).IsEqualTo(null!);
                    it(true).IsTrue();
                    it(3).Should(context => context.AssertionTarget).Return<object>();
                    it(3).Should("not throw", () => { }).NotThrow();
                    if (Asked(ItFailMode))
                    {
                        it(4).IsEqualTo(3);
                    }
                });
        });
    }

    [SpecTest]
    public void FailOnlyWhenAsked()
    {
        if (Asked(SpecFailMode))
        {
            throw new InvalidOperationException(FailureMessage);
        }
    }
}
