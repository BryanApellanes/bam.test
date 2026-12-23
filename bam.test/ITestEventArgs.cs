using Bam.Console;

namespace Bam.Test
{
    /// <summary>
    /// The test a lifecycle event is about, whatever the runner's test method type, so a handler on the non-generic
    /// <see cref="ITestRunner{TTestMethod}.TestStarting"/> event can name it.
    /// </summary>
    public interface ITestEventArgs
    {
        /// <summary>
        /// Gets the test method the event is about.
        /// </summary>
        ConsoleMethod Test { get; }
    }
}
