namespace Bam.Test;

/// <summary>
/// One failing test in a <see cref="TestRunRecord"/>.
/// </summary>
public sealed record TestRunFailure
{
    /// <summary>
    /// The <see cref="TestProjectRun.Name"/> of the project the test is in. A project appears once per kind it ran, so
    /// <see cref="Project"/> and <see cref="Kind"/> together identify the failure's <see cref="TestProjectRun"/>.
    /// </summary>
    public string Project { get; init; } = string.Empty;

    /// <summary>
    /// The <see cref="TestProjectRun.Kind"/> of the run the test failed in.
    /// </summary>
    public TestRunKind Kind { get; init; }

    /// <summary>
    /// The test's name as <see cref="TestNames"/> gives it: the declaring type's full name, namespace included, then
    /// <c>.</c> and the method (for example <c>Bam.Data.Tests.QueryFilterShould.IncludeBothBounds</c>).
    /// </summary>
    public string Test { get; init; } = string.Empty;

    /// <summary>
    /// The failure's message: the exception type and the first line of its message, as bam.test's
    /// <see cref="FailedTest.SummaryLine"/> reports it.
    /// </summary>
    public string Message { get; init; } = string.Empty;
}
