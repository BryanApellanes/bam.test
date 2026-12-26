using System.Text.Json.Serialization;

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

    /// <summary>
    /// Whether the project passed, as bamtest judged it: it exited 0, no test failed, and its "Test Summary" line was seen
    /// (bam.test#36). A project that exited 0 without a summary has <see cref="ExitCode"/> 0 and <see cref="Failed"/> 0 but
    /// didn't pass, so read this, or <see cref="Passes"/>, rather than judging by the counts. Null in a record written before
    /// the field existed, and left out of the JSON when null, so a writer that doesn't set it writes what it wrote before;
    /// the schema is still <c>bam-test-run/1</c>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Succeeded { get; init; }

    /// <summary>
    /// Whether the project passed. It never passes when <see cref="ExitCode"/> isn't 0, <see cref="Failed"/> is above 0, or
    /// <see cref="Explanation"/> is set (bamtest sets it only for a failure its counts don't explain, such as a missing
    /// summary), whatever <see cref="Succeeded"/> says: a record that contradicts itself reads as a failure. Otherwise it
    /// passes unless <see cref="Succeeded"/> is false, so an older record without the field passes on its counts. Not
    /// written to JSON.
    /// </summary>
    [JsonIgnore]
    public bool Passes => ExitCode == 0 && Failed == 0 && Explanation is null && Succeeded != false;
}
