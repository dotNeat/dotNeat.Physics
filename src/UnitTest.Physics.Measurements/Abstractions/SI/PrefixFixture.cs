using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using dotNeat.Physics.Measurements.Abstractions.SI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTest.Physics.Measurements.Abstractions.SI;

[TestClass]
[TestCategory(nameof(PrefixFixture))]
public class PrefixFixture
{
    [TestInitialize]
    public void SetupFixture()
    {
    }

    [TestCleanup]
    public void TearDownFixture()
    {
    }

    [TestMethod]
    public void QuickVisualTest()
    {
        foreach (var prefix in Prefix.Set)
        {
            var trace = $"{prefix.ID}, {prefix.Symbol}, {prefix.Name}, {prefix.Value}";
            Trace.WriteLine(trace);
            Console.WriteLine(trace);
        }
    }

    [TestMethod]
    public void BasicSanityTest()
    {
        var i = 1;
        while (i < Prefix.Set.Count - 1)
        {
            var ratio = Prefix.Set.ToArray()[i - 1].Value / Prefix.Set.ToArray()[i].Value;
            Trace.WriteLine($"{Prefix.Set.ToArray()[i - 1].Symbol} / {Prefix.Set.ToArray()[i].Symbol} = {ratio}.");
            Console.WriteLine(
                $"{Prefix.Set.ToArray()[i - 1].Symbol} / {Prefix.Set.ToArray()[i].Symbol} = {ratio}.");
            const double EPSILON = 0.000001d;
            Assert.IsTrue(Math.Abs(ratio - 10d) < EPSILON || Math.Abs(ratio - 1000d) < EPSILON);
            i++;
        }

        Assert.AreEqual(new HashSet<Prefix>(Prefix.Set).Count, Prefix.Set.Count);
    }
}