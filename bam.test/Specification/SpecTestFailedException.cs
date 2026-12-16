namespace Bam.Test.Specification
{
    public class SpecTestFailedException : Exception
    {
        public SpecTestFailedException(string description) : base($"Specification test failed ({description})") { }

        /// <summary>
        /// A spec test failure caused by <paramref name="cause"/>, whose message follows the description on the first
        /// line so the runner's <c>Failed:</c> line says why (bam.test#21).
        /// </summary>
        /// <param name="description">The scenario or feature that failed.</param>
        /// <param name="cause">The exception that failed it, or null when none was caught.</param>
        public SpecTestFailedException(string description, Exception? cause)
            : base(cause is null ? $"Specification test failed ({description})" : $"Specification test failed ({description}): {cause.GetType().Name}: {cause.Message}", cause) { }
    }
}
