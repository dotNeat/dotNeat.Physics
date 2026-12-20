namespace dotNeat.Physics.Measurements;

/// <summary>
/// Represents a numeric value paired with an IUnit.
/// Arithmetic:
/// - Addition/Subtraction: dimensions must match.
/// - Multiplication/Division by scalar: preserves unit.
/// - Multiplication/Division between quantities: produces a quantity with combined Dimension and (when possible)
/// a composed Unit registered in UnitRegistry.Instance.
/// </summary>
public readonly struct Quantity 
    : IEquatable<Quantity>
{
    /// <summary>
    /// Gets the numeric value associated with the quantity. This value represents
    /// the magnitude of the physical measurement in the context of the associated unit.
    /// </summary>
    public double Value { get; }

    /// <summary>
    /// Gets the unit associated with the quantity. This unit defines
    /// the dimensional and scalar representation of the physical measurement
    /// and provides methods for conversions to and from a base unit.
    /// </summary>
    public IUnit Unit { get; }

    /// <summary>
    /// Represents a numeric value associated with a specific unit of measurement.
    /// This struct supports arithmetic operations and conversions between compatible units.
    /// </summary>
    /// <remarks>
    /// Arithmetic operations:
    /// - Quantities can be added or subtracted if their dimensions match.
    /// - Multiplication and division by scalars preserve the unit of measurement.
    /// - Multiplication and division between quantities produce a new quantity
    /// with a combined dimension and, if applicable, a composed unit.
    /// Conversion:
    /// - Quantities can be converted to another unit of the same dimension using the ConvertTo method.
    /// Equality:
    /// - Two quantities are considered equal if their dimensions match and their values
    /// are equal when expressed in the same unit.
    /// </remarks>
    public Quantity(double value, IUnit unit)
    {
        Unit = unit ?? throw new ArgumentNullException(nameof(unit));
        Value = value;
    }

    /// <summary>
    /// Gets the Dimension associated with the unit of this quantity.
    /// The Dimension represents the physical nature of the measurement,
    /// such as length, time, or a derived dimension (e.g., velocity or force),
    /// and dictates how this quantity interacts with others during arithmetic operations.
    /// </summary>
    public Dimension Dimension => Unit.Dimension;

    /// <summary>
    /// Converts the current quantity to an equivalent quantity in the specified target unit.
    /// </summary>
    /// <param name="targetUnit">
    /// The unit to which the quantity should be converted. This unit must have the same dimension
    /// as the unit of the current quantity to perform a valid conversion.
    /// </param>
    /// <returns>
    /// A new <see cref="Quantity"/> object that represents the same physical quantity
    /// expressed in the specified target unit.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the <paramref name="targetUnit"/> parameter is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the dimension of the <paramref name="targetUnit"/> does not match
    /// the dimension of the current quantity.
    /// </exception>
    public Quantity ConvertTo(IUnit targetUnit)
    {
        if (targetUnit == null) throw new ArgumentNullException(nameof(targetUnit));
        if (!targetUnit.Dimension.Equals(Dimension))
            throw new InvalidOperationException($"Cannot convert from {Dimension} to {targetUnit.Dimension}.");

        double baseValue = Unit.ToBase(Value);
        double targetValue = targetUnit.FromBase(baseValue);
        return new Quantity(targetValue, targetUnit);
    }

    /// <summary>
    /// Defines an operator for performing arithmetic or logical operations on <see cref="Quantity"/> instances.
    /// </summary>
    /// <remarks>
    /// Supported operators include addition, subtraction, multiplication, and division:
    /// - <c>Addition/Subtraction (+, -):</c> Quantities can only be combined if their dimensions match. If necessary,
    ///   one quantity is converted to the unit of the other before the operation.
    /// - <c>Multiplication/Division with scalar (*, /):</c> Quantities can be scaled or divided while retaining their
    ///   unit of measurement.
    /// - <c>Multiplication/Division between quantities (*, /):</c> Produces a new quantity with a combined dimension.
    ///   When applicable, a composed unit is registered in the default unit registry.
    /// </remarks>
    public static Quantity operator +(Quantity a, Quantity b)
    {
        if (!a.Unit.Dimension.Equals(b.Unit.Dimension)) 
            throw new InvalidOperationException("Cannot add quantities of different dimensions.");
        var bInA = b.ConvertTo(a.Unit);
        return new Quantity(a.Value + bInA.Value, a.Unit);
    }

    /// <summary>
    /// Defines the subtraction operator for the <see cref="Quantity"/> struct.
    /// </summary>
    /// <param name="a">The first <see cref="Quantity"/> operand.</param>
    /// <param name="b">The second <see cref="Quantity"/> operand.</param>
    /// <returns>
    /// A new <see cref="Quantity"/> representing the result of subtracting <paramref name="b"/>
    /// from <paramref name="a"/>.
    /// </returns>
    /// <remarks>
    /// This operator requires both <see cref="Quantity"/> operands to have matching dimensions.
    /// If the dimensions differ, an <see cref="InvalidOperationException"/> is thrown.
    /// The result is computed by converting <paramref name="b"/> to the unit of <paramref name="a"/>,
    /// subtracting their values, and retaining the unit of <paramref name="a"/> in
    /// the resultant <see cref="Quantity"/>.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the dimensions of the two <see cref="Quantity"/> operands do not match.
    /// </exception>
    public static Quantity operator -(Quantity a, Quantity b)
    {
        if (!a.Unit.Dimension.Equals(b.Unit.Dimension)) 
            throw new InvalidOperationException("Cannot subtract quantities of different dimensions.");
        var bInA = b.ConvertTo(a.Unit);
        return new Quantity(a.Value - bInA.Value, a.Unit);
    }

    /// <summary>
    /// Multiplies a quantity by a scalar value, producing a new quantity with the same unit of measurement.
    /// </summary>
    /// <param name="q">The quantity to be multiplied.</param>
    /// <param name="scalar">The scalar value to multiply by.</param>
    /// <returns>
    /// A new <see cref="Quantity"/> whose value is the product of the original quantity's value and the scalar,
    /// with the same unit.
    /// </returns>
    /// <exception cref="OverflowException">
    /// Thrown if the result of the operation exceeds the range of a double.
    /// </exception>
    public static Quantity operator *(Quantity q, double scalar) => new Quantity(q.Value * scalar, q.Unit);

    /// <summary>
    /// Multiplies a scalar value by a quantity, producing a new quantity with the same unit of measurement.
    /// </summary>
    /// <param name="scalar">The scalar value to multiply by.</param>
    /// <param name="q">The quantity to be multiplied.</param>
    /// <returns>
    /// A new <see cref="Quantity"/> whose value is the product of the scalar and the original quantity's value,
    /// with the same unit.
    /// </returns>
    /// <exception cref="OverflowException">
    /// Thrown if the result of the operation exceeds the range of a double.
    /// </exception>
    public static Quantity operator *(double scalar, Quantity q) => q * scalar;

    /// <summary>
    /// Divides a <see cref="Quantity"/> by a scalar, producing a new <see cref="Quantity"/>
    /// with the same unit and a value scaled accordingly.
    /// </summary>
    /// <param name="q">The quantity to divide.</param>
    /// <param name="scalar">The scalar by which to divide the quantity.</param>
    /// <returns>
    /// A new <see cref="Quantity"/> with the same unit as the original and a value equal to the result of the division.
    /// </returns>
    /// <exception cref="DivideByZeroException">Thrown if the scalar is zero.</exception>
    /// <remarks>
    /// This operator performs element-wise division of the numeric value associated with the quantity by the supplied
    /// scalar, while preserving the dimensionality and unit of the original quantity.
    /// </remarks>
    public static Quantity operator /(Quantity q, double scalar) => new Quantity(q.Value / scalar, q.Unit);

    /// <summary>
    /// Defines the multiplication operator for combining two quantities.
    /// The operator computes a new quantity with a value equal to the product of the two input quantities' values
    /// and a unit derived from the composition of their respective units.
    /// </summary>
    /// <param name="a">The first quantity in the multiplication operation.</param>
    /// <param name="b">The second quantity in the multiplication operation.</param>
    /// <returns>A new quantity whose value is the product of the values of the input quantities, and whose unit
    /// is the composed unit resulting from the multiplication of the input quantities' units.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the units of the input quantities cannot be composed for multiplication due to unsupported units.
    /// </exception>
    public static Quantity operator *(Quantity a, Quantity b)
    {
        try
        {
            var composedUnit = UnitRegistry.Instance.ComposeAndRegisterMultiply(a.Unit, b.Unit);
            return new Quantity(a.Value * b.Value, composedUnit);
        }
        catch (NotSupportedException ex)
        {
            throw new InvalidOperationException("Unable to compose units for multiplication.", ex);
        }
    }

    /// <summary>
    /// Defines the division operator for the <see cref="Quantity"/> struct,
    /// enabling the division of two quantities to produce a new quantity
    /// with a combined dimension and, if applicable, a composed unit.
    /// </summary>
    /// <param name="a">The dividend quantity participating in the division operation.</param>
    /// <param name="b">The divisor quantity participating in the division operation.</param>
    /// <returns>
    /// A new <see cref="Quantity"/> representing the result of dividing the specified quantities.
    /// The resulting dimension and unit are determined by the <see cref="UnitRegistry"/>.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the division operation cannot be performed because the units
    /// of the quantities cannot be composed into a valid divided unit.
    /// </exception>
    public static Quantity operator /(Quantity a, Quantity b)
    {
        try
        {
            var composedUnit = UnitRegistry.Instance.ComposeAndRegisterDivide(a.Unit, b.Unit);
            return new Quantity(a.Value / b.Value, composedUnit);
        }
        catch (NotSupportedException ex)
        {
            throw new InvalidOperationException("Unable to compose units for division.", ex);
        }
    }

    /// <summary>
    /// Returns a string representation of the Quantity, including its value and unit of measurement.
    /// </summary>
    /// <remarks>
    /// The returned string combines the numeric value and the unit, providing a human-readable
    /// description of the Quantity. This is useful for displaying the Quantity in applications,
    /// logging, or debugging.
    /// </remarks>
    /// <returns>
    /// A string that represents the value of the Quantity followed by its unit.
    /// </returns>
    public override string ToString() => $"{Value} {Unit}";

    /// <summary>
    /// Determines whether the current quantity is equal to another specified quantity.
    /// Equality is determined by comparing the dimensions and values of the quantities,
    /// ensuring their values are the same when expressed in the same unit.
    /// </summary>
    /// <param name="other">The other quantity to compare with the current quantity.</param>
    /// <returns>
    /// True if the current quantity and the specified quantity have matching dimensions and equivalent values;
    /// otherwise, false.
    /// </returns>
    public bool Equals(Quantity other)
    {
        if (!Unit.Dimension.Equals(other.Unit.Dimension)) return false;
        var converted = other.ConvertTo(Unit);
        return Value.Equals(converted.Value);
    }

    /// <summary>
    /// Determines whether the current quantity is equal to a specified object.
    /// Equality is determined by verifying if the specified object is a <c>Quantity</c> and by comparing
    /// the dimensions and values of the quantities, ensuring their values are the same when expressed in the same unit.
    /// </summary>
    /// <param name="obj">The object to compare with the current quantity.</param>
    /// <returns>
    /// True if the specified object is a <c>Quantity</c> with matching dimensions and equivalent values;
    /// otherwise, false.
    /// </returns>
    public override bool Equals(object? obj) => obj is Quantity q && Equals(q);

    /// <summary>
    /// Computes a hash code for the current Quantity instance.
    /// </summary>
    /// <remarks>
    /// The hash code is based on the Dimension of the Unit and the value of the Quantity,
    /// rounded to 12 decimal places to ensure stability in hash calculations for near-equal values.
    /// </remarks>
    /// <returns>
    /// A 32-bit signed integer representing the hash code of the Quantity instance.
    /// </returns>
    public override int GetHashCode() => HashCode.Combine(Unit.Dimension, Math.Round(Value, 12));
}