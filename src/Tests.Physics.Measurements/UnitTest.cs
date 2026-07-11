using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections;
using dotNeat.Physics.Measurements;
using JetBrains.Annotations;

namespace Tests.Physics.Measurements;

[TestClass]
[TestSubject(typeof(Unit))]
public class UnitTest
{
    [TestMethod]
    public void CreateLinear_ValidInput_CreatesInstance()
    {
        var name = "meter";
        var symbols = new[] { "m" };
        var dimension = Dimension.Length;
        var factorToBase = 1.0;
        var offsetToBase = 0.0;

        var unit = Unit.CreateLinear(name, symbols, dimension, factorToBase, offsetToBase);

        Assert.AreEqual(name, unit.Name);
        CollectionAssert.AreEqual(symbols, unit.Symbols as ICollection);
        Assert.AreEqual("m", unit.Symbol);
        Assert.AreEqual(dimension, unit.Dimension);
        Assert.IsTrue(unit.IsLinear);
        Assert.AreEqual(factorToBase, unit.FactorToBase);
        Assert.AreEqual(offsetToBase, unit.OffsetToBase);
    }

    [TestMethod]
    public void CreateLinear_NullName_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(() => 
            Unit.CreateLinear(null!, new[] { "m" }, Dimension.Length, 1.0)
            );
    }

    [TestMethod]
    public void CreateLinear_NullSymbols_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(() => 
            Unit.CreateLinear("meter", symbols:null!, Dimension.Length, 1.0)
            );
    }

    [TestMethod]
    public void CreateLinear_EmptySymbols_ThrowsException()
    {
        Assert.Throws<ArgumentException>(() => 
            Unit.CreateLinear("meter", Array.Empty<string>(), Dimension.Length, 1.0)
            );
    }

    [TestMethod]
    public void CreateCustom_ValidInput_CreatesInstance()
    {
        var name = "temperature";
        var symbols = new[] { "°C" };
        var dimension = Dimension.Temperature;
        Func<double, double> toBase = value => value + 273.15;
        Func<double, double> fromBase = value => value - 273.15;

        var unit = Unit.CreateCustom(name, symbols, dimension, toBase, fromBase);

        Assert.AreEqual(name, unit.Name);
        CollectionAssert.AreEqual(symbols, unit.Symbols as ICollection);
        Assert.AreEqual("°C", unit.Symbol);
        Assert.AreEqual(dimension, unit.Dimension);
        Assert.IsFalse(unit.IsLinear);
    }

    [TestMethod]
    public void CreateCustom_NullName_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(() => 
            Unit.CreateCustom(
                null!
                , "°C"
                , Dimension.Temperature
                , v => v + 273.15
                , v => v - 273.15
                )
        );
    }

    [TestMethod]
    public void CreateCustom_NullSymbols_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(() => 
            Unit.CreateCustom(
                "temperature"
                , symbols: null!
                , Dimension.Temperature
                , v => v + 273.15
                , v => v - 273.15
                )
        );
    }

    [TestMethod]
    public void ToBase_ConvertsCorrectly()
    {
        var unit = Unit.CreateLinear("kilometer", "km", Dimension.Length, 1000);
        var value = 2.0;

        var baseValue = unit.ToBase(value);

        Assert.AreEqual(2000, baseValue);
    }

    [TestMethod]
    public void FromBase_ConvertsCorrectly()
    {
        var unit = Unit.CreateLinear("kilometer", "km", Dimension.Length, 1000);
        var baseValue = 2000.0;

        var value = unit.FromBase(baseValue);

        Assert.AreEqual(2.0, value);
    }

    [TestMethod]
    public void IsAffine_ReturnsTrueForAffineUnits()
    {
        var unit = Unit.CreateLinear(
            "celsius"
            , "°C"
            , Dimension.Temperature
            , 1.0
            , 273.15
            );

        Assert.IsTrue(unit.IsAffine);
    }

    [TestMethod]
    public void IsAffine_ReturnsFalseForNonAffineUnits()
    {
        var unit = Unit.CreateLinear(
            "kelvin"
            , "K"
            , Dimension.Temperature
            , 1.0
            );

        Assert.IsFalse(unit.IsAffine);
    }

    [TestMethod]
    public void AsDeltaUnit_CreatesDeltaUnit()
    {
        var unit = Unit.CreateLinear(
            "celsius"
            , new[] { "°C", "degC" }
            , Dimension.Temperature
            , 1.0
            , 273.15
            );

        var deltaUnit = unit.AsDeltaUnit();

        Assert.AreEqual("Δcelsius", deltaUnit.Name);
        CollectionAssert.AreEqual(new[] { "Δ°C", "ΔdegC" }, (ICollection)deltaUnit.Symbols);
        Assert.AreEqual(unit.Dimension, deltaUnit.Dimension);
        Assert.AreEqual(unit.FactorToBase, deltaUnit.FactorToBase);
        Assert.IsFalse(deltaUnit.IsAffine);
    }
}