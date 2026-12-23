using System;

namespace dotNeat.Physics.Measurements.Abstractions.ISQ;

/// <summary>
/// Represents the dimensionality of a physical quantity as integer exponents of the ISQ base dimensions.
/// </summary>
/// <remarks>
/// A dimension describes the physical nature of a quantity, such as length, time, velocity, force,
/// or a dimensionless quantity. It is expressed as a dimensionality vector over the base dimensions:
/// length, mass, time, thermodynamic temperature, electric current, amount of substance, and luminous intensity.
/// Implementations support equality comparison and dimensional algebra such as multiplication, division,
/// and exponentiation.
/// </remarks>
public interface IDimension 
    : IEquatable<IDimension>
{
    /// <summary>
    /// Gets the rank of the dimension, defined as the number of base dimensions,
    /// which corresponds to the length of the integer-exponent vector used to represent the dimensionality.
    /// </summary>
    int Rank { get; }

    /// <summary>
    /// Gets a value indicating whether the current <see cref="Dimension"/> instance represents
    /// a dimensionless quantity.
    /// A dimensionless quantity is defined as having all base dimension exponents set to zero,
    /// signifying the absence of any physical dimensionality (e.g., a pure scalar or number).
    /// </summary>
    bool IsDimensionless { get; }

    /// <summary>
    /// Retrieves the exponent of the specified base dimension within the dimensionality vector.
    /// </summary>
    /// <param name="baseDimension">The base dimension whose exponent is to be retrieved. For example, Length or Time.</param>
    /// <returns>The integer value representing the exponent of the specified base dimension.</returns>
    int GetExponent(Dimension.BaseDimension baseDimension);

    /// <summary>
    /// Gets the exponent value of a specific base dimension by its index.
    /// Base dimensions include Length, Mass, Time, Temperature, Electric Current,
    /// Amount of Substance, and Luminous Intensity. The dimensions follow the SI convention.
    /// </summary>
    /// <param name="index">The zero-based index corresponding to the base dimension.</param>
    /// <returns>
    /// The integer exponent representing the contribution of the specified base
    /// dimension to the overall dimensionality of the physical quantity.
    /// </returns>
    /// <exception cref="IndexOutOfRangeException">
    /// Thrown when the <paramref name="index"/> is outside the range of valid base dimensions.
    /// </exception>
    int Get(int index);

    /// <summary>
    /// Computes the product of this dimension and another dimension, resulting in a new
    /// dimension whose exponents are the element-wise sum of the exponents of the two operands.
    /// This operation corresponds to the multiplication of two physical dimensions.
    /// </summary>
    /// <param name="other">
    /// The dimension to multiply with this dimension. It must have the same rank as this dimension.
    /// </param>
    /// <returns>
    /// A new <see cref="Dimension"/> instance representing the product of the two dimensions.
    /// </returns>
    Dimension Multiply(Dimension other);

    /// <summary>
    /// Performs division of the current dimension by another dimension, resulting in
    /// a new dimension where the exponents are the difference of the corresponding
    /// exponents in the two dimensions.
    /// </summary>
    /// <param name="other">
    /// The dimension to divide the current dimension by. Must be a valid Dimension object.
    /// </param>
    /// <returns>
    /// A new <see cref="Dimension"/> instance representing the result of the division.
    /// Each exponent in the resulting dimension is computed as the difference between
    /// the corresponding exponents of the current dimension and the provided dimension.
    /// </returns>
    Dimension Divide(Dimension other);

    /// <summary>
    /// Raises each of the base dimension exponents to the specified power, effectively exponentiating the entire
    /// dimensional quantity.
    /// </summary>
    /// <param name="power">The integer power to which each base dimension exponent is raised.</param>
    /// <returns>A new <see cref="Dimension"/> instance representing the result of the exponentiation.</returns>
    Dimension Pow(int power);
}