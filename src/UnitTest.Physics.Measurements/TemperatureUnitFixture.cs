using System;
using System.Diagnostics;
using dotNeat.Physics.Measurements;
using JetBrains.Annotations;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTest.Physics.Measurements;

using isq = dotNeat.Physics.Measurements.Abstractions.ISQ;

[TestClass]
[TestSubject(typeof(TemperatureUnit))]
public class TemperatureUnitFixture
{
    [TestMethod]
    public void QuickVisualTest()
    {
        foreach (var unit in TemperatureUnit.Set)
        {
            Trace.WriteLine(string.Empty);
            Console.WriteLine();

            Trace.WriteLine(unit);
            Console.WriteLine(unit);

            var quantity = isq.Quantity.Get(unit.QuantityId);
            Trace.WriteLine(quantity);
            Console.WriteLine(quantity);
        }
    }
}