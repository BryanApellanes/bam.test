namespace Bam.Test.Specification
{
    /// <summary>
    /// An <c>it(...)</c> assertion in a <c>Then</c> that didn't hold, such as <c>it(4).IsEqualTo(3)</c>
    /// (bam.test#23). <see cref="ScenarioSetupContext.Execute"/> fails the scenario with it, so the runner's
    /// <c>Failed:</c> line names the expectation.
    /// </summary>
    public class SpecAssertionFailedException : Exception
    {
        /// <summary>
        /// A failed assertion in the <c>Then</c> described by <paramref name="then"/>.
        /// </summary>
        /// <param name="failure">The assertion's failure message, for example <c>4 did not equal 3</c>.</param>
        /// <param name="then">The <c>Then</c> step's description.</param>
        public SpecAssertionFailedException(string failure, string then) : base($"{failure} (Then {then})")
        {
            Failure = failure;
            Then = then;
        }

        /// <summary>The assertion's failure message.</summary>
        public string Failure { get; }

        /// <summary>The description of the <c>Then</c> step that recorded it.</summary>
        public string Then { get; }
    }
}
