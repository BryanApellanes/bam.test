using System.Collections.Concurrent;
using Bam.Logging;

namespace Bam.Test
{
    /// <summary>
    /// Reports test messages on a background loop, one at a time and in the order they were added (bam.test#24).
    /// </summary>
    /// <remarks>
    /// Messages may be added from any thread. The loop waits on a signal while the queue is empty, rather than polling,
    /// and keeps no record of finished work. <see cref="Flush"/> waits until every message added so far has been
    /// reported; <see cref="Stop"/> flushes and ends the loop, after which messages are reported on the caller's thread.
    /// The test runner calls <see cref="FlushAll"/> after it writes its summaries, so a child process can't exit before
    /// its last lines are written.
    /// </remarks>
    public abstract class TestReporter
    {
        /// <summary>How long <see cref="FlushAll"/> waits for each reporter when the runner doesn't say.</summary>
        public static readonly TimeSpan DefaultFlushTimeout = TimeSpan.FromSeconds(10);

        static readonly ConcurrentDictionary<TestReporter, byte> Running = new ConcurrentDictionary<TestReporter, byte>();

        readonly ConcurrentQueue<LogMessage> _logMessages;
        readonly SemaphoreSlim _signal;
        readonly object _stopLock = new object();
        readonly Task _loop;
        int _pending;
        volatile bool _stopped;

        public TestReporter()
        {
            EmptyQueueSleepMilliseconds = 1000;
            _logMessages = new ConcurrentQueue<LogMessage>();
            _signal = new SemaphoreSlim(0);
            Running.TryAdd(this, 0);
            AppDomain.CurrentDomain.ProcessExit += (sender, args) => Stop(DefaultFlushTimeout);
            _loop = Task.Run(ProcessQueueAsync);
        }

        /// <summary>
        /// The longest the loop waits for a signal before it checks the queue again, in milliseconds. A safety net only:
        /// adding a message wakes the loop at once.
        /// </summary>
        public int EmptyQueueSleepMilliseconds { get; set; }

        /// <summary>True once <see cref="Stop"/> has ended the loop.</summary>
        public bool IsStopped => _stopped;

        /// <summary>The messages added but not yet reported.</summary>
        public int PendingCount => Volatile.Read(ref _pending);

        /// <summary>Writes one message. Called on the reporter's loop, one message at a time, in the order they were added.</summary>
        /// <param name="message">The message to write.</param>
        protected abstract Task ReportAsync(LogMessage message);

        /// <summary>
        /// Called when <see cref="ReportAsync"/> throws for <paramref name="message"/>. The loop carries on with the next
        /// message. The default writes the message's raw format and the exception to standard error, since the reporter
        /// itself just failed to write it.
        /// </summary>
        /// <param name="message">The message that wasn't reported.</param>
        /// <param name="exception">What <see cref="ReportAsync"/> threw.</param>
        protected virtual void ReportFailed(LogMessage message, Exception exception)
        {
            System.Console.Error.WriteLine($"{GetType().Name} failed to report a message ({message.Format}): {exception.GetType().Name}: {exception.Message}");
        }

        /// <summary>Adds a message to report.</summary>
        /// <param name="format">A <see cref="string.Format(string, object[])"/> format.</param>
        /// <param name="args">Its arguments.</param>
        /// <returns>The message added.</returns>
        public virtual LogMessage AddMessage(string format, params string[] args)
        {
            return Add(new LogMessage(format, args));
        }

        /// <summary>Adds a warning to report.</summary>
        /// <param name="format">A <see cref="string.Format(string, object[])"/> format.</param>
        /// <param name="args">Its arguments.</param>
        /// <returns>The message added.</returns>
        public virtual LogMessage AddWarningMessage(string format, params string[] args)
        {
            return Add(new WarningMessage(format, args));
        }

        /// <summary>Adds an error to report.</summary>
        /// <param name="format">A <see cref="string.Format(string, object[])"/> format.</param>
        /// <param name="ex">The exception behind the error.</param>
        /// <param name="args">Its arguments.</param>
        /// <returns>The message added.</returns>
        public virtual LogMessage AddErrorMessage(string format, Exception ex, params string[] args)
        {
            return Add(new ErrorMessage(format, ex, args));
        }

        /// <summary>
        /// Waits until every message added before this call has been reported, or until <paramref name="timeout"/>.
        /// </summary>
        /// <param name="timeout">The longest to wait.</param>
        /// <returns>True when nothing is left to report.</returns>
        public bool Flush(TimeSpan timeout)
        {
            DateTime deadline = DateTime.UtcNow + timeout;
            while (Volatile.Read(ref _pending) > 0)
            {
                if (_loop.IsCompleted || DateTime.UtcNow >= deadline)
                {
                    return Volatile.Read(ref _pending) == 0;
                }
                Thread.Sleep(1);
            }
            return true;
        }

        /// <summary>
        /// Flushes, then ends the loop. Messages added afterwards are reported on the caller's thread.
        /// </summary>
        /// <param name="timeout">The longest to wait for the flush and for the loop to end.</param>
        /// <returns>True when everything was reported and the loop ended in time.</returns>
        public bool Stop(TimeSpan timeout)
        {
            bool flushed = Flush(timeout);
            lock (_stopLock)
            {
                _stopped = true;
            }
            _signal.Release();
            bool ended = _loop.Wait(timeout);
            Running.TryRemove(this, out _);
            return flushed && ended;
        }

        /// <summary>
        /// Flushes every reporter in the process that hasn't been stopped. The test runner calls it after its summaries.
        /// </summary>
        /// <param name="timeout">The longest to wait for each reporter.</param>
        /// <returns>True when every reporter had nothing left to report.</returns>
        public static bool FlushAll(TimeSpan timeout)
        {
            bool all = true;
            foreach (TestReporter reporter in Running.Keys)
            {
                all &= reporter.Flush(timeout);
            }
            return all;
        }

        private LogMessage Add(LogMessage message)
        {
            lock (_stopLock)
            {
                if (!_stopped)
                {
                    Interlocked.Increment(ref _pending);
                    _logMessages.Enqueue(message);
                    _signal.Release();
                    return message;
                }
            }
            Report(message);
            return message;
        }

        private async Task ProcessQueueAsync()
        {
            while (true)
            {
                while (_logMessages.TryDequeue(out LogMessage? message))
                {
                    await ReportOneAsync(message).ConfigureAwait(false);
                    Interlocked.Decrement(ref _pending);
                }
                if (_stopped && _logMessages.IsEmpty)
                {
                    return;
                }
                await _signal.WaitAsync(Math.Max(1, EmptyQueueSleepMilliseconds)).ConfigureAwait(false);
            }
        }

        private void Report(LogMessage message)
        {
            ReportOneAsync(message).GetAwaiter().GetResult();
        }

        private async Task ReportOneAsync(LogMessage message)
        {
            try
            {
                await ReportAsync(message).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // A reporter that fails on one message must not stop the loop or lose the rest, but the failure is shown.
                try
                {
                    ReportFailed(message, ex);
                }
                catch (Exception)
                {
                    // ReportFailed itself failed: nowhere left to say so.
                }
            }
        }
    }
}
