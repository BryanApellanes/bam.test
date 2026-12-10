using Bam.Test.Specification;
using Bam.Test.Tests.Integration;

namespace Bam.Test.Tests.Specification;

/// <summary>
/// A spec fixture that TestExitCodeShould runs in a child process with <c>--spec</c>. Its one spec test fails only
/// when the child's <see cref="ExitCodeFixture.ModeVariable"/> is <see cref="SpecFailMode"/>, so a normal
/// <c>--spec</c> run passes it (bam.test#18).
/// </summary>
public class SpecFailureFixture : SpecTestContainer
{
    public const string SpecFailMode = "spec-fail";
    public const string FailureMessage = "deliberate spec fixture failure";

    [SpecTest]
    public void FailOnlyWhenAsked()
    {
        if (SpecFailMode.Equals(Environment.GetEnvironmentVariable(ExitCodeFixture.ModeVariable), StringComparison.Ordinal))
        {
            throw new InvalidOperationException(FailureMessage);
        }
    }
}
