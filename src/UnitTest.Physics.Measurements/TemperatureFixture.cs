using System;
using System.Diagnostics;
using dotNeat.Physics.Measurements;
using JetBrains.Annotations;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTest.Physics.Measurements;

[TestClass]
[TestSubject(typeof(Temperature))]
public class TemperatureFixture
{
    [TestMethod]
    public void BasicTest()
    {
        var defaultUnit = TemperatureUnitID.Kelvin;
        var measurement = new Temperature(0);
        Console.WriteLine($"Temperature: {measurement}");
        Trace.WriteLine($"Temperature: {measurement}");
        Assert.AreEqual(defaultUnit, measurement.BaseUnit);

        var tF = new Temperature(32, TemperatureUnitID.Fahrenheit);
        var tC = new Temperature(0, TemperatureUnitID.Celsius);
        Trace.WriteLine(tF);
        Trace.WriteLine(tC);
        Assert.AreEqual(tF, tC);

        Assert.AreNotEqual(new Temperature(32, TemperatureUnitID.Fahrenheit),
            new Temperature(-1, TemperatureUnitID.Celsius));
        Assert.AreEqual(new Temperature(32, TemperatureUnitID.Fahrenheit),
            new Temperature(0, TemperatureUnitID.Celsius));
        Assert.AreNotEqual(new Temperature(32, TemperatureUnitID.Fahrenheit),
            new Temperature(1, TemperatureUnitID.Celsius));
    }
}