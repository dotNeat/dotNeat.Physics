using System;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose unit implementation. Supports arbitrary conversion functions.
    /// For linear units you can use the convenience CreateLinear method.
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        public string Symbol { get; }
        public DimensionType Dimension { get; }

        private readonly Func<double, double> _toBase;
        private readonly Func<double, double> _fromBase;

        public Unit(string name, string symbol, DimensionType dimension, Func<double,double> toBase, Func<double,double> fromBase)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Symbol = symbol ?? throw new ArgumentNullException(nameof(symbol));
            Dimension = dimension;
            _toBase = toBase ?? throw new ArgumentNullException(nameof(toBase));
            _fromBase = fromBase ?? throw new ArgumentNullException(nameof(fromBase));
        }

        /// <summary>
        /// Linear conversion: base = value * factor + offset; inverse is (base - offset) / factor.
        /// For many units offset==0.
        /// </summary>
        public static Unit CreateLinear(string name, string symbol, DimensionType dimension, double factorToBase, double offsetToBase = 0.0)
        {
            Func<double,double> toBase = v => v * factorToBase + offsetToBase;
            Func<double,double> fromBase = b => (b - offsetToBase) / factorToBase;
            return new Unit(name, symbol, dimension, toBase, fromBase);
        }

        public double ToBase(double value) => _toBase(value);
        public double FromBase(double baseValue) => _fromBase(baseValue);

        public override string ToString() => Symbol;
    }
}