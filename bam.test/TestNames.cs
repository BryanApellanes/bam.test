using System.Reflection;

namespace Bam.Test
{
    /// <summary>
    /// Names a test the same way in every line bam.test prints about it: <c>&lt;Type&gt;.&lt;Method&gt;</c>.
    /// </summary>
    public static class TestNames
    {
        /// <summary>
        /// Gets a test's name from its method.
        /// </summary>
        /// <param name="method">The test method, if known.</param>
        /// <returns>The full type name, a dot and the method name; placeholders where either is unknown.</returns>
        public static string Of(MethodInfo? method)
        {
            return method is null ? "<unknown test>" : $"{method.DeclaringType?.FullName ?? "<unknown type>"}.{method.Name}";
        }
    }
}
