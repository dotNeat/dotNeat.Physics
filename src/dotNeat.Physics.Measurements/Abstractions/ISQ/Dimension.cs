namespace dotNeat.Physics.Measurements.Abstractions.ISQ;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Models the dimensionality of a physical quantity using an integer-exponent vector of base dimensions.
/// Base dimensions follow SI convention: Length, Mass, Time, Temperature, ElectricCurrent, AmountOfSubstance,
/// LuminousIntensity.
/// This class is immutable and provides operations for dimensional arithmetic, including multiplication, division,
/// and exponentiation.
/// </summary>
public sealed class Dimension
    : IDimension
        , IEquatable<Dimension>
{
    public enum BaseDimension
    {
        Length = 0,
        Mass,
        Time,
        Temperature,
        ElectricCurrent,
        AmountOfSubstance,
        LuminousIntensity,
    }
    
    private static readonly string[] BaseNames =
    [
        "L", // Length
        "M", // Mass
        "T", // Time
        "Θ", // Temperature
        "I", // Electric current
        "N", // Amount of substance
        "J"  // Luminous intensity
    ];

    private readonly int[] _exponents;

    /// <summary>
    /// Gets the rank of the dimension, defined as the number of base dimensions,
    /// which corresponds to the length of the integer-exponent vector used to represent the dimensionality.
    /// </summary>
    public int Rank => _exponents.Length;

    /// <summary>
    /// Represents the dimensionality of a physical quantity using an integer-exponent vector of base dimensions
    /// following the SI convention. Base dimensions include Length, Mass, Time, Temperature, Electric Current,
    /// Amount of Substance, and Luminous Intensity. This class is immutable and supports dimensional arithmetic
    /// operations such as multiplication, division, and exponentiation.
    /// </summary>
    public Dimension(params int[] exponents)
    {
        if (exponents == null) throw new ArgumentNullException(nameof(exponents));
        if (exponents.Length != BaseNames.Length)
            throw new ArgumentException(
                $"Expected { BaseNames.Length } exponents (one per base dimension)."
                , nameof(exponents)
                );
        _exponents = (int[])exponents.Clone();
    }

    /// <summary>
    /// Returns the symbolic representation of the specified base dimension using the SI notation.
    /// </summary>
    /// <param name="baseDimension">The base dimension whose symbol is to be retrieved.</param>
    /// <returns>A string representing the symbol for the specified base dimension.</returns>
    public static string GetSymbol(BaseDimension baseDimension)
    {
        return BaseNames[(int)baseDimension];
    }

    /// <summary>
    /// Retrieves the exponent of the specified base dimension within the dimensionality vector.
    /// </summary>
    /// <param name="baseDimension">The base dimension whose exponent is to be retrieved. For example, Length or Time.</param>
    /// <returns>The integer value representing the exponent of the specified base dimension.</returns>
    public int GetExponent(BaseDimension baseDimension)
    {
        return _exponents[(int)baseDimension];
    }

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
    public int Get(int index) => _exponents[index];

    /// <summary>
    /// Gets a <see cref="Dimension"/> instance that represents a dimensionless quantity.
    /// This is the default state where all base dimension exponents are set to zero,
    /// indicating the absence of any physical dimensionality (e.g., a pure number or scalar).
    /// </summary>
    public static Dimension Zero => new Dimension(new int[BaseNames.Length]);

    #region Predefined base dimensions 

    /// <summary>
    /// Gets a <see cref="Dimension"/> instance that represents the base physical dimension of length
    /// based on the SI convention. This dimension has an exponent of 1 for the length component
    /// and exponents of 0 for all other base dimensions, signifying a physical quantity related to spatial extent.
    /// </summary>
    public static Dimension Length => FromIndex(0, 1);

    /// <summary>
    /// Gets a <see cref="Dimension"/> instance that represents the dimensionality of mass.
    /// This corresponds to the SI base dimension for mass and is expressed as a single unit
    /// exponent in the mass component of the dimension vector.
    /// </summary>
    public static Dimension Mass => FromIndex(1, 1);

    /// <summary>
    /// Gets a <see cref="Dimension"/> instance that represents the base dimension of time.
    /// This corresponds to the SI base dimension for quantities such as seconds,
    /// and is characterized by an exponent of 1 in the 'Time' position of the dimensional vector.
    /// </summary>
    public static Dimension Time => FromIndex(2, 1);

    /// <summary>
    /// Gets a <see cref="Dimension"/> instance that represents the SI base dimension of temperature.
    /// This dimension corresponds to the thermodynamic temperature scale, with the base unit being the Kelvin (K).
    /// It is used to define quantities that involve thermal energy or temperature measurement.
    /// </summary>
    public static Dimension Temperature => FromIndex(3, 1);

    /// <summary>
    /// Gets a <see cref="Dimension"/> instance that represents the dimension of electric current
    /// in the International System of Units (SI). The dimensionality corresponds to the base
    /// quantity of electric current, with all other base dimensions set to zero.
    /// </summary>
    public static Dimension ElectricCurrent => FromIndex(4, 1);

    /// <summary>
    /// Gets a <see cref="Dimension"/> instance that represents the base dimension of Amount of Substance
    /// in the International System of Units (SI). This dimension corresponds to the quantity of entities,
    /// such as atoms, molecules, or ions, in a system and is measured in moles (mol).
    /// </summary>
    public static Dimension AmountOfSubstance => FromIndex(5, 1);

    /// <summary>
    /// Gets a <see cref="Dimension"/> instance that represents the dimensionality of luminous intensity.
    /// This dimension corresponds to one of the seven base quantities in the International System of Units (SI),
    /// used to quantify the perceived power of light as measured in a particular direction (e.g., candela).
    /// </summary>
    public static Dimension LuminousIntensity => FromIndex(6, 1);

    #endregion Predefined base dimensions 
        

    private static Dimension FromIndex(int idx, int power)
    {
        var arr = new int[BaseNames.Length];
        arr[idx] = power;
        return new Dimension(arr);
    }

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
    public Dimension Multiply(Dimension other)
    {
        var outArr = new int[_exponents.Length];
        for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] + other._exponents[i];
        return new Dimension(outArr);
    }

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
    public Dimension Divide(Dimension other)
    {
        var outArr = new int[_exponents.Length];
        for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] - other._exponents[i];
        return new Dimension(outArr);
    }

    /// <summary>
    /// Raises each of the base dimension exponents to the specified power, effectively exponentiating the entire
    /// dimensional quantity.
    /// </summary>
    /// <param name="power">The integer power to which each base dimension exponent is raised.</param>
    /// <returns>A new <see cref="Dimension"/> instance representing the result of the exponentiation.</returns>
    public Dimension Pow(int power)
    {
        var outArr = new int[_exponents.Length];
        for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] * power;
        return new Dimension(outArr);
    }

    /// <summary>
    /// Gets a value indicating whether the current <see cref="Dimension"/> instance represents
    /// a dimensionless quantity.
    /// A dimensionless quantity is defined as having all base dimension exponents set to zero,
    /// signifying the absence of any physical dimensionality (e.g., a pure scalar or number).
    /// </summary>
    public bool IsDimensionless => _exponents.All(e => e == 0);

    /// <summary>
    /// Converts the dimensional representation of a physical quantity into its string form.
    /// The output is a dot-separated list of base dimensions with their respective exponents (if other than 1),
    /// or "1" if the dimension is dimensionless.
    /// </summary>
    /// <returns>
    /// A string that represents the dimensionality of the physical quantity using base dimension symbols
    /// and their exponents.
    /// </returns>
    public override string ToString()
    {
        var parts = new List<string>();
        for (int i = 0; i < _exponents.Length; i++)
        {
            int e = _exponents[i];
            if (e == 0) continue;
            parts.Add(e == 1 ? BaseNames[i] : $"{BaseNames[i]}^{e}");
        }
        return parts.Count == 0 ? "1" : string.Join("·", parts);
    }

    /// <summary>
    /// Determines whether the current <see cref="Dimension"/> is equal to another <see cref="Dimension"/> instance.
    /// Two <see cref="Dimension"/> objects are considered equal if their exponent arrays are element-wise identical.
    /// </summary>
    /// <param name="other">The <see cref="Dimension"/> instance to compare with the current instance.</param>
    /// <returns>
    /// <c>true</c> if the provided <see cref="Dimension"/> is equal to the current instance; otherwise, <c>false</c>.
    /// </returns>
    public bool Equals(Dimension? other)
    {
        if (other == null) return false;
        for (int i = 0; i < _exponents.Length; i++) if (_exponents[i] != other._exponents[i]) return false;
        return true;
    }

    /// <summary>
    /// Determines whether the current dimension is equal to the specified dimension by comparing base-dimension exponents.
    /// </summary>
    /// <param name="other">The dimension to compare with the current dimension.</param>
    /// <return>True if the specified dimension is a Dimension instance with matching exponents; otherwise, false.</return>
    bool IEquatable<IDimension>.Equals(IDimension other) => Equals(other as Dimension);

    /// <summary>
    /// Determines whether the current <see cref="Dimension"/> instance is equal to another object.
    /// The comparison returns true if the other object is a <see cref="Dimension"/> and its exponent array
    /// matches the current instance's exponent array element-wise.
    /// </summary>
    /// <param name="obj">The object to compare with the current instance.</param>
    /// <returns>
    /// <c>true</c> if the provided object is a <see cref="Dimension"/> with the same exponents
    /// as this instance; otherwise, <c>false</c>.
    /// </returns>
    public override bool Equals(object? obj) => Equals(obj as Dimension);

    /// <summary>
    /// Computes a hash code for the current Dimension instance based on its integer-exponent vector of base dimensions.
    /// This method ensures that instances of Dimension with identical values produce the same hash code,
    /// which is essential for proper functioning in hash-based collections like dictionaries and hash sets.
    /// </summary>
    /// <returns>
    /// An integer representing the calculated hash code for the Dimension instance.
    /// </returns>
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