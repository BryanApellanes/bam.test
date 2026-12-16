using System.Reflection;
using Bam.Logging;

namespace Bam.Test.Specification
{
    public class SpecTestRunner : TestRunner<SpecTestMethod>
    {
        readonly Dictionary<Type, SpecTestContainer> _specContainers;
        public SpecTestRunner(Assembly assembly, ILogger logger = null!) : base(assembly, new SpecTestMethodProvider { Assembly = assembly }, logger)
        {
            SetupMethodProvider = new SpecTestSetupMethodProvider();
            TeardownMethodProvider = new SpecTestTeardownMethodProvider();
            _specContainers = new Dictionary<Type, SpecTestContainer>();
        }

        /// <summary>
        /// Runs one spec test, recording a failure in the summary and firing the failed event instead of letting the
        /// exception escape the runner (bam.test#18), as <see cref="TestRunner{TTestMethod}.RunTest(TestMethod)"/> does.
        /// </summary>
        /// <param name="test">The spec test to run.</param>
        public override void RunTest(TestMethod test)
        {
            TestEventArgs<SpecTestMethod> args = FireTestStarting(test);
            try
            {
                SpecTestContainer specContainer = GetContainer(test);
                specContainer.Setup();
                RunThenTearDown(specContainer, (SpecTestMethod)test);
                TestSummary.PassedTests.Add(test);
                FireTestPassed(args);
            }
            catch (Exception ex) when (ex.GetBaseException() is SkipTestException skipTestException)
            {
                FireTestSkipped(test, skipTestException);
            }
            catch (ReflectionTypeLoadException rtle)
            {
                FireTestFailed(test, rtle);
            }
            catch (Exception ex)
            {
                FireTestFailed(test, FailedTest.ReportedException(ex));
            }
            FireTestFinished(args);
        }

        /// <summary>
        /// Runs the spec test, then its container's teardown. When both throw, the spec's failure is kept and the
        /// teardown's failure is reported with it, so a teardown error can't hide why the spec failed. A skipped spec
        /// whose teardown throws is recorded as failed, not skipped, on purpose: the teardown did fail.
        /// </summary>
        private static void RunThenTearDown(SpecTestContainer specContainer, SpecTestMethod test)
        {
            Exception? specFailure = null;
            try
            {
                specContainer.RunSpecTest(specContainer, test);
            }
            catch (Exception ex)
            {
                specFailure = ex;
                throw;
            }
            finally
            {
                try
                {
                    specContainer.TearDown();
                }
                catch (Exception teardownFailure) when (specFailure is not null)
                {
                    throw new AggregateException(FailedTest.ReportedException(specFailure), teardownFailure);
                }
            }
        }

        private SpecTestContainer GetContainer(TestMethod test)
        {
            Type? type = test.Method.DeclaringType;
            if (!_specContainers.ContainsKey(type!))
            {
                _specContainers.Add(type!, type!.Construct<SpecTestContainer>());
            }
            return _specContainers[type!];
        }
    }
}
