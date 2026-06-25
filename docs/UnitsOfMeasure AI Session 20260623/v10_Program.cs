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