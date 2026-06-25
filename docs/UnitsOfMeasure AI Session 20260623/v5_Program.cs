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