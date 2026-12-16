namespace Bam.Test.Specification
{
    public class FeatureSetupFailedException : SpecTestFailedException
    {
        public FeatureSetupFailedException(string description) : base($"Feature ({description})") { }

        /// <summary>A feature whose setup threw <paramref name="cause"/> (bam.test#20).</summary>
        /// <param name="description">The feature.</param>
        /// <param name="cause">The exception its setup threw, or null.</param>
        public FeatureSetupFailedException(string description, Exception? cause) : base($"Feature ({description})", cause) { }
    }
}
