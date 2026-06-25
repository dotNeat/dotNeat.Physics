// (Only the new methods are shown here — rest of UnitRegistry unchanged.)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UnitsOfMeasure
{
    public sealed partial class UnitRegistry
    {
        /// <summary>
        /// Try to parse a textual quantity like "12.34 m" or "0.75 m/s" using the units registered in this registry.
        /// Supports compound symbols using '·' for multiplication and '/' for division (simple forms, e.g., "m·m/s").
        /// Uses the provided formatProvider (or InvariantCulture if null) for numeric parsing.
        /// </summary>
        public bool TryParseQuantity(string text, out Quantity quantity, IFormatProvider formatProvider = null)
        {
            quantity = default;
            if (string.IsNullOrWhiteSpace(text)) return false;
            formatProvider ??= CultureInfo.InvariantCulture;

            // Split numeric part and unit symbol part: first whitespace separates them.
            var idx = text.Trim().IndexOf(' ');
            if (idx <= 0) return false;
            var numberPart = text.Substring(0, idx).Trim();
            var unitPart = text.Substring(idx + 1).Trim();
            if (!double.TryParse(numberPart, NumberStyles.Float | NumberStyles.AllowThousands, formatProvider, out var val))
                return false;

            if (TryGetUnitBySymbolOrCompose(unitPart, out var unit))
            {
                quantity = new Quantity(val, unit);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Parse a quantity or throw on failure.
        /// </summary>
        public Quantity ParseQuantity(string text, IFormatProvider formatProvider = null)
        {
            if (TryParseQuantity(text, out var q, formatProvider)) return q;
            throw new FormatException($"Unable to parse quantity from '{text}'.");
        }

        // Helper to find a unit by symbol or attempt to compose it from registered symbols.
        private bool TryGetUnitBySymbolOrCompose(string symbolExpression, out IUnit unit)
        {
            unit = null;
            if (string.IsNullOrWhiteSpace(symbolExpression)) return false;

            // direct lookup
            lock (_lock)
            {
                if (_bySymbol.TryGetValue(symbolExpression, out var direct))
                {
                    unit = direct;
                    return true;
                }
            }

            // Attempt to parse a simple fraction form like "m/s" or product "N·m" or "m·m"
            // Support a single '/', with multiplicative groups on numerator/denominator separated by '·' or '.' or '*'.
            string[] fracParts = symbolExpression.Split('/');
            string numeratorPart = fracParts[0].Trim();
            string denominatorPart = fracParts.Length > 1 ? fracParts[1].Trim() : null;

            string[] splitSymbols(string part)
            {
                if (string.IsNullOrEmpty(part)) return Array.Empty<string>();
                // accept '·', '.', '*', or whitespace as multipliers
                return part.Split(new[] { '·', '.', '*', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToArray();
            }

            var numSymbols = splitSymbols(numeratorPart);
            var denSymbols = denominatorPart != null ? splitSymbols(denominatorPart) : Array.Empty<string>();

            // Lookup each symbol and get units
            var numUnits = new List<IUnit>();
            var denUnits = new List<IUnit>();

            lock (_lock)
            {
                foreach (var s in numSymbols)
                {
                    if (!_bySymbol.TryGetValue(s, out var u)) return false;
                    numUnits.Add(u);
                }

                foreach (var s in denSymbols)
                {
                    if (!_bySymbol.TryGetValue(s, out var u)) return false;
                    denUnits.Add(u);
                }
            }

            // Compose: multiply all numerator units, then divide by all denominator units
            IUnit composed = null;

            if (numUnits.Count == 0 && denUnits.Count == 0) return false;

            // Start with first numerator unit (or dimensionless)
            composed = numUnits.Count > 0 ? numUnits[0] : null;
            for (int i = 1; i < numUnits.Count; i++)
            {
                composed = ComposeAndRegisterMultiply(composed, numUnits[i]);
            }

            for (int i = 0; i < denUnits.Count; i++)
            {
                if (composed == null)
                    composed = ComposeAndRegisterDivide(Unit.CreateLinear("one", "1", Dimension.Zero, factorToBase: 1.0), denUnits[i]); // dimensionless / unit
                else
                    composed = ComposeAndRegisterDivide(composed, denUnits[i]);
            }

            if (composed != null)
            {
                unit = composed;
                return true;
            }

            return false;
        }
    }
}