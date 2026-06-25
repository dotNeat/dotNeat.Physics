using System.Collections.Generic;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Abstraction for a unit. Implementations must provide conversion to/from the canonical base for the unit's Dimension.
    /// Symbol remains the primary symbol (first of Symbols).
    /// Symbols is mutable (IList) so aliases can be added/removed and kept in sync with a registry.
    /// </summary>
    public interface IUnit
    {
        string Name { get; }
        /// <summary>
        /// Primary symbol (first alias in Symbols).
        /// </summary>
        string Symbol { get; }

        /// <summary>
        /// All registered symbols/aliases for this unit (primary symbol is Symbols[0]).
        /// Mutable IList so callers (registry, tooling) may add/remove aliases via Unit methods.
        /// </summary>
        IList<string> Symbols { get; }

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
}