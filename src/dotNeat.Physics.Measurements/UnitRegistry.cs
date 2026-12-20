namespace dotNeat.Physics.Measurements;

/// <summary>
/// Represents a thread-safe registry for managing units and their associated aliases.
/// Provides methods to register units, define aliases, compose units, and perform unit lookups by key, name, or symbol.
/// </summary>
/// <typeparam name="TUnitKey">
/// The enumeration type serving as a unique identifier for units stored in the registry.
/// </typeparam>
public sealed class UnitRegistry
{
    //private readonly Dictionary<Enum, IUnit> _byKey = 
        //new Dictionary<Enum, IUnit>(Enum.GetValues<TUnitKey>().Length);
    private readonly Dictionary<string, IUnit> _byName = 
        new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, IUnit> _bySymbol = 
        new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);

    // canonical symbol by unit
    private readonly Dictionary<IUnit, string> _canonicalSymbolByUnit = 
        new Dictionary<IUnit, string>();    

    // cache for composed units
    private readonly Dictionary<(IUnit left, IUnit right, char op), IUnit> _composedCache
        = new Dictionary<(IUnit, IUnit, char), IUnit>();
    
    private readonly Lock _lock = new Lock();

    public static UnitRegistry Instance { get; } = new UnitRegistry();

    // Events
    /// <summary>
    /// Raised when a new alias is added to a unit in the registry.
    /// Includes details about the affected unit, the alias added, and the updated list of all aliases.
    /// </summary>
    public event EventHandler<AliasChangedEventArgs>? AliasAdded;

    /// <summary>
    /// Raised when an alias is removed from a unit in the registry.
    /// Includes details about the affected unit, the alias removed, and the updated list of all remaining aliases.
    /// </summary>
    public event EventHandler<AliasChangedEventArgs>? AliasRemoved;

    /// <summary>
    /// Provides data for events related to alias changes in a unit registry, including the unit affected,
    /// the specific alias that was added or removed,
    /// and the full list of aliases associated with the unit at the time of the event.
    /// </summary>
    public sealed class AliasChangedEventArgs 
        : EventArgs
    {
        public IUnit Unit { get; }
        public string Alias { get; }

        /// <summary>
        /// Gets the complete list of aliases associated with a unit at the time of the alias change event.
        /// Includes all the aliases currently registered for the affected unit.
        /// </summary>
        public IReadOnlyList<string> Aliases { get; }

        /// <summary>
        /// Represents the arguments for an event triggered when an alias for a unit changes in the UnitRegistry.
        /// Contains the unit affected, the alias that was added or removed, and the full list of aliases
        /// associated with the unit at the time of the event.
        /// </summary>
        public AliasChangedEventArgs(IUnit unit, string alias, IReadOnlyList<string>? aliases)
        {
            Unit = unit;
            Alias = alias;
            Aliases = aliases ?? Array.Empty<string>();
        }
    }

    /// <summary>
    /// Registers a unit in the unit registry. This operation ensures the unit's
    /// name and symbols are unique within the registry and associates the unit
    /// with its canonical symbol. For affine units, their delta unit is also
    /// registered automatically. Alias addition events are triggered as needed.
    /// </summary>
    /// <param name="unitKey">
    /// The key associated with the unit being registered. Serves as the identifier for the unit.
    /// </param>
    /// <param name="unit">
    /// The unit to be registered. Must not be null.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the provided unit is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when a different unit is already registered with the same name.
    /// </exception>
    public void Register(IUnit unit)

    // public void Register<TUnitKey>(TUnitKey unitKey, IUnit unit)
    //     where TUnitKey : struct, Enum
    {
        if (unit == null) throw new ArgumentNullException(nameof(unit));

        var addedEvents = new List<AliasChangedEventArgs>();

        lock (_lock)
        {
            // Name registration (avoid conflicts)
            // if (_byKey.TryGetValue(unitKey, out var existingByKey) && !ReferenceEquals(existingByKey, unit))
            //     throw new InvalidOperationException($"A different unit is already registered with key '{unitKey}'.");

            if (_byName.TryGetValue(unit.Name, out var existingByName) && !ReferenceEquals(existingByName, unit))
                throw new InvalidOperationException($"A different unit is already registered with name '{unit.Name}'.");

            // if (!_byKey.ContainsKey(unitKey))
            //     _byKey[unitKey] = unit;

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

    /// <summary>
    /// Attempts to retrieve a unit registered in the registry by its key.
    /// </summary>
    /// <param name="unitKey">
    /// The key used to uniquely identify the unit in the registry.
    /// Must be a value of the enumeration type defined for the registry.
    /// </param>
    /// <param name="unit">
    /// When this method returns, contains the unit associated with the specified key if found;
    /// otherwise, it will be null. This parameter is passed uninitialized.
    /// </param>
    /// <returns>
    /// True if a unit corresponding to the specified key was found; otherwise, false.
    /// </returns>
    // public bool TryGetByKey<TUnitKey>(TUnitKey unitKey, out IUnit? unit)
    //     where TUnitKey : struct, Enum
    // {
    //     lock (_lock) return _byKey.TryGetValue(unitKey, out unit);
    // }

    /// <summary>
    /// Attempts to retrieve a registered unit by its symbol.
    /// </summary>
    /// <param name="symbol">The symbol associated with the unit to retrieve. Case-insensitive. Can be null.</param>
    /// <param name="unit">
    /// When the method returns, contains the <see cref="IUnit"/> associated with the specified symbol if found,
    /// or null if the symbol is null or if no matching unit is registered.
    /// </param>
    /// <returns>
    /// True if a unit with the specified symbol exists and was successfully retrieved; otherwise, false.
    /// </returns>
    public bool TryGetBySymbol(string? symbol, out IUnit? unit)
    {
        if (symbol == null) { unit = null; return false; }
        lock (_lock) return _bySymbol.TryGetValue(symbol, out unit);
    }

    /// <summary>
    /// Attempts to retrieve a unit registered under the specified name.
    /// </summary>
    /// <param name="name">The name of the unit to retrieve. The search is case-insensitive.</param>
    /// <param name="unit">
    /// When this method returns, contains the unit associated with the specified name,
    /// if the name is found; otherwise, it will be null. This parameter is passed uninitialized.
    /// </param>
    /// <returns>
    /// true if a unit with the specified name exists in the registry; otherwise, false.
    /// </returns>
    public bool TryGetByName(string? name, out IUnit? unit)
    {
        if (name == null) { unit = null; return false; }
        lock (_lock) return _byName.TryGetValue(name, out unit);
    }

    /// <summary>
    /// Gets an enumerable collection of all unique units registered in the UnitRegistry.
    /// This collection includes every unit added to the registry, regardless of
    /// how many symbols or aliases are associated with each unit.
    /// </summary>
    /// <returns>
    /// An <see cref="IEnumerable{T}"/> of <see cref="IUnit"/> representing all the unique units
    /// currently registered in the UnitRegistry.
    /// </returns>
    public IEnumerable<IUnit> AllUnits()
    {
        lock (_lock) return _bySymbol.Values.Distinct().ToList();
        //lock (_lock) return _byKey.Values.ToList();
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
        IReadOnlyList<string>? aliasesAfter = null;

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

        bool actuallyRemoved;
        IReadOnlyList<string>? aliasesAfter;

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

    /// <summary>
    /// Attempts to retrieve all aliases associated with the unit identified by the specified symbol.
    /// </summary>
    /// <param name="symbol">The symbol of the unit for which aliases are being retrieved. The comparison is case-insensitive.</param>
    /// <param name="aliases">
    /// When this method returns, contains the list of aliases associated with the specified unit,
    /// or null if the symbol does not match any registered unit.
    /// </param>
    /// <returns>
    /// true if the symbol matches a registered unit and aliases are successfully retrieved;
    /// otherwise, false.
    /// </returns>
    public bool TryListAliases(string symbol, out IReadOnlyList<string>? aliases)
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

    /// <summary>
    /// Retrieves the list of aliases associated with the specified unit.
    /// Aliases are the symbolic representations registered for the unit within the UnitRegistry.
    /// </summary>
    /// <param name="unit">The unit for which aliases are to be listed. Must not be null.</param>
    /// <returns>
    /// A read-only list of aliases associated with the specified unit,
    /// or null if the unit is not registered in the registry.
    /// </returns>
    public IReadOnlyList<string>? ListAliases(IUnit unit)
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
    /// Creates a new unit representing the multiplication of two units, registers it in the unit registry,
    /// and returns the newly composed unit. If a composed unit with the same inputs already exists,
    /// the existing unit is returned instead.
    /// </summary>
    /// <param name="a">The first unit to be multiplied.</param>
    /// <param name="b">The second unit to be multiplied.</param>
    /// <param name="unitKey">The key used to register the composed unit in the registry.</param>
    /// <param name="name">An optional name for the composed unit. If not provided, a default name is generated.</param>
    /// <param name="symbol">An optional symbol for the composed unit. If not provided, a default symbol is generated.</param>
    /// <returns>The composed unit representing the product of the two input units.</returns>
    public IUnit ComposeAndRegisterMultiply(
        IUnit a, 
        IUnit b, 
        //TUnitKey unitKey, 
        string? name = null,
        string? symbol = null
        )
        //where TUnitKey : struct, Enum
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
    /// Creates a new unit by dividing one unit by another, registers the resulting unit in the UnitRegistry,
    /// and returns the composed unit. If a unit created with the same operands and operator already exists,
    /// it is retrieved from the cache instead of creating a new one.
    /// </summary>
    /// <param name="a">The unit to be used as the dividend in the composition.</param>
    /// <param name="b">The unit to be used as the divisor in the composition.</param>
    /// <param name="unitKey">The key used to uniquely identify the composed unit.</param>
    /// <param name="name">The optional name to assign to the composed unit.</param>
    /// <param name="symbol">The optional symbol to assign to the composed unit.</param>
    /// <returns>The unit resulting from dividing the input units.</returns>
    public IUnit ComposeAndRegisterDivide(
        IUnit a, 
        IUnit b, 
        //TUnitKey unitKey, 
        string? name = null,
        string? symbol = null
        )
        //where TUnitKey : struct, Enum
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
    /// Ensures that a delta unit corresponding to a specified unit is registered in the unit registry.
    /// If the provided unit is affine and no corresponding delta unit exists, a new delta unit is created,
    /// registered in the registry, and returned. If the unit is not affine or a matching delta unit already exists,
    /// the existing unit or delta unit is returned.
    /// </summary>
    /// <param name="deltaUnitKey">The unique key used to register the delta unit in the unit registry.</param>
    /// <param name="unit">The unit for which to ensure a corresponding delta unit is registered. Must not be null.</param>
    /// <returns>
    /// The delta unit corresponding to the provided unit, or the same unit if no delta unit is applicable.
    /// </returns>
    public IUnit EnsureDeltaRegistered(
        //TUnitKey deltaUnitKey, 
        IUnit unit
        )
        //where TUnitKey : struct, Enum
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

    /// <summary>
    /// Attempts to retrieve a delta unit associated with the given unit.
    /// If the specified unit is affine, it searches for a delta unit using its symbols
    /// and returns it if found. If no delta unit is found, a new one is registered and returned.
    /// </summary>
    /// <param name="unit">
    /// The unit for which to retrieve the associated delta unit.
    /// This may be null or not of type <see cref="Unit"/>.
    /// </param>
    /// <param name="delta">
    /// When the method returns, contains the delta unit associated with the specified unit,
    /// or null if the unit is null and no delta could be resolved.
    /// </param>
    /// <returns>
    /// True if a delta unit was successfully retrieved or registered; otherwise, false.
    /// </returns>
    public bool TryGetDelta(IUnit? unit, out IUnit? delta)
    {
        delta = null;
        if (unit == null) return false;
        
        if (unit is not Unit u)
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
                if (!_bySymbol.TryGetValue(candidate, out var found)) continue;
                delta = found;
                return true;
            }
        }

        // delta = EnsureDeltaRegistered(unit);
        // return true;
        return false;
    }

    /// <summary>
    /// Retrieves the canonical symbol associated with a specified unit. If a canonical symbol
    /// has been registered for the unit, it is returned; otherwise, the default symbol
    /// defined by the unit is returned.
    /// </summary>
    /// <param name="unit">The unit for which the canonical symbol is requested.</param>
    /// <returns>The canonical symbol of the given unit, or its default symbol if no canonical symbol is registered.</returns>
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
    /// Sets the canonical symbol for a registered unit. The canonical symbol must already exist as an alias
    /// associated with the specified unit. This operation ensures that the provided symbol will be the primary
    /// representation of the unit across the registry.
    /// </summary>
    /// <param name="unit">The unit for which the canonical symbol is being set. Must be registered in the registry.</param>
    /// <param name="canonicalSymbol">The new canonical symbol for the unit. Must already exist as a valid alias for the unit.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="unit"/> is null or <paramref name="canonicalSymbol"/> is null or whitespace.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the unit is not registered in the registry, or if the canonical symbol is not an existing alias
    /// mapped to the specified unit.
    /// </exception>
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