using System.Text.Json.Serialization;

namespace Bam.Test;

/// <summary>
/// One test run's results, in the <c>bam-test-run/1</c> shape (bamtest#10): the repository and commit tested, the
/// framework commit inside it, each test project's counts, each failing test with its message, and the coverage files.
/// A plain data record with no I/O; bamtest's <c>JsonTestRunWriter</c> writes it as JSON beside its console summary, and
/// an admin page's test status section reads it back.
/// </summary>
public sealed record TestRunRecord
{
    /// <summary>
    /// The schema name every record carries in <see cref="Schema"/>. Writers and readers compare against this one constant.
    /// </summary>
    public const string SchemaName = "bam-test-run/1";

    /// <summary>
    /// The record's schema. A record built in code gets <see cref="SchemaName"/>. Reading JSON requires the field to be
    /// present (<see cref="JsonRequiredAttribute"/>), so a reader's <c>Schema == SchemaName</c> check is true only for a
    /// record that actually named <c>bam-test-run/1</c>: an object without it, such as <c>{}</c> or a record with
    /// differently cased property names, is refused rather than read as an empty, passing run.
    /// </summary>
    [JsonRequired]
    public string Schema { get; init; } = SchemaName;

    /// <summary>
    /// The repository tested, as <c>owner/name</c> (for example <c>BryanApellanes/bamtk</c>).
    /// </summary>
    public string Repo { get; init; } = string.Empty;

    /// <summary>
    /// The full commit SHA tested.
    /// </summary>
    public string Commit { get; init; } = string.Empty;

    /// <summary>
    /// The bamtk commit the tested code builds against, or null when the repository is bamtk itself or doesn't embed it.
    /// </summary>
    public string? FrameworkCommit { get; init; }

    /// <summary>
    /// When the run finished.
    /// </summary>
    public DateTimeOffset CompletedAt { get; init; }

    /// <summary>
    /// Each test project the run ran, in the order it ran them.
    /// </summary>
    public IReadOnlyList<TestProjectRun> Projects { get; init; } = Array.Empty<TestProjectRun>();

    /// <summary>
    /// Each failing test, across every project, in the order they were reported. Each one names its project entry by
    /// <see cref="TestRunFailure.Project"/> and <see cref="TestRunFailure.Kind"/>.
    /// </summary>
    public IReadOnlyList<TestRunFailure> Failures { get; init; } = Array.Empty<TestRunFailure>();

    /// <summary>
    /// The coverage files the run wrote (Cobertura XML), as paths relative to the record's own directory where possible.
    /// Empty when coverage wasn't collected.
    /// </summary>
    public IReadOnlyList<string> Coverage { get; init; } = Array.Empty<string>();
}
