using System;
using System.Linq;
using System.Threading.Tasks;
using UnitsOfMeasure;
using Xunit;

namespace UnitsOfMeasure.Tests
{
    public class CompositionAndConversionTests
    {
        const double EPS = 1e-9;

        [Fact]
        public void DerivedUnitRegistration_And_Conversion_Works_For_Speed()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);
            var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);

            registry.Register(meter);
            registry.Register(centimeter);
            registry.Register(second);

            // Compose m/s and cm/s
            var mPerS = registry.ComposeAndRegisterDivide(meter, second, name: "meter per second");
            var cmPerS = registry.ComposeAndRegisterDivide(centimeter, second, name: "centimeter per second");

            // Ensure composed symbol is findable (uses canonical symbols 'm' and 's' by default)
            Assert.True(registry.TryGetBySymbol("m/s", out var found) && ReferenceEquals(found, mPerS));

            // speed: 150 cm over 2 s => 75 cm/s => convert to m/s => 0.75 m/s
            var speedCmPerS = new Quantity(150.0 / 2.0, cmPerS);
            var speedInMPerS = speedCmPerS.ConvertTo(mPerS);

            Assert.InRange(speedInMPerS.Value, 0.75 - EPS, 0.75 + EPS);
        }

        [Fact]
        public void TemperatureConversions_And_Delta_Rates_Are_Correct()
        {
            var registry = new UnitRegistry();

            // Base: Kelvin
            var kelvin = Unit.CreateLinear("kelvin", "K", Dimension.Temperature, factorToBase: 1.0, offsetToBase: 0.0);
            // Celsius affine: K = C + 273.15
            var celsius = Unit.CreateLinear("celsius", new[] { "°C", "degC" }, Dimension.Temperature, factorToBase: 1.0, offsetToBase: 273.15);
            // Fahrenheit: K = (F - 32) * 5/9 + 273.15
            var fahrenheit = Unit.CreateLinear(
                "fahrenheit", "°F", Dimension.Temperature,
                factorToBase: 5.0 / 9.0,
                offsetToBase: 273.15 - 32.0 * (5.0 / 9.0));

            var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);

            registry.Register(kelvin);
            registry.Register(celsius);
            registry.Register(fahrenheit);
            registry.Register(second);

            // Absolute conversion: 25 °C -> 298.15 K
            var tC = new Quantity(25.0, celsius);
            var tK = tC.ConvertTo(kelvin);
            Assert.InRange(tK.Value, 298.15 - 1e-12, 298.15 + 1e-12);

            // Delta handling: ensure Δ°C auto-registered
            Assert.True(registry.TryGetBySymbol("Δ°C", out var deltaCUnit));
            Assert.NotNull(deltaCUnit);

            // Construct a temperature-change rate: 10 Δ°C over 2 s => 5 Δ°C/s
            var deltaChange = new Quantity(10.0, deltaCUnit);
            var duration = new Quantity(2.0, second);

            var deltaPerSecondUnit = registry.ComposeAndRegisterDivide(deltaCUnit, second, name: "degC per second", symbol: "Δ°C/s");
            var kPerSecondUnit = registry.ComposeAndRegisterDivide(kelvin, second, name: "kelvin per second", symbol: "K/s");

            var rate = new Quantity(deltaChange.Value / duration.Value, deltaPerSecondUnit);

            // Δ°C and K deltas should be equivalent (factor 1), so conversion to K/s should preserve value
            var rateInKPerS = rate.ConvertTo(kPerSecondUnit);
            Assert.InRange(rateInKPerS.Value, 5.0 - EPS, 5.0 + EPS);
        }

        [Fact]
        public void Area_Composition_And_Conversion_Between_m2_and_cm2_Works_And_Caching_Is_Preserved()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);

            registry.Register(meter);
            registry.Register(centimeter);

            // Compose square meter and square centimeter
            var m2 = registry.ComposeAndRegisterMultiply(meter, meter, name: "square meter");
            var cm2 = registry.ComposeAndRegisterMultiply(centimeter, centimeter, name: "square centimeter");

            // Composition caching: composing same pair again returns same instance
            var m2b = registry.ComposeAndRegisterMultiply(meter, meter, name: "square meter duplicate");
            Assert.True(ReferenceEquals(m2, m2b));

            // Check symbol simplification (should be m^2)
            Assert.Contains("m", m2.Symbol);
            Assert.Contains("m", cm2.Symbol); // primary symbols include 'cm' for cm^2

            // Area: 6 m^2 -> convert to cm^2 => 6 * (100^2) = 60000 cm^2
            var area = new Quantity(6.0, m2);
            var converted = area.ConvertTo(cm2);
            var expected = 6.0 * Math.Pow(100.0, 2); // 60000
            Assert.InRange(converted.Value, expected - 1e-6, expected + 1e-6);

            // Dimension check: m^2 dimension is Length^2
            var expectedDim = Dimension.Length.Pow(2);
            Assert.True(m2.Dimension.Equals(expectedDim));
        }

        [Fact]
        public async Task DerivedUnitRegistration_IsThreadSafe_Under_Concurrent_Composition()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var second = Unit.CreateLinear("second", "s", Dimension.Time, factorToBase: 1.0);

            registry.Register(meter);
            registry.Register(second);

            var tasks = Enumerable.Range(0, 50).Select(_ => Task.Run(() =>
            {
                var unit = registry.ComposeAndRegisterDivide(meter, second, name: "meter per second");
                // Assert produced unit has the expected dimension
                Assert.Equal(Dimension.Length.Divide(Dimension.Time).ToString(), unit.Dimension.ToString());
            })).ToArray();

            await Task.WhenAll(tasks);

            // After concurrent compositions, repository should contain the composed unit
            Assert.True(registry.TryGetBySymbol("m/s", out var composed));
            Assert.NotNull(composed);
        }
    }
}