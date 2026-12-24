namespace Bam.Test;

/// <summary>
/// One test project's part of a <see cref="TestRunRecord"/>.
/// </summary>
public sealed record TestProjectRun
{
    /// <summary>
    /// The test project's name (its project file name without the extension).
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Which kind of tests this project ran. One bamtest run can run several kinds (<c>--ut</c>, <c>--spec</c>,
    /// <c>--it</c>), each project once per kind, so the kind is recorded per project rather than per run.
    /// </summary>
    public TestRunKind Kind { get; init; }

    /// <summary>
    /// How many tests passed.
    /// </summary>
    public int Passed { get; init; }

    /// <summary>
    /// How many tests failed.
    /// </summary>
    public int Failed { get; init; }

    /// <summary>
    /// How many tests were skipped.
    /// </summary>
    public int Skipped { get; init; }

    /// <summary>
    /// The test process's exit code. Non-zero with no failed tests means the process itself failed (a crash, a hang, a
    /// build error), and <see cref="Explanation"/> says why.
    /// </summary>
    public int ExitCode { get; init; }

    /// <summary>
    /// How long the project's test process ran, in milliseconds. That's the whole process: for a project run bamtest uses
    /// <c>dotnet run</c>, so it includes the build.
    /// </summary>
    public long DurationMilliseconds { get; init; }

    /// <summary>
    /// Why the project failed when its failed count doesn't say (bamtest#13), or null.
    /// </summary>
    public string? Explanation { get; init; }
}
