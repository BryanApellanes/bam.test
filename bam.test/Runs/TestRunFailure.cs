namespace Bam.Test;

/// <summary>
/// One failing test in a <see cref="TestRunRecord"/>.
/// </summary>
public sealed record TestRunFailure
{
    /// <summary>
    /// The <see cref="TestProjectRun.Name"/> of the project the test is in.
    /// </summary>
    public string Project { get; init; } = string.Empty;

    /// <summary>
    /// The test's name, <c>&lt;Type&gt;.&lt;Method&gt;</c> as <see cref="TestNames"/> gives it.
    /// </summary>
    public string Test { get; init; } = string.Empty;

    /// <summary>
    /// The failure's message: the exception type and the first line of its message, as bam.test's
    /// <see cref="FailedTest.SummaryLine"/> reports it.
    /// </summary>
    public string Message { get; init; } = string.Empty;
}
