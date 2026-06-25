using System;
using System.Linq;
using System.Threading.Tasks;
using UnitsOfMeasure;

class Program
{
    static async Task Main()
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

        // Concurrently add/remove aliases to demonstrate thread-safety and events
        var tasks = Enumerable.Range(0, 10).Select(i =>
            Task.Run(() =>
            {
                var alias = $"m_alias_{i}";
                try
                {
                    registry.AddAlias(meter, alias);
                    // simulate some work
                    Task.Delay(10).Wait();
                    registry.RemoveAlias(meter, alias);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error in task {i}: {ex.Message}");
                }
            })
        ).ToArray();

        await Task.WhenAll(tasks);

        Console.WriteLine("Concurrent alias add/remove finished.");

        // Show final aliases
        if (registry.TryListAliases("m", out var aliases))
            Console.WriteLine($"Final aliases for 'm': {string.Join(", ", aliases)}");
    }
}