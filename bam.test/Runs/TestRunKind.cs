using System.Text.Json.Serialization;

namespace Bam.Test;

/// <summary>
/// The kind of tests a <see cref="TestProjectRun"/> ran. Part of the <c>bam-test-run/1</c> wire schema, so it is written as
/// its name (<c>"Unit"</c>, not <c>1</c>) by every writer, and the numbers are fixed: never renumber a value.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<TestRunKind>))]
public enum TestRunKind
{
    /// <summary>
    /// Not recorded. A record missing its kind reads back as this, rather than silently as <see cref="Unit"/>.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Unit tests (<c>[UnitTest]</c>, bamtest's <c>--ut</c>).
    /// </summary>
    Unit = 1,

    /// <summary>
    /// Specification tests (bamtest's <c>--spec</c>).
    /// </summary>
    Spec = 2,

    /// <summary>
    /// Integration tests (<c>[IntegrationTest]</c>, bamtest's <c>--it</c>).
    /// </summary>
    Integration = 3
}
