using dotNeat.Physics.Measurements;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using JetBrains.Annotations;

namespace Tests.Physics.Measurements;

[TestClass]
[TestSubject(typeof(Dimension))]
public class DimensionTest
{
    [TestMethod]
    public void Constructor_ValidExponents_ShouldCreateInstance()
    {
        // Arrange
        var exponents = new[] { 1, 0, -1, 0, 0, 1, 0 };

        // Act
        var dimension = new Dimension(exponents);

        // Assert
        Assert.AreEqual(7, dimension.Rank);
        Assert.AreEqual(1, dimension.Get(0));
        Assert.AreEqual(-1, dimension.Get(2));
        Assert.AreEqual(1, dimension.Get(5));
    }

    [TestMethod]
    public void Constructor_NullExponents_ShouldThrowArgumentNullException()
    {
        // Act
        Assert.Throws<ArgumentNullException>(() => new Dimension(null!));
    }

    [TestMethod]
    public void Constructor_IncorrectExponentsLength_ShouldThrowArgumentException()
    {
        // Arrange
        var exponents = new[] { 1, 0, -1 }; // Less than BaseNames.Length

        // Act
        Assert.Throws<ArgumentException>(() => new Dimension(exponents));
    }

    [TestMethod]
    public void Get_ValidIndex_ShouldReturnExponent()
    {
        // Arrange
        var exponents = new[] { 1, 2, 3, 4, 5, 6, 7 };
        var dimension = new Dimension(exponents);

        // Act and Assert
        for (int i = 0; i < exponents.Length; i++)
        {
            Assert.AreEqual(exponents[i], dimension.Get(i));
        }
    }

    [TestMethod]
    public void Get_InvalidIndex_ShouldThrowIndexOutOfRangeException()
    {
        // Arrange
        var exponents = new[] { 1, 2, 3, 4, 5, 6, 7 };
        var dimension = new Dimension(exponents);

        // Act
        Assert.Throws<IndexOutOfRangeException>(() => dimension.Get(-1));
    }

    [TestMethod]
    public void Zero_ShouldRepresentDimensionlessQuantity()
    {
        // Act
        var zero = Dimension.Zero;

        // Assert
        Assert.IsTrue(zero.IsDimensionless);
        for (int i = 0; i < zero.Rank; i++)
        {
            Assert.AreEqual(0, zero.Get(i));
        }
    }

    [TestMethod]
    public void Multiply_ShouldAddExponents()
    {
        // Arrange
        var dim1 = new Dimension(1, 0, 1, 0, 0, 0, 0);
        var dim2 = new Dimension(0, 2, 0, 1, 0, 0, 0);

        // Act
        var result = dim1.Multiply(dim2);

        // Assert
        Assert.AreEqual(1, result.Get(0));
        Assert.AreEqual(2, result.Get(1));
        Assert.AreEqual(1, result.Get(2));
        Assert.AreEqual(1, result.Get(3));
    }

    [TestMethod]
    public void Divide_ShouldSubtractExponents()
    {
        // Arrange
        var dim1 = new Dimension(1, 2, 1, 0, 0, 0, 0);
        var dim2 = new Dimension(0, 1, 1, 1, 0, 0, 0);

        // Act
        var result = dim1.Divide(dim2);

        // Assert
        Assert.AreEqual(1, result.Get(0));
        Assert.AreEqual(1, result.Get(1));
        Assert.AreEqual(0, result.Get(2));
        Assert.AreEqual(-1, result.Get(3));
    }

    [TestMethod]
    public void Pow_ShouldMultiplyExponentsByPower()
    {
        // Arrange
        var dimension = new Dimension(1, -2, 3, 0, 0, 0, 0);

        // Act
        var result = dimension.Pow(2);

        // Assert
        Assert.AreEqual(2, result.Get(0));
        Assert.AreEqual(-4, result.Get(1));
        Assert.AreEqual(6, result.Get(2));
    }

    [TestMethod]
    public void IsDimensionless_ShouldReturnTrueForDimensionless()
    {
        // Arrange
        var dimension = Dimension.Zero;

        // Act
        var result = dimension.IsDimensionless;

        // Assert
        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsDimensionless_ShouldReturnFalseForNonDimensionless()
    {
        // Arrange
        var dimension = new Dimension(1, 0, 0, 0, 0, 0, 0);

        // Act
        var result = dimension.IsDimensionless;

        // Assert
        Assert.IsFalse(result);
    }

    [TestMethod]
    public void ToString_ShouldReturnCorrectRepresentation()
    {
        // Arrange
        var dimension = new Dimension(1, 0, -1, 2, 0, 0, 0);

        // Act
        var result = dimension.ToString();

        // Assert
        Assert.AreEqual("L·T^-1·Θ^2", result);
    }

    [TestMethod]
    public void Equals_SameExponents_ShouldReturnTrue()
    {
        // Arrange
        var dim1 = new Dimension(1, 0, -1, 0, 0, 0, 0);
        var dim2 = new Dimension(1, 0, -1, 0, 0, 0, 0);

        // Act
        var result = dim1.Equals(dim2);

        // Assert
        Assert.IsTrue(result);
    }

    [TestMethod]
    public void Equals_DifferentExponents_ShouldReturnFalse()
    {
        // Arrange
        var dim1 = new Dimension(1, 0, -1, 0, 0, 0, 0);
        var dim2 = new Dimension(0, 1, 0, 0, 0, 0, 0);

        // Act
        var result = dim1.Equals(dim2);

        // Assert
        Assert.IsFalse(result);
    }

    [TestMethod]
    public void GetHashCode_SameExponents_ShouldHaveSameHashCode()
    {
        // Arrange
        var dim1 = new Dimension(1, 0, -1, 0, 0, 0, 0);
        var dim2 = new Dimension(1, 0, -1, 0, 0, 0, 0);

        // Act
        var hash1 = dim1.GetHashCode();
        var hash2 = dim2.GetHashCode();

        // Assert
        Assert.AreEqual(hash1, hash2);
    }
}