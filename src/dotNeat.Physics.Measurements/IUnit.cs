namespace dotNeat.Physics.Measurements;

/// <summary>
/// Abstraction for a unit. Implementations must provide conversion to/from the canonical base for the unit's Dimension.
/// Symbol remains the primary symbol (first of Symbols).
/// Symbols are exposed as IReadOnlyList to prevent external mutation; alias changes must go through UnitRegistry.
/// </summary>
public interface IUnit
{
    /// <summary>
    /// Represents the descriptive name of the unit.
    /// The name is unique and serves as the primary identifier for the unit within the unit registry.
    /// </summary>
    string Name { get; }
    
    /// <summary>
    /// Primary symbol (first alias in Symbols).
    /// </summary>
    string Symbol { get; }

    /// <summary>
    /// All registered symbols/aliases for this unit (the primary symbol is Symbols[0]).
    /// Exposed read-only; use UnitRegistry to add/remove aliases.
    /// </summary>
    IReadOnlyList<string> Symbols { get; }

    /// <summary>
    /// Represents the physical dimension associated with a unit of measurement.
    /// A Dimension is defined by a set of exponents corresponding to base physical quantities,
    /// such as Length, Mass, Time, Temperature, Electric Current, Amount of Substance,
    /// and Luminous Intensity. Dimensions determine the compatibility of units for operations
    /// and conversions.
    /// </summary>
    Dimension Dimension { get; }

    /// <summary>
    /// Convert a value expressed in this unit into the base-unit numeric value for this dimension.
    /// </summary>
    double ToBase(double value);

    /// <summary>
    /// Convert a value expressed in the base unit for this dimension into this unit.
    /// </summary>
    double FromBase(double baseValue);
}