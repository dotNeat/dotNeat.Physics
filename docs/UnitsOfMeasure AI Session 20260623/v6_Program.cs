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