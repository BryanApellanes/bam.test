using Bam.DependencyInjection;
using Bam.Services;

namespace Bam.Test.Specification
{
    public class ItContext
    {
        Queue<AssertionAction> _shouldQueue;
        public ItContext()
        {
            _shouldQueue = new Queue<AssertionAction>();
            Assertions = new List<Assertion>();
        }

        public object AssertionTarget { get; set; } = null!;
        protected internal List<Assertion> Assertions { get; set; }
        protected ServiceRegistry SpecificationTestRegistry { get; set; } = null!;

        public ItContext It(object target)
        {
            AssertionTarget = target;
            return this;
        }

        public ItContext Should(Func<ItContext, object> func)
        {
            _shouldQueue.Enqueue(new AssertionFunc<object>
            {
                ShouldDescription = "should return",
                Func = func
            });
            return this;
        }

        public ItContext Should(string description, Action action)
        {
            _shouldQueue.Enqueue(new AssertionAction
            {
                ShouldDescription = description,
                Action = action
            });
            return this;
        }

        public ItContext Return<T>()
        {
            AssertionFunc<T> func = (AssertionFunc<T>)_shouldQueue.Dequeue();
            func.Execute(this);
            Assertions.Add(func);
            return this;
        }

        public ItContext WithoutThrowing()
        {
            return NotThrow();
        }

        public ItContext NotThrow()
        {
            AssertionAction action = _shouldQueue.Dequeue();
            Assertions.Add(action.Execute());
            return this;
        }

        public ItContext IsA<T>()
        {
            string target = AssertionTarget == null ? "[null]" : AssertionTarget.ToString()!;
            if (AssertionTarget is T)
            {
                AddSuccess($"{target} is a {typeof(T).Name}");
            }
            else
            {
                AddFailure($"{target} was NOT a {typeof(T).Name}");
            }
            return this;
        }

        public ItContext Is(object compareTo)
        {
            return Be(compareTo);
        }

        public ItContext IsEqualTo(object compareTo, string? successMessage = null)
        {
            string target = AssertionTarget == null ? "[null]" : AssertionTarget.ToString()!;
            string compare = compareTo == null ? "[null]" : compareTo.ToString()!;
            if (Equals(AssertionTarget, compareTo))
            {
                AddSuccess(successMessage ?? $"{target} equals {compare}");
            }
            else
            {
                AddFailure($"{target} did not equal {compare}");
            }
            return this;
        }

        /// <summary>
        /// Records whether the target is the boolean <c>true</c>. A null or non-boolean target fails the assertion rather
        /// than throwing (bam.test#23).
        /// </summary>
        public ItContext IsTrue(string? message = null)
        {
            string target = Describe(AssertionTarget);
            if (AssertionTarget is true)
            {
                AddSuccess(message ?? $"{target} was true");
            }
            else
            {
                AddFailure(message ?? $"{target} was not true");
            }
            return this;
        }

        /// <summary>
        /// Records whether the target equals <paramref name="compareTo"/>, by value, as <see cref="IsEqualTo"/> does: a
        /// boxed <c>3</c> is <c>3</c>. Either side may be null (bam.test#23).
        /// </summary>
        public ItContext Be(object compareTo)
        {
            string target = Describe(AssertionTarget);
            string compare = Describe(compareTo);
            if (Equals(AssertionTarget, compareTo))
            {
                AddSuccess($"{target} is {compare}");
            }
            else
            {
                AddFailure($"{target} is NOT {compare}");
            }
            return this;
        }

        private static string Describe(object? value)
        {
            return value?.ToString() ?? "[null]";
        }


        protected void AddSuccess(string message)
        {
            Assertions.Add(new Assertion
            {
                Passed = true,
                SuccessMessage = message
            });
        }

        protected void AddFailure(string message)
        {
            Assertions.Add(new Assertion
            {
                Passed = false,
                FailureMessage = message
            });
        }
    }
}
