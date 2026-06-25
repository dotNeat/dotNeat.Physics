using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Unit registry with thread-safe alias operations and events that include the full alias list.
    /// Includes exponent-aware parsing and fast exponentiation for unit composition.
    /// </summary>
    public sealed partial class UnitRegistry
    {
        private readonly Dictionary<string, IUnit> _bySymbol = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IUnit> _byName = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);

        // cache for composed units
        private readonly Dictionary<(IUnit left, IUnit right, char op), IUnit> _composedCache
            = new Dictionary<(IUnit, IUnit, char), IUnit>();

        // canonical symbol by unit
        private readonly Dictionary<IUnit, string> _canonicalSymbolByUnit = new Dictionary<IUnit, string>();

        private readonly object _lock = new object();

        // cached dimensionless unit
        private IUnit _dimensionlessUnit;

        public static UnitRegistry Default { get; } = new UnitRegistry();

        // Events
        public event EventHandler<AliasChangedEventArgs> AliasAdded;
        public event EventHandler<AliasChangedEventArgs> AliasRemoved;

        public sealed class AliasChangedEventArgs : EventArgs
        {
            public IUnit Unit { get; }
            public string Alias { get; }
            public IReadOnlyList<string> Aliases { get; }

            public AliasChangedEventArgs(IUnit unit, string alias, IReadOnlyList<string> aliases)
            {
                Unit = unit;
                Alias = alias;
                Aliases = aliases;
            }
        }

        // --- existing methods for Register/AddAlias/RemoveAlias/etc remain unchanged ---
        // (Keep all previously implemented registry methods here: Register, AddAlias, RemoveAlias,
        // TryGetBySymbol, TryGetByName, AllUnits, TryListAliases, ListAliases, ComposeAndRegisterMultiply,
        // ComposeAndRegisterDivide, EnsureDeltaRegistered, TryGetDelta, GetCanonicalSymbol, SetCanonicalSymbol)
        //
        // For brevity here, assume those earlier implementations remain as previously provided and unchanged.
        // Below are the parsing/compose helpers updated to use fast exponentiation.

        private IUnit GetOrCreateDimensionless()
        {
            lock (_lock)
            {
                if (_dimensionlessUnit != null) return _dimensionlessUnit;
                var one = Unit.CreateLinear("one", "1", Dimension.Zero, factorToBase: 1.0);
                Register(one);
                _dimensionlessUnit = one;
                return _dimensionlessUnit;
            }
        }

        /// <summary>
        /// Try to parse a textual quantity like "12.34 m" or "0.75 m/s" using the units registered in this registry.
        /// Supports exponent notation like m^2 and negative exponents like s^-1.
        /// Uses the provided formatProvider (or InvariantCulture if null) for numeric parsing.
        /// </summary>
        public bool TryParseQuantity(string text, out Quantity quantity, IFormatProvider formatProvider = null)
        {
            quantity = default;
            if (string.IsNullOrWhiteSpace(text)) return false;
            formatProvider ??= CultureInfo.InvariantCulture;

            var trimmed = text.Trim();
            var firstSpace = trimmed.IndexOf(' ');
            if (firstSpace <= 0) return false;
            var numberPart = trimmed.Substring(0, firstSpace).Trim();
            var unitPart = trimmed.Substring(firstSpace + 1).Trim();
            if (!double.TryParse(numberPart, System.Globalization.NumberStyles.Float | System.Globalization.NumberStyles.AllowThousands, formatProvider, out var val))
                return false;

            if (TryGetUnitBySymbolOrCompose(unitPart, out var unit))
            {
                quantity = new Quantity(val, unit);
                return true;
            }

            return false;
        }

        public Quantity ParseQuantity(string text, IFormatProvider formatProvider = null)
        {
            if (TryParseQuantity(text, out var q, formatProvider)) return q;
            throw new FormatException($"Unable to parse quantity from '{text}'.");
        }

        // Enhanced: supports tokens with ^exponent, e.g. m^2 or s^-1, and uses fast exponentiation.
        private bool TryGetUnitBySymbolOrCompose(string symbolExpression, out IUnit unit)
        {
            unit = null;
            if (string.IsNullOrWhiteSpace(symbolExpression)) return false;

            lock (_lock)
            {
                if (_bySymbol.TryGetValue(symbolExpression, out var direct))
                {
                    unit = direct;
                    return true;
                }
            }

            // Split numerator/denominator around a single '/'
            string[] fracParts = symbolExpression.Split(new[] { '/' }, 2);
            string numeratorPart = fracParts[0].Trim();
            string denominatorPart = fracParts.Length > 1 ? fracParts[1].Trim() : null;

            // Parse tokens with optional exponent ^n
            (string sym, int exp)[] parseFactors(string part)
            {
                if (string.IsNullOrWhiteSpace(part)) return Array.Empty<(string, int)>();
                var tokens = part.Split(new[] { '·', '.', '*', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                                 .Select(t => t.Trim())
                                 .Where(t => t.Length > 0)
                                 .ToArray();
                var result = new List<(string, int)>(tokens.Length);
                foreach (var tok in tokens)
                {
                    var idx = tok.IndexOf('^');
                    if (idx < 0)
                    {
                        result.Add((tok, 1));
                        continue;
                    }

                    var sym = tok.Substring(0, idx).Trim();
                    var expStr = tok.Substring(idx + 1).Trim();
                    if (string.IsNullOrEmpty(sym)) return null; // invalid
                    if (!int.TryParse(expStr, System.Globalization.NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var e))
                        return null;
                    result.Add((sym, e));
                }
                return result.ToArray();
            }

            var numFactors = parseFactors(numeratorPart);
            if (numFactors == null) return false;
            var denFactors = parseFactors(denominatorPart);
            if (denFactors == null) return false;

            // Lookup units for each symbol
            var combinedUnits = new List<(IUnit unit, int exp)>(); // positive exponent means multiply, negative means divide

            lock (_lock)
            {
                foreach (var (sym, exp) in numFactors)
                {
                    if (sym == "1")
                    {
                        combinedUnits.Add((GetOrCreateDimensionless(), exp));
                        continue;
                    }
                    if (!_bySymbol.TryGetValue(sym, out var u)) return false;
                    combinedUnits.Add((u, exp));
                }

                foreach (var (sym, exp) in denFactors)
                {
                    if (sym == "1")
                    {
                        combinedUnits.Add((GetOrCreateDimensionless(), -exp)); // denominator exponent moves to negative
                        continue;
                    }
                    if (!_bySymbol.TryGetValue(sym, out var u)) return false;
                    combinedUnits.Add((u, -exp)); // denominator tokens become negative exponents
                }
            }

            // Compose units using exponentiation by squaring for each base unit's exponent.
            // We'll combine by multiplying the powered unit results together.
            IUnit composed = null;
            foreach (var (u, exp) in combinedUnits)
            {
                if (exp == 0) continue;
                var powerUnit = ComposePower(u, exp); // handles sign
                if (powerUnit == null) return false;
                if (composed == null)
                    composed = powerUnit;
                else
                    composed = ComposeAndRegisterMultiply(composed, powerUnit);
            }

            if (composed != null)
            {
                unit = composed;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Compute unit^exponent using exponentiation by squaring.
        /// Positive exponent returns repeated multiplication; zero returns dimensionless "1"; negative returns inverse (1 / unit^|exponent|).
        /// Uses ComposeAndRegisterMultiply/Divide so composed units are cached and registered in the registry.
        /// </summary>
        private IUnit ComposePower(IUnit baseUnit, int exponent)
        {
            if (baseUnit == null) throw new ArgumentNullException(nameof(baseUnit));
            if (exponent == 0) return GetOrCreateDimensionless();

            // handle negative exponents by computing positive power then inverting
            bool negative = exponent < 0;
            var exp = Math.Abs(exponent);

            // exponentiation by squaring: compute baseUnit^exp
            IUnit result = null;
            IUnit basePow = baseUnit;

            // We will build result as we encounter set bits.
            // Example: exp = 13 (1101b) -> result = basePow^(1) * basePow^(4) * basePow^(8)
            while (exp > 0)
            {
                if ((exp & 1) == 1)
                {
                    result = result == null ? basePow : ComposeAndRegisterMultiply(result, basePow);
                }

                exp >>= 1;
                if (exp > 0)
                {
                    // square basePow for next bit
                    basePow = ComposeAndRegisterMultiply(basePow, basePow);
                }
            }

            if (result == null)
                result = GetOrCreateDimensionless();

            if (negative)
            {
                // return 1 / result
                var one = GetOrCreateDimensionless();
                return ComposeAndRegisterDivide(one, result);
            }

            return result;
        }

        // --- rest of UnitRegistry class remains as previously implemented ---
    }
}