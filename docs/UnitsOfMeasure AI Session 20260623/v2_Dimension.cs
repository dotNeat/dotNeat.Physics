using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Represents an integer-exponent vector of base dimensions (SI-like).
    /// Index order: Length, Mass, Time, Temperature, ElectricCurrent, AmountOfSubstance, LuminousIntensity.
    /// Immutable.
    /// </summary>
    public sealed class Dimension : IEquatable<Dimension>
    {
        private static readonly string[] _baseNames = new[]
        {
            "L", // Length
            "M", // Mass
            "T", // Time
            "Θ", // Temperature
            "I", // Electric current
            "N", // Amount of substance
            "J"  // Luminous intensity
        };

        private readonly int[] _exponents;

        public int Rank => _exponents.Length;

        public Dimension(params int[] exponents)
        {
            if (exponents == null) throw new ArgumentNullException(nameof(exponents));
            if (exponents.Length != _baseNames.Length)
                throw new ArgumentException($"Expected { _baseNames.Length } exponents (one per base dimension).", nameof(exponents));
            _exponents = (int[])exponents.Clone();
        }

        public int Get(int index) => _exponents[index];

        public static Dimension Zero => new Dimension(new int[_baseNames.Length]);

        // Predefined base dimensions
        public static Dimension Length => FromIndex(0, 1);
        public static Dimension Mass => FromIndex(1, 1);
        public static Dimension Time => FromIndex(2, 1);
        public static Dimension Temperature => FromIndex(3, 1);
        public static Dimension ElectricCurrent => FromIndex(4, 1);
        public static Dimension AmountOfSubstance => FromIndex(5, 1);
        public static Dimension LuminousIntensity => FromIndex(6, 1);

        private static Dimension FromIndex(int idx, int power)
        {
            var arr = new int[_baseNames.Length];
            arr[idx] = power;
            return new Dimension(arr);
        }

        public Dimension Multiply(Dimension other)
        {
            var outArr = new int[_exponents.Length];
            for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] + other._exponents[i];
            return new Dimension(outArr);
        }

        public Dimension Divide(Dimension other)
        {
            var outArr = new int[_exponents.Length];
            for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] - other._exponents[i];
            return new Dimension(outArr);
        }

        public Dimension Pow(int power)
        {
            var outArr = new int[_exponents.Length];
            for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] * power;
            return new Dimension(outArr);
        }

        public bool IsDimensionless => _exponents.All(e => e == 0);

        public override string ToString()
        {
            var parts = new List<string>();
            for (int i = 0; i < _exponents.Length; i++)
            {
                int e = _exponents[i];
                if (e == 0) continue;
                parts.Add(e == 1 ? _baseNames[i] : $"{_baseNames[i]}^{e}");
            }
            return parts.Count == 0 ? "1" : string.Join("·", parts);
        }

        public bool Equals(Dimension other)
        {
            if (other == null) return false;
            for (int i = 0; i < _exponents.Length; i++) if (_exponents[i] != other._exponents[i]) return false;
            return true;
        }

        public override bool Equals(object obj) => Equals(obj as Dimension);
        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                foreach (var e in _exponents) h = h * 31 + e;
                return h;
            }
        }
    }
}