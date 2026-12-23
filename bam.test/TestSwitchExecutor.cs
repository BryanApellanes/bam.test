using System.Reflection;
using System.Runtime.CompilerServices;
using Bam.Console;
using Bam.Logging;
using Bam.Test.Integration;
using Bam.Test.Specification;
using Bam.Test.Unit;

namespace Bam.Test
{
    /// <summary>
    /// Runs the test switches (<c>--ut</c>, <c>--spec</c>, <c>--it</c>) for a test executable and ends the process
    /// with a non-zero exit code when any executed test failed, so a plain <c>dotnet run -- --ut</c> is a valid CI gate.
    /// </summary>
    public class TestSwitchExecutor : ITestSwitchExecutor
    {
        /// <summary>
        /// The exit code a test executable ends with when at least one executed test failed.
        /// </summary>
        public const int FailedTestsExitCode = 1;

        /// <summary>
        /// Executes the test switches in <paramref name="arguments"/> against <paramref name="assembly"/>. When any
        /// executed test fails, the process exits with <see cref="FailedTestsExitCode"/> after the summaries are logged.
        /// </summary>
        /// <param name="assembly">The assembly containing the tests.</param>
        /// <param name="logger">The logger the summary counts are written to. Failed tests are named on the console only.</param>
        /// <param name="arguments">The parsed command line arguments.</param>
        /// <returns>True if any test switch was executed; otherwise false. A run with a failed test never returns.</returns>
        public bool ExecuteTestSwitches(Assembly assembly, ILogger logger, IParsedArguments arguments)
        {
            bool hasTestSwitch = arguments.Contains("ut") || arguments.Contains("spec") || arguments.Contains("it");

            if (arguments.Contains("coverage") && hasTestSwitch)
            {
                var coverageRunner = new CoverageRunner(logger);
                int exitCode = coverageRunner.Run(arguments);
                if (exitCode != 0)
                {
                    BamConsoleContext.Exit(exitCode);
                }
                return true;
            }

            bool executed = false;
            List<TestRunnerSummary> summaries = new List<TestRunnerSummary>();

            // Every switch goes through Record, so the "Test Summary" line bamtest parses and the summary the exit
            // code is computed from can't drift apart for one switch.
            void Record(TestRunnerSummary summary)
            {
                // Spec output goes through TestReporter's background loop: write what's queued before the summary, so it
                // can't print after or between the summary lines (bam.test#24).
                TestReporter.FlushAll(TestReporter.DefaultFlushTimeout);
                LogSummary(logger, summary);
                summaries.Add(summary);
                executed = true;
            }

            if (arguments.Contains("ut"))
            {
                var runner = new UnitTestRunner(assembly, logger);
                AnnounceStarts(runner, logger);
                runner.RunAllTests();
                Record(runner.TestSummary);
            }

            if (arguments.Contains("spec"))
            {
                var runner = new SpecTestRunner(assembly, logger);
                AnnounceStarts(runner, logger);
                runner.RunAllTests();
                Record(runner.TestSummary);
            }

            if (arguments.Contains("it", out string? itGroup))
            {
                var runner = new IntegrationTestRunner(assembly, logger);
                AnnounceStarts(runner, logger);
                if (!string.IsNullOrEmpty(itGroup))
                    runner.RunTestGroup(itGroup);
                else
                    runner.RunAllTests();
                Record(runner.TestSummary);
            }

            // And anything added since the last summary, before the process can exit.
            TestReporter.FlushAll(TestReporter.DefaultFlushTimeout);

            int runExitCode = ExitCodeFor(summaries);
            if (runExitCode != 0)
            {
                BamConsoleContext.Exit(runExitCode);
            }

            return executed;
        }

        /// <summary>
        /// Gets the exit code for a set of test run summaries: <see cref="FailedTestsExitCode"/> when any summary records
        /// a failed test, otherwise 0. Skipped tests don't fail a run, and no summaries at all is 0.
        /// </summary>
        /// <param name="summaries">The summaries of the test runs that executed.</param>
        /// <returns>The process exit code for the runs.</returns>
        public static int ExitCodeFor(IEnumerable<TestRunnerSummary> summaries)
        {
            foreach (TestRunnerSummary summary in summaries)
            {
                if (summary.FailedTests.Count > 0)
                {
                    return FailedTestsExitCode;
                }
            }

            return 0;
        }

        /// <summary>
        /// Prints <see cref="TestStartLine"/> as each test starts and flushes it, so a crash or hang leaves the test in
        /// flight named (bam.test#32). It runs through <see cref="TestRunner{TTestMethod}.Announcing"/>, ahead of the
        /// before-each setup methods. The previous test's output is written first: the logger and every
        /// <see cref="TestReporter"/> write asynchronously, so both are drained, keeping each test's lines between its
        /// start line and the next.
        /// </summary>
        private static void AnnounceStarts<TTestMethod>(TestRunner<TTestMethod> runner, ILogger logger) where TTestMethod : TestMethod
        {
            runner.Announcing = test =>
            {
                logger.BlockUntilEventQueueIsEmpty();
                TestReporter.FlushAll(TestReporter.DefaultFlushTimeout);
                global::System.Console.Out.WriteLine(TestStartLine.For(test));
                global::System.Console.Out.Flush();
            };
        }

        private static void LogSummary(ILogger logger, TestRunnerSummary summary)
        {
            logger.Info("Test Summary: {0} passed, {1} failed, {2} skipped", summary.PassedTests.Count, summary.FailedTests.Count, summary.SkippedTests.Count);
            // One line per failure, after the counts, written straight to the console so it starts its line: a throwing
            // [UnitTest] is named nowhere else (bam.test#16). The logger writes asynchronously, so drain it first to keep
            // the names after the counts. Only the console gets the names: the default logger is the console too, so
            // writing them to both printed each failure twice (bam.test#17 review).
            logger.BlockUntilEventQueueIsEmpty();
            foreach (FailedTest failed in summary.FailedTests)
            {
                global::System.Console.Out.WriteLine(failed.SummaryLine());
            }

            global::System.Console.Out.Flush();
        }
    }

    internal static class TestModuleInitializer
    {
        // Deliberate use in a library: referencing bam.test is what registers the in-process test
        // executor (BamConsoleContext warns "ensure bam.test is referenced" when none is found), so
        // test projects do not each have to wire it up in Program.cs.
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2255:The 'ModuleInitializer' attribute should not be used in libraries",
            Justification = "Self-registration on load is the contract bam.console relies on; see BamConsoleContext's ITestSwitchExecutor lookup.")]
        [ModuleInitializer]
        internal static void Initialize()
        {
            BamConsoleContext.Current.ServiceRegistry.Set<ITestSwitchExecutor>(new TestSwitchExecutor());
        }
    }
}
