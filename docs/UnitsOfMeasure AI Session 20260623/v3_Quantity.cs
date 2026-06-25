using System;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Represents a numeric value paired with an IUnit.
    /// Arithmetic:
    /// - Addition/Subtraction: dimensions must match.
    /// - Multiplication/Division by scalar: preserves unit.
    /// - Multiplication/Division between quantities: produces a quantity with combined Dimension and (when possible) a composed Unit registered in UnitRegistry.Default.
    /// </summary>
    public readonly struct Quantity : IEquatable<Quantity>
    {
        public double Value { get; }
        public IUnit Unit { get; }

        public Quantity(double value, IUnit unit)
        {
            Unit = unit ?? throw new ArgumentNullException(nameof(unit));
            Value = value;
        }

        public Dimension Dimension => Unit.Dimension;

        public Quantity ConvertTo(IUnit targetUnit)
        {
            if (targetUnit == null) throw new ArgumentNullException(nameof(targetUnit));
            if (!targetUnit.Dimension.Equals(Dimension))
                throw new InvalidOperationException($"Cannot convert from {Dimension} to {targetUnit.Dimension}.");

            double baseValue = Unit.ToBase(Value);
            double targetValue = targetUnit.FromBase(baseValue);
            return new Quantity(targetValue, targetUnit);
        }

        public static Quantity operator +(Quantity a, Quantity b)
        {
            if (!a.Unit.Dimension.Equals(b.Unit.Dimension)) throw new InvalidOperationException("Cannot add quantities of different dimensions.");
            var bInA = b.ConvertTo(a.Unit);
            return new Quantity(a.Value + bInA.Value, a.Unit);
        }

        public static Quantity operator -(Quantity a, Quantity b)
        {
            if (!a.Unit.Dimension.Equals(b.Unit.Dimension)) throw new InvalidOperationException("Cannot subtract quantities of different dimensions.");
            var bInA = b.ConvertTo(a.Unit);
            return new Quantity(a.Value - bInA.Value, a.Unit);
        }

        public static Quantity operator *(Quantity q, double scalar) => new Quantity(q.Value * scalar, q.Unit);
        public static Quantity operator *(double scalar, Quantity q) => q * scalar;
        public static Quantity operator /(Quantity q, double scalar) => new Quantity(q.Value / scalar, q.Unit);

        // Quantity * Quantity => Combined dimension and (when possible) composed unit (registered)
        public static Quantity operator *(Quantity a, Quantity b)
        {
            try
            {
                var composedUnit = UnitRegistry.Default.ComposeAndRegisterMultiply(a.Unit, b.Unit);
                return new Quantity(a.Value * b.Value, composedUnit);
            }
            catch (NotSupportedException ex)
            {
                throw new InvalidOperationException("Unable to compose units for multiplication.", ex);
            }
        }

        // Quantity / Quantity => Combined dimension and (when possible) composed unit (registered)
        public static Quantity operator /(Quantity a, Quantity b)
        {
            try
            {
                var composedUnit = UnitRegistry.Default.ComposeAndRegisterDivide(a.Unit, b.Unit);
                return new Quantity(a.Value / b.Value, composedUnit);
            }
            catch (NotSupportedException ex)
            {
                throw new InvalidOperationException("Unable to compose units for division.", ex);
            }
        }

        public override string ToString() => $"{Value} {Unit}";

        public bool Equals(Quantity other)
        {
            if (!Unit.Dimension.Equals(other.Unit.Dimension)) return false;
            var converted = other.ConvertTo(Unit);
            return Value.Equals(converted.Value);
        }

        public override bool Equals(object obj) => obj is Quantity q && Equals(q);
        public override int GetHashCode() => HashCode.Combine(Unit.Dimension, Math.Round(Value, 12));
    }
}