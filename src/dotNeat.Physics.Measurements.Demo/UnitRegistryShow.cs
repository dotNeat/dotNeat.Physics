namespace dotNeat.Physics.Measurements.Demo;

public static class UnitRegistryShow
{
    public static void DemoAliasChangeEvents()
    {
        var registry = UnitRegistry.Instance;

        registry.AliasAdded += (_, e) =>
            Console.WriteLine($"AliasAdded: '{e.Alias}' for unit '{e.Unit.Name}' - current aliases: {string.Join(", ", e.Aliases)}");

        registry.AliasRemoved += (_, e) =>
            Console.WriteLine($"AliasRemoved: '{e.Alias}' for unit '{e.Unit.Name}' - current aliases: {string.Join(", ", e.Aliases)}");

        var celsius = Unit.CreateLinear("celsius", new[] { "°C", "degC" }, Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);
        registry.Register(celsius);

        registry.AddAlias(celsius, "C"); // event includes full alias list (e.g., °C, degC, C)
        registry.RemoveAlias(celsius, "C"); // event includes full alias list after removal
    }
}