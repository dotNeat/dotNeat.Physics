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