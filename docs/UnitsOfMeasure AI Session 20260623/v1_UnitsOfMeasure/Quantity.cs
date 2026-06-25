using System;
using System.Globalization;

namespace UnitsOfMeasure
{
    public readonly partial struct Quantity : IEquatable<Quantity>, IFormattable
    {
        // existing properties and methods unchanged...

        // IFormattable implementation
        public string ToString(string format, IFormatProvider formatProvider)
        {
            var provider = formatProvider ?? CultureInfo.CurrentCulture;
            var fmt = string.IsNullOrEmpty(format) ? "G" : format;
            var valueStr = Value.ToString(fmt, provider);
            return $"{valueStr} {Unit.Symbol}";
        }

        // override default ToString to use current culture
        public override string ToString() => ToString(null, CultureInfo.CurrentCulture);
    }
}