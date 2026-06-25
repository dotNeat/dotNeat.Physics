using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using UnitsOfMeasure;
using Xunit;

namespace UnitsOfMeasure.Tests
{
    public class UnitRegistryTests
    {
        [Fact]
        public void AliasAdded_And_Removed_EventPayloadsContainCurrentAliases()
        {
            var registry = new UnitRegistry();

            // create a unit with two aliases
            var celsius = Unit.CreateLinear("celsius", new[] { "°C", "degC" }, Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);

            AliasChangedEventArgs? lastAdded = null;
            AliasChangedEventArgs? lastRemoved = null;

            registry.AliasAdded += (_, e) => lastAdded = e;
            registry.AliasRemoved += (_, e) => lastRemoved = e;

            // register -> should auto-register delta aliases as well; events are raised for aliases added during Register
            registry.Register(celsius);

            // Add a new alias and assert AliasAdded contains the added alias and the current alias list
            registry.AddAlias(celsius, "C");
            Assert.NotNull(lastAdded);
            Assert.Equal("C", lastAdded!.Alias);
            Assert.Contains("C", lastAdded.Aliases);
            Assert.Contains("°C", lastAdded.Aliases);
            Assert.Contains("degC", lastAdded.Aliases);

            // Remove the alias and assert AliasRemoved contains the removed alias and updated alias list
            bool removed = registry.RemoveAlias(celsius, "C");
            Assert.True(removed);
            Assert.NotNull(lastRemoved);
            Assert.Equal("C", lastRemoved!.Alias);
            Assert.DoesNotContain("C", lastRemoved.Aliases);
            // original aliases remain
            Assert.Contains("°C", lastRemoved.Aliases);
            Assert.Contains("degC", lastRemoved.Aliases);
        }

        [Fact]
        public async Task Concurrent_Add_Remove_Aliases_NoErrors_And_EventsReflectChanges()
        {
            var registry = UnitRegistry.Default;

            // create and register a unit
            var meter = Unit.CreateLinear("meter", new[] { "m" }, Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            var exceptions = new ConcurrentQueue<Exception>();
            var addedEvents = new ConcurrentQueue<UnitRegistry.AliasChangedEventArgs>();
            var removedEvents = new ConcurrentQueue<UnitRegistry.AliasChangedEventArgs>();

            registry.AliasAdded += (_, e) => addedEvents.Enqueue(e);
            registry.AliasRemoved += (_, e) => removedEvents.Enqueue(e);

            var tasks = Enumerable.Range(0, 100).Select(i => Task.Run(() =>
            {
                var alias = $"m_alias_{i}";
                try
                {
                    registry.AddAlias(meter, alias);
                    // small delay to increase interleaving
                    Task.Delay(5).Wait();
                    var ok = registry.RemoveAlias(meter, alias);
                    if (!ok)
                    {
                        exceptions.Enqueue(new InvalidOperationException($"Failed to remove alias {alias}"));
                    }
                }
                catch (Exception ex)
                {
                    exceptions.Enqueue(ex);
                }
            })).ToArray();

            await Task.WhenAll(tasks);

            // assert no exceptions captured
            if (exceptions.Count > 0)
            {
                var sample = exceptions.Take(5).ToArray();
                Assert.True(false, $"Exceptions were thrown during concurrent alias ops: {string.Join(" | ", sample.Select(e => e.Message))}");
            }

            // confirm that final alias list includes original primary alias only (since all added aliases were removed)
            Assert.True(registry.TryListAliases("m", out var aliases));
            Assert.Contains("m", aliases);
            // ensure there are no leftover m_alias_* entries
            Assert.DoesNotContain(aliases, a => a.StartsWith("m_alias_"));

            // Events: we should have as many added and removed events as tasks (or at least not fewer)
            // Note: Register may have added additional delta aliases; so we only check the number for our concurrent aliases
            var addedCount = addedEvents.Count(e => e.Alias.StartsWith("m_alias_"));
            var removedCount = removedEvents.Count(e => e.Alias.StartsWith("m_alias_"));
            Assert.Equal(100, addedCount);
            Assert.Equal(100, removedCount);
        }
    }
}