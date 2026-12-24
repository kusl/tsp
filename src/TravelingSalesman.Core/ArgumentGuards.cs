using System.Runtime.CompilerServices;

namespace TravelingSalesman.Core;

internal static class ArgumentGuards
{
    extension(ArgumentOutOfRangeException)
    {
        public static void ThrowIfNotFinite(double value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, "The value must be finite.");
            }
        }
    }
}
