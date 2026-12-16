namespace Bam.Test.Specification
{
    public class SpecTestFailedException : Exception
    {
        public SpecTestFailedException(string description) : base($"Specification test failed ({description})") { }

        /// <summary>
        /// A spec test failure caused by <paramref name="cause"/>, whose message follows the description on the first
        /// line so the runner's <c>Failed:</c> line says why (bam.test#21). Only the cause message's first non-empty line
        /// is used; the whole cause stays the <see cref="Exception.InnerException"/>. The <c>Failed:</c> line is cut at
        /// <see cref="FailedTest.MaxMessageLength"/> characters, so a very long description can still push the cause off it.
        /// </summary>
        /// <param name="description">The scenario or feature that failed.</param>
        /// <param name="cause">The exception that failed it, or null when none was caught.</param>
        public SpecTestFailedException(string description, Exception? cause)
            : base(cause is null ? $"Specification test failed ({description})" : $"Specification test failed ({description}): {cause.GetType().Name}: {FirstLine(cause.Message)}", cause) { }

        private static string FirstLine(string message)
        {
            return message.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? string.Empty;
        }
    }
}
