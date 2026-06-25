using System;
using System.Diagnostics;
using UnitsOfMeasure;
using Xunit;

namespace UnitsOfMeasure.Tests
{
    public class LargeExponentTests
    {
        [Fact]
        public void LargeExponentCorrectness_m1024()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            bool ok = registry.TryParseQuantity("1 m^1024", out var parsed);
            Assert.True(ok);
            Assert.NotNull(parsed.Unit);

            var expectedDim = Dimension.Length.Pow(1024);
            Assert.True(parsed.Unit.Dimension.Equals(expectedDim), $"Expected dimension {expectedDim}, got {parsed.Unit.Dimension}");
        }

        [Fact]
        public void LargeExponentPerformance_m1024_multiple_parses()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            registry.Register(meter);

            // Warm-up to ensure caches are created
            Assert.True(registry.TryParseQuantity("1 m^1024", out var warm), "Warm-up parse failed");

            // Measure repeated parsing to confirm performance is acceptable
            var sw = Stopwatch.StartNew();
            const int iterations = 100;
            for (int i = 0; i < iterations; i++)
            {
                bool ok = registry.TryParseQuantity("1 m^1024", out var parsed);
                if (!ok) Assert.True(false, $"Parse failed on iteration {i}");
                // quick sanity check on dimension
                Assert.True(parsed.Unit.Dimension.Equals(Dimension.Length.Pow(1024)));
            }
            sw.Stop();

            // Allow up to 2 seconds for the batch on typical CI/desktop machines.
            // This ensures exponentiation by squaring and caching keeps performance reasonable.
            Assert.InRange(sw.Elapsed.TotalSeconds, 0, 2.0);
        }
    }
}