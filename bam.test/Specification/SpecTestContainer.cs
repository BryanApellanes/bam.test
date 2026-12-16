/*
	Copyright © Bryan Apellanes 2015  
*/

using Bam.DependencyInjection;
using Bam.Console;
using Bam.Logging;
using Bam.Services;

namespace Bam.Test.Specification
{
    public abstract class SpecTestContainer 
    {
        Dictionary<string, object> _features;

        protected SpecTestContainer()
        {
            FeatureContext = new FeatureContext();
            ScenarioContext = new ScenarioContext();
            SpecTestRegistry = new ServiceRegistry();
            _features = new Dictionary<string, object>();
            //TestResults = new TestReporter();
        }

        public ServiceRegistry SpecTestRegistry { get; set; }
        internal FeatureContext FeatureContext { get; set; }
        internal ScenarioContext ScenarioContext { get; set; }
        internal TestReporter TestResults = null!;

        FeatureContextSetup _currentFeatureSetupContext = null!;
        ScenarioSetupContext _currentScenarioContextSetup = null!;

        public virtual void Setup() { }
        public virtual void TearDown() { }

        ILogger? _logger;

        /// <summary>
        /// The logger feature setup failures are written to. A <see cref="ConsoleLogger"/> unless one is set (bam.test#20).
        /// </summary>
        public virtual ILogger Logger
        {
            get => _logger ??= new ConsoleLogger();
            set => _logger = value;
        }
        
        /// <summary>
        /// Runs one spec test: invokes it to queue its features and scenarios, then runs them. The queues are emptied
        /// when the test ends, pass or fail, so a failed test's remaining scenarios can't run as part of the next spec
        /// test in this container (bam.test#18).
        /// </summary>
        /// <param name="container">The container the spec test queues its features and scenarios on.</param>
        /// <param name="testMethod">The spec test.</param>
        public void RunSpecTest(SpecTestContainer container, SpecTestMethod testMethod)
        {
            try
            {
                testMethod.Provider = container;
                testMethod.Invoke();
                while (container.FeatureContext.Features.Count > 0)
                {
                    _currentFeatureSetupContext = container.FeatureContext.Features.Dequeue();
                    _currentFeatureSetupContext.SpecTestContainer = this;
                    Exception? featureFailure = null;
                    if (!_currentFeatureSetupContext.TrySetup((f, x) =>
                        {
                            featureFailure = x;
                            Logger.AddEntry("Feature ({0}) failed: {1}", x, f.Description, x.Message);
                        }))
                    {
                        Logger.Error("Feature prep failed");
                        throw new FeatureSetupFailedException(_currentFeatureSetupContext.Description, featureFailure);
                    }
                    else
                    {
                        while (ScenarioContext.Scenarios.Count > 0)
                        {
                            _currentScenarioContextSetup = ScenarioContext.Scenarios.Dequeue();
                            _currentScenarioContextSetup.FeatureContext = container.FeatureContext;
                            _currentScenarioContextSetup.CurrentFeature = _currentFeatureSetupContext;
                            _currentScenarioContextSetup.SpecTestContainer = this;
                            bool success = _currentScenarioContextSetup.Execute();
                            if (!success)
                            {
                                throw new SpecTestFailedException(_currentScenarioContextSetup.Description, _currentScenarioContextSetup.FailureException);
                            }
                        }
                    }
                }
            }
            finally
            {
                // The runner passes this container as both; reset each in case a caller passes another.
                container.ResetSpecState();
                ResetSpecState();
            }
        }

        /// <summary>
        /// Empties the queued features and scenarios and forgets the current scenario.
        /// </summary>
        internal void ResetSpecState()
        {
            FeatureContext.Features.Clear();
            ScenarioContext.Scenarios.Clear();
            ScenarioContext.CurrentScenario = null!;
        }

        public void Feature<T>(string feature, Action<T> featureSetup)
        {
            FeatureContext.Features.Enqueue(new FeatureContextSetup<T>(feature, featureSetup));
        }

        public void Feature(string feature, Action featureAction)
        {
            FeatureContext.Features.Enqueue(new FeatureContextSetup(feature, featureAction));
        }

        public ScenarioSetupContext Scenario(string scenario, Action scenarioAction)
        {
            return ScenarioContext.AddScenario(scenario, scenarioAction);
        }

        public ScenarioSetupContext Given(string given, Action givenAction)
        {
            return ScenarioContext.CurrentScenario.Given(given, givenAction);
        }

        /// <summary>
        /// The reporter every container without a registered one shares. One for the process, because each
        /// <see cref="TestReporter"/> keeps a background loop running until the process ends (bam.test#22 review).
        /// </summary>
        static readonly Lazy<TestReporter> DefaultReporter = new Lazy<TestReporter>(() => new ConsoleTestReporter());

        /// <summary>
        /// Gets the <see cref="TestReporter"/> registered in <see cref="SpecTestRegistry"/>, or, when none is, the one
        /// <see cref="ConsoleTestReporter"/> shared by every container in the process (bam.test#20).
        /// </summary>
        /// <returns>The reporter; never null.</returns>
        public TestReporter GetReporter()
        {
            if (SpecTestRegistry.TryGet(out TestReporter reporter) && reporter is not null)
            {
                return reporter;
            }

            return DefaultReporter.Value;
        }
    }
}
