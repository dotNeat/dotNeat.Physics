using System;
using System.Collections.Generic;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Also caches composed units created by composition helpers.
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
            _bySymbol[unit.Symbol] = unit;
            _byName[unit.Name] = unit;
        }

        public bool TryGetBySymbol(string symbol, out IUnit unit) => _bySymbol.TryGetValue(symbol ?? string.Empty, out unit);
        public bool TryGetByName(string name, out IUnit unit) => _byName.TryGetValue(name ?? string.Empty, out unit);

        public IEnumerable<IUnit> AllUnits() => _bySymbol.Values;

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
    }
}