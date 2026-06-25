using System;
using System.Globalization;
using System.Linq;
using UnitsOfMeasure;
using Xunit;

namespace UnitsOfMeasure.Tests
{
    public class FormattingAndAliasOrderingTests
    {
        [Fact]
        public void Quantity_ToString_WithFormatAndCulture_Works()
        {
            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var q = new Quantity(1234.5678, meter);

            // Use invariant culture and F2 format
            var s = q.ToString("F2", CultureInfo.InvariantCulture);
            Assert.Equal("1234.57 m", s);

            // Use German culture where decimal separator is comma
            var sDe = q.ToString("F1", new CultureInfo("de-DE"));
            Assert.Equal("1234,6 m", sDe);
        }

        [Fact]
        public void ParseQuantity_WithCompositeUnit_ReturnsCorrectUnitAndValue()
        {
            var registry = new UnitRegistry();
            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);
            registry.Register(meter);
            registry.Register(second);

            // create and register composed unit m/s
            var mPerS = registry.ComposeAndRegisterDivide(meter, second, name: "meter per second", symbol: "m/s");

            Assert.True(registry.TryParseQuantity("0.75 m/s", out var parsed, CultureInfo.InvariantCulture));
            Assert.Equal(0.75, parsed.Value, 12);
            Assert.Equal(mPerS.Dimension.ToString(), parsed.Unit.Dimension.ToString());
            Assert.Equal("m/s", parsed.Unit.Symbol);
        }

        [Fact]
        public void AliasEvents_AreEmitted_InOrder_For_AddAlias_And_Register()
        {
            var registry = new UnitRegistry();
            var events = new System.Collections.Generic.List<string>();
            registry.AliasAdded += (_, e) => events.Add(e.Alias + "|" + string.Join(",", e.Aliases));

            var unit = Unit.CreateLinear("u", new[] { "a", "b", "c" }, Dimension.None, factorToBase: 1.0);
            // Register should emit events for a,b,c in that order
            registry.Register(unit);
            // The first three events should correspond to the primary aliases registered
            Assert.True(events.Count >= 3);
            Assert.Equal("a", events[0].Split('|')[0]);
            Assert.Equal("b", events[1].Split('|')[0]);
            Assert.Equal("c", events[2].Split('|')[0]);

            events.Clear();

            // Add aliases sequentially and ensure ordering follows calls
            registry.AddAlias(unit, "d");
            registry.AddAlias(unit, "e");
            registry.AddAlias(unit, "f");

            Assert.Equal(3, events.Count);
            Assert.Equal("d", events[0].Split('|')[0]);
            Assert.Equal("e", events[1].Split('|')[0]);
            Assert.Equal("f", events[2].Split('|')[0]);
        }
    }
}