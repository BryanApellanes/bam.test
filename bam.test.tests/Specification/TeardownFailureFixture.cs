using Bam.Test.Specification;

namespace Bam.Test.Tests.Specification;

/// <summary>
/// A spec container whose <see cref="TearDown"/> always throws, for <c>SpecTeardownShould</c> (bam.test#19 review).
/// Its methods carry no <see cref="SpecTestAttribute"/>, so a <c>--spec</c> run never picks them up; the test runs them
/// one at a time through <see cref="SpecTestRunner.RunTest"/>.
/// </summary>
public class TeardownFailureFixture : SpecTestContainer
{
    public const string SpecMessage = "deliberate spec failure before a failing teardown";
    public const string TeardownMessage = "deliberate teardown failure";

    public override void TearDown()
    {
        throw new InvalidOperationException(TeardownMessage);
    }

    public void FailsBeforeTeardown()
    {
        throw new InvalidOperationException(SpecMessage);
    }

    public void PassesBeforeTeardown()
    {
    }
}
