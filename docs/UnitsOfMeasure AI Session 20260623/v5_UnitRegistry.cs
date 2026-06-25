using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Also caches composed units created by composition helpers.
    /// When an affine (offset) linear unit is registered, a delta variant (zero-offset) is created and registered automatically for all aliases.
    /// Aliases can be registered explicitly via AddAlias.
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

            // Name registration (avoid conflicts)
            if (_byName.TryGetValue(unit.Name, out var existingByName) && !ReferenceEquals(existingByName, unit))
                throw new InvalidOperationException($"A different unit is already registered with name '{unit.Name}'.");

            _byName[unit.Name] = unit;

            // Register all aliases/symbols; avoid conflicts with other units.
            foreach (var s in unit.Symbols)
            {
                if (_bySymbol.TryGetValue(s, out var existing))
                {
                    if (!ReferenceEquals(existing, unit))
                        throw new InvalidOperationException($"Symbol/alias '{s}' is already registered for a different unit.");
                }
                else
                {
                    _bySymbol[s] = unit;
                }
            }

            // If the unit is an affine linear unit, automatically create and register its delta variant (zero-offset) for all aliases.
            if (unit is Unit u && u.IsAffine)
            {
                var delta = u.AsDeltaUnit();

                // Register delta name if not conflicting
                if (!_byName.ContainsKey(delta.Name))
                    _byName[delta.Name] = delta;
                // Register delta symbols (aliases)
                foreach (var ds in delta.Symbols)
                {
                    if (_bySymbol.TryGetValue(ds, out var existingDelta))
                    {
                        // if conflict and it's a different unit, throw
                        if (!ReferenceEquals(existingDelta, delta))
                            throw new InvalidOperationException($"Delta symbol/alias '{ds}' conflicts with an existing unit.");
                    }
                    else
                    {
                        _bySymbol[ds] = delta;
                    }
                }
            }
        }

        public bool TryGetBySymbol(string symbol, out IUnit unit) => _bySymbol.TryGetValue(symbol ?? string.Empty, out unit);
        public bool TryGetByName(string name, out IUnit unit) => _byName.TryGetValue(name ?? string.Empty, out unit);

        public IEnumerable<IUnit> AllUnits() => _bySymbol.Values.Distinct();

        /// <summary>
        /// Add an alias for an already-registered unit. Throws if alias already exists and maps to another unit.
        /// </summary>
        public void AddAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));

            if (!_byName.ContainsKey(unit.Name))
                throw new InvalidOperationException("Unit must be registered before adding aliases.");

            if (_bySymbol.TryGetValue(alias, out var existing))
            {
                if (!ReferenceEquals(existing, unit))
                    throw new InvalidOperationException($"Alias '{alias}' is already registered for a different unit.");
                // else alias already present for same unit -> no-op
                return;
            }

            _bySymbol[alias] = unit;
        }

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

            // Look for an existing delta alias for any of the unit's symbols.
            foreach (var s in u.Symbols)
            {
                var candidate = $"Δ{s}";
                if (_bySymbol.TryGetValue(candidate, out var found) && found.Dimension.Equals(u.Dimension))
                    return found;
            }

            // Not present yet; create & register
            var delta = u.AsDeltaUnit();
            Register(delta);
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

            // Look up by each alias prefixed with Δ
            foreach (var s in u.Symbols)
            {
                var candidate = $"Δ{s}";
                if (_bySymbol.TryGetValue(candidate, out var found))
                {
                    delta = found;
                    return true;
                }
            }

            // Not present; create & register
            delta = EnsureDeltaRegistered(unit);
            return delta != null;
        }
    }
}