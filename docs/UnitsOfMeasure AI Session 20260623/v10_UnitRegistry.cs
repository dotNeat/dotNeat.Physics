using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Unit registry with thread-safe alias operations and events that include the full alias list.
    /// </summary>
    public sealed class UnitRegistry
    {
        private readonly Dictionary<string, IUnit> _bySymbol = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IUnit> _byName = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);

        // cache for composed units
        private readonly Dictionary<(IUnit left, IUnit right, char op), IUnit> _composedCache
            = new Dictionary<(IUnit, IUnit, char), IUnit>();

        // canonical symbol by unit
        private readonly Dictionary<IUnit, string> _canonicalSymbolByUnit = new Dictionary<IUnit, string>();

        private readonly object _lock = new object();

        public static UnitRegistry Default { get; } = new UnitRegistry();

        // Events
        public event EventHandler<AliasChangedEventArgs> AliasAdded;
        public event EventHandler<AliasChangedEventArgs> AliasRemoved;

        public sealed class AliasChangedEventArgs : EventArgs
        {
            public IUnit Unit { get; }
            public string Alias { get; }
            /// <summary> Current alias list snapshot for the affected unit (after the change). </summary>
            public IReadOnlyList<string> Aliases { get; }

            public AliasChangedEventArgs(IUnit unit, string alias, IReadOnlyList<string> aliases)
            {
                Unit = unit;
                Alias = alias;
                Aliases = aliases;
            }
        }

        public void Register(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));

            var addedEvents = new List<AliasChangedEventArgs>();

            lock (_lock)
            {
                // Name registration (avoid conflicts)
                if (_byName.TryGetValue(unit.Name, out var existingByName) && !ReferenceEquals(existingByName, unit))
                    throw new InvalidOperationException($"A different unit is already registered with name '{unit.Name}'.");

                if (!_byName.ContainsKey(unit.Name))
                    _byName[unit.Name] = unit;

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
                        // capture event args using the unit's current snapshot (safe: Symbols is a snapshot)
                        addedEvents.Add(new AliasChangedEventArgs(unit, s, unit.Symbols));
                    }
                }

                // Ensure canonical symbol for this unit
                if (!_canonicalSymbolByUnit.ContainsKey(unit))
                    _canonicalSymbolByUnit[unit] = unit.Symbol;

                // Affine delta registration
                if (unit is Unit u && u.IsAffine)
                {
                    var delta = u.AsDeltaUnit();

                    if (!_byName.ContainsKey(delta.Name))
                        _byName[delta.Name] = delta;

                    foreach (var ds in delta.Symbols)
                    {
                        if (_bySymbol.TryGetValue(ds, out var existingDelta))
                        {
                            if (!ReferenceEquals(existingDelta, delta))
                                throw new InvalidOperationException($"Delta symbol/alias '{ds}' conflicts with an existing unit.");
                        }
                        else
                        {
                            _bySymbol[ds] = delta;
                            addedEvents.Add(new AliasChangedEventArgs(delta, ds, delta.Symbols));
                        }
                    }

                    if (!_canonicalSymbolByUnit.ContainsKey(delta))
                        _canonicalSymbolByUnit[delta] = delta.Symbol;
                }
            }

            // Raise events outside the lock
            foreach (var ev in addedEvents) AliasAdded?.Invoke(this, ev);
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
        /// Raises AliasAdded event that includes the full alias list after addition.
        /// </summary>
        public void AddAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));

            bool actuallyAdded = false;
            IReadOnlyList<string> aliasesAfter = null;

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
                        aliasesAfter = u.Symbols;
                    }
                    else
                    {
                        // fallback: build alias list from registry
                        aliasesAfter = ListAliases(unit);
                    }
                }
            }

            if (actuallyAdded)
                AliasAdded?.Invoke(this, new AliasChangedEventArgs(unit, alias, aliasesAfter));
        }

        /// <summary>
        /// Remove an alias binding from the registry and from the Unit instance.
        /// Raises AliasRemoved and includes the full alias list after removal.
        /// </summary>
        public bool RemoveAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));

            bool actuallyRemoved = false;
            IReadOnlyList<string> aliasesAfter = null;

            lock (_lock)
            {
                if (!_bySymbol.TryGetValue(alias, out var mapped)) return false;
                if (!ReferenceEquals(mapped, unit)) return false;

                if (unit is Unit u)
                {
                    if (u.Symbols.Count == 1 && u.Symbols.Contains(alias))
                        throw new InvalidOperationException("Cannot remove the last alias from a Unit; a unit must have at least one symbol.");
                }

                _bySymbol.Remove(alias);
                actuallyRemoved = true;

                if (unit is Unit uu)
                {
                    uu.InternalRemoveAlias(alias);
                    aliasesAfter = uu.Symbols;
                }
                else
                {
                    aliasesAfter = ListAliases(unit);
                }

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
                AliasRemoved?.Invoke(this, new AliasChangedEventArgs(unit, alias, aliasesAfter));
                return true;
            }

            return false;
        }

        public bool TryListAliases(string symbol, out IReadOnlyList<string> aliases)
        {
            aliases = null;
            if (string.IsNullOrWhiteSpace(symbol)) return false;
            lock (_lock)
            {
                if (!_bySymbol.TryGetValue(symbol, out var unit)) return false;
                var list = _bySymbol.Where(kvp => ReferenceEquals(kvp.Value, unit)).Select(kvp => kvp.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                aliases = list.AsReadOnly();
                return true;
            }
        }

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

        public IUnit EnsureDeltaRegistered(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (!(unit is Unit u)) return unit;
            if (!u.IsAffine) return unit;

            lock (_lock)
            {
                foreach (var s in u.Symbols)
                {
                    var candidate = $"Δ{s}";
                    if (_bySymbol.TryGetValue(candidate, out var found) && found.Dimension.Equals(u.Dimension))
                        return found;
                }
            }

            var delta = u.AsDeltaUnit();
            Register(delta);
            return delta;
        }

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

            delta = EnsureDeltaRegistered(unit);
            return delta != null;
        }

        public string GetCanonicalSymbol(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            lock (_lock)
            {
                if (_canonicalSymbolByUnit.TryGetValue(unit, out var s)) return s;
                return unit.Symbol;
            }
        }

        public void SetCanonicalSymbol(IUnit unit, string canonicalSymbol)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(canonicalSymbol)) throw new ArgumentNullException(nameof(canonicalSymbol));
            lock (_lock)
            {
                if (!_byName.ContainsKey(unit.Name)) throw new InvalidOperationException("Unit must be registered.");
                if (!_bySymbol.TryGetValue(canonicalSymbol, out var mapped) || !ReferenceEquals(mapped, unit))
                    throw new InvalidOperationException("Canonical symbol must be an existing alias mapped to the same unit.");

                if (unit is Unit u)
                    u.InternalSetPrimarySymbol(canonicalSymbol);

                _canonicalSymbolByUnit[unit] = canonicalSymbol;
            }
        }
    }
}