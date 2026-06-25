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