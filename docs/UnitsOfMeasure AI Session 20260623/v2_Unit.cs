using System;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose Unit implementation. Supports linear units via CreateLinear and also arbitrary conversion functions.
    /// For automatic composition (derived units) we only support linear units that have zero offset (no affine part).
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        public string Symbol { get; }
        public Dimension Dimension { get; }

        private readonly Func<double, double> _toBase;
        private readonly Func<double, double> _fromBase;

        // Linear metadata (nullable when not linear)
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

        /// <summary>
        /// Compose two units by multiplication (derived unit). Only supported when both units are linear and have zero offsets.
        /// </summary>
        public static Unit ComposeMultiply(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));

            if (!(a is Unit ua) || !(b is Unit ub))
                throw new NotSupportedException("Composition is supported only for Unit instances created via this type.");

            if (!ua.IsLinear || !ub.IsLinear)
                throw new NotSupportedException("Both units must be linear to compose (no arbitrary conversion functions).");

            if (!IsZeroOffset(ua) || !IsZeroOffset(ub))
                throw new NotSupportedException("Composition currently requires zero offsets (affine units are not supported for composition).");

            var composedDim = ua.Dimension.Multiply(ub.Dimension);
            var factor = ua.FactorToBase * ub.FactorToBase;
            var composedName = name ?? $"{ua.Name}*{ub.Name}";
            var composedSymbol = symbol ?? $"{ua.Symbol}·{ub.Symbol}";

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

        /// <summary>
        /// Compose two units by division a / b. Same constraints as ComposeMultiply.
        /// </summary>
        public static Unit ComposeDivide(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));

            if (!(a is Unit ua) || !(b is Unit ub))
                throw new NotSupportedException("Composition is supported only for Unit instances created via this type.");

            if (!ua.IsLinear || !ub.IsLinear)
                throw new NotSupportedException("Both units must be linear to compose.");

            if (!IsZeroOffset(ua) || !IsZeroOffset(ub))
                throw new NotSupportedException("Composition currently requires zero offsets (affine units are not supported for composition).");

            var composedDim = ua.Dimension.Divide(ub.Dimension);
            var factor = ua.FactorToBase / ub.FactorToBase;
            var composedName = name ?? $"{ua.Name}/{ub.Name}";
            var composedSymbol = symbol ?? $"{ua.Symbol}/{ub.Symbol}";

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

        private static bool IsZeroOffset(Unit u) => u.OffsetToBase == 0.0;
    }
}