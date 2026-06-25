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