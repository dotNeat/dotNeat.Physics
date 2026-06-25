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