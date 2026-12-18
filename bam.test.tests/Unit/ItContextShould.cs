using Bam.Test.Specification;

namespace Bam.Test.Tests.Unit;

/// <summary>
/// Pins what each <see cref="ItContext"/> assertion records, now that a failed one fails its scenario (bam.test#23):
/// the passing forms record <c>Passed</c>, the failing forms record why, and a null target is a failure, not an exception.
/// </summary>
[UnitTestMenu("ItContextShould")]
public class ItContextShould : UnitTestMenuContainer
{
    [UnitTest]
    public void RecordEachAssertionsResultAndMessage()
    {
        When.A<string>("runs each it(...) assertion form on a fresh context",
            "cases",
            (_) => new ItContextOutcome(new[]
            {
                Record("Should(...).Return<object>()", it => it.It(3).Should(context => context.AssertionTarget).Return<object>()),
                Record("Should(...).NotThrow() on an action that returns", it => it.It(3).Should("not throw", () => { }).NotThrow()),
                Record("Should(...).NotThrow() on an action that throws", it => it.It(3).Should("not throw", () => throw new InvalidOperationException("it threw")).NotThrow()),
                Record("IsEqualTo: null and null", it => it.It(null!).IsEqualTo(null!)),
                Record("IsEqualTo: null and 3", it => it.It(null!).IsEqualTo(3)),
                Record("Is: 3 and 3", it => it.It(3).Is(3)),
                Record("Is: 4 and 3", it => it.It(4).Is(3)),
                Record("Is: null and 3", it => it.It(null!).Is(3)),
                Record("IsTrue: true", it => it.It(true).IsTrue()),
                Record("IsTrue: false", it => it.It(false).IsTrue()),
                Record("IsTrue: null", it => it.It(null!).IsTrue()),
            }))
        .TheTest
        .ShouldPass<ItContextOutcome>((because, _, outcome) =>
        {
            because.ItsTrue("Return<object>() records a pass", Passed(outcome, "Should(...).Return<object>()"));
            because.ItsTrue("NotThrow() on an action that returns records a pass", Passed(outcome, "Should(...).NotThrow() on an action that returns"));
            because.ItsTrue("NotThrow() on an action that throws records the exception's message", Failed(outcome, "Should(...).NotThrow() on an action that throws", "it threw"));
            because.ItsTrue("null IsEqualTo null records a pass", Passed(outcome, "IsEqualTo: null and null"));
            because.ItsTrue("null IsEqualTo 3 records '[null] did not equal 3'", Failed(outcome, "IsEqualTo: null and 3", "[null] did not equal 3"));
            because.ItsTrue("3 Is 3 compares values and records a pass", Passed(outcome, "Is: 3 and 3"));
            because.ItsTrue("4 Is 3 records '4 is NOT 3'", Failed(outcome, "Is: 4 and 3", "4 is NOT 3"));
            because.ItsTrue("null Is 3 records '[null] is NOT 3'", Failed(outcome, "Is: null and 3", "[null] is NOT 3"));
            because.ItsTrue("true IsTrue records a pass", Passed(outcome, "IsTrue: true"));
            because.ItsTrue("false IsTrue records 'False was not true'", Failed(outcome, "IsTrue: false", "False was not true"));
            because.ItsTrue("null IsTrue records '[null] was not true'", Failed(outcome, "IsTrue: null", "[null] was not true"));
            because.ItsTrue($"every form recorded exactly one assertion and none threw ({string.Join("; ", outcome.Cases.Where(c => c.Count != 1 || c.Thrown is not null).Select(c => $"{c.Case}: {c.Count}, {c.Thrown}"))})",
                outcome.Cases.All(c => c.Count == 1 && c.Thrown is null));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    private static bool Passed(ItContextOutcome outcome, string name)
    {
        RecordedAssertion recorded = outcome.Cases.Single(c => c.Case == name);
        return recorded.Passed;
    }

    private static bool Failed(ItContextOutcome outcome, string name, string message)
    {
        RecordedAssertion recorded = outcome.Cases.Single(c => c.Case == name);
        return !recorded.Passed && recorded.FailureMessage == message;
    }

    private static RecordedAssertion Record(string name, Action<ProbeContext> assert)
    {
        ProbeContext context = new ProbeContext();
        try
        {
            assert(context);
        }
        catch (Exception ex)
        {
            return new RecordedAssertion(name, false, null, context.Recorded.Count, ex.GetType().Name + ": " + ex.Message);
        }
        Assertion? last = context.Recorded.LastOrDefault();
        return new RecordedAssertion(name, last?.Passed ?? false, last is null || last.Passed ? null : last.FailureMessage, context.Recorded.Count, null);
    }

    /// <summary>Exposes the assertions an <see cref="ItContext"/> records.</summary>
    private sealed class ProbeContext : ItContext
    {
        public IReadOnlyList<Assertion> Recorded => Assertions;
    }

    private sealed record RecordedAssertion(string Case, bool Passed, string? FailureMessage, int Count, string? Thrown);

    private sealed record ItContextOutcome(RecordedAssertion[] Cases);
}
