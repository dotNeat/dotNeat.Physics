using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Also caches composed units created by composition helpers.
    /// Provides AliasAdded/AliasRemoved events and thread-safe alias operations which synchronize back to Unit instances.
    /// Externally, alias mutation must be done via the registry APIs; Unit.Symbols is read-only for consumers.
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

        // lock for thread-safety
        private readonly object _lock = new object();

        // A default shared registry for convenience (used by Quantity arithmetic to auto-register composed units).
        public static UnitRegistry Default { get; } = new UnitRegistry();

        // Events
        public event EventHandler<AliasChangedEventArgs> AliasAdded;
        public event EventHandler<AliasChangedEventArgs> AliasRemoved;

        /// <summary>
        /// Raised when an alias is added; contains the unit and alias string.
        /// </summary>
        public sealed class AliasChangedEventArgs : EventArgs
        {
            public IUnit Unit { get; }
            public string Alias { get; }
            public AliasChangedEventArgs(IUnit unit, string alias)
            {
                Unit = unit;
                Alias = alias;
            }
        }

        public void Register(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));

            var addedAliases = new List<string>();
            var addedDeltaAliases = new List<string>();
            var addedNames = new List<string>();

            lock (_lock)
            {
                // Name registration (avoid conflicts)
                if (_byName.TryGetValue(unit.Name, out var existingByName) && !ReferenceEquals(existingByName, unit))
                    throw new InvalidOperationException($"A different unit is already registered with name '{unit.Name}'.");

                if (!_byName.ContainsKey(unit.Name))
                {
                    _byName[unit.Name] = unit;
                    addedNames.Add(unit.Name);
                }

                // Register all aliases/symbols; avoid conflicts with other units.
                foreach (var s in unit.Symbols.ToList())
                {
                    if (_bySymbol.TryGetValue(s, out var existing))
                    {
                        if (!ReferenceEquals(existing, unit))
                            throw new InvalidOperationException($"Symbol/alias '{s}' is already registered for a different unit.");
                        // else already mapped to same unit -> no-op
                    }
                    else
                    {
                        _bySymbol[s] = unit;
                        addedAliases.Add(s);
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
                    {
                        _byName[delta.Name] = delta;
                        addedNames.Add(delta.Name);
                    }
                    // Register delta symbols (aliases)
                    foreach (var ds in delta.Symbols)
                    {
                        if (_bySymbol.TryGetValue(ds, out var existingDelta))
                        {
                            // if conflict and it's a different unit, throw
                            if (!ReferenceEquals(existingDelta, delta))
                                throw new InvalidOperationException($"Delta symbol/alias '{ds}' conflicts with an existing unit.");
                            // else already mapped to same delta unit -> no-op
                        }
                        else
                        {
                            _bySymbol[ds] = delta;
                            addedDeltaAliases.Add(ds);
                        }
                    }

                    // set canonical for delta if not present
                    if (!_canonicalSymbolByUnit.ContainsKey(delta))
                        _canonicalSymbolByUnit[delta] = delta.Symbol;
                }
            }

            // Fire events outside lock
            foreach (var a in addedAliases) AliasAdded?.Invoke(this, new AliasChangedEventArgs(unit, a));
            foreach (var a in addedDeltaAliases) AliasAdded?.Invoke(this, new AliasChangedEventArgs(unit, a));
        }

        public bool TryGetBySymbol(string symbol, out IUnit unit)
        {
            if (symbol == null) { unit = null; return false; }
            lock (_lock) return _bySymbol.TryGetValue(symbol, out unit);
        }
        public bool TryGetByName(string name, out IUnit unit)
        {
            if (name == null) { unit = null; return false; }
            lock (_lock) return _byName.TryGetValue(name, out unit);
        }

        public IEnumerable<IUnit> AllUnits()
        {
            lock (_lock) return _bySymbol.Values.Distinct().ToList();
        }

        /// <summary>
        /// Add an alias for an already-registered unit. Throws if alias already exists and maps to another unit.
        /// This also updates the Unit.Symbols list on the Unit instance via internal helper.
        /// Thread-safe; raises AliasAdded event.
        /// </summary>
        public void AddAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));

            bool actuallyAdded = false;
            lock (_lock)
            {
                if (!_byName.ContainsKey(unit.Name))
                    throw new InvalidOperationException("Unit must be registered before adding aliases.");

                if (_bySymbol.TryGetValue(alias, out var existing))
                {
                    if (!ReferenceEquals(existing, unit))
                        throw new InvalidOperationException($"Alias '{alias}' is already registered for a different unit.");
                    // else alias already present for same unit -> no-op
                }
                else
                {
                    _bySymbol[alias] = unit;
                    actuallyAdded = true;
                    // Update unit instance via internal helper if possible
                    if (unit is Unit u)
                    {
                        u.InternalAddAlias(alias);
                    }
                }
            }

            if (actuallyAdded)
            {
                AliasAdded?.Invoke(this, new AliasChangedEventArgs(unit, alias));
            }
        }

        /// <summary>
        /// Remove an alias binding from the registry and from the Unit instance (internal helper).
        /// If alias was the canonical symbol for the unit, a new canonical is chosen from remaining aliases if any; otherwise canonical mapping is removed.
        /// Returns true on success. Raises AliasRemoved event if removed.
        /// Thread-safe.
        /// </summary>
        public bool RemoveAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));

            bool actuallyRemoved = false;
            lock (_lock)
            {
                if (!_bySymbol.TryGetValue(alias, out var mapped)) return false;
                if (!ReferenceEquals(mapped, unit)) return false;

                // If removing would leave the unit with no aliases, prevent it
                if (unit is Unit u)
                {
                    if (u.Symbols.Count == 1 && u.Symbols.Contains(alias))
                        throw new InvalidOperationException("Cannot remove the last alias from a Unit; a unit must have at least one symbol.");
                }

                _bySymbol.Remove(alias);
                actuallyRemoved = true;

                // Update unit instance via internal helper if possible
                if (unit is Unit uu)
                {
                    uu.InternalRemoveAlias(alias);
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
            }

            if (actuallyRemoved)
            {
                AliasRemoved?.Invoke(this, new AliasChangedEventArgs(unit, alias));
                return true;
            }

            return false;
        }

        /// <summary>
        /// Try to list all aliases currently registered for the same unit as the provided symbol.
        /// Returns true and sets aliases when the symbol is known; otherwise returns false.
        /// Thread-safe.
        /// </summary>
        public bool TryListAliases(string symbol, out IReadOnlyList<string> aliases)
        {
            aliases = null;
            if (string.IsNullOrWhiteSpace(symbol)) return false;
            lock (_lock)
            {
                if (!_bySymbol.TryGetValue(symbol, out var unit)) return false;

                // collect current symbols mapped to this unit
                var list = _bySymbol.Where(kvp => ReferenceEquals(kvp.Value, unit)).Select(kvp => kvp.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                aliases = list.AsReadOnly();
                return true;
            }
        }

        /// <summary>
        /// Return all aliases currently registered for the given unit (if registered), or null if unit not registered.
        /// Thread-safe.
        /// </summary>
        public IReadOnlyList<string> ListAliases(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            lock (_lock)
            {
                if (!_byName.ContainsKey(unit.Name)) return null;
                var list = _bySymbol.Where(kvp => ReferenceEquals(kvp.Value, unit)).Select(kvp => kvp.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                return list.AsReadOnly();
            }
        }

        /// <summary>
        /// Compose a * b into a derived unit, register it (if not already), and return the unit.
        /// Thread-safe via Register and the internal lock.
        /// </summary>
        public IUnit ComposeAndRegisterMultiply(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            var key = (a, b, '*');
            lock (_lock)
            {
                if (_composedCache.TryGetValue(key, out var cached)) return cached;
            }

            var composed = Unit.ComposeMultiplyInternal(a, b, name, symbol);
            Register(composed);

            lock (_lock)
            {
                _composedCache[key] = composed;
            }

            return composed;
        }

        /// <summary>
        /// Compose a / b into a derived unit, register it (if not already), and return the unit.
        /// Thread-safe via Register and the internal lock.
        /// </summary>
        public IUnit ComposeAndRegisterDivide(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            var key = (a, b, '/');
            lock (_lock)
            {
                if (_composedCache.TryGetValue(key, out var cached)) return cached;
            }

            var composed = Unit.ComposeDivideInternal(a, b, name, symbol);
            Register(composed);

            lock (_lock)
            {
                _composedCache[key] = composed;
            }

            return composed;
        }

        /// <summary>
        /// Ensure the delta (zero-offset) variant of the given unit is registered and return it.
        /// If the unit is not affine, returns the unit itself.
        /// Thread-safe.
        /// </summary>
        public IUnit EnsureDeltaRegistered(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (!(unit is Unit u)) return unit;
            if (!u.IsAffine) return unit;

            lock (_lock)
            {
                // Look for an existing delta alias for any of the unit's symbols.
                foreach (var s in u.Symbols)
                {
                    var candidate = $"Δ{s}";
                    if (_bySymbol.TryGetValue(candidate, out var found) && found.Dimension.Equals(u.Dimension))
                        return found;
                }
            }

            // Not present yet; create & register
            var delta = u.AsDeltaUnit();
            Register(delta);
            return delta;
        }

        /// <summary>
        /// Try to get the delta variant for a unit. If the unit is not affine, returns the unit itself.
        /// Returns true if a (possibly created) delta unit is available.
        /// Thread-safe.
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

            lock (_lock)
            {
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
            }

            // Not present; create & register
            delta = EnsureDeltaRegistered(unit);
            return delta != null;
        }

        /// <summary>
        /// Get canonical symbol for a unit (if one exists); otherwise return unit.Symbol.
        /// Thread-safe.
        /// </summary>
        public string GetCanonicalSymbol(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            lock (_lock)
            {
                if (_canonicalSymbolByUnit.TryGetValue(unit, out var s)) return s;
                return unit.Symbol;
            }
        }

        /// <summary>
        /// Set or change the canonical symbol for a registered unit. The symbol must already be registered as an alias for the same unit.
        /// This will reorder the Unit.Symbols on the Unit instance so the canonical becomes the primary.
        /// Thread-safe.
        /// </summary>
        public void SetCanonicalSymbol(IUnit unit, string canonicalSymbol)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(canonicalSymbol)) throw new ArgumentNullException(nameof(canonicalSymbol));
            lock (_lock)
            {
                if (!_byName.ContainsKey(unit.Name)) throw new InvalidOperationException("Unit must be registered.");
                if (!_bySymbol.TryGetValue(canonicalSymbol, out var mapped) || !ReferenceEquals(mapped, unit))
                    throw new InvalidOperationException("Canonical symbol must be an existing alias mapped to the same unit.");

                // Update the unit instance primary symbol via internal helper if possible
                if (unit is Unit u)
                {
                    u.InternalSetPrimarySymbol(canonicalSymbol);
                }

                _canonicalSymbolByUnit[unit] = canonicalSymbol;
            }
        }
    }
}