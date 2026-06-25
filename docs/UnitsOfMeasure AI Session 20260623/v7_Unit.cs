using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose Unit implementation. Supports linear units via CreateLinear and also arbitrary conversion functions.
    /// Symbols/aliases are mutable; the first symbol is treated as the primary one.
    /// Thread-safe alias operations (AddAlias/RemoveAlias/SetPrimarySymbol).
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        private readonly List<string> _symbols;
        private readonly object _symbolsLock = new object();
        public IList<string> Symbols => _symbols;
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
        public Dimension Dimension { get; }

        private readonly Func<double, double> _toBase;
        private readonly Func<double, double> _fromBase;

        // Linear metadata (valid when IsLinear == true)
        public bool IsLinear { get; }
        public double FactorToBase { get; } // base = value * FactorToBase + OffsetToBase
        public double OffsetToBase { get; }

        private Unit(string name, IEnumerable<string> symbols, Dimension dimension, Func<double, double> toBase, Func<double, double> fromBase, bool isLinear = false, double factor = 1.0, double offset = 0.0)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            if (symbols == null) throw new ArgumentNullException(nameof(symbols));
            var list = symbols.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
            if (list.Count == 0) throw new ArgumentException("At least one non-empty symbol must be provided.", nameof(symbols));
            _symbols = new List<string>(list);

            Dimension = dimension ?? throw new ArgumentNullException(nameof(dimension));
            _toBase = toBase ?? throw new ArgumentNullException(nameof(toBase));
            _fromBase = fromBase ?? throw new ArgumentNullException(nameof(fromBase));
            IsLinear = isLinear;
            FactorToBase = factor;
            OffsetToBase = offset;
        }

        // Backwards-compatible single-symbol overloads
        public static Unit CreateLinear(string name, string symbol, Dimension dimension, double factorToBase, double offsetToBase = 0.0)
            => CreateLinear(name, new[] { symbol }, dimension, factorToBase, offsetToBase);

        public static Unit CreateLinear(string name, IEnumerable<string> symbols, Dimension dimension, double factorToBase, double offsetToBase = 0.0)
        {
            Func<double, double> toBase = v => v * factorToBase + offsetToBase;
            Func<double, double> fromBase = b => (b - offsetToBase) / factorToBase;
            return new Unit(name, symbols, dimension, toBase, fromBase, isLinear: true, factor: factorToBase, offset: offsetToBase);
        }

        public static Unit CreateCustom(string name, string symbol, Dimension dimension, Func<double, double> toBase, Func<double, double> fromBase)
            => CreateCustom(name, new[] { symbol }, dimension, toBase, fromBase);

        public static Unit CreateCustom(string name, IEnumerable<string> symbols, Dimension dimension, Func<double, double> toBase, Func<double, double> fromBase)
            => new Unit(name, symbols, dimension, toBase, fromBase, isLinear: false, factor: double.NaN, offset: double.NaN);

        public double ToBase(double value) => _toBase(value);
        public double FromBase(double baseValue) => _fromBase(baseValue);

        public override string ToString() => Symbol;

        public bool IsAffine => IsLinear && OffsetToBase != 0.0;

        /// <summary>
        /// Return a delta (difference) variant of this unit: same factor, zero offset.
        /// For affine units (e.g., Celsius), deltas use the same multiplicative factor but no offset.
        /// If the unit is already zero-offset, returns this.
        /// The delta unit carries the same set of aliases with a "Δ" prefix for each alias.
        /// </summary>
        public Unit AsDeltaUnit()
        {
            if (!IsLinear) throw new NotSupportedException("Delta variant is only defined for linear units.");
            if (OffsetToBase == 0.0) return this;

            var deltaName = $"Δ{this.Name}";
            string[] deltaSymbols;
            lock (_symbolsLock)
            {
                deltaSymbols = this._symbols.Select(s => $"Δ{s}").ToArray();
            }
            return CreateLinear(deltaName, deltaSymbols, this.Dimension, this.FactorToBase, 0.0);
        }

        /// <summary>
        /// Add an alias to this unit instance (no registry changes).
        /// Duplicate aliases are ignored. Alias must be non-empty.
        /// Thread-safe.
        /// </summary>
        public void AddAlias(string alias)
        {
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
            lock (_symbolsLock)
            {
                if (_symbols.Contains(alias)) return;
                _symbols.Add(alias);
            }
        }

        /// <summary>
        /// Remove an alias from this unit instance.
        /// Returns true if removed. Cannot remove the last remaining alias; in that case throws.
        /// Thread-safe.
        /// </summary>
        public bool RemoveAlias(string alias)
        {
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
            lock (_symbolsLock)
            {
                if (!_symbols.Contains(alias)) return false;
                if (_symbols.Count == 1 && _symbols[0] == alias)
                    throw new InvalidOperationException("Cannot remove the last alias from a Unit. A unit must have at least one symbol.");
                return _symbols.Remove(alias);
            }
        }

        /// <summary>
        /// Reorder symbols to make the provided alias the primary (first) symbol.
        /// The alias must already be present.
        /// Thread-safe.
        /// </summary>
        public void SetPrimarySymbol(string primary)
        {
            if (string.IsNullOrWhiteSpace(primary)) throw new ArgumentNullException(nameof(primary));
            lock (_symbolsLock)
            {
                if (!_symbols.Contains(primary)) throw new InvalidOperationException("Symbol must already be an alias of this unit.");
                if (_symbols[0] == primary) return;
                _symbols.Remove(primary);
                _symbols.Insert(0, primary);
            }
        }

        /// <summary>
        /// Compose two units by multiplication (derived unit). This will accept affine units by converting them to their delta variants.
        /// Only supported when both (possibly delta-converted) units are linear.
        /// Uses canonical symbols from UnitRegistry.Default to create normalized composed symbols.
        /// </summary>
        internal static Unit ComposeMultiplyInternal(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));

            if (!(a is Unit ua) || !(b is Unit ub))
                throw new NotSupportedException("Composition is supported only for Unit instances created via this type.");

            // If affine, use delta variant (difference) for composition
            if (ua.IsAffine) ua = ua.AsDeltaUnit();
            if (ub.IsAffine) ub = ub.AsDeltaUnit();

            if (!ua.IsLinear || !ub.IsLinear)
                throw new NotSupportedException("Both units must be linear to compose (no arbitrary conversion functions).");

            var composedDim = ua.Dimension.Multiply(ub.Dimension);
            var factor = ua.FactorToBase * ub.FactorToBase;
            var composedName = name ?? $"{ua.Name}*{ub.Name}";

            // Use registry canonical symbols (if available) for normalized composition strings
            var reg = UnitRegistry.Default;
            var sA = reg.GetCanonicalSymbol(ua);
            var sB = reg.GetCanonicalSymbol(ub);
            var primarySymbol = SimplifySymbolsForCompose(new[] { sA, sB }, null);
            string composedSymbol = symbol ?? primarySymbol;

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

        /// <summary>
        /// Compose two units by division a / b. This will accept affine units by converting them to their delta variants.
        /// Uses canonical symbols from UnitRegistry.Default to create normalized composed symbols.
        /// </summary>
        internal static Unit ComposeDivideInternal(IUnit a, IUnit b, string name = null, string symbol = null)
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

            var reg = UnitRegistry.Default;
            var sA = reg.GetCanonicalSymbol(ua);
            var sB = reg.GetCanonicalSymbol(ub);
            var primarySymbol = SimplifySymbolsForCompose(new[] { sA }, new[] { sB });
            string composedSymbol = symbol ?? primarySymbol;

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

        /// <summary>
        /// Build a simplified symbol given numerator symbols and denominator symbols.
        /// Reuses repeated symbols as powers (e.g., m·m -> m^2).
        /// </summary>
        private static string SimplifySymbolsForCompose(IEnumerable<string> numerators, IEnumerable<string> denominators)
        {
            // Use a symbol -> exponent map
            var exps = new Dictionary<string, int>(StringComparer.Ordinal);
            void add(IEnumerable<string> seq, int delta)
            {
                if (seq == null) return;
                foreach (var s in seq)
                {
                    var key = s ?? string.Empty;
                    if (!exps.TryGetValue(key, out var cur)) cur = 0;
                    exps[key] = cur + delta;
                }
            }

            add(numerators, +1);
            add(denominators, -1);

            var numParts = new List<string>();
            var denParts = new List<string>();
            foreach (var kv in exps)
            {
                var sym = kv.Key;
                var e = kv.Value;
                if (e == 0) continue;
                var part = e == 1 ? sym : $"{sym}^{Math.Abs(e)}";
                if (e > 0) numParts.Add(part); else denParts.Add(part);
            }

            string joinParts(IEnumerable<string> parts)
            {
                return parts == null ? string.Empty : string.Join("·", parts);
            }

            var num = joinParts(numParts);
            var den = joinParts(denParts);

            if (string.IsNullOrEmpty(num) && string.IsNullOrEmpty(den)) return "1";
            if (string.IsNullOrEmpty(den)) return num;
            if (string.IsNullOrEmpty(num)) return $"1/{den}";
            return $"{num}/{den}";
        }
    }
}