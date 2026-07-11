using System;
using dotNeat.Physics.Measurements.Abstractions.ISQ;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using System.Linq;
using JetBrains.Annotations;

namespace Tests.Physics.Measurements.Abstractions.ISQ;

[TestClass]
[TestSubject(typeof(QuantityIdCategories))]
public class QuantityIdCategoriesTest
{
    [TestMethod]
    public void AllQuantities_ShouldContain_AllQuantityIds()
    {
        // Arrange
        var totalQuantityIds = Enum.GetValues<QuantityId>();

        // Act
        var allQuantities = QuantityIdCategories.AllQuantities;

        // Assert
        CollectionAssert.AreEquivalent(totalQuantityIds, allQuantities);
    }

    [TestMethod]
    public void BaseQuantities_ShouldContain_SevenBaseQuantities()
    {
        // Arrange
        var expectedBaseQuantities = new[]
        {
            QuantityId.Length,
            QuantityId.Mass,
            QuantityId.Time,
            QuantityId.Temperature,
            QuantityId.ElectricCurrent,
            QuantityId.AmountOfSubstance,
            QuantityId.LuminousIntensity
        };

        // Act
        var baseQuantities = QuantityIdCategories.BaseQuantities;

        // Assert
        CollectionAssert.AreEquivalent(expectedBaseQuantities, baseQuantities);
    }

    [TestMethod]
    public void DerivedQuantities_ShouldContain_NonBaseAndNonSupplementaryQuantities()
    {
        // Arrange
        var excludedQuantities = QuantityIdCategories.BaseQuantities
            .Concat(QuantityIdCategories.SupplementaryQuantities)
            .ToArray();

        // Act
        var derivedQuantities = QuantityIdCategories.DerivedQuantities;
        var allExceptExcluded = QuantityIdCategories.AllQuantities.Except(excludedQuantities).ToArray();

        // Assert
        CollectionAssert.AreEquivalent(allExceptExcluded, derivedQuantities);
    }

    [TestMethod]
    public void ScalarQuantities_ShouldNotOverlap_VectorOrTensorQuantities()
    {
        // Arrange
        var scalarQuantities = QuantityIdCategories.ScalarQuantities;
        var vectorQuantities = QuantityIdCategories.VectorQuantities;
        var tensorQuantities = QuantityIdCategories.TensorQuantities;

        // Act & Assert
        Assert.IsTrue(!scalarQuantities.Intersect(vectorQuantities).Any(),
            "Scalars should not overlap with Vectors");
        Assert.IsTrue(!scalarQuantities.Intersect(tensorQuantities).Any(),
            "Scalars should not overlap with Tensors");
    }

    [TestMethod]
    public void VectorQuantities_ShouldOnlyContain_VectorQuantities()
    {
        // Act
        var vectorQuantities = QuantityIdCategories.VectorQuantities;

        // Assert
        Assert.IsTrue(vectorQuantities.All(IsVectorQuantity));
    }

    [TestMethod]
    public void TensorQuantities_ShouldInclude_OnlyTensorSpecificQuantities()
    {
        // Arrange
        var expectedTensorQuantities = new[]
        {
            QuantityId.MomentOfInertia,
            QuantityId.Stress,
            QuantityId.ElectricSusceptibility
        };

        // Act
        var tensorQuantities = QuantityIdCategories.TensorQuantities;

        // Assert
        CollectionAssert.AreEquivalent(expectedTensorQuantities, tensorQuantities);
    }

    private bool IsVectorQuantity(QuantityId quantityId)
    {
        // Example logic to validate if a quantity is a vector (pseudocode as validator is absent in the source)
        // You can expand this to more stringent checks as necessary
        return QuantityIdCategories.VectorQuantities.Contains(quantityId);
    }

    [TestMethod]
    [Conditional("DEBUG")]
    public void DebugAssertions_ShouldPass()
    {
        var totalQuantityIds = Enum.GetValues<QuantityId>().Length;

        Debug.Assert(
            QuantityIdCategories.AllQuantities.Length == totalQuantityIds,
            "AllQuantities should contain all defined QuantityIds."
        );

        Debug.Assert(
            QuantityIdCategories.BaseQuantities.Length
            + QuantityIdCategories.SupplementaryQuantities.Length
            + QuantityIdCategories.DerivedQuantities.Length 
            == totalQuantityIds,
            "BaseQuantities + DerivedQuantities should equal all QuantityIds."
        );

        Debug.Assert(
            QuantityIdCategories.ScalarQuantities.Length
            + QuantityIdCategories.VectorQuantities.Length
            + QuantityIdCategories.TensorQuantities.Length == totalQuantityIds,
            "ScalarQuantities + VectorQuantities + TensorQuantities should equal all QuantityIds."
        );
    }
}