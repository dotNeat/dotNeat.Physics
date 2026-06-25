// ... existing using & namespace & class ...

        [Fact]
        public void Parse_And_Convert_With_Exponents_Works_m2_to_cm2()
        {
            var registry = new UnitRegistry();

            var meter = Unit.CreateLinear("meter", "m", Dimension.Length, factorToBase: 1.0);
            var centimeter = Unit.CreateLinear("centimeter", "cm", Dimension.Length, factorToBase: 0.01);

            registry.Register(meter);
            registry.Register(centimeter);

            // Parse "6 m^2"
            Assert.True(registry.TryParseQuantity("6 m^2", out var parsed));
            Assert.Equal(6.0, parsed.Value, 12);
            // parsed.Unit should be a composed unit with dimension Length^2
            Assert.Equal(Dimension.Length.Pow(2).ToString(), parsed.Unit.Dimension.ToString());

            // Convert to cm^2
            var cm2 = registry.ComposeAndRegisterMultiply(centimeter, centimeter, name: "square centimeter", symbol: "cm^2");
            var converted = parsed.ConvertTo(cm2);

            var expected = 6.0 * Math.Pow(100.0, 2); // 6 m^2 -> 60000 cm^2
            Assert.InRange(converted.Value, expected - 1e-6, expected + 1e-6);
        }