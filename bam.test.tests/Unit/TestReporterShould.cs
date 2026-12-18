using System.Collections.Concurrent;
using Bam.Logging;

namespace Bam.Test.Tests.Unit;

/// <summary>
/// Pins bam.test#24: <see cref="TestReporter"/> takes messages from any thread, reports them in order on one loop,
/// survives a reporter that throws, and flushes before the process can exit.
/// </summary>
[UnitTestMenu("TestReporterShould")]
public class TestReporterShould : UnitTestMenuContainer
{
    private static readonly TimeSpan FlushTimeout = TimeSpan.FromSeconds(20);

    [UnitTest]
    public void DeliverEveryMessageAddedFromSeveralThreads()
    {
        const int threads = 8;
        const int perThread = 250;
        When.A<RecordingReporter>("adds 250 messages from each of 8 threads, then flushes",
            () => new RecordingReporter(TimeSpan.Zero),
            (reporter) =>
            {
                Parallel.For(0, threads, new ParallelOptions { MaxDegreeOfParallelism = threads }, thread =>
                {
                    for (int index = 0; index < perThread; index++)
                    {
                        reporter.AddMessage($"t{thread}:{index}");
                    }
                });
                bool flushed = reporter.Flush(FlushTimeout);
                string[] reported = reporter.Reported.ToArray();
                bool eachThreadInOrder = Enumerable.Range(0, threads).All(thread =>
                    reported.Where(line => line.StartsWith($"t{thread}:", StringComparison.Ordinal))
                        .Select(line => int.Parse(line.Substring(line.IndexOf(':') + 1)))
                        .SequenceEqual(Enumerable.Range(0, perThread)));
                reporter.Stop(FlushTimeout);
                return new DeliveryOutcome(flushed, reported.Length, reported.Distinct(StringComparer.Ordinal).Count(), eachThreadInOrder, reporter.PendingCount);
            })
        .TheTest
        .ShouldPass<DeliveryOutcome>((because, outcome) =>
        {
            because.ItsTrue("the flush finished", outcome.Flushed);
            because.ItsTrue($"all {threads * perThread} messages arrived ({outcome.Reported})", outcome.Reported == threads * perThread);
            because.ItsTrue($"none twice ({outcome.Distinct} distinct)", outcome.Distinct == threads * perThread);
            because.ItsTrue("each thread's messages arrived in the order it added them", outcome.EachThreadInOrder);
            because.ItsTrue($"nothing is left pending ({outcome.Pending})", outcome.Pending == 0);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void FlushTheLastMessageBeforeReturning()
    {
        When.A<RecordingReporter>("adds a message to a reporter that takes 200 ms per message, then flushes at once",
            () => new RecordingReporter(TimeSpan.FromMilliseconds(200)),
            (reporter) =>
            {
                reporter.AddMessage("first");
                reporter.AddMessage("last");
                bool flushed = reporter.Flush(FlushTimeout);
                string[] reported = reporter.Reported.ToArray();
                reporter.Stop(FlushTimeout);
                return new FlushOutcome(flushed, reported);
            })
        .TheTest
        .ShouldPass<FlushOutcome>((because, outcome) =>
        {
            because.ItsTrue("the flush finished", outcome.Flushed);
            because.ItsTrue($"both messages, the last one too, were reported by the time it returned ({string.Join(", ", outcome.Reported)})",
                outcome.Reported.SequenceEqual(new[] { "first", "last" }));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void KeepReportingAfterOneMessageThrows()
    {
        When.A<RecordingReporter>("reports a message its ReportAsync throws on, then another",
            () => new RecordingReporter(TimeSpan.Zero, "boom"),
            (reporter) =>
            {
                reporter.AddMessage("boom");
                reporter.AddMessage("after");
                bool flushed = reporter.Flush(FlushTimeout);
                string[] reported = reporter.Reported.ToArray();
                reporter.Stop(FlushTimeout);
                return new ThrowOutcome(flushed, reported, reporter.Failures.ToArray());
            })
        .TheTest
        .ShouldPass<ThrowOutcome>((because, outcome) =>
        {
            because.ItsTrue("the flush finished, so the loop survived the throw", outcome.Flushed);
            because.ItsTrue($"the next message still arrived ({string.Join(", ", outcome.Reported)})", outcome.Reported.SequenceEqual(new[] { "after" }));
            because.ItsTrue($"and the failure was handed to ReportFailed with its message and exception ({string.Join(", ", outcome.Failures)})",
                outcome.Failures.SequenceEqual(new[] { "boom: reporter failed on purpose" }));
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void StopItsLoopAndStillReportLaterMessages()
    {
        When.A<RecordingReporter>("adds a message, stops, then adds another",
            () => new RecordingReporter(TimeSpan.FromMilliseconds(50)),
            (reporter) =>
            {
                reporter.AddMessage("before stop");
                bool stopped = reporter.Stop(FlushTimeout);
                reporter.AddMessage("after stop");
                bool flushedEverywhere = TestReporter.FlushAll(FlushTimeout);
                return new StopOutcome(stopped, reporter.IsStopped, reporter.Reported.ToArray(), flushedEverywhere);
            })
        .TheTest
        .ShouldPass<StopOutcome>((because, outcome) =>
        {
            because.ItsTrue("Stop flushed and ended the loop in time", outcome.Stopped && outcome.IsStopped);
            because.ItsTrue($"the message added before stopping was reported, and the one after on the caller's thread ({string.Join(", ", outcome.Reported)})",
                outcome.Reported.SequenceEqual(new[] { "before stop", "after stop" }));
            because.ItsTrue("FlushAll still finishes once a reporter has stopped", outcome.FlushedEverywhere);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    /// <summary>Records each message's text, optionally after a delay, and throws on one text when asked.</summary>
    private sealed class RecordingReporter : TestReporter
    {
        private readonly TimeSpan _delay;
        private readonly string? _throwOn;

        public RecordingReporter(TimeSpan delay, string? throwOn = null)
        {
            _delay = delay;
            _throwOn = throwOn;
        }

        public ConcurrentQueue<string> Reported { get; } = new ConcurrentQueue<string>();

        public ConcurrentQueue<string> Failures { get; } = new ConcurrentQueue<string>();

        protected override void ReportFailed(LogMessage message, Exception exception)
        {
            Failures.Enqueue($"{message}: {exception.Message}");
        }

        protected override async Task ReportAsync(LogMessage message)
        {
            if (_delay > TimeSpan.Zero)
            {
                await Task.Delay(_delay).ConfigureAwait(false);
            }
            string text = message.ToString();
            if (string.Equals(text, _throwOn, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("reporter failed on purpose");
            }
            Reported.Enqueue(text);
        }
    }

    private sealed record DeliveryOutcome(bool Flushed, int Reported, int Distinct, bool EachThreadInOrder, int Pending);

    private sealed record FlushOutcome(bool Flushed, string[] Reported);

    private sealed record ThrowOutcome(bool Flushed, string[] Reported, string[] Failures);

    private sealed record StopOutcome(bool Stopped, bool IsStopped, string[] Reported, bool FlushedEverywhere);
}
