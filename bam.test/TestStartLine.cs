using Bam.Console;

namespace Bam.Test
{
    /// <summary>
    /// The line printed as each test starts, before it runs: <c>Starting: &lt;Type&gt;.&lt;Method&gt;</c>. When a test
    /// process crashes or hangs, the last start line without a result names the test in flight (bam.test#32). The
    /// prefix never matches <c>Test Summary</c>, <c>Failed: </c> or <c>Testing </c>, which runner scripts and bamtest
    /// parse.
    /// </summary>
    public static class TestStartLine
    {
        /// <summary>
        /// The prefix of every start line.
        /// </summary>
        public const string Prefix = "Starting: ";

        /// <summary>
        /// Gets the start line for a test.
        /// </summary>
        /// <param name="test">The test.</param>
        /// <returns>The line.</returns>
        public static string For(ConsoleMethod? test)
        {
            return Prefix + TestNames.Of(test?.Method);
        }
    }
}
