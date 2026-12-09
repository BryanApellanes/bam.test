using System.Reflection;
using Bam.Console;

namespace Bam.Test
{
    /// <summary>
    /// Represents a test that failed, holding the test method and the exception that caused the failure.
    /// </summary>
    public class FailedTest
    {
        /// <summary>
        /// Gets or sets the test method that failed.
        /// </summary>
        public ConsoleMethod Test { get; set; } = null!;

        /// <summary>
        /// Gets or sets the exception that caused the test failure.
        /// </summary>
        public Exception Exception { get; set; } = null!;

        /// <summary>
        /// The prefix of every <see cref="SummaryLine"/>, at the start of its line so a CI log can find it (bam.test#16).
        /// </summary>
        public const string SummaryPrefix = "Failed: ";

        /// <summary>
        /// One line naming this failure: <c>Failed: &lt;Type&gt;.&lt;Method&gt;: &lt;ExceptionType&gt;: &lt;first line of the
        /// message&gt;</c>. Only the message's first non-empty line is kept, cut to <see cref="MaxMessageLength"/>
        /// characters, so the line stays bounded.
        /// </summary>
        /// <returns>The line.</returns>
        public string SummaryLine()
        {
            MethodInfo? method = Test?.Method;
            string name = method is null ? "<unknown test>" : $"{method.DeclaringType?.FullName ?? "<unknown type>"}.{method.Name}";
            string exceptionType = Exception?.GetType().FullName ?? "<no exception>";
            string message = Exception?.Message ?? string.Empty;
            string firstLine = message.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? string.Empty;
            if (firstLine.Length > MaxMessageLength)
            {
                firstLine = firstLine.Substring(0, MaxMessageLength) + "…";
            }

            return $"{SummaryPrefix}{name}: {exceptionType}: {firstLine}";
        }

        /// <summary>
        /// The most characters of the exception message a <see cref="SummaryLine"/> carries.
        /// </summary>
        public const int MaxMessageLength = 300;
    }
}
