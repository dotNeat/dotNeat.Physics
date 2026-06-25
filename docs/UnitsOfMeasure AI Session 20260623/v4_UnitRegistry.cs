using System;
using System.Collections.Generic;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Also caches composed units created by composition helpers.
    /// When an affine (offset) linear unit is registered, a delta variant (zero-offset) is created and registered automatically.
    /// </summary>
    public sealed class UnitRegistry
    {
        private readonly Dictionary<string, IUnit> _bySymbol = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IUnit> _byName = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);

        // Cache for composed units: keys are (left, right, op)
        private readonly Dictionary<(IUnit left, IUnit right, char op), IUnit> _composedCache
            = new Dictionary<(IUnit, IUnit, char), IUnit>();

        // A default shared registry for convenience (used by Quantity arithmetic to auto-register composed units).
        public static UnitRegistry Default { get; } = new UnitRegistry();

        public void Register(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));

            // Register primary unit (overwrite any previous mapping for same symbol/name).
            _bySymbol[unit.Symbol] = unit;
            _byName[unit.Name] = unit;

            // If the unit is an affine linear unit, automatically create and register its delta variant (zero-offset).
            if (unit is Unit u && u.IsAffine)
            {
                var delta = u.AsDeltaUnit();

                // Avoid overwriting existing registrations for the delta symbol/name.
                if (!_bySymbol.ContainsKey(delta.Symbol) && !_byName.ContainsKey(delta.Name))
                {
                    _bySymbol[delta.Symbol] = delta;
                    _byName[delta.Name] = delta;
                }
            }
        }

        public bool TryGetBySymbol(string symbol, out IUnit unit) => _bySymbol.TryGetValue(symbol ?? string.Empty, out unit);
        public bool TryGetByName(string name, out IUnit unit) => _byName.TryGetValue(name ?? string.Empty, out unit);

        public IEnumerable<IUnit> AllUnits() => _bySymbol.Values;

        /// <summary>
        /// Compose a * b into a derived unit, register it (if not already), and return the unit.
        /// </summary>
        public IUnit ComposeAndRegisterMultiply(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            var key = (a, b, '*');
            if (_composedCache.TryGetValue(key, out var cached)) return cached;

            var composed = Unit.ComposeMultiplyInternal(a, b, name, symbol);
            Register(composed);
            _composedCache[key] = composed;
            return composed;
        }

        /// <summary>
        /// Compose a / b into a derived unit, register it (if not already), and return the unit.
        /// </summary>
        public IUnit ComposeAndRegisterDivide(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            var key = (a, b, '/');
            if (_composedCache.TryGetValue(key, out var cached)) return cached;

            var composed = Unit.ComposeDivideInternal(a, b, name, symbol);
            Register(composed);
            _composedCache[key] = composed;
            return composed;
        }

        /// <summary>
        /// Ensure the delta (zero-offset) variant of the given unit is registered and return it.
        /// If the unit is not affine, returns the unit itself.
        /// </summary>
        public IUnit EnsureDeltaRegistered(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));

            if (!(unit is Unit u)) return unit;
            if (!u.IsAffine) return unit;

            var delta = u.AsDeltaUnit();

            // If a unit with the delta symbol already exists and matches dimension, return that one.
            if (_bySymbol.TryGetValue(delta.Symbol, out var existingBySymbol) && existingBySymbol.Dimension.Equals(delta.Dimension))
                return existingBySymbol;

            if (_byName.TryGetValue(delta.Name, out var existingByName) && existingByName.Dimension.Equals(delta.Dimension))
                return existingByName;

            // Otherwise register the delta variant.
            _bySymbol[delta.Symbol] = delta;
            _byName[delta.Name] = delta;
            return delta;
        }

        /// <summary>
        /// Try to get the delta variant for a unit. If the unit is not affine, returns the unit itself.
        /// Returns true if a (possibly created) delta unit is available.
        /// </summary>
        public bool TryGetDelta(IUnit unit, out IUnit delta)
        {
            delta = null;
            if (unit == null) return false;
            if (!(unit is Unit u))
            {
                delta = unit;
                return true;
            }
            if (!u.IsAffine)
            {
                delta = unit;
                return true;
            }

            // Look up by symbol first (Δ prefix), then name.
            var candidateSymbol = $"Δ{u.Symbol}";
            if (_bySymbol.TryGetValue(candidateSymbol, out var found))
            {
                delta = found;
                return true;
            }

            var candidateName = $"Δ{u.Name}";
            if (_byName.TryGetValue(candidateName, out found))
            {
                delta = found;
                return true;
            }

            // Not present yet; create & register
            delta = EnsureDeltaRegistered(unit);
            return delta != null;
        }
    }
}