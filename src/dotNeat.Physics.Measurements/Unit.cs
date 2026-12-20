using System.Collections.ObjectModel;

namespace dotNeat.Physics.Measurements;

/// <summary>
/// Unit with thread-safe internal alias mutation.
/// Symbols is exposed as an immutable ReadOnlyCollection snapshot that is atomically replaced on changes.
/// </summary>
public sealed class Unit
    : IUnit
{
    private readonly List<string> _symbols;
    private volatile ReadOnlyCollection<string> _symbolsSnapshot; // atomic snapshot reference
    private readonly Lock _symbolsLock = new Lock();
    
    private readonly Func<double, double> _toBase;
    private readonly Func<double, double> _fromBase;


    /// <summary>
    /// Gets the name of the unit. The name is a human-readable identifier that represents the unit
    /// and is typically used for display purposes or to distinguish between different units in the same dimension.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the list of symbols associated with the unit. These symbols are used as shorthand or
    /// representations for the unit and may include multiple aliases. The list is read-only
    /// and reflects the current set of symbols assigned to the unit.
    /// </summary>
    /// <remarks>
    /// Exposed snapshot; updated atomically when internal list changes.
    /// </remarks>
    public IReadOnlyList<string> Symbols => _symbolsSnapshot;

    /// <summary>
    /// Gets the primary symbol of the unit. The primary symbol is a concise,
    /// standard notation that uniquely identifies the unit and is used as
    /// its canonical representation.
    /// </summary>
    /// <remarks>
    /// Primary symbol (reads first element under lock)
    /// </remarks>
    public string Symbol
    {
        get
        {
            lock (_symbolsLock)
            {
                return _symbols[0];
            }
        }
    }

    /// <summary>
    /// Represents the physical dimension associated with a unit of measurement.
    /// A dimension defines the qualitative aspect of a measurement, such as length, time, mass,
    /// or a combination thereof.
    /// </summary>
    public Dimension Dimension { get; }

    /// <summary>
    /// Indicates whether the unit is linear. A linear unit has a direct proportionality to the base unit,
    /// meaning it can be converted to the base unit using a scaling factor and an optional offset.
    /// Non-linear units require custom conversion functions.
    /// </summary>
    public bool IsLinear { get; }

    /// <summary>
    /// Gets the factor by which a value in this unit is converted to its base unit.
    /// This multiplier represents the proportional relationship between the unit and the base unit within the
    /// same dimension.
    /// </summary>
    public double FactorToBase { get; } // base = value * FactorToBase + OffsetToBase

    /// <summary>
    /// Gets the offset applied during conversions from the unit to the base unit.
    /// The base unit value is calculated using the formula: base = value * FactorToBase + OffsetToBase.
    /// This property is typically used to account for shifts in measurement scales, such as the
    /// difference between absolute and relative temperature scales.
    /// </summary>
    public double OffsetToBase { get; }

    /// <summary>
    /// Represents a unit of measurement, including its name, symbols, dimension, and mathematical relationships to
    /// a base unit.
    /// </summary>
    /// <remarks>
    /// A unit can be either linear or custom. Linear units have a defined factor and offset relative to a base unit,
    /// while custom units use user-defined conversion functions for transformations to and from a base unit.
    /// </remarks>
    private Unit(
        string name
        , IEnumerable<string> symbols
        , Dimension dimension
        , Func<double, double> toBase
        , Func<double, double> fromBase
        , bool isLinear = false
        , double factor = 1.0
        , double offset = 0.0
    )
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        if (symbols == null) throw new ArgumentNullException(nameof(symbols));
        var list = symbols.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
        if (list.Count == 0)
            throw new ArgumentException("At least one non-empty symbol must be provided.", nameof(symbols));
        _symbols = new List<string>(list);
        _symbolsSnapshot = _symbols.AsReadOnly();

        Dimension = dimension ?? throw new ArgumentNullException(nameof(dimension));
        _toBase = toBase ?? throw new ArgumentNullException(nameof(toBase));
        _fromBase = fromBase ?? throw new ArgumentNullException(nameof(fromBase));
        IsLinear = isLinear;
        FactorToBase = factor;
        OffsetToBase = offset;
    }

    /// <summary>
    /// Creates a linear unit of measurement, defining its name, symbols, dimensional relationship, and conversion factors
    /// relative to a base unit.
    /// </summary>
    /// <param name="name">The name of the linear unit.</param>
    /// <param name="symbol">The primary symbol representing the unit.</param>
    /// <param name="dimension">The dimensional association of the unit, such as length, mass, or time.</param>
    /// <param name="factorToBase">The scaling factor used to convert this unit to its base unit.</param>
    /// <param name="offsetToBase">
    /// An optional offset used during the conversion to the base unit. Defaults to 0.0.
    /// </param>
    /// <returns>A new instance of a linear unit with the specified properties.</returns>
    public static Unit CreateLinear(
        string name
        , string symbol
        , Dimension dimension
        , double factorToBase
        , double offsetToBase = 0.0
    )
        => CreateLinear(name, new[] { symbol }, dimension, factorToBase, offsetToBase);

    /// <summary>
    /// Creates a linear unit of measurement with a specified name, symbols, dimension,
    /// conversion factor to the base unit, and an optional offset.
    /// </summary>
    /// <param name="name">The name of the unit.</param>
    /// <param name="symbols">A collection of symbols representing the unit.</param>
    /// <param name="dimension">The physical dimension associated with the unit.</param>
    /// <param name="factorToBase">The multiplication factor used to convert values to the base unit.</param>
    /// <param name="offsetToBase">
    /// The additive offset used to convert values to the base unit. Default is 0.0.
    /// </param>
    /// <returns>A new instance of a linear unit.</returns>
    public static Unit CreateLinear(
        string name
        , IEnumerable<string> symbols
        , Dimension dimension
        , double factorToBase
        , double offsetToBase = 0.0
    )
    {
        Func<double, double> toBase = v => v * factorToBase + offsetToBase;
        Func<double, double> fromBase = b => (b - offsetToBase) / factorToBase;
        return new Unit(
            name, symbols, dimension
            , toBase, fromBase
            , isLinear: true, factor: factorToBase, offset: offsetToBase
        );
    }

    /// <summary>
    /// Creates a custom unit of measurement, defined by user-provided conversion functions for transformations
    /// to and from a base unit.
    /// </summary>
    /// <param name="name">The name of the custom unit.</param>
    /// <param name="symbol">The primary symbol representing the custom unit.</param>
    /// <param name="dimension">The dimensional characteristics associated with the custom unit.</param>
    /// <param name="toBase">A function that converts a value from the custom unit to the base unit.</param>
    /// <param name="fromBase">A function that converts a value from the base unit to the custom unit.</param>
    /// <returns>
    /// A new <see cref="Unit"/> instance configured with the specified properties and conversion functions.
    /// </returns>
    public static Unit CreateCustom(
        string name
        , string symbol
        , Dimension dimension
        , Func<double, double> toBase
        , Func<double, double> fromBase
    )
        => CreateCustom(name, new[] { symbol }, dimension, toBase, fromBase);

    /// <summary>
    /// Creates a custom unit of measurement with user-defined conversion functions to and from a base unit.
    /// </summary>
    /// <param name="name">The name of the custom unit.</param>
    /// <param name="symbols">A collection of symbols representing the custom unit.</param>
    /// <param name="dimension">The dimensionality of the custom unit, expressed as a <see cref="Dimension"/>.</param>
    /// <param name="toBase">A function that defines how to convert a value from the custom unit to its base unit.</param>
    /// <param name="fromBase">A function that defines how to convert a value from the base unit to the custom unit.</param>
    /// <returns>A new <see cref="Unit"/> object representing the custom unit.</returns>
    public static Unit CreateCustom(
        string name
        , IEnumerable<string> symbols
        , Dimension dimension
        , Func<double, double> toBase
        , Func<double, double> fromBase
    )
        => new Unit(name, symbols, dimension, toBase, fromBase, isLinear: false, factor: double.NaN,
            offset: double.NaN);

    /// <summary>
    /// Converts a specified value from the current unit to its equivalent value in the base unit.
    /// </summary>
    /// <param name="value">The value to be converted to the base unit.</param>
    /// <returns>The equivalent value in the base unit.</returns>
    public double ToBase(double value) => _toBase(value);

    /// <summary>
    /// Converts a value from the base unit to the current unit using a predefined transformation function.
    /// </summary>
    /// <param name="baseValue">The value expressed in the base unit to convert.</param>
    /// <returns>The equivalent value in the current unit.</returns>
    public double FromBase(double baseValue) => _fromBase(baseValue);

    /// <summary>
    /// Returns a string representation of the unit, typically using its primary symbol.
    /// </summary>
    /// <returns>
    /// A string that represents the current unit, usually the primary symbol associated with the unit.
    /// </returns>
    public override string ToString() => Symbol;

    /// <summary>
    /// Indicates whether the unit is affine. An affine unit retains a fixed offset when converted to another unit in
    /// the same dimension.
    /// This is determined by the combination of whether the unit is linear and has a non-zero offset to the base unit.
    /// </summary>
    public bool IsAffine => IsLinear && OffsetToBase != 0.0;

    /// <summary>
    /// Return a delta (difference) variant of this unit: same factor, zero offset.
    /// The delta unit carries delta-prefixed aliases for each alias of this unit.
    /// </summary>
    public Unit AsDeltaUnit()
    {
        if (!IsLinear) throw new NotSupportedException("Delta variant is only defined for linear units.");
        if (OffsetToBase == 0.0) return this;

        string[] deltaSymbols;
        lock (_symbolsLock)
        {
            deltaSymbols = _symbols.Select(s => $"Δ{s}").ToArray();
        }

        var deltaName = $"Δ{this.Name}";
        return CreateLinear(deltaName, deltaSymbols, this.Dimension, this.FactorToBase);
    }

    // Internal mutation helpers used by UnitRegistry. These are internal (assembly)
    // so external consumers cannot mutate symbols.
    internal void InternalAddAlias(string alias)
    {
        if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
        lock (_symbolsLock)
        {
            if (_symbols.Contains(alias)) return;
            _symbols.Add(alias);
            // replace snapshot with a fresh immutable read-only view
            _symbolsSnapshot = _symbols.ToList().AsReadOnly();
        }
    }

    internal bool InternalRemoveAlias(string alias)
    {
        if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
        lock (_symbolsLock)
        {
            if (!_symbols.Contains(alias)) return false;
            if (_symbols.Count == 1 && _symbols[0] == alias)
                throw new InvalidOperationException(
                    "Cannot remove the last alias from a Unit. A unit must have at least one symbol.");
            var removed = _symbols.Remove(alias);
            _symbolsSnapshot = _symbols.ToList().AsReadOnly();
            return removed;
        }
    }

    internal void InternalSetPrimarySymbol(string primary)
    {
        if (string.IsNullOrWhiteSpace(primary))
            throw new ArgumentNullException(nameof(primary));
        lock (_symbolsLock)
        {
            if (!_symbols.Contains(primary))
                throw new InvalidOperationException("Symbol must already be an alias of this unit.");
            if (_symbols[0] == primary) return;
            _symbols.Remove(primary);
            _symbols.Insert(0, primary);
            _symbolsSnapshot = _symbols.ToList().AsReadOnly();
        }
    }

    // Compose helpers unchanged...
    internal static Unit ComposeMultiplyInternal(IUnit a, IUnit b, string? name = null, string? symbol = null)
    {
        if (a == null) throw new ArgumentNullException(nameof(a));
        if (b == null) throw new ArgumentNullException(nameof(b));

        if (!(a is Unit ua) || !(b is Unit ub))
            throw new NotSupportedException("Composition is supported only for Unit instances created via this type.");

        if (ua.IsAffine) ua = ua.AsDeltaUnit();
        if (ub.IsAffine) ub = ub.AsDeltaUnit();

        if (!ua.IsLinear || !ub.IsLinear)
            throw new NotSupportedException(
                "Both units must be linear to compose (no arbitrary conversion functions).");

        var composedDim = ua.Dimension.Multiply(ub.Dimension);
        var factor = ua.FactorToBase * ub.FactorToBase;
        var composedName = name ?? $"{ua.Name}*{ub.Name}";

        var reg = UnitRegistry.Instance;
        var sA = reg.GetCanonicalSymbol(ua);
        var sB = reg.GetCanonicalSymbol(ub);
        var primarySymbol = SimplifySymbolsForCompose(new[] { sA, sB }, null);
        string composedSymbol = symbol ?? primarySymbol;

        return CreateLinear(composedName, composedSymbol, composedDim, factor);
    }

    internal static Unit ComposeDivideInternal(IUnit a, IUnit b, string? name = null, string? symbol = null)
    {
        if (a == null) throw new ArgumentNullException(nameof(a));
        if (b == null) throw new ArgumentNullException(nameof(b));

        if (!(a is Unit ua) || !(b is Unit ub))
            throw new NotSupportedException("Composition is supported only for Unit instances created via this type.");

        if (ua.IsAffine) ua = ua.AsDeltaUnit();
        if (ub.IsAffine) ub = ub.AsDeltaUnit();

        if (!ua.IsLinear || !ub.IsLinear)
            throw new NotSupportedException("Both units must be linear to compose.");

        var composedDim = ua.Dimension.Divide(ub.Dimension);
        var factor = ua.FactorToBase / ub.FactorToBase;
        var composedName = name ?? $"{ua.Name}/{ub.Name}";

        var reg = UnitRegistry.Instance;
        var sA = reg.GetCanonicalSymbol(ua);
        var sB = reg.GetCanonicalSymbol(ub);
        var primarySymbol = SimplifySymbolsForCompose(new[] { sA }, new[] { sB });
        string composedSymbol = symbol ?? primarySymbol;

        return CreateLinear(composedName, composedSymbol, composedDim, factor);
    }

    private static string SimplifySymbolsForCompose(IEnumerable<string> numerators, IEnumerable<string>? denominators)
    {
        var exps = new Dictionary<string, int>(StringComparer.Ordinal);

        void AddDelta(IEnumerable<string>? seq, int delta)
        {
            if (seq == null) return;
            foreach (var s in seq)
            {
                var key = s;
                var cur = exps.GetValueOrDefault(key, 0);
                exps[key] = cur + delta;
            }
        }

        AddDelta(numerators, +1);
        AddDelta(denominators, -1);

        var numParts = new List<string>();
        var denParts = new List<string>();
        foreach (var kv in exps)
        {
            var sym = kv.Key;
            var e = kv.Value;
            if (e == 0) continue;
            var part = Math.Abs(e) == 1 ? sym : $"{sym}^{Math.Abs(e)}";
            if (e > 0) numParts.Add(part);
            else denParts.Add(part);
        }

        string JoinParts(IEnumerable<string>? parts)
        {
            return parts == null ? string.Empty : string.Join("·", parts);
        }

        var num = JoinParts(numParts);
        var den = JoinParts(denParts);

        if (string.IsNullOrEmpty(num) && string.IsNullOrEmpty(den)) return "1";
        if (string.IsNullOrEmpty(den)) return num;
        if (string.IsNullOrEmpty(num)) return $"1/{den}";
        return $"{num}/{den}";
    }
}