// /Users/andrey/dev/GitHub/dotNeat/dotNeat.Physics/src/Tests.Physics.Measurements/UnitRegistryTest.cs

using dotNeat.Physics.Measurements;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using JetBrains.Annotations;

namespace Tests.Physics.Measurements;

[TestClass]
[TestSubject(typeof(UnitRegistry))]
public class UnitRegistryTest
{
    // Test: Register a valid unit
    [TestMethod]
    public void Register_ValidUnit_RegistersSuccessfully()
    {
        var registry = new UnitRegistry();
        var unit = Unit.CreateLinear("meter", "m", Dimension.Length, 1.0);

        registry.Register(unit);

        Assert.IsTrue(registry.TryGetBySymbol("m", out var retrievedUnit));
        Assert.AreSame(unit, retrievedUnit);

        Assert.IsTrue(registry.TryGetByName("meter", out retrievedUnit));
        Assert.AreSame(unit, retrievedUnit);
    }

    // Test: Register a null unit
    [TestMethod]
    public void Register_NullUnit_ThrowsArgumentNullException()
    {
        var registry = new UnitRegistry();
        Assert.Throws<ArgumentNullException>(() => registry.Register(null!));
    }

    // Test: Register multiple aliases
    [TestMethod]
    public void Register_UnitWithAliases_RegistersAllAliases()
    {
        var registry = new UnitRegistry();
        var unit = Unit.CreateLinear("meter", new[] { "m", "metre" }, Dimension.Length, 1.0);

        registry.Register(unit);

        Assert.IsTrue(registry.TryGetBySymbol("m", out var retrievedUnit));
        Assert.AreSame(unit, retrievedUnit);
        Assert.IsTrue(registry.TryGetBySymbol("metre", out retrievedUnit));
        Assert.AreSame(unit, retrievedUnit);
    }

    // Test: TryGetBySymbol with null or unregistered symbol
    [TestMethod]
    public void TryGetBySymbol_HandlesNullOrUnregisteredSymbolGracefully()
    {
        var registry = new UnitRegistry();
        Assert.IsFalse(registry.TryGetBySymbol(null, out var unit));
        Assert.IsNull(unit);

        Assert.IsFalse(registry.TryGetBySymbol("unknown", out unit));
        Assert.IsNull(unit);
    }

    // Test: AddAlias to registered unit
    [TestMethod]
    public void AddAlias_ValidAlias_AddsSuccessfully()
    {
        var registry = new UnitRegistry();
        var unit = Unit.CreateLinear("meter", "m", Dimension.Length, 1.0);
        registry.Register(unit);

        registry.AddAlias(unit, "metre");

        Assert.IsTrue(registry.TryGetBySymbol("metre", out var retrievedUnit));
        Assert.AreSame(unit, retrievedUnit);
    }

    // Test: AddAlias to unregistered unit
    [TestMethod]
    public void AddAlias_UnregisteredUnit_ThrowsException()
    {
        var registry = new UnitRegistry();
        var unit = Unit.CreateLinear("meter", "m", Dimension.Length, 1.0);

        Assert.Throws<InvalidOperationException>(() => 
            registry.AddAlias(unit, "metre")
        );
    }

    // Test: RemoveAlias from registered unit
    [TestMethod]
    public void RemoveAlias_ValidAlias_RemovesSuccessfully()
    {
        var registry = new UnitRegistry();
        var unit = Unit.CreateLinear("meter", new[] { "m", "metre" }, Dimension.Length, 1.0);
        registry.Register(unit);

        var result = registry.RemoveAlias(unit, "metre");

        Assert.IsTrue(result);
        Assert.IsFalse(registry.TryGetBySymbol("metre", out _));
    }

    // Test: RemoveAlias with null or invalid alias
    [TestMethod]
    public void RemoveAlias_InvalidAlias_ReturnsFalse()
    {
        var registry = new UnitRegistry();
        var unit = Unit.CreateLinear("meter", "m", Dimension.Length, 1.0);
        registry.Register(unit);

        Assert.IsFalse(registry.RemoveAlias(unit, "unknown"));
        //Assert.IsFalse(registry.RemoveAlias(unit, null!));
        Assert.Throws<ArgumentNullException>(() =>
            registry.RemoveAlias(unit, null!)
        );
    }

    // Test: ComposeAndRegisterMultiply for two units
    [TestMethod]
    public void ComposeAndRegisterMultiply_ValidUnits_ComposesSuccessfully()
    {
        var registry = new UnitRegistry();
        var meter = Unit.CreateLinear("meter", "m", Dimension.Length, 1.0);
        var second = Unit.CreateLinear("second", "s", Dimension.Time, 1.0);
        registry.Register(meter);
        registry.Register(second);

        var composed = registry.ComposeAndRegisterMultiply(meter, second);

        Assert.AreEqual("m·s", composed.Symbol);
        Assert.AreEqual(Dimension.Length.Multiply(Dimension.Time), composed.Dimension);
    }

    // Test: ComposeAndRegisterDivide for two units
    [TestMethod]
    public void ComposeAndRegisterDivide_ValidUnits_ComposesSuccessfully()
    {
        var registry = new UnitRegistry();
        var meter = Unit.CreateLinear("meter", "m", Dimension.Length, 1.0);
        var second = Unit.CreateLinear("second", "s", Dimension.Time, 1.0);
        registry.Register(meter);
        registry.Register(second);

        var composed = registry.ComposeAndRegisterDivide(meter, second);
        Assert.AreEqual("m/s", composed.Symbol);

        var divided = Dimension.Length.Divide(Dimension.Time);
        Assert.AreEqual(divided, composed.Dimension);
    }

    // Test: EnsureDeltaRegistered with affine unit
    [TestMethod]
    public void EnsureDeltaRegistered_AffineUnit_RegistersDeltaUnit()
    {
        var registry = new UnitRegistry();
        var celsius = Unit.CreateLinear(
            "celsius"
            , new[] { "°C", "degC" }
            , Dimension.Temperature
            , 1.0
            , 273.15
            );
        registry.Register(celsius);

        var delta = registry.EnsureDeltaRegistered(celsius);

        Assert.AreNotSame(celsius, delta);
        Assert.AreEqual("Δ°C", delta.Symbol);
    }

    // Test: GetCanonicalSymbol for registered unit
    [TestMethod]
    public void GetCanonicalSymbol_ValidUnit_ReturnsExpectedSymbol()
    {
        var registry = new UnitRegistry();
        var unit = Unit.CreateLinear("meter", new[] { "m", "metre" }, Dimension.Length, 1.0);
        registry.Register(unit);

        Assert.AreEqual("m", registry.GetCanonicalSymbol(unit));
    }

    // Test: SetCanonicalSymbol to registered unit
    [TestMethod]
    public void SetCanonicalSymbol_ValidSymbol_SetsSuccessfully()
    {
        var registry = new UnitRegistry();
        var unit = Unit.CreateLinear("meter", new[] { "m", "metre" }, Dimension.Length, 1.0);
        registry.Register(unit);

        registry.SetCanonicalSymbol(unit, "metre");

        Assert.AreEqual("metre", registry.GetCanonicalSymbol(unit));
    }

    // Test: SetCanonicalSymbol with invalid alias
    [TestMethod]
    public void SetCanonicalSymbol_InvalidAlias_ThrowsException()
    {
        var registry = new UnitRegistry();
        var unit = Unit.CreateLinear("meter", "m", Dimension.Length, 1.0);
        registry.Register(unit);

        Assert.Throws<InvalidOperationException>(() => 
            registry.SetCanonicalSymbol(unit, "unknown")
        );
    }

    
}