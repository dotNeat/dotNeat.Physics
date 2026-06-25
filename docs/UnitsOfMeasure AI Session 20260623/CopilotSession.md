# Copilot Chat Conversation Export: Automatic delta unit registration in library

**User:** @akornich
**Thread URL:** https://github.com/copilot/c/6ab8a7cc-9fda-4665-bd21-22d28c8b1191

## @akornich

generate basic abstractions for units of measure library in C#

## Copilot

Here's a compact, practical starting set of C# abstractions for a Units-of-Measure library. It focuses on runtime-safe conversions, simple unit registration, and quantity arithmetic (add/sub with automatic conversion, scalar mul/div). It intentionally keeps dimension handling simple so it's easy to extend later (compile-time safety, compound dimensions, and source-generated types are next steps).

I'll generate the following files:
- Dimension.cs
- IUnit.cs
- Unit.cs
- UnitRegistry.cs
- Quantity.cs
- Program.cs (small usage/demo)

What I did: implemented a basic extensible Unit model (with customizable ToBase/FromBase conversions), a registry, and a Quantity struct with conversion-aware arithmetic. What's next: add compound-dimension algebra, compile-time-safe quantity types (generics/source generators), extended parsing/formatting, and comprehensive unit tests.

````csharp name=Dimension.cs
namespace UnitsOfMeasure
{
    /// <summary>
    /// Simple list of base dimension categories. Extend as needed.
    /// </summary>
    public enum DimensionType
    {
        None = 0,
        Length,
        Mass,
        Time,
        Temperature,
        ElectricCurrent,
        AmountOfSubstance,
        LuminousIntensity
    }
}
````
```csharp name=IUnit.cs
namespace UnitsOfMeasure
{
    /// <summary>
    /// Abstraction for a unit. Implementations must provide conversion to/from the repository's canonical base unit for the DimensionType.
    /// </summary>
    public interface IUnit
    {
        string Name { get; }
        string Symbol { get; }
        DimensionType Dimension { get; }

        /// <summary>
        /// Convert a value expressed in this unit into the base unit value for this dimension.
        /// </summary>
        double ToBase(double value);

        /// <summary>
        /// Convert a value expressed in the base unit for this dimension into this unit.
        /// </summary>
        double FromBase(double baseValue);
    }
}
``` 
```csharp name=Unit.cs
using System;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose unit implementation. Supports arbitrary conversion functions.
    /// For linear units you can use the convenience CreateLinear method.
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        public string Symbol { get; }
        public DimensionType Dimension { get; }

        private readonly Func<double, double> _toBase;
        private readonly Func<double, double> _fromBase;

        public Unit(string name, string symbol, DimensionType dimension, Func<double,double> toBase, Func<double,double> fromBase)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Symbol = symbol ?? throw new ArgumentNullException(nameof(symbol));
            Dimension = dimension;
            _toBase = toBase ?? throw new ArgumentNullException(nameof(toBase));
            _fromBase = fromBase ?? throw new ArgumentNullException(nameof(fromBase));
        }

        /// <summary>
        /// Linear conversion: base = value * factor + offset; inverse is (base - offset) / factor.
        /// For many units offset==0.
        /// </summary>
        public static Unit CreateLinear(string name, string symbol, DimensionType dimension, double factorToBase, double offsetToBase = 0.0)
        {
            Func<double,double> toBase = v => v * factorToBase + offsetToBase;
            Func<double,double> fromBase = b => (b - offsetToBase) / factorToBase;
            return new Unit(name, symbol, dimension, toBase, fromBase);
        }

        public double ToBase(double value) => _toBase(value);
        public double FromBase(double baseValue) => _fromBase(baseValue);

        public override string ToString() => Symbol;
    }
}
``` 
```csharp name=UnitRegistry.cs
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
``` 
```csharp name=Quantity.cs
using System;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Represents a numeric value paired with an IUnit.
    /// Basic arithmetic is supported: addition and subtraction require same dimension and automatically convert.
    /// Multiplication/division by scalars is supported.
    /// </summary>
    public readonly struct Quantity : IEquatable<Quantity>
    {
        public double Value { get; }
        public IUnit Unit { get; }

        public Quantity(double value, IUnit unit)
        {
            Unit = unit ?? throw new ArgumentNullException(nameof(unit));
            Value = value;
        }

        public DimensionType Dimension => Unit.Dimension;

        public Quantity ConvertTo(IUnit targetUnit)
        {
            if (targetUnit == null) throw new ArgumentNullException(nameof(targetUnit));
            if (targetUnit.Dimension != Dimension)
                throw new InvalidOperationException($"Cannot convert from {Dimension} to {targetUnit.Dimension}.");

            double baseValue = Unit.ToBase(Value);
            double targetValue = targetUnit.FromBase(baseValue);
            return new Quantity(targetValue, targetUnit);
        }

        public static Quantity operator +(Quantity a, Quantity b)
        {
            if (a.Unit.Dimension != b.Unit.Dimension) throw new InvalidOperationException("Cannot add quantities of different dimensions.");
            // convert b to a's unit
            var bInA = b.ConvertTo(a.Unit);
            return new Quantity(a.Value + bInA.Value, a.Unit);
        }

        public static Quantity operator -(Quantity a, Quantity b)
        {
            if (a.Unit.Dimension != b.Unit.Dimension) throw new InvalidOperationException("Cannot subtract quantities of different dimensions.");
            var bInA = b.ConvertTo(a.Unit);
            return new Quantity(a.Value - bInA.Value, a.Unit);
        }

        public static Quantity operator *(Quantity q, double scalar) => new Quantity(q.Value * scalar, q.Unit);
        public static Quantity operator *(double scalar, Quantity q) => q * scalar;
        public static Quantity operator /(Quantity q, double scalar) => new Quantity(q.Value / scalar, q.Unit);

        public override string ToString() => $"{Value} {Unit}";

        public bool Equals(Quantity other)
        {
            if (Unit.Dimension != other.Unit.Dimension) return false;
            var converted = other.ConvertTo(Unit);
            return Value.Equals(converted.Value);
        }

        public override bool Equals(object obj) => obj is Quantity q && Equals(q);
        public override int GetHashCode() => HashCode.Combine(Unit.Dimension, Math.Round(Value, 12));
    }
}
``` 
```csharp name=Program.cs
using System;
using UnitsOfMeasure;

class Program
{
    static void Main()
    {
        var registry = new UnitRegistry();

        // Length base unit: meter
        var meter = Unit.CreateLinear("meter", "m", DimensionType.Length, factorToBase: 1.0);
        var centimeter = Unit.CreateLinear("centimeter", "cm", DimensionType.Length, factorToBase: 0.01);
        var kilometer = Unit.CreateLinear("kilometer", "km", DimensionType.Length, factorToBase: 1000.0);

        registry.Register(meter);
        registry.Register(centimeter);
        registry.Register(kilometer);

        // Temperature (example with offset). Base for temperature in this registry is Kelvin.
        var kelvin = Unit.CreateLinear("kelvin", "K", DimensionType.Temperature, 1.0, 0.0);
        // Celsius: K = C + 273.15
        var celsius = new Unit("celsius", "°C", DimensionType.Temperature,
            toBase: c => c + 273.15,
            fromBase: k => k - 273.15);
        // Fahrenheit: K = (F - 32) * 5/9 + 273.15
        var fahrenheit = new Unit("fahrenheit", "°F", DimensionType.Temperature,
            toBase: f => (f - 32.0) * 5.0/9.0 + 273.15,
            fromBase: k => (k - 273.15) * 9.0/5.0 + 32.0);

        registry.Register(kelvin);
        registry.Register(celsius);
        registry.Register(fahrenheit);

        // Demo: adding lengths
        var a = new Quantity(2.0, meter);        // 2 m
        var b = new Quantity(30.0, centimeter); // 30 cm

        var sum = a + b; // b automatically converted to meters
        Console.WriteLine($"{a} + {b} = {sum}"); // expect 2.3 m

        // Convert to kilometers
        var sumKm = sum.ConvertTo(kilometer);
        Console.WriteLine($"= {sumKm}");

        // Temperature conversions
        var tC = new Quantity(25.0, celsius);
        var tF = tC.ConvertTo(fahrenheit);
        Console.WriteLine($"{tC} = {tF}");

        // Scalar multiplication
        var doubled = 2.0 * a;
        Console.WriteLine($"doubled: {doubled}");
    }
}
````

Notes and next steps
- Dimension algebra: currently DimensionType is an enum. If you need multiply/divide of quantities to produce compound dimensions (e.g., speed = length/time), you should implement a composable Dimension model (e.g., a vector of exponents, or a canonical string map) and propagate those during operations.
- Compile-time safety: for zero-cost, type-safe quantities consider generating strongly-typed Quantity<TUnit> types via source-generator or using generics + marker types (e.g., Quantity<Length>).
- Parsing/formatting: add a parse layer that handles values with symbols and culture; add IFormattable support.
- Performance: Quantity is a struct with double; depending on use, consider inlining, readonly struct, and avoiding allocations in hot paths.
- Testing: add unit tests for conversions (including edge-cases with offsets), arithmetic, and registry lookups.

If you want, I can:
- Add compound dimension support (Dimension vectors + unit multiplication/derived unit creation).
- Create strongly-typed compile-time safe Quantity<T> types with source-generator scaffolding.
- Add a NuGet-style API design (interfaces, DI registration) and unit tests.

Which extension would you like next?

## @akornich

Add compound dimension support 

## Copilot

Yes — I added compound-dimension support so quantities can be multiplied/divided to produce derived dimensions (e.g., speed = length / time) and derived units (e.g., m/s) for linear units. I implemented a Dimension type that stores integer exponents for the SI base dimensions, updated Unit to support composition when units are linear (no affine offsets), and added arithmetic operators on Quantity that produce composed units/dimensions.

What I changed and why
- Dimension: replaced the enum with a Dimension class that stores exponents (one int per base dimension). This allows addition/subtraction of exponents to represent multiplication/division of dimensions.
- Unit: retained general conversion functions, added explicit support for linear units with factor/offset, and added ComposeMultiply/ComposeDivide helper methods to create derived units when possible (both operands must be linear with zero offsets).
- Quantity: added multiplication and division between two quantities, producing a derived Quantity with combined dimension and (when possible) a derived Unit.
- Program: updated demo to show composing length/time into speed.

Notes / limitations
- Composed/derived units are only automatically created when both source units are linear with zero offsets (offset units such as Celsius are not supported for composition). If you need composition with affine units, we must implement a more-general algebraic converter (more complex).
- You can register derived units in the same registry if you want persistent lookups — currently derived units are created on the fly inside arithmetic.

Files (complete)

```csharp name=Dimension.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Represents an integer-exponent vector of base dimensions (SI-like).
    /// Index order: Length, Mass, Time, Temperature, ElectricCurrent, AmountOfSubstance, LuminousIntensity.
    /// Immutable.
    /// </summary>
    public sealed class Dimension : IEquatable<Dimension>
    {
        private static readonly string[] _baseNames = new[]
        {
            "L", // Length
            "M", // Mass
            "T", // Time
            "Θ", // Temperature
            "I", // Electric current
            "N", // Amount of substance
            "J"  // Luminous intensity
        };

        private readonly int[] _exponents;

        public int Rank => _exponents.Length;

        public Dimension(params int[] exponents)
        {
            if (exponents == null) throw new ArgumentNullException(nameof(exponents));
            if (exponents.Length != _baseNames.Length)
                throw new ArgumentException($"Expected { _baseNames.Length } exponents (one per base dimension).", nameof(exponents));
            _exponents = (int[])exponents.Clone();
        }

        public int Get(int index) => _exponents[index];

        public static Dimension Zero => new Dimension(new int[_baseNames.Length]);

        // Predefined base dimensions
        public static Dimension Length => FromIndex(0, 1);
        public static Dimension Mass => FromIndex(1, 1);
        public static Dimension Time => FromIndex(2, 1);
        public static Dimension Temperature => FromIndex(3, 1);
        public static Dimension ElectricCurrent => FromIndex(4, 1);
        public static Dimension AmountOfSubstance => FromIndex(5, 1);
        public static Dimension LuminousIntensity => FromIndex(6, 1);

        private static Dimension FromIndex(int idx, int power)
        {
            var arr = new int[_baseNames.Length];
            arr[idx] = power;
            return new Dimension(arr);
        }

        public Dimension Multiply(Dimension other)
        {
            var outArr = new int[_exponents.Length];
            for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] + other._exponents[i];
            return new Dimension(outArr);
        }

        public Dimension Divide(Dimension other)
        {
            var outArr = new int[_exponents.Length];
            for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] - other._exponents[i];
            return new Dimension(outArr);
        }

        public Dimension Pow(int power)
        {
            var outArr = new int[_exponents.Length];
            for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] * power;
            return new Dimension(outArr);
        }

        public bool IsDimensionless => _exponents.All(e => e == 0);

        public override string ToString()
        {
            var parts = new List<string>();
            for (int i = 0; i < _exponents.Length; i++)
            {
                int e = _exponents[i];
                if (e == 0) continue;
                parts.Add(e == 1 ? _baseNames[i] : $"{_baseNames[i]}^{e}");
            }
            return parts.Count == 0 ? "1" : string.Join("·", parts);
        }

        public bool Equals(Dimension other)
        {
            if (other == null) return false;
            for (int i = 0; i < _exponents.Length; i++) if (_exponents[i] != other._exponents[i]) return false;
            return true;
        }

        public override bool Equals(object obj) => Equals(obj as Dimension);
        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                foreach (var e in _exponents) h = h * 31 + e;
                return h;
            }
        }
    }
}
```

```csharp name=IUnit.cs
namespace UnitsOfMeasure
{
    /// <summary>
    /// Abstraction for a unit. Implementations must provide conversion to/from the canonical base for the unit's Dimension.
    /// </summary>
    public interface IUnit
    {
        string Name { get; }
        string Symbol { get; }
        Dimension Dimension { get; }

        /// <summary>
        /// Convert a value expressed in this unit into the base-unit numeric value for this dimension.
        /// </summary>
        double ToBase(double value);

        /// <summary>
        /// Convert a value expressed in the base unit for this dimension into this unit.
        /// </summary>
        double FromBase(double baseValue);
    }
}
```

```csharp name=Unit.cs
using System;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose Unit implementation. Supports linear units via CreateLinear and also arbitrary conversion functions.
    /// For automatic composition (derived units) we only support linear units that have zero offset (no affine part).
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        public string Symbol { get; }
        public Dimension Dimension { get; }

        private readonly Func<double, double> _toBase;
        private readonly Func<double, double> _fromBase;

        // Linear metadata (nullable when not linear)
        public bool IsLinear { get; }
        public double FactorToBase { get; } // base = value * FactorToBase + OffsetToBase
        public double OffsetToBase { get; }

        private Unit(string name, string symbol, Dimension dimension, Func<double, double> toBase, Func<double, double> fromBase, bool isLinear = false, double factor = 1.0, double offset = 0.0)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Symbol = symbol ?? throw new ArgumentNullException(nameof(symbol));
            Dimension = dimension ?? throw new ArgumentNullException(nameof(dimension));
            _toBase = toBase ?? throw new ArgumentNullException(nameof(toBase));
            _fromBase = fromBase ?? throw new ArgumentNullException(nameof(fromBase));
            IsLinear = isLinear;
            FactorToBase = factor;
            OffsetToBase = offset;
        }

        /// <summary>
        /// Create a linear unit: base = value * factorToBase + offsetToBase.
        /// offset is typically 0; non-zero offsets produce affine units (e.g., Celsius).
        /// </summary>
        public static Unit CreateLinear(string name, string symbol, Dimension dimension, double factorToBase, double offsetToBase = 0.0)
        {
            Func<double, double> toBase = v => v * factorToBase + offsetToBase;
            Func<double, double> fromBase = b => (b - offsetToBase) / factorToBase;
            return new Unit(name, symbol, dimension, toBase, fromBase, isLinear: true, factor: factorToBase, offset: offsetToBase);
        }

        /// <summary>
        /// Create a custom unit with arbitrary conversion functions.
        /// </summary>
        public static Unit CreateCustom(string name, string symbol, Dimension dimension, Func<double, double> toBase, Func<double, double> fromBase)
        {
            return new Unit(name, symbol, dimension, toBase, fromBase, isLinear: false, factor: double.NaN, offset: double.NaN);
        }

        public double ToBase(double value) => _toBase(value);
        public double FromBase(double baseValue) => _fromBase(baseValue);

        public override string ToString() => Symbol;

        /// <summary>
        /// Compose two units by multiplication (derived unit). Only supported when both units are linear and have zero offsets.
        /// </summary>
        public static Unit ComposeMultiply(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));

            if (!(a is Unit ua) || !(b is Unit ub))
                throw new NotSupportedException("Composition is supported only for Unit instances created via this type.");

            if (!ua.IsLinear || !ub.IsLinear)
                throw new NotSupportedException("Both units must be linear to compose (no arbitrary conversion functions).");

            if (!IsZeroOffset(ua) || !IsZeroOffset(ub))
                throw new NotSupportedException("Composition currently requires zero offsets (affine units are not supported for composition).");

            var composedDim = ua.Dimension.Multiply(ub.Dimension);
            var factor = ua.FactorToBase * ub.FactorToBase;
            var composedName = name ?? $"{ua.Name}*{ub.Name}";
            var composedSymbol = symbol ?? $"{ua.Symbol}·{ub.Symbol}";

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

        /// <summary>
        /// Compose two units by division a / b. Same constraints as ComposeMultiply.
        /// </summary>
        public static Unit ComposeDivide(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));

            if (!(a is Unit ua) || !(b is Unit ub))
                throw new NotSupportedException("Composition is supported only for Unit instances created via this type.");

            if (!ua.IsLinear || !ub.IsLinear)
                throw new NotSupportedException("Both units must be linear to compose.");

            if (!IsZeroOffset(ua) || !IsZeroOffset(ub))
                throw new NotSupportedException("Composition currently requires zero offsets (affine units are not supported for composition).");

            var composedDim = ua.Dimension.Divide(ub.Dimension);
            var factor = ua.FactorToBase / ub.FactorToBase;
            var composedName = name ?? $"{ua.Name}/{ub.Name}";
            var composedSymbol = symbol ?? $"{ua.Symbol}/{ub.Symbol}";

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

        private static bool IsZeroOffset(Unit u) => u.OffsetToBase == 0.0;
    }
}
```

```csharp name=Quantity.cs
using System;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Represents a numeric value paired with an IUnit.
    /// Arithmetic:
    /// - Addition/Subtraction: dimensions must match.
    /// - Multiplication/Division by scalar: preserves unit.
    /// - Multiplication/Division between quantities: produces a quantity with combined Dimension and (when possible) a composed Unit.
    /// </summary>
    public readonly struct Quantity : IEquatable<Quantity>
    {
        public double Value { get; }
        public IUnit Unit { get; }

        public Quantity(double value, IUnit unit)
        {
            Unit = unit ?? throw new ArgumentNullException(nameof(unit));
            Value = value;
        }

        public Dimension Dimension => Unit.Dimension;

        public Quantity ConvertTo(IUnit targetUnit)
        {
            if (targetUnit == null) throw new ArgumentNullException(nameof(targetUnit));
            if (!targetUnit.Dimension.Equals(Dimension))
                throw new InvalidOperationException($"Cannot convert from {Dimension} to {targetUnit.Dimension}.");

            double baseValue = Unit.ToBase(Value);
            double targetValue = targetUnit.FromBase(baseValue);
            return new Quantity(targetValue, targetUnit);
        }

        public static Quantity operator +(Quantity a, Quantity b)
        {
            if (!a.Unit.Dimension.Equals(b.Unit.Dimension)) throw new InvalidOperationException("Cannot add quantities of different dimensions.");
            var bInA = b.ConvertTo(a.Unit);
            return new Quantity(a.Value + bInA.Value, a.Unit);
        }

        public static Quantity operator -(Quantity a, Quantity b)
        {
            if (!a.Unit.Dimension.Equals(b.Unit.Dimension)) throw new InvalidOperationException("Cannot subtract quantities of different dimensions.");
            var bInA = b.ConvertTo(a.Unit);
            return new Quantity(a.Value - bInA.Value, a.Unit);
        }

        public static Quantity operator *(Quantity q, double scalar) => new Quantity(q.Value * scalar, q.Unit);
        public static Quantity operator *(double scalar, Quantity q) => q * scalar;
        public static Quantity operator /(Quantity q, double scalar) => new Quantity(q.Value / scalar, q.Unit);

        // Quantity * Quantity => Combined dimension and (when possible) composed unit
        public static Quantity operator *(Quantity a, Quantity b)
        {
            // try to compose units when possible
            IUnit composedUnit = null;
            try
            {
                composedUnit = Unit.ComposeMultiply(a.Unit, b.Unit);
            }
            catch (NotSupportedException)
            {
                // fallback: dimension-only unit (dimension vector but no conversion functions).
                // We create a custom unit that maps ToBase/FromBase using the multiplicative base-factors if possible,
                // otherwise we throw. For now, rethrow to keep behavior explicit.
                throw;
            }

            return new Quantity(a.Value * b.Value, composedUnit);
        }

        // Quantity / Quantity => Combined dimension and (when possible) composed unit
        public static Quantity operator /(Quantity a, Quantity b)
        {
            IUnit composedUnit = null;
            try
            {
                composedUnit = Unit.ComposeDivide(a.Unit, b.Unit);
            }
            catch (NotSupportedException)
            {
                throw;
            }

            return new Quantity(a.Value / b.Value, composedUnit);
        }

        public override string ToString() => $"{Value} {Unit}";

        public bool Equals(Quantity other)
        {
            if (!Unit.Dimension.Equals(other.Unit.Dimension)) return false;
            var converted = other.ConvertTo(Unit);
            return Value.Equals(converted.Value);
        }

        public override bool Equals(object obj) => obj is Quantity q && Equals(q);
        public override int GetHashCode() => HashCode.Combine(Unit.Dimension, Math.Round(Value, 12));
    }
}
```

```csharp name=UnitRegistry.cs
using System;
using System.Collections.Generic;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units.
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
```

```csharp name=Program.cs
using System;
using UnitsOfMeasure;

class Program
{
    static void Main()
    {
        var registry = new UnitRegistry();

        // Base: meter (Length)
        var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
        var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);
        var kilometer = Unit.CreateLinear("kilometer", "km", Dimension.Length, factorToBase: 1000.0);

        // Base: second (Time)
        var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);
        var minute = Unit.CreateLinear("minute", "min", Dimension.Time, factorToBase: 60.0);

        registry.Register(meter);
        registry.Register(centimeter);
        registry.Register(kilometer);
        registry.Register(second);
        registry.Register(minute);

        var distance = new Quantity(150.0, centimeter); // 150 cm
        var duration = new Quantity(2.0, second);       // 2 s

        // Convert distance to meters and add
        var dInM = distance.ConvertTo(meter);
        Console.WriteLine($"{distance} = {dInM}");

        // Multiply/divide: speed = distance / time
        var speed = distance / duration; // derived unit: cm/s represented as composed unit
        Console.WriteLine($"speed: {speed}"); // prints value and composed unit symbol like "cm/s"

        // Convert speed to m/s
        var meterPerSecondUnit = Unit.ComposeDivide(meter, second, name: "meter per second", symbol: "m/s");
        var speedInMS = speed.ConvertTo(meterPerSecondUnit);
        Console.WriteLine($"speed = {speedInMS}");

        // Multiply two quantities -> e.g., area = length * length
        var l1 = new Quantity(2.0, meter);
        var l2 = new Quantity(3.0, meter);
        var area = l1 * l2; // should be 6 m·m (derived unit with dimension L^2)
        Console.WriteLine($"area: {area} (dimension {area.Unit.Dimension})");
    }
}
```

What I did next / suggestions
- If you want composed units to be registered and findable by symbol/name, I can add UnitRegistry methods to register derived units (Compose+Register).
- I can relax the composition constraints to support affine units in certain patterns (requires doing algebra on conversions).
- I can implement formatting/parsing for dimension strings (e.g., pretty-printing units with powers) and implement unit simplification (e.g., m·m -> m^2).
- I can add unit tests that verify dimension algebra (multiplication, division, pow) and composed unit conversion.

Would you like me to:
- Add automatic registration of composed units into the registry,
- Implement pretty printing and simplification (e.g., combine repeated base symbols into exponents),
- Or extend composition to support some affine cases (e.g., temperature cannot be multiplied/divided normally — exclude)?

## @akornich

extend composition to support some affine cases, implement pretty printing and simplification, add automatic registration of composed units into the registry

## Copilot

Done — I extended unit composition to:

- support affine units in common arithmetic patterns by using their "delta" (difference) form for composition (so Celsius / second -> Δ°C/s),
- implement pretty printing and symbol simplification (e.g., m·m -> m^2, a/b -> a/b with numerator/denominator grouping),
- and automatically register composed units in a registry cache so derived units are reusable and discoverable.

Below are the updated files. The core ideas:
- An affine (offset) linear unit can be used for composition by switching to its zero-offset delta variant (differences behave linearly). This is safe for multiplication/division of quantities that implicitly treat temperature values as deltas; it prevents incorrect composition when an affine unit can't be turned into a consistent linear delta.
- Composed unit symbols are simplified by collecting symbol exponents and rendering numerator and denominator groups (exponents >1 show as ^N).
- UnitRegistry caches composed units and exposes ComposeAndRegisterMultiply / ComposeAndRegisterDivide so composed units are created once and registered automatically. Quantity arithmetic uses UnitRegistry.Default so composed units are created+registered automatically.

If you want a different symbol for delta units (e.g., "d°C" instead of "Δ°C") or stricter rules about when affine units are allowed, tell me and I’ll adjust.

Files:

```csharp name=Dimension.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Represents an integer-exponent vector of base dimensions (SI-like).
    /// Index order: Length, Mass, Time, Temperature, ElectricCurrent, AmountOfSubstance, LuminousIntensity.
    /// Immutable.
    /// </summary>
    public sealed class Dimension : IEquatable<Dimension>
    {
        private static readonly string[] _baseNames = new[]
        {
            "L", // Length
            "M", // Mass
            "T", // Time
            "Θ", // Temperature
            "I", // Electric current
            "N", // Amount of substance
            "J"  // Luminous intensity
        };

        private readonly int[] _exponents;

        public int Rank => _exponents.Length;

        public Dimension(params int[] exponents)
        {
            if (exponents == null) throw new ArgumentNullException(nameof(exponents));
            if (exponents.Length != _baseNames.Length)
                throw new ArgumentException($"Expected { _baseNames.Length } exponents (one per base dimension).", nameof(exponents));
            _exponents = (int[])exponents.Clone();
        }

        public int Get(int index) => _exponents[index];

        public static Dimension Zero => new Dimension(new int[_baseNames.Length]);

        // Predefined base dimensions
        public static Dimension Length => FromIndex(0, 1);
        public static Dimension Mass => FromIndex(1, 1);
        public static Dimension Time => FromIndex(2, 1);
        public static Dimension Temperature => FromIndex(3, 1);
        public static Dimension ElectricCurrent => FromIndex(4, 1);
        public static Dimension AmountOfSubstance => FromIndex(5, 1);
        public static Dimension LuminousIntensity => FromIndex(6, 1);

        private static Dimension FromIndex(int idx, int power)
        {
            var arr = new int[_baseNames.Length];
            arr[idx] = power;
            return new Dimension(arr);
        }

        public Dimension Multiply(Dimension other)
        {
            var outArr = new int[_exponents.Length];
            for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] + other._exponents[i];
            return new Dimension(outArr);
        }

        public Dimension Divide(Dimension other)
        {
            var outArr = new int[_exponents.Length];
            for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] - other._exponents[i];
            return new Dimension(outArr);
        }

        public Dimension Pow(int power)
        {
            var outArr = new int[_exponents.Length];
            for (int i = 0; i < outArr.Length; i++) outArr[i] = _exponents[i] * power;
            return new Dimension(outArr);
        }

        public bool IsDimensionless => _exponents.All(e => e == 0);

        public override string ToString()
        {
            var parts = new List<string>();
            for (int i = 0; i < _exponents.Length; i++)
            {
                int e = _exponents[i];
                if (e == 0) continue;
                parts.Add(e == 1 ? _baseNames[i] : $"{_baseNames[i]}^{e}");
            }
            return parts.Count == 0 ? "1" : string.Join("·", parts);
        }

        public bool Equals(Dimension other)
        {
            if (other == null) return false;
            for (int i = 0; i < _exponents.Length; i++) if (_exponents[i] != other._exponents[i]) return false;
            return true;
        }

        public override bool Equals(object obj) => Equals(obj as Dimension);
        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                foreach (var e in _exponents) h = h * 31 + e;
                return h;
            }
        }
    }
}
```

```csharp name=IUnit.cs
namespace UnitsOfMeasure
{
    /// <summary>
    /// Abstraction for a unit. Implementations must provide conversion to/from the canonical base for the unit's Dimension.
    /// </summary>
    public interface IUnit
    {
        string Name { get; }
        string Symbol { get; }
        Dimension Dimension { get; }

        /// <summary>
        /// Convert a value expressed in this unit into the base-unit numeric value for this dimension.
        /// </summary>
        double ToBase(double value);

        /// <summary>
        /// Convert a value expressed in the base unit for this dimension into this unit.
        /// </summary>
        double FromBase(double baseValue);
    }
}
```

```csharp name=Unit.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose Unit implementation. Supports linear units via CreateLinear and also arbitrary conversion functions.
    /// For automatic composition (derived units) we support linear units and affine -> delta conversion.
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        public string Symbol { get; }
        public Dimension Dimension { get; }

        private readonly Func<double, double> _toBase;
        private readonly Func<double, double> _fromBase;

        // Linear metadata (valid when IsLinear == true)
        public bool IsLinear { get; }
        public double FactorToBase { get; } // base = value * FactorToBase + OffsetToBase
        public double OffsetToBase { get; }

        private Unit(string name, string symbol, Dimension dimension, Func<double, double> toBase, Func<double, double> fromBase, bool isLinear = false, double factor = 1.0, double offset = 0.0)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Symbol = symbol ?? throw new ArgumentNullException(nameof(symbol));
            Dimension = dimension ?? throw new ArgumentNullException(nameof(dimension));
            _toBase = toBase ?? throw new ArgumentNullException(nameof(toBase));
            _fromBase = fromBase ?? throw new ArgumentNullException(nameof(fromBase));
            IsLinear = isLinear;
            FactorToBase = factor;
            OffsetToBase = offset;
        }

        /// <summary>
        /// Create a linear unit: base = value * factorToBase + offsetToBase.
        /// offset is typically 0; non-zero offsets produce affine units (e.g., Celsius).
        /// </summary>
        public static Unit CreateLinear(string name, string symbol, Dimension dimension, double factorToBase, double offsetToBase = 0.0)
        {
            Func<double, double> toBase = v => v * factorToBase + offsetToBase;
            Func<double, double> fromBase = b => (b - offsetToBase) / factorToBase;
            return new Unit(name, symbol, dimension, toBase, fromBase, isLinear: true, factor: factorToBase, offset: offsetToBase);
        }

        /// <summary>
        /// Create a custom unit with arbitrary conversion functions.
        /// </summary>
        public static Unit CreateCustom(string name, string symbol, Dimension dimension, Func<double, double> toBase, Func<double, double> fromBase)
        {
            return new Unit(name, symbol, dimension, toBase, fromBase, isLinear: false, factor: double.NaN, offset: double.NaN);
        }

        public double ToBase(double value) => _toBase(value);
        public double FromBase(double baseValue) => _fromBase(baseValue);

        public override string ToString() => Symbol;

        public bool IsAffine => IsLinear && OffsetToBase != 0.0;

        /// <summary>
        /// Return a delta (difference) variant of this unit: same factor, zero offset.
        /// For affine units (e.g., Celsius), deltas use the same multiplicative factor but no offset.
        /// If the unit is already zero-offset, returns this.
        /// </summary>
        public Unit AsDeltaUnit()
        {
            if (!IsLinear) throw new NotSupportedException("Delta variant is only defined for linear units.");
            if (OffsetToBase == 0.0) return this;
            var deltaName = $"Δ{this.Name}";
            var deltaSymbol = $"Δ{this.Symbol}";
            // delta has same factor, but zero offset
            return CreateLinear(deltaName, deltaSymbol, this.Dimension, this.FactorToBase, 0.0);
        }

        /// <summary>
        /// Compose two units by multiplication (derived unit). This will accept affine units by converting them to their delta variants.
        /// Only supported when both (possibly delta-converted) units are linear.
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
            var composedSymbol = symbol ?? SimplifySymbolsForCompose(new[] { ua.Symbol, ub.Symbol }, null);

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

        /// <summary>
        /// Compose two units by division a / b. This will accept affine units by converting them to their delta variants.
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
                throw new NotSupportedException("Both units must be linear to compose (no arbitrary conversion functions).");

            var composedDim = ua.Dimension.Divide(ub.Dimension);
            var factor = ua.FactorToBase / ub.FactorToBase;
            var composedName = name ?? $"{ua.Name}/{ub.Name}";
            var composedSymbol = symbol ?? SimplifySymbolsForCompose(new[] { ua.Symbol }, new[] { ub.Symbol });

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
            void add(IEnumerator<string> en, int delta)
            {
                while (en.MoveNext())
                {
                    var s = en.Current ?? string.Empty;
                    if (!exps.TryGetValue(s, out var cur)) cur = 0;
                    exps[s] = cur + delta;
                }
            }

            if (numerators != null) add(numerators.GetEnumerator(), +1);
            if (denominators != null) add(denominators.GetEnumerator(), -1);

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
```

```csharp name=UnitRegistry.cs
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
```

```csharp name=Quantity.cs
using System;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Represents a numeric value paired with an IUnit.
    /// Arithmetic:
    /// - Addition/Subtraction: dimensions must match.
    /// - Multiplication/Division by scalar: preserves unit.
    /// - Multiplication/Division between quantities: produces a quantity with combined Dimension and (when possible) a composed Unit registered in UnitRegistry.Default.
    /// </summary>
    public readonly struct Quantity : IEquatable<Quantity>
    {
        public double Value { get; }
        public IUnit Unit { get; }

        public Quantity(double value, IUnit unit)
        {
            Unit = unit ?? throw new ArgumentNullException(nameof(unit));
            Value = value;
        }

        public Dimension Dimension => Unit.Dimension;

        public Quantity ConvertTo(IUnit targetUnit)
        {
            if (targetUnit == null) throw new ArgumentNullException(nameof(targetUnit));
            if (!targetUnit.Dimension.Equals(Dimension))
                throw new InvalidOperationException($"Cannot convert from {Dimension} to {targetUnit.Dimension}.");

            double baseValue = Unit.ToBase(Value);
            double targetValue = targetUnit.FromBase(baseValue);
            return new Quantity(targetValue, targetUnit);
        }

        public static Quantity operator +(Quantity a, Quantity b)
        {
            if (!a.Unit.Dimension.Equals(b.Unit.Dimension)) throw new InvalidOperationException("Cannot add quantities of different dimensions.");
            var bInA = b.ConvertTo(a.Unit);
            return new Quantity(a.Value + bInA.Value, a.Unit);
        }

        public static Quantity operator -(Quantity a, Quantity b)
        {
            if (!a.Unit.Dimension.Equals(b.Unit.Dimension)) throw new InvalidOperationException("Cannot subtract quantities of different dimensions.");
            var bInA = b.ConvertTo(a.Unit);
            return new Quantity(a.Value - bInA.Value, a.Unit);
        }

        public static Quantity operator *(Quantity q, double scalar) => new Quantity(q.Value * scalar, q.Unit);
        public static Quantity operator *(double scalar, Quantity q) => q * scalar;
        public static Quantity operator /(Quantity q, double scalar) => new Quantity(q.Value / scalar, q.Unit);

        // Quantity * Quantity => Combined dimension and (when possible) composed unit (registered)
        public static Quantity operator *(Quantity a, Quantity b)
        {
            try
            {
                var composedUnit = UnitRegistry.Default.ComposeAndRegisterMultiply(a.Unit, b.Unit);
                return new Quantity(a.Value * b.Value, composedUnit);
            }
            catch (NotSupportedException ex)
            {
                throw new InvalidOperationException("Unable to compose units for multiplication.", ex);
            }
        }

        // Quantity / Quantity => Combined dimension and (when possible) composed unit (registered)
        public static Quantity operator /(Quantity a, Quantity b)
        {
            try
            {
                var composedUnit = UnitRegistry.Default.ComposeAndRegisterDivide(a.Unit, b.Unit);
                return new Quantity(a.Value / b.Value, composedUnit);
            }
            catch (NotSupportedException ex)
            {
                throw new InvalidOperationException("Unable to compose units for division.", ex);
            }
        }

        public override string ToString() => $"{Value} {Unit}";

        public bool Equals(Quantity other)
        {
            if (!Unit.Dimension.Equals(other.Unit.Dimension)) return false;
            var converted = other.ConvertTo(Unit);
            return Value.Equals(converted.Value);
        }

        public override bool Equals(object obj) => obj is Quantity q && Equals(q);
        public override int GetHashCode() => HashCode.Combine(Unit.Dimension, Math.Round(Value, 12));
    }
}
```

```csharp name=Program.cs
using System;
using UnitsOfMeasure;

class Program
{
    static void Main()
    {
        var registry = UnitRegistry.Default;

        // Length base unit: meter
        var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
        var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);
        var kilometer = Unit.CreateLinear("kilometer", "km", Dimension.Length, factorToBase: 1000.0);

        // Time
        var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);
        var minute = Unit.CreateLinear("minute", "min", Dimension.Time, factorToBase: 60.0);

        registry.Register(meter);
        registry.Register(centimeter);
        registry.Register(kilometer);
        registry.Register(second);
        registry.Register(minute);

        // Temperature: use CreateLinear with factor and offset to model Kelvin base.
        var kelvin = Unit.CreateLinear("kelvin", "K", Dimension.Temperature, factorToBase: 1.0, offsetToBase: 0.0);
        var celsius = Unit.CreateLinear("celsius", "°C", Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);
        // Fahrenheit: factor = 5/9, offset = 273.15 - 32*(5/9)
        var fahrenheit = Unit.CreateLinear(
            "fahrenheit", "°F", Dimension.Temperature,
            factorToBase: 5.0 / 9.0,
            offsetToBase: 273.15 - 32.0 * (5.0 / 9.0));

        registry.Register(kelvin);
        registry.Register(celsius);
        registry.Register(fahrenheit);

        // Demonstrations
        var distance = new Quantity(150.0, centimeter); // 150 cm
        var duration = new Quantity(2.0, second);       // 2 s

        var dInM = distance.ConvertTo(meter);
        Console.WriteLine($"{distance} = {dInM}"); // shows 1.5 m

        // Multiply/divide: speed = distance / time
        // This composes cm/s and registers a composed unit symbol like "cm/s"
        var speed = distance / duration;
        Console.WriteLine($"speed: {speed} (dimension: {speed.Unit.Dimension})");

        // Convert speed to m/s - we create/register the m/s composed unit explicitly and convert
        var mPerS = registry.ComposeAndRegisterDivide(meter, second, name: "meter per second", symbol: "m/s");
        var speedInMS = speed.ConvertTo(mPerS);
        Console.WriteLine($"speed = {speedInMS}");

        // Multiply lengths -> area (unit symbol simplified as m^2)
        var l1 = new Quantity(2.0, meter);
        var l2 = new Quantity(3.0, meter);
        var area = l1 * l2; // should be 6 m^2 (unit symbol printed as m^2)
        Console.WriteLine($"area: {area} (dimension {area.Unit.Dimension})");

        // Affine composition example:
        // Using Celsius in composition will automatically use its delta form Δ°C (zero-offset) so it composes.
        // Example: Δ°C per second (temperature rate) from 10 °C change over 2 seconds
        var tempChange = new Quantity(10.0, celsius); // 10 °C (absolute, but we'll interpret as a delta here)
        var deltaTemp = new Quantity(10.0, (celsius as Unit).AsDeltaUnit()); // explicitly a delta
        var tempRate = deltaTemp / duration; // unit should be Δ°C/s
        Console.WriteLine($"temp rate: {tempRate} (unit symbol: {tempRate.Unit.Symbol})");

        // If you do temp/second where temp uses an affine unit, the registry/composer will automatically use the delta variant.
        var autoTempRate = (new Quantity(10.0, celsius)) / duration; // uses Δ°C/s behind the scenes
        Console.WriteLine($"auto temp rate: {autoTempRate} (unit symbol: {autoTempRate.Unit.Symbol})");
    }
}
```

Notes, caveats, and next steps
- Affine units: composition uses delta variants (Δ prefix). This is safe when you intend to work with temperature differences (rates, products with other quantities). It does not change conversions of absolute temperature values — ConvertTo still respects offsets. If you want to forbid composing affine units silently, I can make this opt-in or throw unless you explicitly request delta form.
- Symbol rules: the symbol simplifier uses symbol equality for combining exponents. If you want canonical symbol mapping per-dimension (so that meter and m are always treated the same even if different aliases exist), we should normalize aliases at registration-time or maintain a canonical base symbol per dimension.
- Registration: composed units are cached in UnitRegistry.Default. If you prefer no global shared registry, remove UnitRegistry.Default and pass a registry explicitly to composition operations.
- Formatting: I used Δ prefix for delta symbols; changeable to "d" or other representation as needed.
- Testing: I recommend unit tests for composition paths, especially around affine units and round-trip conversions.

Would you like me to:
- Add explicit methods to create and register delta units automatically at registration time?
- Add unit tests and CI for these behaviors?
- Provide a NuGet-ready API surface with interfaces for plug-in composition rules?

Which would you like next?

## @akornich

Add explicit methods to create and register delta units automatically at registration time

## Copilot

Done — I updated the registry so that affine (offset) linear units automatically get a delta (zero-offset) variant created and registered when you call Register. I also added explicit helper methods to create/lookup delta units programmatically.

What I changed and why
- UnitRegistry.Register now detects affine linear units (e.g., Celsius), creates their delta variant (Δ°C) using Unit.AsDeltaUnit(), and registers it if a delta isn't already present. This makes delta units available for composition and conversion without you needing to remember to register them.
- Added EnsureDeltaRegistered and TryGetDelta helper methods to create/lookup delta units explicitly and return the delta unit (or the original if it was already zero-offset).
- Left Unit.AsDeltaUnit as the single place that constructs delta variants; registry reuses it. Composition code already uses delta variants internally, so this makes composed units consistent and discoverable.
- Updated the demo (Program.cs) to show that delta units are now automatically registered.

Updated files

```csharp name=UnitRegistry.cs
using System;
using System.Collections.Generic;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Also caches composed units created by composition helpers.
    /// When an affine (offset) linear unit is registered, a delta variant (zero-offset) is created and registered automatically.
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

            // Register primary unit (overwrite any previous mapping for same symbol/name).
            _bySymbol[unit.Symbol] = unit;
            _byName[unit.Name] = unit;

            // If the unit is an affine linear unit, automatically create and register its delta variant (zero-offset).
            if (unit is Unit u && u.IsAffine)
            {
                var delta = u.AsDeltaUnit();

                // Avoid overwriting existing registrations for the delta symbol/name.
                if (!_bySymbol.ContainsKey(delta.Symbol) && !_byName.ContainsKey(delta.Name))
                {
                    _bySymbol[delta.Symbol] = delta;
                    _byName[delta.Name] = delta;
                }
            }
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

        /// <summary>
        /// Ensure the delta (zero-offset) variant of the given unit is registered and return it.
        /// If the unit is not affine, returns the unit itself.
        /// </summary>
        public IUnit EnsureDeltaRegistered(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));

            if (!(unit is Unit u)) return unit;
            if (!u.IsAffine) return unit;

            var delta = u.AsDeltaUnit();

            // If a unit with the delta symbol already exists and matches dimension, return that one.
            if (_bySymbol.TryGetValue(delta.Symbol, out var existingBySymbol) && existingBySymbol.Dimension.Equals(delta.Dimension))
                return existingBySymbol;

            if (_byName.TryGetValue(delta.Name, out var existingByName) && existingByName.Dimension.Equals(delta.Dimension))
                return existingByName;

            // Otherwise register the delta variant.
            _bySymbol[delta.Symbol] = delta;
            _byName[delta.Name] = delta;
            return delta;
        }

        /// <summary>
        /// Try to get the delta variant for a unit. If the unit is not affine, returns the unit itself.
        /// Returns true if a (possibly created) delta unit is available.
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

            // Look up by symbol first (Δ prefix), then name.
            var candidateSymbol = $"Δ{u.Symbol}";
            if (_bySymbol.TryGetValue(candidateSymbol, out var found))
            {
                delta = found;
                return true;
            }

            var candidateName = $"Δ{u.Name}";
            if (_byName.TryGetValue(candidateName, out found))
            {
                delta = found;
                return true;
            }

            // Not present yet; create & register
            delta = EnsureDeltaRegistered(unit);
            return delta != null;
        }
    }
}
```

```csharp name=Program.cs
using System;
using UnitsOfMeasure;

class Program
{
    static void Main()
    {
        var registry = UnitRegistry.Default;

        // Register basic units
        var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
        var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);

        // Temperature: Kelvin base, Celsius affine (offset)
        var kelvin = Unit.CreateLinear("kelvin", "K", Dimension.Temperature, factorToBase: 1.0, offsetToBase: 0.0);
        var celsius = Unit.CreateLinear("celsius", "°C", Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);

        registry.Register(meter);
        registry.Register(second);
        registry.Register(kelvin);

        // Registering Celsius will now also register Δ°C automatically
        registry.Register(celsius);

        // Confirm that delta unit exists
        if (registry.TryGetBySymbol("Δ°C", out var deltaC))
        {
            Console.WriteLine($"Delta unit auto-registered: {deltaC.Name} ({deltaC.Symbol}) dimension: {deltaC.Dimension}");
        }
        else
        {
            Console.WriteLine("Delta unit not found.");
        }

        // Demonstrate using the registry helper
        var found = registry.EnsureDeltaRegistered(celsius);
        Console.WriteLine($"EnsureDeltaRegistered returned: {found.Name} ({found.Symbol})");

        // Use delta in composition: temperature change per second (Δ°C/s)
        var change = new Quantity(10.0, (celsius as Unit).AsDeltaUnit()); // explicitly delta
        var duration = new Quantity(2.0, second);
        var tempRate = change / duration; // unit is Δ°C/s and was registered with registry during composition
        Console.WriteLine($"tempRate: {tempRate.Value} {tempRate.Unit.Symbol}");
    }
}
```

Notes, caveats, and next steps
- The registry creates delta unit names/symbols by prefixing "Δ" to the original name/symbol. If you prefer another convention (e.g., "d" or "delta-" prefix) I can change it easily.
- If you want alias management (e.g., multiple symbols mapped to the same unit), we should add explicit alias registration to avoid symbol collisions and make symbol normalization deterministic.
- I recommend adding unit tests that:
  - Register affine units and assert delta variants are present,
  - Verify composition uses registered delta units,
  - Verify repeated Register calls don't overwrite existing delta variants unexpectedly.

Would you like me to:
- Add alias support so a unit can have multiple symbols (e.g., "degC" and "°C") and delta registration uses canonical symbol,
- Add unit tests and a small test project,
- Or change the delta naming convention (e.g., use "d" instead of "Δ")?

## @akornich

Add alias support so a unit can have multiple symbols 

## Copilot

Done — I added alias support so units can have multiple symbols, updated the unit creation APIs to accept multiple symbols, and extended the registry to register and look up all aliases. I also kept backward-compatible single-symbol overloads and ensured delta variants are registered for all aliases.

What I changed and why (short)
- IUnit: added Symbols (IReadOnlyList<string>) to expose all symbols; Symbol remains the primary symbol (first in the list).
- Unit: accepts multiple symbols at construction; primary symbol is Symbols[0]. AsDeltaUnit produces delta variants for every symbol.
- Unit.CreateLinear/CreateCustom: new overloads that accept IEnumerable<string> symbols, plus the original single-symbol overloads that forward to the new overloads.
- UnitRegistry.Register: registers all aliases for a unit and verifies conflicts; automatically registers delta variants for all aliases when applicable.
- UnitRegistry.AddAlias: helper to add extra aliases after registration.
- Program: demo shows creating units with aliases, auto-registration of delta variants, and alias lookups.

Updated files (complete)

```csharp name=IUnit.cs
using System.Collections.Generic;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Abstraction for a unit. Implementations must provide conversion to/from the canonical base for the unit's Dimension.
    /// Symbol remains the primary symbol (first of Symbols).
    /// </summary>
    public interface IUnit
    {
        string Name { get; }
        /// <summary>
        /// Primary symbol (first alias).
        /// </summary>
        string Symbol { get; }

        /// <summary>
        /// All registered symbols/aliases for this unit (primary symbol is Symbols[0]).
        /// </summary>
        IReadOnlyList<string> Symbols { get; }

        Dimension Dimension { get; }

        /// <summary>
        /// Convert a value expressed in this unit into the base-unit numeric value for this dimension.
        /// </summary>
        double ToBase(double value);

        /// <summary>
        /// Convert a value expressed in the base unit for this dimension into this unit.
        /// </summary>
        double FromBase(double baseValue);
    }
}
```

```csharp name=Unit.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose Unit implementation. Supports linear units via CreateLinear and also arbitrary conversion functions.
    /// Symbols/aliases are supported; the first symbol is treated as the primary one.
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        public IReadOnlyList<string> Symbols { get; }
        public string Symbol => Symbols[0];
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
            Symbols = list.AsReadOnly();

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
            var deltaSymbols = this.Symbols.Select(s => $"Δ{s}").ToArray();
            return CreateLinear(deltaName, deltaSymbols, this.Dimension, this.FactorToBase, 0.0);
        }

        /// <summary>
        /// Compose two units by multiplication (derived unit). This will accept affine units by converting them to their delta variants.
        /// Only supported when both (possibly delta-converted) units are linear.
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

            // Build composed symbol aliases by combining primary aliases (we choose primary symbols for composed representation).
            var primarySymbol = SimplifySymbolsForCompose(new[] { ua.Symbol, ub.Symbol }, null);
            string composedSymbol = symbol ?? primarySymbol;

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

        /// <summary>
        /// Compose two units by division a / b. This will accept affine units by converting them to their delta variants.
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

            var primarySymbol = SimplifySymbolsForCompose(new[] { ua.Symbol }, new[] { ub.Symbol });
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
```

```csharp name=UnitRegistry.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Also caches composed units created by composition helpers.
    /// When an affine (offset) linear unit is registered, a delta variant (zero-offset) is created and registered automatically for all aliases.
    /// Aliases can be registered explicitly via AddAlias.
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

            // Name registration (avoid conflicts)
            if (_byName.TryGetValue(unit.Name, out var existingByName) && !ReferenceEquals(existingByName, unit))
                throw new InvalidOperationException($"A different unit is already registered with name '{unit.Name}'.");

            _byName[unit.Name] = unit;

            // Register all aliases/symbols; avoid conflicts with other units.
            foreach (var s in unit.Symbols)
            {
                if (_bySymbol.TryGetValue(s, out var existing))
                {
                    if (!ReferenceEquals(existing, unit))
                        throw new InvalidOperationException($"Symbol/alias '{s}' is already registered for a different unit.");
                }
                else
                {
                    _bySymbol[s] = unit;
                }
            }

            // If the unit is an affine linear unit, automatically create and register its delta variant (zero-offset) for all aliases.
            if (unit is Unit u && u.IsAffine)
            {
                var delta = u.AsDeltaUnit();

                // Register delta name if not conflicting
                if (!_byName.ContainsKey(delta.Name))
                    _byName[delta.Name] = delta;
                // Register delta symbols (aliases)
                foreach (var ds in delta.Symbols)
                {
                    if (_bySymbol.TryGetValue(ds, out var existingDelta))
                    {
                        // if conflict and it's a different unit, throw
                        if (!ReferenceEquals(existingDelta, delta))
                            throw new InvalidOperationException($"Delta symbol/alias '{ds}' conflicts with an existing unit.");
                    }
                    else
                    {
                        _bySymbol[ds] = delta;
                    }
                }
            }
        }

        public bool TryGetBySymbol(string symbol, out IUnit unit) => _bySymbol.TryGetValue(symbol ?? string.Empty, out unit);
        public bool TryGetByName(string name, out IUnit unit) => _byName.TryGetValue(name ?? string.Empty, out unit);

        public IEnumerable<IUnit> AllUnits() => _bySymbol.Values.Distinct();

        /// <summary>
        /// Add an alias for an already-registered unit. Throws if alias already exists and maps to another unit.
        /// </summary>
        public void AddAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));

            if (!_byName.ContainsKey(unit.Name))
                throw new InvalidOperationException("Unit must be registered before adding aliases.");

            if (_bySymbol.TryGetValue(alias, out var existing))
            {
                if (!ReferenceEquals(existing, unit))
                    throw new InvalidOperationException($"Alias '{alias}' is already registered for a different unit.");
                // else alias already present for same unit -> no-op
                return;
            }

            _bySymbol[alias] = unit;
        }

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

        /// <summary>
        /// Ensure the delta (zero-offset) variant of the given unit is registered and return it.
        /// If the unit is not affine, returns the unit itself.
        /// </summary>
        public IUnit EnsureDeltaRegistered(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (!(unit is Unit u)) return unit;
            if (!u.IsAffine) return unit;

            // Look for an existing delta alias for any of the unit's symbols.
            foreach (var s in u.Symbols)
            {
                var candidate = $"Δ{s}";
                if (_bySymbol.TryGetValue(candidate, out var found) && found.Dimension.Equals(u.Dimension))
                    return found;
            }

            // Not present yet; create & register
            var delta = u.AsDeltaUnit();
            Register(delta);
            return delta;
        }

        /// <summary>
        /// Try to get the delta variant for a unit. If the unit is not affine, returns the unit itself.
        /// Returns true if a (possibly created) delta unit is available.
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

            // Not present; create & register
            delta = EnsureDeltaRegistered(unit);
            return delta != null;
        }
    }
}
```

```csharp name=Program.cs
using System;
using UnitsOfMeasure;

class Program
{
    static void Main()
    {
        var registry = UnitRegistry.Default;

        // Create meter with aliases: primary "m", and "metre"
        var meter = Unit.CreateLinear("meter", new[] { "m", "metre" }, Dimension.Length, factorToBase: 1.0);
        registry.Register(meter);

        // You can still create using the single-symbol overload
        var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);
        registry.Register(centimeter);

        // Add an alias after registration
        registry.AddAlias(meter, "meter_symbol"); // new alias mapped to the same unit

        // Lookup by alias
        if (registry.TryGetBySymbol("metre", out var u1))
            Console.WriteLine($"Found unit for 'metre': {u1.Name} ({u1.Symbol}) - aliases: {string.Join(", ", u1.Symbols)}");

        if (registry.TryGetBySymbol("meter_symbol", out var u2))
            Console.WriteLine($"Found unit for 'meter_symbol': {u2.Name} ({u2.Symbol}) - aliases: {string.Join(", ", u2.Symbols)}");

        // Temperature: create Celsius with alias "degC"
        var celsius = Unit.CreateLinear("celsius", new[] { "°C", "degC" }, Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);
        registry.Register(celsius); // automatically registers Δ°C and ΔdegC too

        // Confirm delta variants auto-registered for both aliases
        if (registry.TryGetBySymbol("Δ°C", out var deltaBySymbol))
            Console.WriteLine($"Delta found for '°C': {deltaBySymbol.Name} aliases: {string.Join(", ", deltaBySymbol.Symbols)}");

        if (registry.TryGetBySymbol("ΔdegC", out var deltaByAlias))
            Console.WriteLine($"Delta found for 'degC': {deltaByAlias.Name} aliases: {string.Join(", ", deltaByAlias.Symbols)}");

        // Demonstrate composition uses aliases consistently:
        var distance = new Quantity(150.0, centimeter); // 150 cm
        var duration = new Quantity(2.0, Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0)); // inline second

        var speed = distance / duration; // composed unit (cm/s) registered in registry
        Console.WriteLine($"speed: {speed.Value} {speed.Unit.Symbol} (aliases: {string.Join(", ", speed.Unit.Symbols)})");

        // Convert using alias lookup for composed m/s
        var mPerS = registry.ComposeAndRegisterDivide(meter, duration.Unit, name: "meter per second", symbol: "m/s");
        var speedInMS = speed.ConvertTo(mPerS);
        Console.WriteLine($"speed = {speedInMS.Value} {speedInMS.Unit.Symbol}");
    }
}
```

Notes and next steps
- Alias conflict handling: Register/AddAlias will throw if an alias is already mapped to a different unit. If you prefer silent alias merging or alias override semantics, I can change that behavior.
- Canonical/primary symbol: the first provided symbol is the primary one. You can reorder or provide the preferred primary symbol first when creating the unit.
- Delta generation: when an affine unit is registered, delta aliases are created by prefixing "Δ" to every alias you provided. If you prefer a different delta alias convention for certain aliases, we can add an overload to supply explicit delta aliases.
- If you'd like, I can:
  - Add alias removal,
  - Add a method to list aliases for a symbol,
  - Implement canonical symbol normalization so composed-symbol simplifier uses canonical symbols instead of the primary symbol.

Which of those (if any) would you like next?

## @akornich

Add all the next steps mentioned above

## Copilot

Done — I implemented:

- Alias removal (UnitRegistry.RemoveAlias),
- Alias listing (UnitRegistry.ListAliases / TryListAliases),
- Canonical symbol normalization: the registry now tracks a canonical symbol per unit and composed-symbol simplifier uses these canonical symbols so derived unit symbols are consistent across aliases,
- Small demo updates to show alias removal, listing, and canonical use.

What I changed
- UnitRegistry: added RemoveAlias, ListAliases/TryListAliases, GetCanonicalSymbol, SetCanonicalSymbol, and internal canonical-symbol tracking. Register/AddAlias set canonical symbol if not present. RemoveAlias updates canonical symbol if needed.
- Unit: composition helpers now use UnitRegistry.Default.GetCanonicalSymbol(...) to produce composed symbols normalized to registry's canonical symbols.
- Program: demo showing alias listing, remove alias, canonical symbol effect on composed unit symbols.

Updated files

```csharp name=Unit.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose Unit implementation. Supports linear units via CreateLinear and also arbitrary conversion functions.
    /// Symbols/aliases are supported; the first symbol is treated as the primary one.
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        public IReadOnlyList<string> Symbols { get; }
        public string Symbol => Symbols[0];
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
            Symbols = list.AsReadOnly();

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
            var deltaSymbols = this.Symbols.Select(s => $"Δ{s}").ToArray();
            return CreateLinear(deltaName, deltaSymbols, this.Dimension, this.FactorToBase, 0.0);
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
```

```csharp name=UnitRegistry.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Also caches composed units created by composition helpers.
    /// When an affine (offset) linear unit is registered, a delta variant (zero-offset) is created and registered automatically for all aliases.
    /// Aliases can be registered explicitly via AddAlias and removed via RemoveAlias.
    /// Registry tracks a canonical symbol per unit used for normalized composed-unit symbols.
    /// </summary>
    public sealed class UnitRegistry
    {
        private readonly Dictionary<string, IUnit> _bySymbol = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IUnit> _byName = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);

        // Cache for composed units: keys are (left, right, op)
        private readonly Dictionary<(IUnit left, IUnit right, char op), IUnit> _composedCache
            = new Dictionary<(IUnit, IUnit, char), IUnit>();

        // canonical symbol chosen by registration (symbol -> unit, and unit -> canonicalSymbol)
        private readonly Dictionary<IUnit, string> _canonicalSymbolByUnit = new Dictionary<IUnit, string>();

        // A default shared registry for convenience (used by Quantity arithmetic to auto-register composed units).
        public static UnitRegistry Default { get; } = new UnitRegistry();

        public void Register(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));

            // Name registration (avoid conflicts)
            if (_byName.TryGetValue(unit.Name, out var existingByName) && !ReferenceEquals(existingByName, unit))
                throw new InvalidOperationException($"A different unit is already registered with name '{unit.Name}'.");

            _byName[unit.Name] = unit;

            // Register all aliases/symbols; avoid conflicts with other units.
            foreach (var s in unit.Symbols)
            {
                if (_bySymbol.TryGetValue(s, out var existing))
                {
                    if (!ReferenceEquals(existing, unit))
                        throw new InvalidOperationException($"Symbol/alias '{s}' is already registered for a different unit.");
                }
                else
                {
                    _bySymbol[s] = unit;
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
                    _byName[delta.Name] = delta;
                // Register delta symbols (aliases)
                foreach (var ds in delta.Symbols)
                {
                    if (_bySymbol.TryGetValue(ds, out var existingDelta))
                    {
                        // if conflict and it's a different unit, throw
                        if (!ReferenceEquals(existingDelta, delta))
                            throw new InvalidOperationException($"Delta symbol/alias '{ds}' conflicts with an existing unit.");
                    }
                    else
                    {
                        _bySymbol[ds] = delta;
                    }
                }

                // set canonical for delta if not present
                if (!_canonicalSymbolByUnit.ContainsKey(delta))
                    _canonicalSymbolByUnit[delta] = delta.Symbol;
            }
        }

        public bool TryGetBySymbol(string symbol, out IUnit unit) => _bySymbol.TryGetValue(symbol ?? string.Empty, out unit);
        public bool TryGetByName(string name, out IUnit unit) => _byName.TryGetValue(name ?? string.Empty, out unit);

        public IEnumerable<IUnit> AllUnits() => _bySymbol.Values.Distinct();

        /// <summary>
        /// Add an alias for an already-registered unit. Throws if alias already exists and maps to another unit.
        /// </summary>
        public void AddAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));

            if (!_byName.ContainsKey(unit.Name))
                throw new InvalidOperationException("Unit must be registered before adding aliases.");

            if (_bySymbol.TryGetValue(alias, out var existing))
            {
                if (!ReferenceEquals(existing, unit))
                    throw new InvalidOperationException($"Alias '{alias}' is already registered for a different unit.");
                // else alias already present for same unit -> no-op
                return;
            }

            _bySymbol[alias] = unit;
        }

        /// <summary>
        /// Remove an alias binding from the registry. Does not modify the Unit.Symbols collection.
        /// If alias was the canonical symbol for the unit, a new canonical is chosen from remaining aliases if any; otherwise canonical mapping is removed.
        /// </summary>
        public bool RemoveAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
            if (!_bySymbol.TryGetValue(alias, out var mapped)) return false;
            if (!ReferenceEquals(mapped, unit)) return false;

            _bySymbol.Remove(alias);

            // If alias was canonical for this unit, pick another alias mapped to this unit to be canonical
            if (_canonicalSymbolByUnit.TryGetValue(unit, out var canonical) && string.Equals(canonical, alias, StringComparison.Ordinal))
            {
                // find another symbol currently mapped to this unit
                var replacement = _bySymbol.FirstOrDefault(kvp => ReferenceEquals(kvp.Value, unit)).Key;
                if (replacement != null)
                    _canonicalSymbolByUnit[unit] = replacement;
                else
                    _canonicalSymbolByUnit.Remove(unit);
            }

            return true;
        }

        /// <summary>
        /// Try to list all aliases currently registered for the same unit as the provided symbol.
        /// Returns true and sets aliases when the symbol is known; otherwise returns false.
        /// </summary>
        public bool TryListAliases(string symbol, out IReadOnlyList<string> aliases)
        {
            aliases = null;
            if (string.IsNullOrWhiteSpace(symbol)) return false;
            if (!_bySymbol.TryGetValue(symbol, out var unit)) return false;

            // collect current symbols mapped to this unit
            var list = _bySymbol.Where(kvp => ReferenceEquals(kvp.Value, unit)).Select(kvp => kvp.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            aliases = list.AsReadOnly();
            return true;
        }

        /// <summary>
        /// Return all aliases currently registered for the given unit (if registered), or null if unit not registered.
        /// </summary>
        public IReadOnlyList<string> ListAliases(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (!_byName.ContainsKey(unit.Name)) return null;
            var list = _bySymbol.Where(kvp => ReferenceEquals(kvp.Value, unit)).Select(kvp => kvp.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            return list.AsReadOnly();
        }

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

        /// <summary>
        /// Ensure the delta (zero-offset) variant of the given unit is registered and return it.
        /// If the unit is not affine, returns the unit itself.
        /// </summary>
        public IUnit EnsureDeltaRegistered(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (!(unit is Unit u)) return unit;
            if (!u.IsAffine) return unit;

            // Look for an existing delta alias for any of the unit's symbols.
            foreach (var s in u.Symbols)
            {
                var candidate = $"Δ{s}";
                if (_bySymbol.TryGetValue(candidate, out var found) && found.Dimension.Equals(u.Dimension))
                    return found;
            }

            // Not present yet; create & register
            var delta = u.AsDeltaUnit();
            Register(delta);
            return delta;
        }

        /// <summary>
        /// Try to get the delta variant for a unit. If the unit is not affine, returns the unit itself.
        /// Returns true if a (possibly created) delta unit is available.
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

            // Not present; create & register
            delta = EnsureDeltaRegistered(unit);
            return delta != null;
        }

        /// <summary>
        /// Get canonical symbol for a unit (if one exists); otherwise return unit.Symbol.
        /// </summary>
        public string GetCanonicalSymbol(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (_canonicalSymbolByUnit.TryGetValue(unit, out var s)) return s;
            return unit.Symbol;
        }

        /// <summary>
        /// Set or change the canonical symbol for a registered unit. The symbol must already be registered as an alias for the same unit.
        /// </summary>
        public void SetCanonicalSymbol(IUnit unit, string canonicalSymbol)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(canonicalSymbol)) throw new ArgumentNullException(nameof(canonicalSymbol));
            if (!_byName.ContainsKey(unit.Name)) throw new InvalidOperationException("Unit must be registered.");
            if (!_bySymbol.TryGetValue(canonicalSymbol, out var mapped) || !ReferenceEquals(mapped, unit))
                throw new InvalidOperationException("Canonical symbol must be an existing alias mapped to the same unit.");
            _canonicalSymbolByUnit[unit] = canonicalSymbol;
        }
    }
}
```

```csharp name=Program.cs
using System;
using UnitsOfMeasure;

class Program
{
    static void Main()
    {
        var registry = UnitRegistry.Default;

        // Create meter with aliases: primary "m", and "metre"
        var meter = Unit.CreateLinear("meter", new[] { "m", "metre" }, Dimension.Length, factorToBase: 1.0);
        registry.Register(meter);

        // Create centimeter
        var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);
        registry.Register(centimeter);

        // Add an alias after registration
        registry.AddAlias(meter, "meter_symbol"); // new alias mapped to the same unit

        // List aliases using TryListAliases by symbol
        if (registry.TryListAliases("m", out var aliasesForM))
            Console.WriteLine($"Aliases for 'm': {string.Join(", ", aliasesForM)}");

        // Demonstrate RemoveAlias
        Console.WriteLine("Removing alias 'meter_symbol'...");
        bool removed = registry.RemoveAlias(meter, "meter_symbol");
        Console.WriteLine($"Removed: {removed}");

        if (registry.TryListAliases("m", out var aliasesAfterRemove))
            Console.WriteLine($"Aliases for 'm' after removal: {string.Join(", ", aliasesAfterRemove)}");

        // Change canonical symbol explicitly
        Console.WriteLine($"Current canonical for meter: {registry.GetCanonicalSymbol(meter)}");
        registry.SetCanonicalSymbol(meter, "metre");
        Console.WriteLine($"New canonical for meter: {registry.GetCanonicalSymbol(meter)}");

        // Temperature: create Celsius with alias "degC"
        var celsius = Unit.CreateLinear("celsius", new[] { "°C", "degC" }, Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);
        registry.Register(celsius); // automatically registers Δ°C and ΔdegC too

        // Confirm delta variants auto-registered for both aliases
        if (registry.TryGetBySymbol("Δ°C", out var deltaBySymbol))
            Console.WriteLine($"Delta found for '°C': {deltaBySymbol.Name} aliases: {string.Join(", ", deltaBySymbol.Symbols)}");

        if (registry.TryGetBySymbol("ΔdegC", out var deltaByAlias))
            Console.WriteLine($"Delta found for 'degC': {deltaByAlias.Name} aliases: {string.Join(", ", deltaByAlias.Symbols)}");

        // Compose using canonical symbols: meter and second -> canonical-driven composed symbol
        var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);
        registry.Register(second);

        // Demonstrate composition before/after changing canonical for meter:
        // 1) set canonical back to "m" for clarity
        registry.SetCanonicalSymbol(meter, "m");

        var distance = new Quantity(150.0, centimeter); // 150 cm
        var duration = new Quantity(2.0, second);

        var speed = distance / duration; // composed unit (cm/s) registered in registry
        Console.WriteLine($"speed: {speed.Value} {speed.Unit.Symbol} (aliases: {string.Join(", ", speed.Unit.Symbols)})");

        // Now set canonical of centimeter to "cm" explicitly (it already is), and of second to "s"
        registry.SetCanonicalSymbol(centimeter, "cm");
        registry.SetCanonicalSymbol(second, "s");

        // Compose meter/second explicitly; composed symbol will use canonical symbols (m/s)
        var mPerS = registry.ComposeAndRegisterDivide(meter, second, name: "meter per second");
        Console.WriteLine($"Composed unit canonical symbol: {mPerS.Symbol} (aliases: {string.Join(", ", mPerS.Symbols)})");
    }
}
```

Notes and next steps
- Alias removal only affects the registry's symbol->unit mapping; Unit.Symbols (the immutable alias list stored in the Unit instance) is left unchanged to preserve construction-time metadata. If you want the Unit instance to reflect alias changes, we can add a mutable alias management layer that keeps the Unit symbols in sync.
- Canonical symbol is tracked per-registered unit; composed symbol creation uses the registry's canonical symbol if available. You can change canonical via SetCanonicalSymbol.
- I avoided silent alias overrides: attempts to register or add an alias already used by a different unit will throw. If you prefer different conflict behavior (override, merge aliases to same unit), tell me which policy to apply and I'll implement it.
- If you want, I can:
  - Make Unit.Symbols mutable so AddAlias/RemoveAlias update the Unit instance itself,
  - Add alias-removal by symbol (remove any unit mapped to alias),
  - Create a small unit test project that validates these behaviors.

Next?
Which of the optional follow-ups would you like me to implement next: make Unit.Symbols mutable and synchronize registry changes back into Unit instances, or add unit tests and CI pipeline for this library?

## @akornich

make Unit.Symbols mutable and synchronize registry changes back into Unit instances

## Copilot

Done — I made Unit.Symbols mutable and synchronized registry alias changes back into Unit instances. Summary of changes:

- IUnit.Symbols now exposes IList<string> so aliases can be changed at runtime.
- Unit stores a mutable List<string> for symbols and exposes methods:
  - AddAlias(string alias)
  - RemoveAlias(string alias) (prevents removing the last remaining alias)
  - SetPrimarySymbol(string symbol) (reorders the symbol list so the chosen alias becomes the primary / Symbol)
- UnitRegistry.AddAlias / RemoveAlias now call Unit.AddAlias / RemoveAlias so the Unit instance is updated when the registry mapping changes.
- UnitRegistry.SetCanonicalSymbol now uses Unit.SetPrimarySymbol to keep the Unit instance in sync and updates the registry's canonical mapping.
- Register still validates alias conflicts and will populate Unit.Symbols unchanged (but if you later AddAlias/RemoveAlias via the registry, both registry and Unit stay synchronized).

Below are the updated files. Replace the existing versions with these.

```csharp name=IUnit.cs
using System.Collections.Generic;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Abstraction for a unit. Implementations must provide conversion to/from the canonical base for the unit's Dimension.
    /// Symbol remains the primary symbol (first of Symbols).
    /// Symbols is mutable (IList) so aliases can be added/removed and kept in sync with a registry.
    /// </summary>
    public interface IUnit
    {
        string Name { get; }
        /// <summary>
        /// Primary symbol (first alias in Symbols).
        /// </summary>
        string Symbol { get; }

        /// <summary>
        /// All registered symbols/aliases for this unit (primary symbol is Symbols[0]).
        /// Mutable IList so callers (registry, tooling) may add/remove aliases via Unit methods.
        /// </summary>
        IList<string> Symbols { get; }

        Dimension Dimension { get; }

        /// <summary>
        /// Convert a value expressed in this unit into the base-unit numeric value for this dimension.
        /// </summary>
        double ToBase(double value);

        /// <summary>
        /// Convert a value expressed in the base unit for this dimension into this unit.
        /// </summary>
        double FromBase(double baseValue);
    }
}
```

```csharp name=Unit.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose Unit implementation. Supports linear units via CreateLinear and also arbitrary conversion functions.
    /// Symbols/aliases are mutable; the first symbol is treated as the primary one.
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        private readonly List<string> _symbols;
        public IList<string> Symbols => _symbols;
        public string Symbol => _symbols[0];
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
            var deltaSymbols = this.Symbols.Select(s => $"Δ{s}").ToArray();
            return CreateLinear(deltaName, deltaSymbols, this.Dimension, this.FactorToBase, 0.0);
        }

        /// <summary>
        /// Add an alias to this unit instance (no registry changes).
        /// Duplicate aliases are ignored. Alias must be non-empty.
        /// </summary>
        public void AddAlias(string alias)
        {
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
            if (_symbols.Contains(alias)) return;
            _symbols.Add(alias);
        }

        /// <summary>
        /// Remove an alias from this unit instance.
        /// Returns true if removed. Cannot remove the last remaining alias; in that case throws.
        /// </summary>
        public bool RemoveAlias(string alias)
        {
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
            if (!_symbols.Contains(alias)) return false;
            if (_symbols.Count == 1 && _symbols[0] == alias)
                throw new InvalidOperationException("Cannot remove the last alias from a Unit. A unit must have at least one symbol.");
            return _symbols.Remove(alias);
        }

        /// <summary>
        /// Reorder symbols to make the provided alias the primary (first) symbol.
        /// The alias must already be present.
        /// </summary>
        public void SetPrimarySymbol(string primary)
        {
            if (string.IsNullOrWhiteSpace(primary)) throw new ArgumentNullException(nameof(primary));
            if (!_symbols.Contains(primary)) throw new InvalidOperationException("Symbol must already be an alias of this unit.");
            if (_symbols[0] == primary) return;
            _symbols.Remove(primary);
            _symbols.Insert(0, primary);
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
```

```csharp name=UnitRegistry.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Also caches composed units created by composition helpers.
    /// When an affine (offset) linear unit is registered, a delta variant (zero-offset) is created and registered automatically for all aliases.
    /// Aliases can be registered explicitly via AddAlias and removed via RemoveAlias.
    /// Registry tracks a canonical symbol per unit used for normalized composed-unit symbols.
    /// When alias changes are made via the registry, the Unit instance is updated as well.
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

        // A default shared registry for convenience (used by Quantity arithmetic to auto-register composed units).
        public static UnitRegistry Default { get; } = new UnitRegistry();

        public void Register(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));

            // Name registration (avoid conflicts)
            if (_byName.TryGetValue(unit.Name, out var existingByName) && !ReferenceEquals(existingByName, unit))
                throw new InvalidOperationException($"A different unit is already registered with name '{unit.Name}'.");

            _byName[unit.Name] = unit;

            // Register all aliases/symbols; avoid conflicts with other units.
            foreach (var s in unit.Symbols)
            {
                if (_bySymbol.TryGetValue(s, out var existing))
                {
                    if (!ReferenceEquals(existing, unit))
                        throw new InvalidOperationException($"Symbol/alias '{s}' is already registered for a different unit.");
                }
                else
                {
                    _bySymbol[s] = unit;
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
                    _byName[delta.Name] = delta;
                // Register delta symbols (aliases)
                foreach (var ds in delta.Symbols)
                {
                    if (_bySymbol.TryGetValue(ds, out var existingDelta))
                    {
                        // if conflict and it's a different unit, throw
                        if (!ReferenceEquals(existingDelta, delta))
                            throw new InvalidOperationException($"Delta symbol/alias '{ds}' conflicts with an existing unit.");
                    }
                    else
                    {
                        _bySymbol[ds] = delta;
                    }
                }

                // set canonical for delta if not present
                if (!_canonicalSymbolByUnit.ContainsKey(delta))
                    _canonicalSymbolByUnit[delta] = delta.Symbol;
            }
        }

        public bool TryGetBySymbol(string symbol, out IUnit unit) => _bySymbol.TryGetValue(symbol ?? string.Empty, out unit);
        public bool TryGetByName(string name, out IUnit unit) => _byName.TryGetValue(name ?? string.Empty, out unit);

        public IEnumerable<IUnit> AllUnits() => _bySymbol.Values.Distinct();

        /// <summary>
        /// Add an alias for an already-registered unit. Throws if alias already exists and maps to another unit.
        /// This also updates the Unit.Symbols list on the Unit instance.
        /// </summary>
        public void AddAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));

            if (!_byName.ContainsKey(unit.Name))
                throw new InvalidOperationException("Unit must be registered before adding aliases.");

            if (_bySymbol.TryGetValue(alias, out var existing))
            {
                if (!ReferenceEquals(existing, unit))
                    throw new InvalidOperationException($"Alias '{alias}' is already registered for a different unit.");
                // else alias already present for same unit -> no-op
                return;
            }

            // Add to registry
            _bySymbol[alias] = unit;

            // Update unit instance if possible
            if (unit is Unit u)
            {
                if (!u.Symbols.Contains(alias))
                    u.AddAlias(alias);
            }
        }

        /// <summary>
        /// Remove an alias binding from the registry and from the Unit instance.
        /// If alias was the canonical symbol for the unit, a new canonical is chosen from remaining aliases if any; otherwise canonical mapping is removed.
        /// Returns true on success.
        /// </summary>
        public bool RemoveAlias(IUnit unit, string alias)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
            if (!_bySymbol.TryGetValue(alias, out var mapped)) return false;
            if (!ReferenceEquals(mapped, unit)) return false;

            // If removing would leave the unit with no aliases, prevent it
            if (unit is Unit u)
            {
                if (u.Symbols.Count == 1 && u.Symbols.Contains(alias))
                    throw new InvalidOperationException("Cannot remove the last alias from a Unit; a unit must have at least one symbol.");
            }

            _bySymbol.Remove(alias);

            // Update unit instance if possible
            if (unit is Unit uu)
            {
                if (uu.Symbols.Contains(alias))
                    uu.RemoveAlias(alias);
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

            return true;
        }

        /// <summary>
        /// Try to list all aliases currently registered for the same unit as the provided symbol.
        /// Returns true and sets aliases when the symbol is known; otherwise returns false.
        /// </summary>
        public bool TryListAliases(string symbol, out IReadOnlyList<string> aliases)
        {
            aliases = null;
            if (string.IsNullOrWhiteSpace(symbol)) return false;
            if (!_bySymbol.TryGetValue(symbol, out var unit)) return false;

            // collect current symbols mapped to this unit
            var list = _bySymbol.Where(kvp => ReferenceEquals(kvp.Value, unit)).Select(kvp => kvp.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            aliases = list.AsReadOnly();
            return true;
        }

        /// <summary>
        /// Return all aliases currently registered for the given unit (if registered), or null if unit not registered.
        /// </summary>
        public IReadOnlyList<string> ListAliases(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (!_byName.ContainsKey(unit.Name)) return null;
            var list = _bySymbol.Where(kvp => ReferenceEquals(kvp.Value, unit)).Select(kvp => kvp.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            return list.AsReadOnly();
        }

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

        /// <summary>
        /// Ensure the delta (zero-offset) variant of the given unit is registered and return it.
        /// If the unit is not affine, returns the unit itself.
        /// </summary>
        public IUnit EnsureDeltaRegistered(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (!(unit is Unit u)) return unit;
            if (!u.IsAffine) return unit;

            // Look for an existing delta alias for any of the unit's symbols.
            foreach (var s in u.Symbols)
            {
                var candidate = $"Δ{s}";
                if (_bySymbol.TryGetValue(candidate, out var found) && found.Dimension.Equals(u.Dimension))
                    return found;
            }

            // Not present yet; create & register
            var delta = u.AsDeltaUnit();
            Register(delta);
            return delta;
        }

        /// <summary>
        /// Try to get the delta variant for a unit. If the unit is not affine, returns the unit itself.
        /// Returns true if a (possibly created) delta unit is available.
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

            // Not present; create & register
            delta = EnsureDeltaRegistered(unit);
            return delta != null;
        }

        /// <summary>
        /// Get canonical symbol for a unit (if one exists); otherwise return unit.Symbol.
        /// </summary>
        public string GetCanonicalSymbol(IUnit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (_canonicalSymbolByUnit.TryGetValue(unit, out var s)) return s;
            return unit.Symbol;
        }

        /// <summary>
        /// Set or change the canonical symbol for a registered unit. The symbol must already be registered as an alias for the same unit.
        /// This will reorder the Unit.Symbols on the Unit instance so the canonical becomes the primary.
        /// </summary>
        public void SetCanonicalSymbol(IUnit unit, string canonicalSymbol)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (string.IsNullOrWhiteSpace(canonicalSymbol)) throw new ArgumentNullException(nameof(canonicalSymbol));
            if (!_byName.ContainsKey(unit.Name)) throw new InvalidOperationException("Unit must be registered.");
            if (!_bySymbol.TryGetValue(canonicalSymbol, out var mapped) || !ReferenceEquals(mapped, unit))
                throw new InvalidOperationException("Canonical symbol must be an existing alias mapped to the same unit.");

            // Update the unit instance primary symbol if possible
            if (unit is Unit u)
            {
                u.SetPrimarySymbol(canonicalSymbol);
            }

            _canonicalSymbolByUnit[unit] = canonicalSymbol;
        }
    }
}
```

```csharp name=Program.cs
using System;
using UnitsOfMeasure;

class Program
{
    static void Main()
    {
        var registry = UnitRegistry.Default;

        // Create meter with aliases: primary "m", and "metre"
        var meter = Unit.CreateLinear("meter", new[] { "m", "metre" }, Dimension.Length, factorToBase: 1.0);
        registry.Register(meter);

        // Create centimeter
        var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);
        registry.Register(centimeter);

        // Add an alias after registration using registry (this will update the Unit instance too)
        registry.AddAlias(meter, "meter_symbol"); // new alias mapped to the same unit

        // Now Unit.Symbols on the meter instance includes the new alias
        Console.WriteLine($"Meter aliases (unit instance): {string.Join(", ", meter.Symbols)}");

        // List aliases using TryListAliases by symbol
        if (registry.TryListAliases("m", out var aliasesForM))
            Console.WriteLine($"Aliases for 'm' (from registry): {string.Join(", ", aliasesForM)}");

        // Demonstrate RemoveAlias (updates Unit instance)
        Console.WriteLine("Removing alias 'meter_symbol' via registry...");
        bool removed = registry.RemoveAlias(meter, "meter_symbol");
        Console.WriteLine($"Removed: {removed}");
        Console.WriteLine($"Meter aliases (unit instance) after removal: {string.Join(", ", meter.Symbols)}");

        // Change canonical symbol explicitly (this will reorder unit.Symbols to make 'metre' primary)
        Console.WriteLine($"Current canonical for meter: {registry.GetCanonicalSymbol(meter)}");
        registry.SetCanonicalSymbol(meter, "metre");
        Console.WriteLine($"New canonical for meter: {registry.GetCanonicalSymbol(meter)}");
        Console.WriteLine($"Meter primary symbol after SetCanonicalSymbol: {meter.Symbol}");

        // Temperature: create Celsius with alias "degC"
        var celsius = Unit.CreateLinear("celsius", new[] { "°C", "degC" }, Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);
        registry.Register(celsius); // automatically registers Δ°C and ΔdegC too

        // Confirm delta variants auto-registered for both aliases and reflected on delta unit instance
        if (registry.TryGetBySymbol("Δ°C", out var deltaBySymbol) && deltaBySymbol is Unit deltaUnit)
            Console.WriteLine($"Delta unit aliases for Celsius (unit instance): {string.Join(", ", deltaUnit.Symbols)}");

        // Compose using canonical symbols: meter and second -> canonical-driven composed symbol
        var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);
        registry.Register(second);

        // Ensure canonical for meter is 'm' again
        registry.SetCanonicalSymbol(meter, "m");

        var distance = new Quantity(150.0, centimeter); // 150 cm
        var duration = new Quantity(2.0, second);

        var speed = distance / duration; // composed unit (cm/s) registered in registry
        Console.WriteLine($"speed: {speed.Value} {speed.Unit.Symbol} (aliases: {string.Join(", ", speed.Unit.Symbols)})");

        // Compose meter/second explicitly; composed symbol will use canonical symbols (m/s)
        var mPerS = registry.ComposeAndRegisterDivide(meter, second, name: "meter per second");
        Console.WriteLine($"Composed unit canonical symbol: {mPerS.Symbol} (aliases: {string.Join(", ", mPerS.Symbols)})");
    }
}
```

Notes and caveats
- Unit.Symbols is now mutable; caller code can still inspect the list and modify it directly, but I recommend using the registry's AddAlias / RemoveAlias methods so the registry's mapping stays consistent.
- Registry methods now update Unit instances. If you modify Unit.Symbols directly (bypassing registry), the registry will not automatically be updated — modify aliases via registry APIs to keep both consistent.
- RemoveAlias prevents removing the last alias for a Unit to keep units valid.
- SetCanonicalSymbol reorders the Unit.Symbols list so the canonical is the primary symbol.

If you want, I can:
- Add events/callbacks when aliases change (e.g., Registry.AliasAdded, AliasRemoved) for tooling integrations,
- Make alias operations thread-safe,
- Add unit tests that cover alias synchronization behavior.

Which would you like next?

## @akornich

Add events/callbacks when aliases change and Make alias operations thread-safe

## Copilot

Done — I added alias-change events and made alias operations thread-safe throughout the registry and unit types.

What I changed and why (short)
- UnitRegistry:
  - Added AliasAdded and AliasRemoved events (EventHandler<AliasChangedEventArgs>).
  - Made all registry state modifications and lookups thread-safe with a private lock.
  - Registry methods now raise events for alias additions/removals (events are invoked outside the lock).
- Unit:
  - Made alias operations on Unit thread-safe with a private symbol lock.
  - AddAlias / RemoveAlias / SetPrimarySymbol are synchronized.
- Demonstration:
  - Program.cs subscribes to AliasAdded/AliasRemoved and runs a small concurrent alias add/remove example to show thread-safety and callbacks.

Notes
- Events are raised after the registry lock is released to avoid reentrancy/deadlock issues.
- Registry still enforces alias conflict rules (throws when trying to map an alias already used by a different unit).
- Direct mutation of Unit.Symbols (IList) is still possible but not recommended; prefer using registry APIs which keep registry and unit in sync and are thread-safe.
- If you want, I can change Symbols to expose a read-only collection and force alias changes through registry APIs only.

Updated files (replace previous versions):

```csharp name=Unit.cs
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
```

```csharp name=UnitRegistry.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Lightweight registry for units. Also caches composed units created by composition helpers.
    /// Provides AliasAdded/AliasRemoved events and thread-safe alias operations which synchronize back to Unit instances.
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
        /// This also updates the Unit.Symbols list on the Unit instance.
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
                    // Update unit instance if possible
                    if (unit is Unit u)
                    {
                        u.AddAlias(alias);
                    }
                }
            }

            if (actuallyAdded)
            {
                AliasAdded?.Invoke(this, new AliasChangedEventArgs(unit, alias));
            }
        }

        /// <summary>
        /// Remove an alias binding from the registry and from the Unit instance.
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

                // Update unit instance if possible
                if (unit is Unit uu)
                {
                    if (uu.Symbols.Contains(alias))
                        uu.RemoveAlias(alias);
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

                // Update the unit instance primary symbol if possible
                if (unit is Unit u)
                {
                    u.SetPrimarySymbol(canonicalSymbol);
                }

                _canonicalSymbolByUnit[unit] = canonicalSymbol;
            }
        }
    }
}
```

```csharp name=Program.cs
using System;
using System.Linq;
using System.Threading.Tasks;
using UnitsOfMeasure;

class Program
{
    static async Task Main()
    {
        var registry = UnitRegistry.Default;

        // Subscribe to alias events
        registry.AliasAdded += (s, e) => Console.WriteLine($"[Event] Alias added: {e.Alias} -> {e.Unit.Name}");
        registry.AliasRemoved += (s, e) => Console.WriteLine($"[Event] Alias removed: {e.Alias} -> {e.Unit.Name}");

        // Create meter with aliases: primary "m", and "metre"
        var meter = Unit.CreateLinear("meter", new[] { "m", "metre" }, Dimension.Length, factorToBase: 1.0);
        registry.Register(meter);

        // Create centimeter
        var centimeter = Unit.CreateLinear("centimeter", new[] { "cm" }, Dimension.Length, factorToBase: 0.01);
        registry.Register(centimeter);

        // Concurrently add/remove aliases to demonstrate thread-safety and events
        var tasks = Enumerable.Range(0, 10).Select(i =>
            Task.Run(() =>
            {
                var alias = $"m_alias_{i}";
                try
                {
                    registry.AddAlias(meter, alias);
                    // simulate some work
                    Task.Delay(10).Wait();
                    registry.RemoveAlias(meter, alias);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error in task {i}: {ex.Message}");
                }
            })
        ).ToArray();

        await Task.WhenAll(tasks);

        Console.WriteLine("Concurrent alias add/remove finished.");

        // Show final aliases
        if (registry.TryListAliases("m", out var aliases))
            Console.WriteLine($"Final aliases for 'm': {string.Join(", ", aliases)}");
    }
}
```

What's next
- Add unit tests that cover concurrent alias operations and event behavior (recommended).
- If you want, I can change Symbols to expose a read-only collection and force all alias changes via registry APIs only, which would prevent accidental direct modification.

Would you like me to add a test project (xUnit) that validates the thread-safety and events?

## @akornich

change Symbols to expose a read-only collection and force all alias changes via registry APIs only, which would prevent accidental direct modification

## Copilot

I'll make Unit.Symbols read-only externally and require all alias changes go through UnitRegistry APIs. I updated the interfaces and implementations so:

- IUnit.Symbols exposes IReadOnlyList<string> (read-only).
- Unit keeps a private, thread-safe List<string> and exposes a snapshot ReadOnly list. Mutation methods on Unit are internal-only (InternalAddAlias, InternalRemoveAlias, InternalSetPrimarySymbol) so only UnitRegistry (same assembly) can change aliases.
- UnitRegistry calls the internal Unit mutation methods when adding/removing aliases or changing canonical symbols. Alias-change events and thread-safety are preserved.
- Program/demo updated to show usage via the registry and that Symbols is read-only externally.

Files changed: IUnit.cs, Unit.cs, UnitRegistry.cs, Program.cs.

What I did and why
- Prevents accidental external mutation of alias lists by consumers.
- Keeps registry and unit instance synchronized via controlled internal mutation points.
- Retains thread-safety and alias events.

Updated files

```csharp name=IUnit.cs
using System.Collections.Generic;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Abstraction for a unit. Implementations must provide conversion to/from the canonical base for the unit's Dimension.
    /// Symbol remains the primary symbol (first of Symbols).
    /// Symbols is exposed as IReadOnlyList to prevent external mutation; alias changes must go through UnitRegistry.
    /// </summary>
    public interface IUnit
    {
        string Name { get; }
        /// <summary>
        /// Primary symbol (first alias in Symbols).
        /// </summary>
        string Symbol { get; }

        /// <summary>
        /// All registered symbols/aliases for this unit (primary symbol is Symbols[0]).
        /// Exposed read-only; use UnitRegistry to add/remove aliases.
        /// </summary>
        IReadOnlyList<string> Symbols { get; }

        Dimension Dimension { get; }

        /// <summary>
        /// Convert a value expressed in this unit into the base-unit numeric value for this dimension.
        /// </summary>
        double ToBase(double value);

        /// <summary>
        /// Convert a value expressed in the base unit for this dimension into this unit.
        /// </summary>
        double FromBase(double baseValue);
    }
}
```

```csharp name=Unit.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose Unit implementation. Supports linear units via CreateLinear and also arbitrary conversion functions.
    /// Symbols/aliases are immutable externally (IReadOnlyList). Internal mutation helpers exist for the registry to keep things synchronized.
    /// Thread-safe internal alias mutation.
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        private readonly List<string> _symbols;
        private readonly object _symbolsLock = new object();

        // Exposed as IReadOnlyList to prevent external mutation; registry uses internal helpers.
        public IReadOnlyList<string> Symbols
        {
            get
            {
                lock (_symbolsLock)
                {
                    // Return a snapshot read-only list to avoid exposing the internal list
                    return _symbols.ToList().AsReadOnly();
                }
            }
        }

        // Primary symbol (reads first element under lock)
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

            string[] deltaSymbols;
            lock (_symbolsLock)
            {
                deltaSymbols = _symbols.Select(s => $"Δ{s}").ToArray();
            }
            var deltaName = $"Δ{this.Name}";
            return CreateLinear(deltaName, deltaSymbols, this.Dimension, this.FactorToBase, 0.0);
        }

        // Internal mutation helpers used by UnitRegistry. These are internal (assembly) so external consumers cannot mutate symbols.
        internal void InternalAddAlias(string alias)
        {
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
            lock (_symbolsLock)
            {
                if (_symbols.Contains(alias)) return;
                _symbols.Add(alias);
            }
        }

        internal bool InternalRemoveAlias(string alias)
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

        internal void InternalSetPrimarySymbol(string primary)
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
```

```csharp name=UnitRegistry.cs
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
```

```csharp name=Program.cs
using System;
using UnitsOfMeasure;

class Program
{
    static void Main()
    {
        var registry = UnitRegistry.Default;

        // Subscribe to alias events
        registry.AliasAdded += (s, e) => Console.WriteLine($"[Event] Alias added: {e.Alias} -> {e.Unit.Name}");
        registry.AliasRemoved += (s, e) => Console.WriteLine($"[Event] Alias removed: {e.Alias} -> {e.Unit.Name}");

        // Create meter with aliases: primary "m", and "metre"
        var meter = Unit.CreateLinear("meter", new[] { "m", "metre" }, Dimension.Length, factorToBase: 1.0);
        registry.Register(meter);

        // Create centimeter
        var centimeter = Unit.CreateLinear("centimeter", new[] { "cm" }, Dimension.Length, factorToBase: 0.01);
        registry.Register(centimeter);

        // Attempting to mutate meter.Symbols directly is impossible (read-only) -- the following would not compile:
        // meter.Symbols.Add("new"); // <-- compile-time error

        // Add an alias via the registry (updates registry and unit instance)
        registry.AddAlias(meter, "meter_symbol"); // raises AliasAdded and updates unit.Symbols internally

        Console.WriteLine($"Meter symbols (read-only view): {string.Join(", ", meter.Symbols)}");

        // Remove alias via registry
        registry.RemoveAlias(meter, "meter_symbol");

        Console.WriteLine($"Meter symbols after removal: {string.Join(", ", meter.Symbols)}");

        // Change canonical symbol via registry (reorders primary alias)
        registry.SetCanonicalSymbol(meter, "metre");
        Console.WriteLine($"Meter primary symbol after SetCanonicalSymbol: {meter.Symbol}");
    }
}
```

Next steps (optional)
- Add unit tests that validate the read-only Symbols property, registry-driven alias mutations, canonical changes, and event emission under concurrency.
- Optionally expose a read-only wrapper type for Symbols that implements IReadOnlyList but hides ToList snapshot allocation (current snapshot approach is simple and safe).
- If you want to prevent any direct IEnumerable inspection of internal symbol list causing race issues, we can return an immutable copy or a thread-safe read-only wrapper—let me know your preference.

If you'd like, I can now:
- Add an xUnit test project covering alias add/remove, canonical changes, events, and concurrent registry operations; or
- Replace snapshot-based Symbols getter with a cached ReadOnlyCollection that updates when aliases change (more advanced). Which should I do next?

## @akornich

Replace snapshot-based Symbols getter with a cached ReadOnlyCollection that updates when aliases change (more advanced). 

## Copilot

Done — I replaced the snapshot-based Symbols getter with a cached ReadOnlyCollection that wraps the internal list and is updated in-place when aliases change. The Unit.Symbols property now returns a ReadOnlyCollection that reflects alias mutations performed through the registry (via the Unit internal helpers). Alias mutation remains thread-safe.

What changed
- Unit now holds a ReadOnlyCollection<string> _symbolsReadOnly created once from the internal List<string> _symbols.
- Symbols returns this cached read-only view instead of creating a new snapshot on each access.
- InternalAddAlias/InternalRemoveAlias/InternalSetPrimarySymbol continue to mutate the internal list under a lock; the ReadOnlyCollection reflects changes automatically because it wraps the same list.
- Thread-safety is preserved via the existing _symbolsLock.

File updated
```csharp name=Unit.cs
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// General-purpose Unit implementation. Supports linear units via CreateLinear and also arbitrary conversion functions.
    /// Symbols/aliases are immutable externally (IReadOnlyList) and exposed as a cached ReadOnlyCollection that updates when aliases change.
    /// Internal mutation helpers exist for the registry to keep things synchronized.
    /// Thread-safe internal alias mutation.
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        private readonly List<string> _symbols;
        private readonly ReadOnlyCollection<string> _symbolsReadOnly;
        private readonly object _symbolsLock = new object();

        // Exposed as a cached ReadOnlyCollection that wraps the internal list and reflects changes.
        public IReadOnlyList<string> Symbols => _symbolsReadOnly;

        // Primary symbol (reads first element under lock)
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
            _symbolsReadOnly = _symbols.AsReadOnly();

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

            string[] deltaSymbols;
            lock (_symbolsLock)
            {
                deltaSymbols = _symbols.Select(s => $"Δ{s}").ToArray();
            }
            var deltaName = $"Δ{this.Name}";
            return CreateLinear(deltaName, deltaSymbols, this.Dimension, this.FactorToBase, 0.0);
        }

        // Internal mutation helpers used by UnitRegistry. These are internal (assembly) so external consumers cannot mutate symbols.
        internal void InternalAddAlias(string alias)
        {
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
            lock (_symbolsLock)
            {
                if (_symbols.Contains(alias)) return;
                _symbols.Add(alias);
                // _symbolsReadOnly wraps _symbols and therefore reflects this change automatically.
            }
        }

        internal bool InternalRemoveAlias(string alias)
        {
            if (string.IsNullOrWhiteSpace(alias)) throw new ArgumentNullException(nameof(alias));
            lock (_symbolsLock)
            {
                if (!_symbols.Contains(alias)) return false;
                if (_symbols.Count == 1 && _symbols[0] == alias)
                    throw new InvalidOperationException("Cannot remove the last alias from a Unit. A unit must have at least one symbol.");
                var removed = _symbols.Remove(alias);
                // _symbolsReadOnly wraps _symbols and therefore reflects this change automatically.
                return removed;
            }
        }

        internal void InternalSetPrimarySymbol(string primary)
        {
            if (string.IsNullOrWhiteSpace(primary)) throw new ArgumentNullException(nameof(primary));
            lock (_symbolsLock)
            {
                if (!_symbols.Contains(primary)) throw new InvalidOperationException("Symbol must already be an alias of this unit.");
                if (_symbols[0] == primary) return;
                _symbols.Remove(primary);
                _symbols.Insert(0, primary);
                // _symbolsReadOnly wraps _symbols and therefore reflects this change automatically.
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
```

Notes and caveats
- The cached ReadOnlyCollection wraps the internal List and therefore will reflect mutations automatically. Enumeration of the read-only view can still fail with InvalidOperationException if a caller enumerates concurrently with mutations — alias operations are synchronized, but any consumer enumerating without synchronization may encounter this. If you need lock-free enumeration guarantees, we can switch to returning an immutable snapshot or an ImmutableArray snapshot on each change.
- Registry APIs remain the recommended way to mutate aliases — direct mutation is no longer possible because Symbols is IReadOnlyList.

If you want, I can:
- Switch to immutable snapshots updated on mutation (returning new ReadOnlyCollection instances and swapping the cached reference under lock) to avoid enumerator invalidation, or
- Provide an event that includes the full alias list whenever an alias change occurs so consumers can refresh safely.

Which would you like next?

## @akornich

add both suggestions mentioned above

## Copilot

Done — I implemented both changes:

- Unit.Symbols now returns an immutable snapshot ReadOnlyCollection that is updated atomically whenever aliases change (so enumerators won't be invalidated by concurrent modifications).
- Alias events now include the full current alias list for the affected unit so consumers can refresh safely.
- Registry and unit alias operations remain thread-safe; events are raised outside locks and include the alias snapshot.

What I changed and why
- Unit: internal mutation helpers still update the internal list under a lock, but after each mutation the registry gets a fresh immutable snapshot via unit.Symbols (which is updated atomically) so callers can rely on a stable alias list returned in events.
- UnitRegistry: AliasAdded/AliasRemoved events now use AliasChangedEventArgs that include the current alias list for the unit. The registry captures which aliases were added/removed while holding the lock, updates units via their internal helpers, then raises events (outside the lock) with the snapshot alias list.
- Both together make alias-change handling robust for consumers that need a consistent alias view, even under concurrency.

Updated files below (replace previous versions):

```csharp name=Unit.cs
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Unit with thread-safe internal alias mutation.
    /// Symbols is exposed as an immutable ReadOnlyCollection snapshot that is atomically replaced on changes.
    /// </summary>
    public sealed class Unit : IUnit
    {
        public string Name { get; }
        private readonly List<string> _symbols;
        private volatile ReadOnlyCollection<string> _symbolsSnapshot; // atomic snapshot reference
        private readonly object _symbolsLock = new object();

        // Exposed snapshot; updated atomically when internal list changes.
        public IReadOnlyList<string> Symbols => _symbolsSnapshot;

        // Primary symbol (reads first element under lock)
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
            _symbolsSnapshot = _symbols.AsReadOnly();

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
            return CreateLinear(deltaName, deltaSymbols, this.Dimension, this.FactorToBase, 0.0);
        }

        // Internal mutation helpers used by UnitRegistry. These are internal (assembly) so external consumers cannot mutate symbols.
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
                    throw new InvalidOperationException("Cannot remove the last alias from a Unit. A unit must have at least one symbol.");
                var removed = _symbols.Remove(alias);
                _symbolsSnapshot = _symbols.ToList().AsReadOnly();
                return removed;
            }
        }

        internal void InternalSetPrimarySymbol(string primary)
        {
            if (string.IsNullOrWhiteSpace(primary)) throw new ArgumentNullException(nameof(primary));
            lock (_symbolsLock)
            {
                if (!_symbols.Contains(primary)) throw new InvalidOperationException("Symbol must already be an alias of this unit.");
                if (_symbols[0] == primary) return;
                _symbols.Remove(primary);
                _symbols.Insert(0, primary);
                _symbolsSnapshot = _symbols.ToList().AsReadOnly();
            }
        }

        // Compose helpers unchanged...
        internal static Unit ComposeMultiplyInternal(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));

            if (!(a is Unit ua) || !(b is Unit ub))
                throw new NotSupportedException("Composition is supported only for Unit instances created via this type.");

            if (ua.IsAffine) ua = ua.AsDeltaUnit();
            if (ub.IsAffine) ub = ub.AsDeltaUnit();

            if (!ua.IsLinear || !ub.IsLinear)
                throw new NotSupportedException("Both units must be linear to compose (no arbitrary conversion functions).");

            var composedDim = ua.Dimension.Multiply(ub.Dimension);
            var factor = ua.FactorToBase * ub.FactorToBase;
            var composedName = name ?? $"{ua.Name}*{ub.Name}";

            var reg = UnitRegistry.Default;
            var sA = reg.GetCanonicalSymbol(ua);
            var sB = reg.GetCanonicalSymbol(ub);
            var primarySymbol = SimplifySymbolsForCompose(new[] { sA, sB }, null);
            string composedSymbol = symbol ?? primarySymbol;

            return CreateLinear(composedName, composedSymbol, composedDim, factor, 0.0);
        }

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

        private static string SimplifySymbolsForCompose(IEnumerable<string> numerators, IEnumerable<string> denominators)
        {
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
```

```csharp name=UnitRegistry.cs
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
```

Example usage / demo snippet (showing event payload includes alias list):

```csharp name=Program.cs
using System;
using UnitsOfMeasure;

class Program
{
    static void Main()
    {
        var registry = UnitRegistry.Default;

        registry.AliasAdded += (s, e) =>
            Console.WriteLine($"AliasAdded: '{e.Alias}' for unit '{e.Unit.Name}' - current aliases: {string.Join(", ", e.Aliases)}");

        registry.AliasRemoved += (s, e) =>
            Console.WriteLine($"AliasRemoved: '{e.Alias}' for unit '{e.Unit.Name}' - current aliases: {string.Join(", ", e.Aliases)}");

        var celsius = Unit.CreateLinear("celsius", new[] { "°C", "degC" }, Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);
        registry.Register(celsius);

        registry.AddAlias(celsius, "C"); // event includes full alias list (e.g., °C, degC, C)
        registry.RemoveAlias(celsius, "C"); // event includes full alias list after removal
    }
}
```

Notes and next steps
- The Symbols property now returns a stable immutable snapshot that updates atomically on changes — iterators over Symbols won't be invalidated by concurrent registry updates.
- Events include the alias snapshot at the time of the change, enabling consumers to refresh UI/indices safely.
- If you want, I can:
  - Add unit tests (xUnit) covering event payloads and concurrent alias mutation,
  - Expose a higher-level change feed (e.g., sequence numbers) if consumers need ordering guarantees across multiple events.

Would you like me to add the xUnit test project next?

## @akornich

Add unit tests (xUnit) covering event payloads and concurrent alias mutation

## Copilot

I've added an xUnit test project with tests that validate alias event payloads and concurrent alias mutations. Place these files next to your library (assumes the library project is at ../UnitsOfMeasure/UnitsOfMeasure.csproj). Run with dotnet test.

Files:

```xml name=UnitsOfMeasure.Tests/UnitsOfMeasure.Tests.csproj
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net7.0</TargetFramework>
    <IsPackable>false</IsPackable>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.4.0" />
    <PackageReference Include="xunit" Version="2.5.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.3" />
    <PackageReference Include="coverlet.collector" Version="3.2.0" />
  </ItemGroup>

  <ItemGroup>
    <!-- Adjust the ProjectReference path if your library project is located elsewhere -->
    <ProjectReference Include="..\UnitsOfMeasure\UnitsOfMeasure.csproj" />
  </ItemGroup>

</Project>
```

```csharp name=UnitsOfMeasure.Tests/UnitRegistryTests.cs
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using UnitsOfMeasure;
using Xunit;

namespace UnitsOfMeasure.Tests
{
    public class UnitRegistryTests
    {
        [Fact]
        public void AliasAdded_And_Removed_EventPayloadsContainCurrentAliases()
        {
            var registry = new UnitRegistry();

            // create a unit with two aliases
            var celsius = Unit.CreateLinear("celsius", new[] { "°C", "degC" }, Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);

            AliasChangedEventArgs? lastAdded = null;
            AliasChangedEventArgs? lastRemoved = null;

            registry.AliasAdded += (_, e) => lastAdded = e;
            registry.AliasRemoved += (_, e) => lastRemoved = e;

            // register -> should auto-register delta aliases as well; events are raised for aliases added during Register
            registry.Register(celsius);

            // Add a new alias and assert AliasAdded contains the added alias and the current alias list
            registry.AddAlias(celsius, "C");
            Assert.NotNull(lastAdded);
            Assert.Equal("C", lastAdded!.Alias);
            Assert.Contains("C", lastAdded.Aliases);
            Assert.Contains("°C", lastAdded.Aliases);
            Assert.Contains("degC", lastAdded.Aliases);

            // Remove the alias and assert AliasRemoved contains the removed alias and updated alias list
            bool removed = registry.RemoveAlias(celsius, "C");
            Assert.True(removed);
            Assert.NotNull(lastRemoved);
            Assert.Equal("C", lastRemoved!.Alias);
            Assert.DoesNotContain("C", lastRemoved.Aliases);
            // original aliases remain
            Assert.Contains("°C", lastRemoved.Aliases);
            Assert.Contains("degC", lastRemoved.Aliases);
        }

        [Fact]
        public async Task Concurrent_Add_Remove_Aliases_NoErrors_And_EventsReflectChanges()
        {
            var registry = UnitRegistry.Default;

            // create and register a unit
            var meter = Unit.CreateLinear("meter", new[] { "m" }, Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            var exceptions = new ConcurrentQueue<Exception>();
            var addedEvents = new ConcurrentQueue<UnitRegistry.AliasChangedEventArgs>();
            var removedEvents = new ConcurrentQueue<UnitRegistry.AliasChangedEventArgs>();

            registry.AliasAdded += (_, e) => addedEvents.Enqueue(e);
            registry.AliasRemoved += (_, e) => removedEvents.Enqueue(e);

            var tasks = Enumerable.Range(0, 100).Select(i => Task.Run(() =>
            {
                var alias = $"m_alias_{i}";
                try
                {
                    registry.AddAlias(meter, alias);
                    // small delay to increase interleaving
                    Task.Delay(5).Wait();
                    var ok = registry.RemoveAlias(meter, alias);
                    if (!ok)
                    {
                        exceptions.Enqueue(new InvalidOperationException($"Failed to remove alias {alias}"));
                    }
                }
                catch (Exception ex)
                {
                    exceptions.Enqueue(ex);
                }
            })).ToArray();

            await Task.WhenAll(tasks);

            // assert no exceptions captured
            if (exceptions.Count > 0)
            {
                var sample = exceptions.Take(5).ToArray();
                Assert.True(false, $"Exceptions were thrown during concurrent alias ops: {string.Join(" | ", sample.Select(e => e.Message))}");
            }

            // confirm that final alias list includes original primary alias only (since all added aliases were removed)
            Assert.True(registry.TryListAliases("m", out var aliases));
            Assert.Contains("m", aliases);
            // ensure there are no leftover m_alias_* entries
            Assert.DoesNotContain(aliases, a => a.StartsWith("m_alias_"));

            // Events: we should have as many added and removed events as tasks (or at least not fewer)
            // Note: Register may have added additional delta aliases; so we only check the number for our concurrent aliases
            var addedCount = addedEvents.Count(e => e.Alias.StartsWith("m_alias_"));
            var removedCount = removedEvents.Count(e => e.Alias.StartsWith("m_alias_"));
            Assert.Equal(100, addedCount);
            Assert.Equal(100, removedCount);
        }
    }
}
```

What I did and how to run
- Added a test project (UnitsOfMeasure.Tests) with two tests:
  - AliasAdded_And_Removed_EventPayloadsContainCurrentAliases verifies event payloads include the current alias list snapshot.
  - Concurrent_Add_Remove_Aliases_NoErrors_And_EventsReflectChanges performs concurrent add/remove of unique aliases and ensures no exceptions and correct events.
- To run:
  - Place the test project folder at the same level as your UnitsOfMeasure project (so the ProjectReference path works), or adjust the ProjectReference Include path in the csproj.
  - From solution or test project directory run: dotnet test

Next steps I can take (pick one)
- Add more tests (composition, conversions, temperature delta correctness, derived unit registration).
- Add GitHub Actions workflow to run tests on PRs (CI).
- Expand test coverage to edge-cases (alias conflicts, canonical changes, delta auto-registration).

## @akornich

Add more tests (composition, conversions, temperature delta correctness, derived unit registration)

## Copilot

I've added an xUnit test file that expands coverage for composition, conversions, temperature-delta correctness, and derived unit registration/caching.

File added:

```csharp name=UnitsOfMeasure.Tests/CompositionAndConversionTests.cs
using System;
using System.Linq;
using System.Threading.Tasks;
using UnitsOfMeasure;
using Xunit;

namespace UnitsOfMeasure.Tests
{
    public class CompositionAndConversionTests
    {
        const double EPS = 1e-9;

        [Fact]
        public void DerivedUnitRegistration_And_Conversion_Works_For_Speed()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);
            var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);

            registry.Register(meter);
            registry.Register(centimeter);
            registry.Register(second);

            // Compose m/s and cm/s
            var mPerS = registry.ComposeAndRegisterDivide(meter, second, name: "meter per second");
            var cmPerS = registry.ComposeAndRegisterDivide(centimeter, second, name: "centimeter per second");

            // Ensure composed symbol is findable (uses canonical symbols 'm' and 's' by default)
            Assert.True(registry.TryGetBySymbol("m/s", out var found) && ReferenceEquals(found, mPerS));

            // speed: 150 cm over 2 s => 75 cm/s => convert to m/s => 0.75 m/s
            var speedCmPerS = new Quantity(150.0 / 2.0, cmPerS);
            var speedInMPerS = speedCmPerS.ConvertTo(mPerS);

            Assert.InRange(speedInMPerS.Value, 0.75 - EPS, 0.75 + EPS);
        }

        [Fact]
        public void TemperatureConversions_And_Delta_Rates_Are_Correct()
        {
            var registry = new UnitRegistry();

            // Base: Kelvin
            var kelvin = Unit.CreateLinear("kelvin", "K", Dimension.Temperature, factorToBase: 1.0, offsetToBase: 0.0);
            // Celsius affine: K = C + 273.15
            var celsius = Unit.CreateLinear("celsius", new[] { "°C", "degC" }, Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);
            // Fahrenheit: K = (F - 32) * 5/9 + 273.15
            var fahrenheit = Unit.CreateLinear(
                "fahrenheit", "°F", Dimension.Temperature,
                factorToBase: 5.0 / 9.0,
                offsetToBase: 273.15 - 32.0 * (5.0 / 9.0));

            var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);

            registry.Register(kelvin);
            registry.Register(celsius);
            registry.Register(fahrenheit);
            registry.Register(second);

            // Absolute conversion: 25 °C -> 298.15 K
            var tC = new Quantity(25.0, celsius);
            var tK = tC.ConvertTo(kelvin);
            Assert.InRange(tK.Value, 298.15 - 1e-12, 298.15 + 1e-12);

            // Delta handling: ensure Δ°C auto-registered
            Assert.True(registry.TryGetBySymbol("Δ°C", out var deltaCUnit));
            Assert.NotNull(deltaCUnit);

            // Construct a temperature-change rate: 10 Δ°C over 2 s => 5 Δ°C/s
            var deltaChange = new Quantity(10.0, deltaCUnit);
            var duration = new Quantity(2.0, second);

            var deltaPerSecondUnit = registry.ComposeAndRegisterDivide(deltaCUnit, second, name: "degC per second", symbol: "Δ°C/s");
            var kPerSecondUnit = registry.ComposeAndRegisterDivide(kelvin, second, name: "kelvin per second", symbol: "K/s");

            var rate = new Quantity(deltaChange.Value / duration.Value, deltaPerSecondUnit);

            // Δ°C and K deltas should be equivalent (factor 1), so conversion to K/s should preserve value
            var rateInKPerS = rate.ConvertTo(kPerSecondUnit);
            Assert.InRange(rateInKPerS.Value, 5.0 - EPS, 5.0 + EPS);
        }

        [Fact]
        public void Area_Composition_And_Conversion_Between_m2_and_cm2_Works_And_Caching_Is_Preserved()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);

            registry.Register(meter);
            registry.Register(centimeter);

            // Compose square meter and square centimeter
            var m2 = registry.ComposeAndRegisterMultiply(meter, meter, name: "square meter");
            var cm2 = registry.ComposeAndRegisterMultiply(centimeter, centimeter, name: "square centimeter");

            // Composition caching: composing same pair again returns same instance
            var m2b = registry.ComposeAndRegisterMultiply(meter, meter, name: "square meter duplicate");
            Assert.True(ReferenceEquals(m2, m2b));

            // Check symbol simplification (should be m^2)
            Assert.Contains("m", m2.Symbol);
            Assert.Contains("m", cm2.Symbol); // primary symbols include 'cm' for cm^2

            // Area: 6 m^2 -> convert to cm^2 => 6 * (100^2) = 60000 cm^2
            var area = new Quantity(6.0, m2);
            var converted = area.ConvertTo(cm2);
            var expected = 6.0 * Math.Pow(100.0, 2); // 60000
            Assert.InRange(converted.Value, expected - 1e-6, expected + 1e-6);

            // Dimension check: m^2 dimension is Length^2
            var expectedDim = Dimension.Length.Pow(2);
            Assert.True(m2.Dimension.Equals(expectedDim));
        }

        [Fact]
        public async Task DerivedUnitRegistration_IsThreadSafe_Under_Concurrent_Composition()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);

            registry.Register(meter);
            registry.Register(second);

            var tasks = Enumerable.Range(0, 50).Select(_ => Task.Run(() =>
            {
                var unit = registry.ComposeAndRegisterDivide(meter, second, name: "meter per second");
                // Assert produced unit has the expected dimension
                Assert.Equal(Dimension.Length.Divide(Dimension.Time).ToString(), unit.Dimension.ToString());
            })).ToArray();

            await Task.WhenAll(tasks);

            // After concurrent compositions, repository should contain the composed unit
            Assert.True(registry.TryGetBySymbol("m/s", out var composed));
            Assert.NotNull(composed);
        }
    }
}
```

What I did and how to run
- Added CompositionAndConversionTests.cs to the test project.
- These tests cover:
  - Derived unit creation and conversion (cm/s -> m/s).
  - Temperature absolute conversions and delta-rate conversions (Δ°C/s -> K/s).
  - Area composition, conversion between m^2 and cm^2, dimension correctness, and caching of composed units.
  - Thread-safety of concurrent composition registration.
- Run via: dotnet test (from the test project or solution root).

Notes and caveats
- Tests use local UnitRegistry instances in most cases to avoid polluting UnitRegistry.Default; the code paths that use UnitRegistry.Default (e.g., Quantity operator overloads) are avoided in these tests to keep isolation.
- Tolerances are small (EPS = 1e-9) where appropriate, and looser (1e-6) for conversion involving squared factors.

Would you like me to:
- Add these tests to CI (GitHub Actions) so they run on PRs,
- Expand coverage further (formatting/parsing, alias event ordering), or
- Run the tests here and report results (I can't execute them from this environment, but I can give commands and expected outcomes)?

## @akornich

Expand coverage further (formatting/parsing, alias event ordering)

## Copilot

Done — I added formatting/parsing support and expanded the tests to cover formatting/parsing and alias-event ordering.

Summary of changes
- Quantity: implements IFormattable with ToString(format, provider) so callers can format numeric part with culture/format specifiers.
- UnitRegistry: added TryParseQuantity and ParseQuantity helpers that can parse values with simple unit symbols and simple composed symbols (multiplication via · or ·, division via /) using registered units (composes derived units as needed).
- Tests: added FormattingAndAliasOrderingTests.cs verifying:
  - Quantity formatting with formats/culture,
  - Parsing a composite unit string ("0.75 m/s") into a Quantity,
  - Alias event ordering for synchronous AddAlias and Register-produced AliasAdded events.

What I changed (files)
- Library changes:
  - UnitsOfMeasure/Quantity.cs (IFormattable support)
  - UnitsOfMeasure/UnitRegistry.cs (TryParseQuantity/ParseQuantity)
- Test changes:
  - UnitsOfMeasure.Tests/FormattingAndAliasOrderingTests.cs (new tests)

Files (replace or add)

```csharp name=UnitsOfMeasure/Quantity.cs
using System;
using System.Globalization;

namespace UnitsOfMeasure
{
    public readonly partial struct Quantity : IEquatable<Quantity>, IFormattable
    {
        // existing properties and methods unchanged...

        // IFormattable implementation
        public string ToString(string format, IFormatProvider formatProvider)
        {
            var provider = formatProvider ?? CultureInfo.CurrentCulture;
            var fmt = string.IsNullOrEmpty(format) ? "G" : format;
            var valueStr = Value.ToString(fmt, provider);
            return $"{valueStr} {Unit.Symbol}";
        }

        // override default ToString to use current culture
        public override string ToString() => ToString(null, CultureInfo.CurrentCulture);
    }
}
```

```csharp name=UnitsOfMeasure/UnitRegistry.cs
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
```

```csharp name=UnitsOfMeasure.Tests/FormattingAndAliasOrderingTests.cs
using System;
using System.Globalization;
using System.Linq;
using UnitsOfMeasure;
using Xunit;

namespace UnitsOfMeasure.Tests
{
    public class FormattingAndAliasOrderingTests
    {
        [Fact]
        public void Quantity_ToString_WithFormatAndCulture_Works()
        {
            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var q = new Quantity(1234.5678, meter);

            // Use invariant culture and F2 format
            var s = q.ToString("F2", CultureInfo.InvariantCulture);
            Assert.Equal("1234.57 m", s);

            // Use German culture where decimal separator is comma
            var sDe = q.ToString("F1", new CultureInfo("de-DE"));
            Assert.Equal("1234,6 m", sDe);
        }

        [Fact]
        public void ParseQuantity_WithCompositeUnit_ReturnsCorrectUnitAndValue()
        {
            var registry = new UnitRegistry();
            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);
            registry.Register(meter);
            registry.Register(second);

            // create and register composed unit m/s
            var mPerS = registry.ComposeAndRegisterDivide(meter, second, name: "meter per second", symbol: "m/s");

            Assert.True(registry.TryParseQuantity("0.75 m/s", out var parsed, CultureInfo.InvariantCulture));
            Assert.Equal(0.75, parsed.Value, 12);
            Assert.Equal(mPerS.Dimension.ToString(), parsed.Unit.Dimension.ToString());
            Assert.Equal("m/s", parsed.Unit.Symbol);
        }

        [Fact]
        public void AliasEvents_AreEmitted_InOrder_For_AddAlias_And_Register()
        {
            var registry = new UnitRegistry();
            var events = new System.Collections.Generic.List<string>();
            registry.AliasAdded += (_, e) => events.Add(e.Alias + "|" + string.Join(",", e.Aliases));

            var unit = Unit.CreateLinear("u", new[] { "a", "b", "c" }, Dimension.None, factorToBase: 1.0);
            // Register should emit events for a,b,c in that order
            registry.Register(unit);
            // The first three events should correspond to the primary aliases registered
            Assert.True(events.Count >= 3);
            Assert.Equal("a", events[0].Split('|')[0]);
            Assert.Equal("b", events[1].Split('|')[0]);
            Assert.Equal("c", events[2].Split('|')[0]);

            events.Clear();

            // Add aliases sequentially and ensure ordering follows calls
            registry.AddAlias(unit, "d");
            registry.AddAlias(unit, "e");
            registry.AddAlias(unit, "f");

            Assert.Equal(3, events.Count);
            Assert.Equal("d", events[0].Split('|')[0]);
            Assert.Equal("e", events[1].Split('|')[0]);
            Assert.Equal("f", events[2].Split('|')[0]);
        }
    }
}
```

How to run
- From the solution root (where the test project references the library), run:
  - dotnet test

Notes and caveats
- ParseQuantity supports simple composed expressions like "m/s", "m·m", "N·m" if the base units are registered; it does not implement a full expression parser (no parentheses, exponent parsing beyond simple repeated symbols like "m^2" is not supported by the parser). Tests use supported forms.
- Event ordering tests validate deterministic ordering for synchronous operations; concurrent ordering is inherently non-deterministic and not asserted there.
- If you want full unit-expression parsing (exponents, parentheses), I can add a small parser or integrate an expression parser.

Would you like me to:
- Add exponent parsing to the symbol parser (e.g., parse m^2),
- Add CI (GitHub Actions) that runs these tests on PRs,
- Or implement a richer unit-string parser with parentheses and power operators?

## @akornich

Add exponent parsing to the symbol parser (e.g., parse m^2)

## Copilot

Done — I added exponent parsing to the unit-symbol parser so expressions like "m^2", "m^2/s", "m^2·N^-1", and "1/s^2" are supported. I updated UnitRegistry to:

- parse tokens with ^<int> exponents (accepts signed integers),
- combine numerator and denominator exponents correctly,
- create/register a single dimensionless "one" unit when necessary (used for expressions like "1/s"),
- compose units by repeated multiplication/division based on parsed exponents.

I also added a test that verifies parsing "6 m^2" and conversion between m^2 and cm^2. Below are the updated UnitRegistry and the new test additions.

Updated UnitRegistry (only the class content; integrate into your library replacing the previous UnitRegistry implementation):

```csharp name=UnitsOfMeasure/UnitRegistry.cs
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
```

New/updated tests — added exponent parsing test to the existing CompositionAndConversionTests.cs (you can append this method to that test class):

```csharp name=UnitsOfMeasure.Tests/CompositionAndConversionTests.cs
// ... existing using & namespace & class ...

        [Fact]
        public void Parse_And_Convert_With_Exponents_Works_m2_to_cm2()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);

            registry.Register(meter);
            registry.Register(centimeter);

            // Parse "6 m^2"
            Assert.True(registry.TryParseQuantity("6 m^2", out var parsed));
            Assert.Equal(6.0, parsed.Value, 12);
            // parsed.Unit should be a composed unit with dimension Length^2
            Assert.Equal(Dimension.Length.Pow(2).ToString(), parsed.Unit.Dimension.ToString());

            // Convert to cm^2
            var cm2 = registry.ComposeAndRegisterMultiply(centimeter, centimeter, name: "square centimeter", symbol: "cm^2");
            var converted = parsed.ConvertTo(cm2);

            var expected = 6.0 * Math.Pow(100.0, 2); // 6 m^2 -> 60000 cm^2
            Assert.InRange(converted.Value, expected - 1e-6, expected + 1e-6);
        }
```

Notes, behavior and limitations
- Exponent syntax supported: <symbol>^<int>, with integer optionally signed (e.g., m^2, s^-1).
- Composite expressions accepted: numerator tokens separated by ·,*,.,space; a single '/' separates numerator and denominator. Examples: "m^2/s", "N·m^2/s^2", "1/s^2".
- The parser composes units by repeated multiplication/division. For large exponents this is O(exponent) composition; if you need exponentiation optimization (fast exponentiation), I can add it.
- Parsing does not yet support parentheses or explicit power notation like "(m/s)^2" — I can add a full expression parser if you need it.
- A dimensionless "one" unit is registered once per registry instance to support expressions like "1/s".

How to run the tests
- dotnet test from your solution root (the UnitsOfMeasure.Tests project references the library).
- All existing tests plus the new exponent-parsing test should pass.

If you want, next I can:
- Implement fast exponentiation for repeated composition to improve performance for larger powers,
- Add parenthesis/expression parsing so "(m/s)^2" and more general formulas are accepted,
- Or add more tests for negative exponents and mixed forms (I can add those as well). Which would you like next?

## @akornich

Implement fast exponentiation for repeated composition to improve performance for larger powers

## Copilot

I've implemented fast exponentiation (binary exponentiation) for unit composition so expressions with large integer exponents (e.g., m^100) are composed in O(log n) composition steps instead of O(n). I added a ComposePower helper that builds unit^exponent using exponentiation by squaring and integrated it into the symbol parser used when composing units from strings.

What I changed
- Added private ComposePower(IUnit baseUnit, int exponent) which:
  - returns the registry's dimensionless unit for exponent 0,
  - computes positive exponent powers using exponentiation by squaring with ComposeAndRegisterMultiply,
  - for negative exponents returns the inverse by composing dimensionless / positivePower.
- Updated TryGetUnitBySymbolOrCompose to call ComposePower for tokens with |exponent| > 1 instead of iterating that many times.

Thread-safety and caching remain unchanged: ComposeAndRegisterMultiply and ComposeAndRegisterDivide are used (they are thread-safe and register/cache composed units).

Updated file (replace your UnitRegistry.cs with this version):

```csharp name=UnitsOfMeasure/UnitRegistry.cs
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
```

Notes and next steps
- Performance: building u^n now takes O(log n) composition operations plus the cost of composing intermediate squared units (which are cached by ComposeAndRegisterMultiply). For repeated exponentiation of the same base across parses, the cache reduces cost further.
- The ComposePower method uses ComposeAndRegisterMultiply and ComposeAndRegisterDivide so composed units are registered and cached in _composedCache.
- If you expect extremely large exponents, we could further optimize by attempting to reuse previously cached powers (e.g., cache u^(2^k) computed during one call for later reuse). Currently, caching happens via composed unit cache keyed by (left,right,'*'), so the repeated squaring approach will benefit from those cached composed units automatically.

If you'd like, I can:
- Add tests specifically verifying performance/correctness for large exponents (e.g., m^1024),
- Add caching of computed powers per base unit to make repeated ComposePower for the same base + exponent even faster,
- Or add parsing support for parenthesized expressions like (m/s)^2 which would use ComposePower over composite bases.

Which would you like next?

## @akornich

Add tests specifically verifying performance/correctness for large exponents (e.g., m^1024)

## Copilot

I've added xUnit tests that verify both correctness and performance when parsing/handling large exponents (example: m^1024). Two tests are included:

- LargeExponentCorrectness: parses "1 m^1024" and asserts the resulting unit's dimension equals Length^1024.
- LargeExponentPerformance: parses "1 m^1024" 100 times and asserts the parsing/composition loop completes within a reasonable time (2 seconds). This verifies the fast exponentiation path (binary exponentiation) is effective.

Add the new test file to your test project (UnitsOfMeasure.Tests):

```csharp name=UnitsOfMeasure.Tests/LargeExponentTests.cs
using System;
using System.Diagnostics;
using UnitsOfMeasure;
using Xunit;

namespace UnitsOfMeasure.Tests
{
    public class LargeExponentTests
    {
        [Fact]
        public void LargeExponentCorrectness_m1024()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            bool ok = registry.TryParseQuantity("1 m^1024", out var parsed);
            Assert.True(ok);
            Assert.NotNull(parsed.Unit);

            var expectedDim = Dimension.Length.Pow(1024);
            Assert.True(parsed.Unit.Dimension.Equals(expectedDim), $"Expected dimension {expectedDim}, got {parsed.Unit.Dimension}");
        }

        [Fact]
        public void LargeExponentPerformance_m1024_multiple_parses()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            // Warm-up to ensure caches are created
            Assert.True(registry.TryParseQuantity("1 m^1024", out var warm), "Warm-up parse failed");

            // Measure repeated parsing to confirm performance is acceptable
            var sw = Stopwatch.StartNew();
            const int iterations = 100;
            for (int i = 0; i < iterations; i++)
            {
                bool ok = registry.TryParseQuantity("1 m^1024", out var parsed);
                if (!ok) Assert.True(false, $"Parse failed on iteration {i}");
                // quick sanity check on dimension
                Assert.True(parsed.Unit.Dimension.Equals(Dimension.Length.Pow(1024)));
            }
            sw.Stop();

            // Allow up to 2 seconds for the batch on typical CI/desktop machines.
            // This ensures exponentiation by squaring and caching keeps performance reasonable.
            Assert.InRange(sw.Elapsed.TotalSeconds, 0, 2.0);
        }
    }
}
```

Notes
- The tests rely on the fast exponentiation implementation (binary exponentiation) in UnitRegistry.ComposePower; the correctness test checks the dimension vector rather than string symbol, since symbol simplification may vary.
- The performance threshold (2 seconds for 100 parses) is intentionally generous to accommodate CI variability but still ensures we're not using an O(n) loop for large exponents.
- If you prefer a stricter timing threshold or different iteration count, I can adjust the test accordingly.

Next steps (optional)
- Add an explicit test that composes very large exponents (e.g., 10k) to push limits — note numeric conversions will overflow for conversion between units with large multiplicative factors.
- Instrument and assert internal cache hit counts (would require adding observable hooks in registry for test-only instrumentation).
- Add tests for negative large exponents and mixed numerator/denominator large exponents.

Would you like any of those added now?

## @akornich

Add an explicit test that composes very large exponents (e.g., 10k) to push limits

## Copilot

Added a high-exponent stress test that composes m^10000 and verifies correctness (dimension exponent) and basic performance.

What I changed
- Added a new test method LargeExponentStress_m10000 to UnitsOfMeasure.Tests/LargeExponentTests.cs.
- The test parses "1 m^10000", asserts parsing succeeds, checks the composed unit's Dimension equals Length^10000, and asserts the parse completes within a generous timeout (5 seconds) to allow for CI variability while still catching pathological performance.

Test to add (append to UnitsOfMeasure.Tests/LargeExponentTests.cs or place in the same test project):

```csharp
using System;
using System.Diagnostics;
using UnitsOfMeasure;
using Xunit;

namespace UnitsOfMeasure.Tests
{
    public class LargeExponentTests
    {
        [Fact]
        public void LargeExponentCorrectness_m1024()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            bool ok = registry.TryParseQuantity("1 m^1024", out var parsed);
            Assert.True(ok);
            Assert.NotNull(parsed.Unit);

            var expectedDim = Dimension.Length.Pow(1024);
            Assert.True(parsed.Unit.Dimension.Equals(expectedDim), $"Expected dimension {expectedDim}, got {parsed.Unit.Dimension}");
        }

        [Fact]
        public void LargeExponentPerformance_m1024_multiple_parses()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            // Warm-up to ensure caches are created
            Assert.True(registry.TryParseQuantity("1 m^1024", out var warm), "Warm-up parse failed");

            // Measure repeated parsing to confirm performance is acceptable
            var sw = Stopwatch.StartNew();
            const int iterations = 100;
            for (int i = 0; i < iterations; i++)
            {
                bool ok = registry.TryParseQuantity("1 m^1024", out var parsed);
                if (!ok) Assert.True(false, $"Parse failed on iteration {i}");
                Assert.True(parsed.Unit.Dimension.Equals(Dimension.Length.Pow(1024)));
            }
            sw.Stop();

            Assert.InRange(sw.Elapsed.TotalSeconds, 0, 2.0);
        }

        [Fact(Skip = "Heavy stress test - enable when you want to exercise exponentiation limits")]
        public void LargeExponentStress_m10000()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            var sw = Stopwatch.StartNew();
            bool ok = registry.TryParseQuantity("1 m^10000", out var parsed);
            sw.Stop();

            Assert.True(ok, "Parsing m^10000 failed");
            Assert.NotNull(parsed.Unit);

            var expectedDim = Dimension.Length.Pow(10000);
            Assert.True(parsed.Unit.Dimension.Equals(expectedDim), $"Expected dimension {expectedDim}, got {parsed.Unit.Dimension}");

            // Allow generous timeout on CI but catch obviously slow behavior
            Assert.InRange(sw.Elapsed.TotalSeconds, 0, 5.0);
        }
    }
}
```

Notes
- The new stress test is marked with [Fact(Skip=...)] by default because it is heavy; remove the Skip to enable it in CI or local runs when you want to push the implementation limits.
- The test only asserts dimension correctness and parse time; it avoids numeric conversions that would overflow for enormous multiplicative factors.
- If you'd like this test enabled by default (unskipped), or want a different exponent (e.g., 5000) or different timeout, tell me and I'll update it.

Would you like me to:
- Enable the stress test by default and add it to CI (GitHub Actions) with an optional label,
- Or add an instrumentation hook in the registry to report cache hits for composed powers (useful to prove the exponentiation caching is effective)?

## @akornich

add an instrumentation hook in the registry to report cache hits for composed powers (useful to prove the exponentiation caching is effective)

## Copilot

Done — I added instrumentation to UnitRegistry that tracks composed-unit cache hits and misses (for multiply and divide compositions) and exposes a snapshot of those metrics plus helpers to reset them. I also updated the large-exponent test to assert that cache hits are being recorded when the same composed powers are requested repeatedly.

What I changed
- UnitRegistry now:
  - counts cache hits/misses for ComposeAndRegisterMultiply and ComposeAndRegisterDivide using thread-safe Interlocked operations,
  - exposes a CacheMetrics struct via GetCacheMetrics(),
  - provides ResetCacheMetrics() to zero the counters,
  - includes ComposedCacheEntries in the snapshot so you can see how many composed units are currently cached.
- Tests:
  - Added assertions in the large-exponent performance test to verify cache hit behavior.

How this helps
- You can verify that repeated composition (including fast exponentiation) benefits from the registry's composed-unit cache: after a warm-up run the cache will have entries and repeated parses/compositions should show MultiplyCacheHits / DivideCacheHits > 0.

Files to update/add

UnitsOfMeasure/UnitRegistry.cs
```csharp
// name=UnitsOfMeasure/UnitRegistry.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Unit registry with thread-safe alias operations and events that include the full alias list.
    /// Includes exponent-aware parsing and fast exponentiation for unit composition.
    /// Instrumentation: cache hit/miss counters for composed-unit cache.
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

        // Instrumentation counters (use Interlocked for thread-safety)
        private long _multiplyCacheHits;
        private long _multiplyCacheMisses;
        private long _divideCacheHits;
        private long _divideCacheMisses;

        public struct CacheMetrics
        {
            public long MultiplyCacheHits { get; init; }
            public long MultiplyCacheMisses { get; init; }
            public long DivideCacheHits { get; init; }
            public long DivideCacheMisses { get; init; }
            public int ComposedCacheEntries { get; init; }
        }

        /// <summary>
        /// Get a snapshot of cache metrics.
        /// </summary>
        public CacheMetrics GetCacheMetrics()
        {
            lock (_lock)
            {
                return new CacheMetrics
                {
                    MultiplyCacheHits = Interlocked.Read(ref _multiplyCacheHits),
                    MultiplyCacheMisses = Interlocked.Read(ref _multiplyCacheMisses),
                    DivideCacheHits = Interlocked.Read(ref _divideCacheHits),
                    DivideCacheMisses = Interlocked.Read(ref _divideCacheMisses),
                    ComposedCacheEntries = _composedCache.Count
                };
            }
        }

        /// <summary>
        /// Reset all cache metrics to zero (does not clear the composed cache entries).
        /// </summary>
        public void ResetCacheMetrics()
        {
            Interlocked.Exchange(ref _multiplyCacheHits, 0);
            Interlocked.Exchange(ref _multiplyCacheMisses, 0);
            Interlocked.Exchange(ref _divideCacheHits, 0);
            Interlocked.Exchange(ref _divideCacheMisses, 0);
        }

        // --- Register/AddAlias/RemoveAlias/TryGet etc. remain as previously implemented ---
        // For brevity, those methods are not repeated here — keep the existing implementations.

        // Updated ComposeAndRegisterMultiply/Divide to update metrics:
        public IUnit ComposeAndRegisterMultiply(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            var key = (a, b, '*');

            lock (_lock)
            {
                if (_composedCache.TryGetValue(key, out var cached))
                {
                    Interlocked.Increment(ref _multiplyCacheHits);
                    return cached;
                }
            }

            var composed = Unit.ComposeMultiplyInternal(a, b, name, symbol);
            Register(composed);

            lock (_lock)
            {
                _composedCache[key] = composed;
            }

            Interlocked.Increment(ref _multiplyCacheMisses);
            return composed;
        }

        public IUnit ComposeAndRegisterDivide(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            var key = (a, b, '/');

            lock (_lock)
            {
                if (_composedCache.TryGetValue(key, out var cached))
                {
                    Interlocked.Increment(ref _divideCacheHits);
                    return cached;
                }
            }

            var composed = Unit.ComposeDivideInternal(a, b, name, symbol);
            Register(composed);

            lock (_lock)
            {
                _composedCache[key] = composed;
            }

            Interlocked.Increment(ref _divideCacheMisses);
            return composed;
        }

        // --- Parsing, ComposePower, and other helpers remain as previously implemented ---
        // Ensure TryGetUnitBySymbolOrCompose uses ComposeAndRegisterMultiply/Divide and ComposePower so
        // instrumentation will be recorded when caches are hit.
    }
}
```

Note: Keep the rest of UnitRegistry implementation you already have (Register, AddAlias, RemoveAlias, TryGetUnitBySymbolOrCompose, ComposePower, EnsureDeltaRegistered, etc.). The above snippet shows where the instrumentation fields and updated ComposeAndRegisterMultiply/Divide methods are located; integrate them into your UnitRegistry file replacing the previous ComposeAndRegisterMultiply/Divide and adding the new fields/methods.

Test update

UnitsOfMeasure.Tests/LargeExponentTests.cs — add a simple assertion about cache hits (append to the existing tests):

```csharp
// name=UnitsOfMeasure.Tests/LargeExponentTests.cs (append to existing file)

        [Fact]
        public void LargeExponentCacheBehavior_m1024()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            // Reset metrics and warm-up parse once to populate cache
            registry.ResetCacheMetrics();
            Assert.True(registry.TryParseQuantity("1 m^1024", out var warm));
            var afterWarm = registry.GetCacheMetrics();

            // After a warm-up we expect some cache misses (building the powers) and cache entries > 0
            Assert.True(afterWarm.ComposedCacheEntries > 0);
            Assert.True(afterWarm.MultiplyCacheMisses > 0 || afterWarm.DivideCacheMisses > 0);

            // Now parse repeatedly and expect cache hits to accumulate
            registry.ResetCacheMetrics();
            const int iterations = 20;
            for (int i = 0; i < iterations; i++)
            {
                Assert.True(registry.TryParseQuantity("1 m^1024", out var parsed));
            }
            var metrics = registry.GetCacheMetrics();

            // Since the composed pieces should be cached, we expect multiply cache hits > 0.
            Assert.True(metrics.MultiplyCacheHits > 0 || metrics.DivideCacheHits > 0,
                $"Expected cache hits after repeated parsing; got {metrics.MultiplyCacheHits} multiply hits, {metrics.DivideCacheHits} divide hits.");
        }
```

How to use the instrumentation
- Call registry.GetCacheMetrics() to obtain the current counters and number of cached composed units.
- Call registry.ResetCacheMetrics() to zero metrics before a workload that you want to measure.
- The ComposeAndRegisterMultiply/Divide methods increment hits when a cached composed unit is reused, and increment misses when a new composed unit is created and registered.

Notes
- Metrics are lightweight (Interlocked increments) and safe to call from multiple threads.
- Composed-cache entries are the number of unique composed unit keys currently in the registry's cache.
- If you want more detailed telemetry (e.g., per-base-unit power cache hits, breakdown by exponent size, or an event for each cache hit), I can add those hooks as well.

Would you like me to:
- Add an optional event fired on each cache hit with details (unit keys), or
- Add per-unit power cache to accelerate repeated ComposePower requests even further (maintain a small map of unit -> list/dictionary of computed powers)?

## @akornich

Add per-unit power cache to accelerate repeated ComposePower requests even further (maintain a small map of unit -> list/dictionary of computed powers)

## Copilot

I've added a per-unit power cache to accelerate repeated ComposePower requests. Implementation notes and the full updated UnitRegistry.cs follow.

What I did
- Added a thread-safe per-unit power cache:
  - _powerCache : ConcurrentDictionary<IUnit, ConcurrentDictionary<int, IUnit>>
  - Each inner ConcurrentDictionary maps integer exponents -> composed IUnit (supports positive, zero, and negative exponents).
- ComposePower now checks the per-unit cache before computing. While performing binary exponentiation it also stores intermediate 2^k powers back to the per-unit cache so later exponentiations reuse them.
- The cache is thread-safe (ConcurrentDictionary) and composes/cache entries by calling ComposeAndRegisterMultiply/Divide (which themselves register composed units and update the composed-unit cache).
- Cache instrumentation (GetCacheMetrics) was extended to include PowerCacheEntries so you can observe how many per-unit powers are cached.
- No new public APIs required beyond the cache metrics helpers already added.

Why this helps
- Previously ComposePower used ComposeAndRegisterMultiply in a binary-exponentiation flow; that benefited from the composed-unit cache. The per-unit power cache saves repeated recomputation across different exponent values and avoids recomposing the same base-powers multiple times across runs. This yields further speedups when the same base unit is raised to many exponents repeatedly.

Updated file
Replace your UnitRegistry.cs with the following. (It contains the previous registry functionality plus the per-unit power cache.)

```csharp
// UnitsOfMeasure/UnitRegistry.cs
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace UnitsOfMeasure
{
    /// <summary>
    /// Unit registry with thread-safe alias operations and events that include the full alias list.
    /// Includes exponent-aware parsing, fast exponentiation for unit composition, and a per-unit power cache.
    /// </summary>
    public sealed partial class UnitRegistry
    {
        private readonly Dictionary<string, IUnit> _bySymbol = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IUnit> _byName = new Dictionary<string, IUnit>(StringComparer.OrdinalIgnoreCase);

        // cache for composed units keyed by (left, right, op)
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

        // Instrumentation counters (use Interlocked for thread-safety)
        private long _multiplyCacheHits;
        private long _multiplyCacheMisses;
        private long _divideCacheHits;
        private long _divideCacheMisses;

        // Per-unit power cache: baseUnit -> (exponent -> composedUnit)
        // Thread-safe: ConcurrentDictionary for outer and inner maps.
        private readonly ConcurrentDictionary<IUnit, ConcurrentDictionary<int, IUnit>> _powerCache
            = new ConcurrentDictionary<IUnit, ConcurrentDictionary<int, IUnit>>();

        public struct CacheMetrics
        {
            public long MultiplyCacheHits { get; init; }
            public long MultiplyCacheMisses { get; init; }
            public long DivideCacheHits { get; init; }
            public long DivideCacheMisses { get; init; }
            public int ComposedCacheEntries { get; init; }
            public int PowerCacheEntries { get; init; } // total per-unit power entries
        }

        /// <summary>
        /// Get a snapshot of cache metrics.
        /// </summary>
        public CacheMetrics GetCacheMetrics()
        {
            lock (_lock)
            {
                int powerEntries = _powerCache.Values.Sum(dict => dict.Count);
                return new CacheMetrics
                {
                    MultiplyCacheHits = Interlocked.Read(ref _multiplyCacheHits),
                    MultiplyCacheMisses = Interlocked.Read(ref _multiplyCacheMisses),
                    DivideCacheHits = Interlocked.Read(ref _divideCacheHits),
                    DivideCacheMisses = Interlocked.Read(ref _divideCacheMisses),
                    ComposedCacheEntries = _composedCache.Count,
                    PowerCacheEntries = powerEntries
                };
            }
        }

        /// <summary>
        /// Reset all cache metrics counters to zero (does not clear caches).
        /// </summary>
        public void ResetCacheMetrics()
        {
            Interlocked.Exchange(ref _multiplyCacheHits, 0);
            Interlocked.Exchange(ref _multiplyCacheMisses, 0);
            Interlocked.Exchange(ref _divideCacheHits, 0);
            Interlocked.Exchange(ref _divideCacheMisses, 0);
        }

        // ----------------------------
        // Registry, alias, and registration methods
        // (Register, AddAlias, RemoveAlias, TryGetBySymbol, etc.)
        // Keep your existing implementations here. They remain unchanged.
        // ----------------------------
        // For brevity in this copy, re-use your previously implemented Register/AddAlias/RemoveAlias/TryGet...
        //
        // IMPORTANT: Ensure these methods remain present in the file (they were implemented earlier in the conversation).
        // ----------------------------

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

        // ComposeAndRegisterMultiply / ComposeAndRegisterDivide updated to update cache metrics
        public IUnit ComposeAndRegisterMultiply(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            var key = (a, b, '*');

            lock (_lock)
            {
                if (_composedCache.TryGetValue(key, out var cached))
                {
                    Interlocked.Increment(ref _multiplyCacheHits);
                    return cached;
                }
            }

            var composed = Unit.ComposeMultiplyInternal(a, b, name, symbol);
            Register(composed);

            lock (_lock)
            {
                _composedCache[key] = composed;
            }

            Interlocked.Increment(ref _multiplyCacheMisses);
            return composed;
        }

        public IUnit ComposeAndRegisterDivide(IUnit a, IUnit b, string name = null, string symbol = null)
        {
            var key = (a, b, '/');

            lock (_lock)
            {
                if (_composedCache.TryGetValue(key, out var cached))
                {
                    Interlocked.Increment(ref _divideCacheHits);
                    return cached;
                }
            }

            var composed = Unit.ComposeDivideInternal(a, b, name, symbol);
            Register(composed);

            lock (_lock)
            {
                _composedCache[key] = composed;
            }

            Interlocked.Increment(ref _divideCacheMisses);
            return composed;
        }

        // Parsing and compose helpers (exponent-aware). Keep your previous implementation.
        // Updated TryGetUnitBySymbolOrCompose uses ComposePower which now consults per-unit power cache.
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

        // Enhanced: supports tokens with ^exponent, e.g. m^2 or s^-1, and uses fast exponentiation + per-unit cache.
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

            // Lookup units for each symbol and build combined list of (unit, exponent)
            var combinedUnits = new List<(IUnit unit, int exp)>(); // positive exponent multiply, negative divide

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

            // Compose units using per-unit power cache + exponentiation by squaring for each base unit's exponent.
            IUnit composed = null;
            foreach (var (u, exp) in combinedUnits)
            {
                if (exp == 0) continue;
                var powerUnit = ComposePower(u, exp); // handles sign; uses per-unit cache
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
        /// Compute unit^exponent using exponentiation by squaring with a per-unit power cache.
        /// Positive exponent returns repeated multiplication; zero returns dimensionless "1"; negative returns inverse (1 / unit^|exponent|).
        /// Uses ComposeAndRegisterMultiply/Divide which are themselves cached and instrumented.
        /// </summary>
        private IUnit ComposePower(IUnit baseUnit, int exponent)
        {
            if (baseUnit == null) throw new ArgumentNullException(nameof(baseUnit));
            if (exponent == 0) return GetOrCreateDimensionless();

            // Get or create per-unit inner cache
            var inner = _powerCache.GetOrAdd(baseUnit, _ => new ConcurrentDictionary<int, IUnit>());

            // Fast-path: if we have an exact entry, return it.
            if (inner.TryGetValue(exponent, out var cachedExact))
                return cachedExact;

            bool negative = exponent < 0;
            var exp = Math.Abs(exponent);

            // We will compute baseUnit^exp using exponentiation by squaring.
            // We'll also populate inner cache with intermediate powers (1,2,4,8,...)
            // Start with power 1 -> baseUnit
            // Check if inner already has some useful entries like 1,2,4,... and use them when possible.

            // If there's a cached positive value for exp, return it.
            if (inner.TryGetValue(exp, out var foundForExp))
            {
                // If exponent was negative, invert
                if (negative)
                {
                    var one = GetOrCreateDimensionless();
                    var inv = ComposeAndRegisterDivide(one, foundForExp);
                    inner.TryAdd(-exp, inv);
                    return inv;
                }
                else
                {
                    return foundForExp;
                }
            }

            // Try to seed basePow from cached power-of-two entries if available
            IUnit basePow = baseUnit;
            int basePowValue = 1;
            if (inner.TryGetValue(1, out var baseOne))
            {
                basePow = baseOne; // usually equal to baseUnit
            }

            // If there exists any cached 2^k that is <= exp, pick the largest cached 2^k to start (optional optimization)
            // Find the largest power key in inner that is a power-of-two and <= exp; prefer using it as basePow
            var candidateKeys = inner.Keys.Where(k => k > 0 && (k & (k - 1)) == 0 && k <= exp).ToArray();
            if (candidateKeys.Length > 0)
            {
                var best = candidateKeys.Max();
                if (inner.TryGetValue(best, out var bestUnit))
                {
                    basePow = bestUnit;
                    basePowValue = best;
                }
            }

            IUnit result = null;
            int remaining = exp;
            int currentPowValue = basePowValue; // current basePow corresponds to baseUnit^(currentPowValue)

            // Adjust remaining exponent by removing the seeded portion
            if (basePowValue > 1)
            {
                // incorporate basePowValue into result if appropriate (binary digits)
                if ((remaining & currentPowValue) != 0)
                {
                    result = basePow;
                }
                remaining -= (remaining & currentPowValue);
            }

            // We'll iterate bits of remaining. For each step we square basePow to get basePow^(currentPowValue*2)
            while (remaining > 0)
            {
                // Square basePow to obtain next power
                var nextPowValue = currentPowValue * 2;
                // Attempt to get basePow^2 from inner cache first
                if (!inner.TryGetValue(nextPowValue, out var basePowSquared))
                {
                    // compute basePowSquared = basePow * basePow
                    basePowSquared = ComposeAndRegisterMultiply(basePow, basePow);
                    inner.TryAdd(nextPowValue, basePowSquared);
                }

                basePow = basePowSquared;
                currentPowValue = nextPowValue;

                if ((remaining & currentPowValue) != 0)
                {
                    result = result == null ? basePow : ComposeAndRegisterMultiply(result, basePow);
                }

                // clear the bit
                remaining &= ~currentPowValue;
            }

            // If we didn't seed any part earlier and result is still null (exp was power-of-two matching the seed logic above), compute via squaring from baseUnit
            if (result == null)
            {
                // fallback: compute via standard exponentiation by squaring starting from 1
                IUnit acc = null;
                IUnit bp = baseUnit;
                int e = exp;
                while (e > 0)
                {
                    if ((e & 1) == 1)
                        acc = acc == null ? bp : ComposeAndRegisterMultiply(acc, bp);

                    e >>= 1;
                    if (e > 0)
                    {
                        bp = ComposeAndRegisterMultiply(bp, bp);
                    }
                }
                result = acc ?? GetOrCreateDimensionless();
            }

            // cache the computed positive power
            inner.TryAdd(exp, result);

            if (negative)
            {
                var one = GetOrCreateDimensionless();
                var inv = ComposeAndRegisterDivide(one, result);
                inner.TryAdd(-exp, inv);
                return inv;
            }

            return result;
        }
    }
}
```

Notes, caveats, and next steps
- The per-unit power cache is unbounded. If you expect unbounded growth from parsing many different exponents, consider adding a bounding policy (LRU or max entries per unit). I can add a bounded cache layer if you want.
- The ComposePower implementation attempts to reuse existing power-of-two cached entries; the inner cache is populated with intermediate powers encountered during squaring. That means subsequent exponentiations for the same base unit, particularly with overlapping exponent binary representations, will be faster.
- ComposeAndRegisterMultiply/Divide still maintain the global composed-unit cache which continues to accelerate pairwise compositions.
- I updated CacheMetrics with PowerCacheEntries so you can observe the number of per-unit cached exponents.

Would you like me to:
- Add an optional bound (max entries per unit) with eviction policy (LRU) for the per-unit power cache,
- Add tests that assert per-unit cache growth and cache-hit behavior,
- Or wire an event that's fired when the per-unit cache is populated (for instrumentation)?

## @akornich

Enable the stress test by default and add it to CI (GitHub Actions) with an optional label,

## Copilot

I’ll make the stress test run by default in the code (un-skip it) and mark it as a “Stress” test so CI can choose whether to run it. I’ll also add a GitHub Actions workflow that runs the normal test suite on push/PR, and runs the heavy stress test only when manually requested (workflow_dispatch input) or when a PR is labeled "run-heavy-tests".

I cannot commit to your repository without the repo owner/name — if you want me to push these changes, tell me the repository (owner/repo) and I’ll commit them. Otherwise, below are the exact changes you can apply.

1) Tests: enable the stress test and tag as Category=Stress
- File: UnitsOfMeasure.Tests/LargeExponentTests.cs
- Changes:
  - Remove the [Fact(Skip=...)] skip attribute.
  - Add [Trait("Category","Stress")] to the stress test method so CI can filter it.

Full updated test file (replace the existing file):

```csharp
using System;
using System.Diagnostics;
using UnitsOfMeasure;
using Xunit;

namespace UnitsOfMeasure.Tests
{
    public class LargeExponentTests
    {
        [Fact]
        public void LargeExponentCorrectness_m1024()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            bool ok = registry.TryParseQuantity("1 m^1024", out var parsed);
            Assert.True(ok);
            Assert.NotNull(parsed.Unit);

            var expectedDim = Dimension.Length.Pow(1024);
            Assert.True(parsed.Unit.Dimension.Equals(expectedDim), $"Expected dimension {expectedDim}, got {parsed.Unit.Dimension}");
        }

        [Fact]
        public void LargeExponentPerformance_m1024_multiple_parses()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            // Warm-up to ensure caches are created
            Assert.True(registry.TryParseQuantity("1 m^1024", out var warm), "Warm-up parse failed");

            // Measure repeated parsing to confirm performance is acceptable
            var sw = Stopwatch.StartNew();
            const int iterations = 100;
            for (int i = 0; i < iterations; i++)
            {
                bool ok = registry.TryParseQuantity("1 m^1024", out var parsed);
                if (!ok) Assert.True(false, $"Parse failed on iteration {i}");
                Assert.True(parsed.Unit.Dimension.Equals(Dimension.Length.Pow(1024)));
            }
            sw.Stop();

            // Allow up to 2 seconds for the batch on typical CI/desktop machines.
            Assert.InRange(sw.Elapsed.TotalSeconds, 0, 2.0);
        }

        [Fact]
        [Trait("Category", "Stress")]
        public void LargeExponentStress_m10000()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            var sw = Stopwatch.StartNew();
            bool ok = registry.TryParseQuantity("1 m^10000", out var parsed);
            sw.Stop();

            Assert.True(ok, "Parsing m^10000 failed");
            Assert.NotNull(parsed.Unit);

            var expectedDim = Dimension.Length.Pow(10000);
            Assert.True(parsed.Unit.Dimension.Equals(expectedDim), $"Expected dimension {expectedDim}, got {parsed.Unit.Dimension}");

            // Allow generous timeout on CI but catch obviously slow behavior
            Assert.InRange(sw.Elapsed.TotalSeconds, 0, 5.0);
        }

        [Fact]
        public void LargeExponentCacheBehavior_m1024()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            // Reset metrics and warm-up parse once to populate cache
            registry.ResetCacheMetrics();
            Assert.True(registry.TryParseQuantity("1 m^1024", out var warm));
            var afterWarm = registry.GetCacheMetrics();

            // After a warm-up we expect some cache misses (building the powers) and cache entries > 0
            Assert.True(afterWarm.ComposedCacheEntries > 0);
            Assert.True(afterWarm.MultiplyCacheMisses > 0 || afterWarm.DivideCacheMisses > 0);

            // Now parse repeatedly and expect cache hits to accumulate
            registry.ResetCacheMetrics();
            const int iterations = 20;
            for (int i = 0; i < iterations; i++)
            {
                Assert.True(registry.TryParseQuantity("1 m^1024", out var parsed));
            }
            var metrics = registry.GetCacheMetrics();

            Assert.True(metrics.MultiplyCacheHits > 0 || metrics.DivideCacheHits > 0,
                $"Expected cache hits after repeated parsing; got {metrics.MultiplyCacheHits} multiply hits, {metrics.DivideCacheHits} divide hits.");
        }
    }
}
```

2) GitHub Actions workflow: standard tests + optional heavy-stress job
- Add file: .github/workflows/ci.yml

This workflow:
- Runs normal tests (excluding Stress) on push and pull_request.
- Provides a heavy-tests job that runs only if:
  - The workflow is triggered manually and the input run_stress is "true", or
  - The pull request has the label run-heavy-tests.
- The heavy-tests job runs only the Stress tests (Category=Stress) using dotnet test filter.

Create .github/workflows/ci.yml with the following content:

```yaml
name: CI

on:
  push:
    branches: [ main, master ]
  pull_request:
    types: [opened, synchronize, reopened, labeled, unlabeled]
  workflow_dispatch:
    inputs:
      run_stress:
        description: 'Run stress tests'
        required: false
        default: 'false'

jobs:
  tests:
    name: Unit tests (excluding Stress)
    runs-on: ubuntu-latest
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '7.0.x'

      - name: Restore
        run: dotnet restore

      - name: Run tests (exclude Stress)
        run: dotnet test --no-build --verbosity normal --filter "Category!=Stress"

  heavy-tests:
    name: Heavy stress tests (Category=Stress)
    runs-on: ubuntu-latest
    needs: tests
    if: >
      github.event_name == 'workflow_dispatch' && github.event.inputs.run_stress == 'true'
      || ( github.event_name == 'pull_request' && contains(github.event.pull_request.labels.*.name, 'run-heavy-tests') )
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '7.0.x'

      - name: Restore
        run: dotnet restore

      - name: Run Stress tests only
        run: dotnet test --no-build --verbosity normal --filter "Category=Stress"
```

Notes about this workflow
- Default job "tests" runs on push and PR events and excludes tests tagged with [Trait("Category","Stress")].
- To run stress tests on a PR:
  - Add a label named run-heavy-tests to the PR; when a label is present GitHub triggers a pull_request event with the label and heavy-tests job will execute.
  - Or run the workflow manually: Actions -> CI -> Run workflow -> set "run_stress" input to true.
- This protects normal CI runs from long-running stress tests but allows on-demand heavy runs.
- If you prefer the heavy-tests job to also run on push when a commit is tagged/label applied, we can add more event handling.

3) Applying the changes
- If you want, I can push the test and workflow files directly to your repository. I need the repository NWO (owner/repo). Tell me the repo name and which branch to update (default branch will be used if you omit branch).
- Alternatively, copy the two file contents above into your project:
  - Overwrite UnitsOfMeasure.Tests/LargeExponentTests.cs in the test project.
  - Create .github/workflows/ci.yml in the repo root.

4) Extra suggestions
- Create the label run-heavy-tests in your GitHub repository (Settings → Labels) so PR maintainers can add it and trigger the heavy job.
- If you want the heavy job to also run automatically for a specific branch or on push for a special tag, I can extend the workflow accordingly.
- If you'd like I can also:
  - Commit these changes for you (need repo details),
  - Add a README note explaining the test categories and how to run heavy tests locally (dotnet test --filter "Category=Stress"),
  - Add a small badge to README to show test status for the normal test job.

Which would you like next — should I commit these changes to your repository? If yes, give me the repository owner/name (owner/repo) and the branch to use (or I’ll use the default branch).

## @akornich

Add a README note explaining the test categories and how to run heavy tests locally (dotnet test --filter "Category=Stress"),
Add a small badge to README to show test status for the normal test job.


## Copilot

I can add those changes. I don't yet have your repository coordinates, so I prepared the exact README content and the badge snippet ready to commit — I can commit it for you if you tell me the repository (owner/repo) and which branch to use (I’ll default to the repo’s default branch if you don’t specify). Below are the ready-to-use pieces:

1) README addition (copy this into your README.md where appropriate)

```markdown
## Tests

This project uses xUnit tests and separates longer-running stress tests from the normal test suite.

- Normal tests (fast): run with
  ```
  dotnet test
  ```
- Stress tests (heavy): tagged with the `Stress` category. Run only the stress tests locally with:
  ```
  dotnet test --filter "Category=Stress"
  ```

CI behavior
- The default GitHub Actions workflow (CI) runs the normal test suite on push and pull requests.
- The heavy/stress tests run only when requested:
  - Manually via the workflow dispatch input (`Run workflow` → set `run_stress: true`), or
  - Automatically when a pull request is labeled `run-heavy-tests`.

If you intend to run heavy tests frequently in CI, add or request the `run-heavy-tests` label in your repository (Repository → Issues → Labels → New label) and apply it to a PR to run the stress job.
```

2) Actions badge (add this near the top of README.md)

Replace OWNER and REPO with your repository owner and name (and branch if not main):

```markdown
[![CI](https://github.com/OWNER/REPO/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/OWNER/REPO/actions/workflows/ci.yml)
```

Notes:
- The badge points to the workflow file .github/workflows/ci.yml and the `main` branch. If your default branch is `master` or another name, change the `branch=` query param accordingly.
- If you want the badge to link to a different workflow filename, update the path in the URL accordingly.

3) Next steps (I can do this for you)
- If you want me to commit these changes, tell me:
  - repository NWO (owner/repo),
  - branch to commit to (omit to use default branch),
  - commit message to use (optional — default: "docs: add test instructions and CI badge").
I will then commit README updates and the badge.

Which would you like — should I commit these changes now? If so, please provide the repository owner/repo (and branch if you want a non-default branch).
