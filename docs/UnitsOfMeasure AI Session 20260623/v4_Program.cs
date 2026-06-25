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