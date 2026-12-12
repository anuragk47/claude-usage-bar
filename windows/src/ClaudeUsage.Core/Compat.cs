// Small helpers so the same code builds for .NET Framework 4.8 (the Windows app, through
// netstandard2.0) and for modern .NET (the checks, which run anywhere).

#if NETSTANDARD2_0
namespace System.Runtime.CompilerServices
{
    /// <summary>Lets records and init-only properties compile for netstandard2.0. Public so the app can use them too.</summary>
    public static class IsExternalInit { }
}
#endif

namespace ClaudeUsage.Core
{
    public static class Num
    {
        public static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;

        public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;

        /// <summary>TimeSpan × number (the operator doesn't exist on .NET Framework).</summary>
        public static TimeSpan Times(this TimeSpan span, double factor) => TimeSpan.FromTicks((long)(span.Ticks * factor));
    }
}
