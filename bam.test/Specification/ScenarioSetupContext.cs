/*
	Copyright © Bryan Apellanes 2015  
*/
using Bam.Logging;

namespace Bam.Test.Specification
{
    public class ScenarioSetupContext : SpecTestContextSetup
    {
        Queue<ScenarioSetupAction> _setupActions;
        Queue<ThenAction> _assertionActions;
        public ScenarioSetupContext(string scenario, Action setupScenario, ILogger logger = null!)
        {
            Description = scenario;
            SetupAction = setupScenario;
            _setupActions = new Queue<ScenarioSetupAction>();
            _assertionActions = new Queue<ThenAction>();
            Logger = logger;
        }

        public FeatureContext FeatureContext { get; set; } = null!;
        public FeatureContextSetup CurrentFeature { get; set; } = null!;
        public SpecTestContainer SpecTestContainer { get; set; } = null!;
        public ILogger Logger { get; set; } = null!;

        ItContext _assertionContext = null!;
        object _assertionContextLock = new object();
        public ItContext AssertionContext
        {
            get
            {
                return _assertionContextLock.DoubleCheckLock(ref _assertionContext, () => new ItContext());
            }
        }

        public WhenAction TestAction { get; set; } = null!;

        /// <summary>
        /// The exception that failed the last <see cref="Execute"/>: its setup, a <c>Given</c>/<c>And</c> step, its
        /// <c>When</c> or a <c>Then</c>. Null when it passed (bam.test#21).
        /// </summary>
        public Exception? FailureException { get; private set; }

        public ScenarioSetupContext Given(string given, Action givenAction)
        {
            _setupActions.Enqueue(new ScenarioSetupAction { Description = given, Action = givenAction });
            return this;
        }

        public ScenarioSetupContext And(string and, Action andAction)
        {
            _setupActions.Enqueue(new ScenarioSetupAction { Description = and, Action = andAction });
            return this;
        }

        public ScenarioSetupContext When(string when, Action whenAction)
        {
            if (TestAction != null)
            {
                throw new InvalidOperationException("Test method (When) has already been set for this scenario");
            }
            TestAction = new WhenAction { Description = when, Action = whenAction };
            return this;
        }

        public ScenarioSetupContext Then(string then, Action<ThenDelegate> thenAction)
        {
            _assertionActions.Enqueue(new ThenAction { Description = then, Action = thenAction });
            return this;
        }

        public EventHandler ScenarioExecuting = null!;
        public EventHandler ScenarioSetup = null!;
        public EventHandler ScenarioSetupFailed = null!;

        public EventHandler ScenarioSetupStep = null!;
        public EventHandler ScenarioSetupStepFailed = null!;

        public EventHandler ScenarioTest = null!;
        public EventHandler ScenarioTestFailed = null!;

        public EventHandler AssertionPassed = null!;
        public EventHandler AssertionFailed = null!;

        public EventHandler ScenarioExecuted = null!;

        public bool Execute()
        {
            FireEvent(ScenarioExecuting, new SpecTestEventArgs { ScenarioSetupContext = this, TestAction = TestAction });
            FailureException = null;
            TestReporter reporter = SpecTestContainer.GetReporter();
            if (!TrySetup((setup, ex) => FailureException = ex))
            {
                reporter.AddWarningMessage("Failed to setup scenario: ({0})", Description);
                FireEvent(ScenarioSetupFailed, new SpecTestEventArgs { ScenarioSetupContext = this, TestAction = TestAction });
                return false;
            }
            reporter.AddMessage("Scenario: {0}", Description);
            FireEvent(ScenarioSetup, new SpecTestEventArgs { ScenarioSetupContext = this, TestAction = TestAction });
            while (_setupActions.Count > 0)
            {
                ScenarioSetupAction action = _setupActions.Dequeue();
                try
                {
                    LogMessage infoMessage = reporter.AddMessage(action.Description);
                    action.Action();
                    FireEvent(ScenarioSetupStep, new SpecTestEventArgs { ScenarioSetupContext = this, ScenarioSetupAction = action, TestAction = TestAction });
                }
                catch (Exception ex)
                {
                    FailureException = ex;
                    reporter.AddErrorMessage("Error setting up scenario ({0})\r\n\t{1}: {2}", ex, Description, action.Description, ex.Message);
                    FireEvent(ScenarioSetupStepFailed, new SpecTestEventArgs { ScenarioSetupContext = this, TestAction = TestAction, Exception = ex });
                    return false;
                }
            }
            try
            {
                TestAction.Action();
                reporter.AddMessage("{0} executed", TestAction.Description);
                FireEvent(ScenarioTest, new SpecTestEventArgs { ScenarioSetupContext = this, TestAction = TestAction });
            }
            catch (Exception ex)
            {
                FailureException = ex;
                reporter.AddErrorMessage("Error running scenario ({0}): {1}", ex, Description, ex.Message);
                FireEvent(ScenarioTestFailed, new SpecTestEventArgs { ScenarioSetupContext = this, TestAction = TestAction });
                return false;
            }
            while (_assertionActions.Count > 0)
            {
                ThenAction action = _assertionActions.Dequeue();
                try
                {
                    reporter.AddMessage(action.Description);
                    // it(...) assertions record a result rather than throw, so a failed one is read back here (bam.test#23).
                    int recordedBefore = AssertionContext.Assertions.Count;
                    action.Action(o => AssertionContext.It(o));
                    Assertion? failed = AssertionContext.Assertions.Skip(recordedBefore).FirstOrDefault(assertion => !assertion.Passed);
                    if (failed != null)
                    {
                        throw new SpecAssertionFailedException(failed.FailureMessage ?? "an assertion failed", action.Description);
                    }
                    FireEvent(AssertionPassed, new SpecTestEventArgs { ScenarioSetupContext = this, TestAction = TestAction, AssertionAction = action });
                }
                catch (Exception ex)
                {
                    FailureException = ex;
                    reporter.AddErrorMessage("Error running assertions for scenario ({0}): {1}", ex, Description, ex.Message);
                    FireEvent(AssertionFailed, new SpecTestEventArgs { ScenarioSetupContext = this, TestAction = TestAction, Exception = ex, AssertionAction = action });
                    return false;
                }
            }
            FireEvent(ScenarioExecuted, new SpecTestEventArgs { ScenarioSetupContext = this, TestAction = TestAction });
            return true;
        }


    }
}
