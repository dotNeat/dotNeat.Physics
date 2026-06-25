using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Also caches composed units created by composition helpers.
    /// When an affine (offset) linear unit is registered, a delta variant (zero-offset) is created and registered automatically for all aliases.
    /// Aliases can be registered explicitly via AddAlias and removed via RemoveAlias.
    /// Registry tracks a canonical symbol per unit used for normalized composed-unit symbols.
    /// When alias changes are made via the registry, the Unit instance is updated as well.
    /// </summary>
    public sealed class UnitRegistry
    {
        private readonly Dictionary<string, IUnit> _bySymbol = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IUnit> _byName = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);

        // Cache for composed units: keys are (left, right, op)
        private readonly Dictionary<(IUnit left, IUnit right, char op), IUnit> _composedCache
            = new Dictionary<(IUnit, IUnit, char), IUnit>();

        // canonical symbol chosen by registration (unit -> canonicalSymbol)
        private readonly Dictionary<IUnit, string> _canonicalSymbolByUnit = new Dictionary<IUnit, string>();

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

            // Ensure canonical symbol for this unit
            if (!_canonicalSymbolByUnit.ContainsKey(unit))
            {
                // pick first symbol provided as canonical by default
                _canonicalSymbolByUnit[unit] = unit.Symbol;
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

                // set canonical for delta if not present
                if (!_canonicalSymbolByUnit.ContainsKey(delta))
                    _canonicalSymbolByUnit[delta] = delta.Symbol;
            }
        }

        public bool TryGetBySymbol(string symbol, out IUnit unit) => _bySymbol.TryGetValue(symbol ?? string.Empty, out unit);
        public bool TryGetByName(string name, out IUnit unit) => _byName.TryGetValue(name ?? string.Empty, out unit);

        public IEnumerable<IUnit> AllUnits() => _bySymbol.Values.Distinct();

        /// <summary>
        /// Add an alias for an already-registered unit. Throws if alias already exists and maps to another unit.
        /// This also updates the Unit.Symbols list on the Unit instance.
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

            // Add to registry
            _bySymbol[alias] = unit;

            // Update unit instance if possible
            if (unit is Unit u)
            {
                if (!u.Symbols.Contains(alias))
                    u.AddAlias(alias);
            }
        }

        /// <summary>
        /// Remove an alias binding from the registry and from the Unit instance.
        /// If alias was the canonical symbol for the unit, a new canonical is chosen from remaining aliases if any; otherwise canonical mapping is removed.
        /// Returns true on success.
        /// </summary>
        public bool RemoveAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
            if (!_bySymbol.TryGetValue(alias, out var mapped)) return false;
            if (!ReferenceEquals(mapped, unit)) return false;

            // If removing would leave the unit with no aliases, prevent it
            if (unit is Unit u)
            {
                if (u.Symbols.Count == 1 && u.Symbols.Contains(alias))
                    throw new InvalidOperationException("Cannot remove the last alias from a Unit; a unit must have at least one symbol.");
            }

            _bySymbol.Remove(alias);

            // Update unit instance if possible
            if (unit is Unit uu)
            {
                if (uu.Symbols.Contains(alias))
                    uu.RemoveAlias(alias);
            }

            // If alias was canonical for this unit, pick another alias currently mapped to this unit
            if (_canonicalSymbolByUnit.TryGetValue(unit, out var canonical) && string.Equals(canonical, alias, StringComparison.Ordinal))
            {
                var replacement = _bySymbol.FirstOrDefault(kvp => ReferenceEquals(kvp.Value, unit)).Key;
                if (replacement != null)
                    _canonicalSymbolByUnit[unit] = replacement;
                else
                    _canonicalSymbolByUnit.Remove(unit);
            }

            return true;
        }

        /// <summary>
        /// Try to list all aliases currently registered for the same unit as the provided symbol.
        /// Returns true and sets aliases when the symbol is known; otherwise returns false.
        /// </summary>
        public bool TryListAliases(string symbol, out IReadOnlyList<string> aliases)
        {
            aliases = null;
            if (string.IsNullOrWhiteSpace(symbol)) return false;
            if (!_bySymbol.TryGetValue(symbol, out var unit)) return false;

            // collect current symbols mapped to this unit
            var list = _bySymbol.Where(kvp => ReferenceEquals(kvp.Value, unit)).Select(kvp => kvp.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            aliases = list.AsReadOnly();
            return true;
        }

        /// <summary>
        /// Return all aliases currently registered for the given unit (if registered), or null if unit not registered.
        /// </summary>
        public IReadOnlyList<string> ListAliases(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (!_byName.ContainsKey(unit.Name)) return null;
            var list = _bySymbol.Where(kvp => ReferenceEquals(kvp.Value, unit)).Select(kvp => kvp.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            return list.AsReadOnly();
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

        /// <summary>
        /// Get canonical symbol for a unit (if one exists); otherwise return unit.Symbol.
        /// </summary>
        public string GetCanonicalSymbol(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (_canonicalSymbolByUnit.TryGetValue(unit, out var s)) return s;
            return unit.Symbol;
        }

        /// <summary>
        /// Set or change the canonical symbol for a registered unit. The symbol must already be registered as an alias for the same unit.
        /// This will reorder the Unit.Symbols on the Unit instance so the canonical becomes the primary.
        /// </summary>
        public void SetCanonicalSymbol(IUnit unit, string canonicalSymbol)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(canonicalSymbol)) throw new ArgumentNullException(nameof(canonicalSymbol));
            if (!_byName.ContainsKey(unit.Name)) throw new InvalidOperationException("Unit must be registered.");
            if (!_bySymbol.TryGetValue(canonicalSymbol, out var mapped) || !ReferenceEquals(mapped, unit))
                throw new InvalidOperationException("Canonical symbol must be an existing alias mapped to the same unit.");

            // Update the unit instance primary symbol if possible
            if (unit is Unit u)
            {
                u.SetPrimarySymbol(canonicalSymbol);
            }

            _canonicalSymbolByUnit[unit] = canonicalSymbol;
        }
    }
}