using System;
using System.Globalization;

namespace A_BASIC_Language;

public static class Extensions
{
    extension(int i)
    {
        public bool IsByte() =>
            i.IsIn(0, 255);

        public bool IsIn(int min, int max) =>
            i >= min && i <= max;
    }

    extension(double n)
    {
        public bool NanOrInfinity() =>
            double.IsNaN(n) || double.IsInfinity(n);

        public bool NanOrInfinityOrNegative() =>
            double.IsNaN(n) || double.IsInfinity(n) || n < 0;

        public bool IsByte() =>
            n.IsInt(0, 255);

        public bool EqualsInt(double other) =>
            Math.Abs(n - other) < 0.001;

        public bool IsInt(int min, int max) =>
            !(double.IsNaN(n) || double.IsInfinity(n) || n < min || n > max || Math.Abs(n - Math.Truncate(n)) > 0.001);

    }

    extension(string s)
    {
        public bool ParseDouble(out double n) =>
            double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out n);
    }

    extension(bool b)
    {
        public void ElseThrowInvalidOperationException(string message)
        {
            if (!b)
                throw new InvalidOperationException(message);
        }
    }
}
