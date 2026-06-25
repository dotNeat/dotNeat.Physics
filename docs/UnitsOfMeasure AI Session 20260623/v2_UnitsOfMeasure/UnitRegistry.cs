using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Unit registry with thread-safe alias operations and events that include the full alias list.
    /// (Other members unchanged.)
    /// </summary>
    public sealed partial class UnitRegistry
    {
        // ... existing fields and members remain unchanged ...

        // Cached dimensionless unit for composing expressions like "1/s"
        private IUnit _dimensionlessUnit;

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

        // Try to parse a textual quantity like "12.34 m" or "0.75 m/s" using the units registered in this registry.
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
            if (!double.TryParse(numberPart, NumberStyles.Float | NumberStyles.AllowThousands, formatProvider, out var val))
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

        // Enhanced: supports tokens with ^exponent, e.g. m^2 or s^-1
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
                    if (!int.TryParse(expStr, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var e))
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
            var numUnits = new List<(IUnit unit, int exp)>();
            var denUnits = new List<(IUnit unit, int exp)>();

            lock (_lock)
            {
                foreach (var (sym, exp) in numFactors)
                {
                    // allow numeric '1' meaning dimensionless
                    if (sym == "1")
                    {
                        numUnits.Add((GetOrCreateDimensionless(), exp));
                        continue;
                    }
                    if (!_bySymbol.TryGetValue(sym, out var u)) return false;
                    numUnits.Add((u, exp));
                }

                foreach (var (sym, exp) in denFactors)
                {
                    if (sym == "1")
                    {
                        denUnits.Add((GetOrCreateDimensionless(), exp));
                        continue;
                    }
                    if (!_bySymbol.TryGetValue(sym, out var u)) return false;
                    denUnits.Add((u, exp));
                }
            }

            // Compose units: apply numerator exponents as multiplies, denominator exponents as divides
            IUnit composed = null;

            // handle numerator
            foreach (var (u, exp) in numUnits)
            {
                if (exp == 0) continue;
                var times = Math.Abs(exp);
                for (int i = 0; i < times; i++)
                {
                    if (composed == null)
                        composed = u;
                    else
                        composed = ComposeAndRegisterMultiply(composed, u);
                }
                // if exponent is negative in numerator, treat as division
                if (exp < 0)
                {
                    for (int i = 0; i < times; i++)
                        composed = ComposeAndRegisterDivide(composed, u);
                }
            }

            // handle denominator
            foreach (var (u, exp) in denUnits)
            {
                if (exp == 0) continue;
                var times = Math.Abs(exp);
                for (int i = 0; i < times; i++)
                {
                    if (composed == null)
                    {
                        // create dimensionless / u
                        var one = GetOrCreateDimensionless();
                        composed = ComposeAndRegisterDivide(one, u);
                    }
                    else
                    {
                        composed = ComposeAndRegisterDivide(composed, u);
                    }
                }
                // if exponent negative in denominator, that means multiply instead (e.g., /s^-2 => * s^2)
                if (exp < 0)
                {
                    // already handled by using positive exponent times and dividing above; but exp<0 implies multiply
                    // (Denominator exponent negative: effectively move to numerator)
                    // To support, perform multiplication times
                    for (int i = 0; i < times; i++)
                        composed = ComposeAndRegisterMultiply(composed, u);
                }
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