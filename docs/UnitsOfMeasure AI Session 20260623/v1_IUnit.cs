namespace UnitsOfMeasure
{
    /// <summary>
    /// Abstraction for a unit. Implementations must provide conversion to/from the repository's canonical base unit for the DimensionType.
    /// </summary>
    public interface IUnit
    {
        string Name { get; }
        string Symbol { get; }
        DimensionType Dimension { get; }

        /// <summary>
        /// Convert a value expressed in this unit into the base unit value for this dimension.
        /// </summary>
        double ToBase(double value);

        /// <summary>
        /// Convert a value expressed in the base unit for this dimension into this unit.
        /// </summary>
        double FromBase(double baseValue);
    }
}