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