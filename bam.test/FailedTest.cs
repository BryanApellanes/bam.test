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
        /// The most characters of the exception message a <see cref="SummaryLine"/> carries.
        /// </summary>
        public const int MaxMessageLength = 300;

        /// <summary>
        /// Marks a message cut to <see cref="MaxMessageLength"/>. ASCII, so it survives any console code page.
        /// </summary>
        public const string TruncationMarker = "...";

        /// <summary>
        /// The exception a failed test is reported by. Reflection's <see cref="TargetInvocationException"/> wrappers are
        /// stripped; when what is left is a <see cref="Specification.SpecTestFailedException"/>, it is reported itself,
        /// because its message names the scenario and its cause (bam.test#21). Anything else is reported by its base
        /// exception, as before, so a spec's teardown <see cref="AggregateException"/> stays whole.
        /// </summary>
        /// <param name="thrown">What the test invocation threw.</param>
        /// <returns>The exception to report.</returns>
        public static Exception ReportedException(Exception thrown)
        {
            Exception current = thrown;
            while (current is TargetInvocationException && current.InnerException is not null)
            {
                current = current.InnerException;
            }

            return current is Specification.SpecTestFailedException ? current : thrown.GetBaseException();
        }

        /// <summary>
        /// One line naming this failure: <c>Failed: &lt;Type&gt;.&lt;Method&gt;: &lt;ExceptionType&gt;: &lt;first line of the
        /// message&gt;</c>. Only the message's first non-empty line is kept, cut to <see cref="MaxMessageLength"/>
        /// characters (one fewer when the cut would split a surrogate pair), so the line stays bounded.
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
                int cut = char.IsHighSurrogate(firstLine[MaxMessageLength - 1]) ? MaxMessageLength - 1 : MaxMessageLength;
                firstLine = firstLine.Substring(0, cut) + TruncationMarker;
            }

            return $"{SummaryPrefix}{name}: {exceptionType}: {firstLine}";
        }
    }
}
