namespace Bam.Test;

/// <summary>
/// The kind of tests a <see cref="TestRunRecord"/> ran.
/// </summary>
public enum TestRunKind
{
    /// <summary>
    /// Unit tests (<c>[UnitTest]</c>, bamtest's <c>--ut</c>).
    /// </summary>
    Unit,

    /// <summary>
    /// Integration tests (<c>[IntegrationTest]</c>, bamtest's <c>--it</c>).
    /// </summary>
    Integration
}
