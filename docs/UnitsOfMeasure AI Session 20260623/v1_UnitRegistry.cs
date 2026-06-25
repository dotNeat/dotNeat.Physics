using System;
using System.Collections.Generic;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Thread-safety is minimal (reader-heavy scenarios are fine).
    /// </summary>
    public sealed class UnitRegistry
    {
        private readonly Dictionary<string, IUnit> _bySymbol = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IUnit> _byName = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);

        public void Register(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            _bySymbol[unit.Symbol] = unit;
            _byName[unit.Name] = unit;
        }

        public bool TryGetBySymbol(string symbol, out IUnit unit) => _bySymbol.TryGetValue(symbol ?? string.Empty, out unit);
        public bool TryGetByName(string name, out IUnit unit) => _byName.TryGetValue(name ?? string.Empty, out unit);

        public IEnumerable<IUnit> AllUnits() => _bySymbol.Values;
    }
}