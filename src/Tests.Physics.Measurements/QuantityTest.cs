using System;
using dotNeat.Physics.Measurements;
using JetBrains.Annotations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Tests.Physics.Measurements;

[TestClass]
[TestSubject(typeof(Quantity))]
public class QuantityTest
{
    [TestMethod]
    public void Constructor_ShouldInitializeProperties()
    {
        // Arrange
        var mockUnit = new Mock<IUnit>();
        mockUnit.Setup(u => u.Dimension).Returns(Dimension.Length);

        // Act
        var quantity = new Quantity(5.0, mockUnit.Object);

        // Assert
        Assert.AreEqual(5.0, quantity.Value);
        Assert.AreEqual(mockUnit.Object, quantity.Unit);
    }

    [TestMethod]
    public void Constructor_ShouldThrowArgumentNullException_WhenUnitIsNull()
    {
        // Act
        Assert.Throws<ArgumentNullException>(() =>
            new Quantity(5.0, null!)
        );
    }

    [TestMethod]
    public void ConvertTo_ShouldConvertValidUnit()
    {
        // Arrange
        var sourceUnit = new Mock<IUnit>();
        var targetUnit = new Mock<IUnit>();

        sourceUnit.Setup(u => u.Dimension).Returns(Dimension.Length);
        targetUnit.Setup(u => u.Dimension).Returns(Dimension.Length);

        sourceUnit.Setup(u => u.ToBase(5.0)).Returns(500.0);
        targetUnit.Setup(u => u.FromBase(500.0)).Returns(50.0);

        var quantity = new Quantity(5.0, sourceUnit.Object);

        // Act
        var converted = quantity.ConvertTo(targetUnit.Object);

        // Assert
        Assert.AreEqual(50.0, converted.Value);
        Assert.AreEqual(targetUnit.Object, converted.Unit);
    }

    [TestMethod]
    public void ConvertTo_ShouldThrowArgumentNullException_WhenUnitIsNull()
    {
        // Arrange
        var mockUnit = new Mock<IUnit>();
        mockUnit.Setup(u => u.Dimension).Returns(Dimension.Length);
        var quantity = new Quantity(5.0, mockUnit.Object);

        // Act
        Assert.Throws<ArgumentNullException>(() =>
            quantity.ConvertTo(null!)
        );

    }

    [TestMethod]
    public void ConvertTo_ShouldThrowInvalidOperationException_WhenDimensionsMismatch()
    {
        // Arrange
        var mockUnit = new Mock<IUnit>();
        var targetUnit = new Mock<IUnit>();

        mockUnit.Setup(u => u.Dimension).Returns(Dimension.Length);
        targetUnit.Setup(u => u.Dimension).Returns(Dimension.Mass);

        var quantity = new Quantity(5.0, mockUnit.Object);

        // Act
        Assert.Throws<InvalidOperationException>(() =>
            quantity.ConvertTo(targetUnit.Object)
        );
    }

    [TestMethod]
    public void Operator_Addition_ShouldAddQuantities()
    {
        // Arrange
        var unit = new Mock<IUnit>();
        unit.Setup(u => u.Dimension).Returns(Dimension.Length);
        unit.Setup(u => u.ToBase(It.IsAny<double>())).Returns<double>(v => v);
        unit.Setup(u => u.FromBase(It.IsAny<double>())).Returns<double>(b => b);

        var quantity1 = new Quantity(5.0, unit.Object);
        var quantity2 = new Quantity(3.0, unit.Object);

        // Act
        var result = quantity1 + quantity2;

        // Assert
        Assert.AreEqual(8.0, result.Value);
        Assert.AreEqual(unit.Object, result.Unit);
    }

    [TestMethod]
    public void Operator_Addition_ShouldThrowInvalidOperationException_WhenDimensionsMismatch()
    {
        // Arrange
        var lengthUnit = new Mock<IUnit>();
        var massUnit = new Mock<IUnit>();

        lengthUnit.Setup(u => u.Dimension).Returns(Dimension.Length);
        massUnit.Setup(u => u.Dimension).Returns(Dimension.Mass);

        var quantity1 = new Quantity(5.0, lengthUnit.Object);
        var quantity2 = new Quantity(3.0, massUnit.Object);

        // Act
        Assert.Throws<InvalidOperationException>(() =>
            _ = quantity1 + quantity2
        );
    }

    [TestMethod]
    public void Operator_Subtraction_ShouldSubtractQuantities()
    {
        // Arrange
        var unit = new Mock<IUnit>();
        unit.Setup(u => u.Dimension).Returns(Dimension.Length);
        unit.Setup(u => u.ToBase(It.IsAny<double>())).Returns<double>(v => v);
        unit.Setup(u => u.FromBase(It.IsAny<double>())).Returns<double>(b => b);

        var quantity1 = new Quantity(5.0, unit.Object);
        var quantity2 = new Quantity(3.0, unit.Object);

        // Act
        var result = quantity1 - quantity2;

        // Assert
        Assert.AreEqual(2.0, result.Value);
        Assert.AreEqual(unit.Object, result.Unit);
    }

    [TestMethod]
    public void Operator_Subtraction_ShouldThrowInvalidOperationException_WhenDimensionsMismatch()
    {
        // Arrange
        var lengthUnit = new Mock<IUnit>();
        var massUnit = new Mock<IUnit>();

        lengthUnit.Setup(u => u.Dimension).Returns(Dimension.Length);
        massUnit.Setup(u => u.Dimension).Returns(Dimension.Mass);

        var quantity1 = new Quantity(5.0, lengthUnit.Object);
        var quantity2 = new Quantity(3.0, massUnit.Object);

        // Act
        Assert.Throws<InvalidOperationException>(() =>
            _ = quantity1 - quantity2
        );
    }

    [TestMethod]
    public void Operator_MultiplyWithScalar_ShouldScaleQuantity()
    {
        // Arrange
        var unit = new Mock<IUnit>();
        var quantity = new Quantity(5.0, unit.Object);

        // Act
        var result = quantity * 2.0;

        // Assert
        Assert.AreEqual(10.0, result.Value);
        Assert.AreEqual(unit.Object, result.Unit);
    }

    [TestMethod]
    public void Operator_DivideWithScalar_ShouldScaleQuantity()
    {
        // Arrange
        var unit = new Mock<IUnit>();
        var quantity = new Quantity(10.0, unit.Object);

        // Act
        var result = quantity / 2.0;

        // Assert
        Assert.AreEqual(5.0, result.Value);
        Assert.AreEqual(unit.Object, result.Unit);
    }

    [TestMethod]
    public void ToString_ShouldIncludeValueAndUnit()
    {
        // Arrange
        var unit = new Mock<IUnit>();
        unit.Setup(u => u.ToString()).Returns("m");
        var quantity = new Quantity(5.0, unit.Object);

        // Act
        var result = quantity.ToString();

        // Assert
        Assert.AreEqual("5 m", result);
    }

    [TestMethod]
    public void Equals_ShouldReturnTrueForEquivalentQuantities()
    {
        // Arrange
        var unit = new Mock<IUnit>();
        unit.Setup(u => u.Dimension).Returns(Dimension.Length);
        unit.Setup(u => u.ToBase(It.IsAny<double>())).Returns<double>(v => v);
        unit.Setup(u => u.FromBase(It.IsAny<double>())).Returns<double>(b => b);

        var quantity1 = new Quantity(5.0, unit.Object);
        var quantity2 = new Quantity(5.0, unit.Object);

        // Act
        var result = quantity1.Equals(quantity2);

        // Assert
        Assert.IsTrue(result);
    }

    [TestMethod]
    public void Equals_ShouldReturnFalseForDifferentQuantities()
    {
        // Arrange
        var unit = new Mock<IUnit>();
        unit.Setup(u => u.Dimension).Returns(Dimension.Length);
        unit.Setup(u => u.ToBase(It.IsAny<double>())).Returns<double>(v => v);
        unit.Setup(u => u.FromBase(It.IsAny<double>())).Returns<double>(b => b);

        var quantity1 = new Quantity(5.0, unit.Object);
        var quantity2 = new Quantity(10.0, unit.Object);

        // Act
        var result = quantity1.Equals(quantity2);

        // Assert
        Assert.IsFalse(result);
    }
}