using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose Unit implementation. Supports linear units via CreateLinear and also arbitrary conversion functions.
    /// For automatic composition (derived units) we support linear units and affine -> delta conversion.
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        public string Symbol { get; }
        public Dimension Dimension { get; }

        private readonly Func<double, double> _toBase;
        private readonly Func<double, double> _fromBase;

        // Linear metadata (valid when IsLinear == true)
        public bool IsLinear { get; }
        public double FactorToBase { get; } // base = value * FactorToBase + OffsetToBase
        public double OffsetToBase { get; }

        private Unit(string name, string symbol, Dimension dimension, Func<double, double> toBase, Func<double, double> fromBase, bool isLinear = false, double factor = 1.0, double offset = 0.0)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Symbol = symbol ?? throw new ArgumentNullException(nameof(symbol));
            Dimension = dimension ?? throw new ArgumentNullException(nameof(dimension));
            _toBase = toBase ?? throw new ArgumentNullException(nameof(toBase));
            _fromBase = fromBase ?? throw new ArgumentNullException(nameof(fromBase));
            IsLinear = isLinear;
            FactorToBase = factor;
            OffsetToBase = offset;
        }

        /// <summary>
        /// Create a linear unit: base = value * factorToBase + offsetToBase.
        /// offset is typically 0; non-zero offsets produce affine units (e.g., Celsius).
        /// </summary>
        public static Unit CreateLinear(string name, string symbol, Dimension dimension, double factorToBase, double offsetToBase = 0.0)
        {
            Func<double, double> toBase = v => v * factorToBase + offsetToBase;
            Func<double, double> fromBase = b => (b - offsetToBase) / factorToBase;
            return new Unit(name, symbol, dimension, toBase, fromBase, isLinear: true, factor: factorToBase, offset: offsetToBase);
        }

        /// <summary>
        /// Create a custom unit with arbitrary conversion functions.
        /// </summary>
        public static Unit CreateCustom(string name, string symbol, Dimension dimension, Func<double, double> toBase, Func<double, double> fromBase)
        {
            return new Unit(name, symbol, dimension, toBase, fromBase, isLinear: false, factor: double.NaN, offset: double.NaN);
        }

        public double ToBase(double value) => _toBase(value);
        public double FromBase(double baseValue) => _fromBase(baseValue);

        public override string ToString() => Symbol;

        public bool IsAffine => IsLinear && OffsetToBase != 0.0;

        /// <summary>
        /// Return a delta (difference) variant of this unit: same factor, zero offset.
        /// For affine units (e.g., Celsius), deltas use the same multiplicative factor but no offset.
        /// If the unit is already zero-offset, returns this.
        /// </summary>
        public Unit AsDeltaUnit()
        {
            if (!IsLinear) throw new NotSupportedException("Delta variant is only defined for linear units.");
            if (OffsetToBase == 0.0) return this;
            var deltaName = $"Δ{this.Name}";
            var deltaSymbol = $"Δ{this.Symbol}";
            // delta has same factor, but zero offset
            return CreateLinear(deltaName, deltaSymbol, this.Dimension, this.FactorToBase, 0.0);
        }

        /// <summary>
        /// Compose two units by multiplication (derived unit). This will accept affine units by converting them to their delta variants.
        /// Only supported when both (possibly delta-converted) units are linear.
        /// </summary>
        internal static Unit ComposeMultiplyInternal(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));

            if (!(a is Unit ua) || !(b is Unit ub))
                throw new NotSupportedException("Composition is supported only for Unit instances created via this type.");

            // If affine, use delta variant (difference) for composition
            if (ua.IsAffine) ua = ua.AsDeltaUnit();
            if (ub.IsAffine) ub = ub.AsDeltaUnit();

            if (!ua.IsLinear || !ub.IsLinear)
                throw new NotSupportedException("Both units must be linear to compose (no arbitrary conversion functions).");

            var composedDim = ua.Dimension.Multiply(ub.Dimension);
            var factor = ua.FactorToBase * ub.FactorToBase;
            var composedName = name ?? $"{ua.Name}*{ub.Name}";
            var composedSymbol = symbol ?? SimplifySymbolsForCompose(new[] { ua.Symbol, ub.Symbol }, null);

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

        /// <summary>
        /// Compose two units by division a / b. This will accept affine units by converting them to their delta variants.
        /// </summary>
        internal static Unit ComposeDivideInternal(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));

            if (!(a is Unit ua) || !(b is Unit ub))
                throw new NotSupportedException("Composition is supported only for Unit instances created via this type.");

            if (ua.IsAffine) ua = ua.AsDeltaUnit();
            if (ub.IsAffine) ub = ub.AsDeltaUnit();

            if (!ua.IsLinear || !ub.IsLinear)
                throw new NotSupportedException("Both units must be linear to compose (no arbitrary conversion functions).");

            var composedDim = ua.Dimension.Divide(ub.Dimension);
            var factor = ua.FactorToBase / ub.FactorToBase;
            var composedName = name ?? $"{ua.Name}/{ub.Name}";
            var composedSymbol = symbol ?? SimplifySymbolsForCompose(new[] { ua.Symbol }, new[] { ub.Symbol });

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

        /// <summary>
        /// Build a simplified symbol given numerator symbols and denominator symbols.
        /// Reuses repeated symbols as powers (e.g., m·m -> m^2).
        /// </summary>
        private static string SimplifySymbolsForCompose(IEnumerable<string> numerators, IEnumerable<string> denominators)
        {
            // Use a symbol -> exponent map
            var exps = new Dictionary<string, int>(StringComparer.Ordinal);
            void add(IEnumerator<string> en, int delta)
            {
                while (en.MoveNext())
                {
                    var s = en.Current ?? string.Empty;
                    if (!exps.TryGetValue(s, out var cur)) cur = 0;
                    exps[s] = cur + delta;
                }
            }

            if (numerators != null) add(numerators.GetEnumerator(), +1);
            if (denominators != null) add(denominators.GetEnumerator(), -1);

            var numParts = new List<string>();
            var denParts = new List<string>();
            foreach (var kv in exps)
            {
                var sym = kv.Key;
                var e = kv.Value;
                if (e == 0) continue;
                var part = e == 1 ? sym : $"{sym}^{Math.Abs(e)}";
                if (e > 0) numParts.Add(part); else denParts.Add(part);
            }

            string joinParts(IEnumerable<string> parts)
            {
                return parts == null ? string.Empty : string.Join("·", parts);
            }

            var num = joinParts(numParts);
            var den = joinParts(denParts);

            if (string.IsNullOrEmpty(num) && string.IsNullOrEmpty(den)) return "1";
            if (string.IsNullOrEmpty(den)) return num;
            if (string.IsNullOrEmpty(num)) return $"1/{den}";
            return $"{num}/{den}";
        }
    }
}