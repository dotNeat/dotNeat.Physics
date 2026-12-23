using System;
using System.Collections.Generic;
using dotNeat.Physics.Measurements.Abstractions.ISQ;
using JetBrains.Annotations;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTest.Physics.Measurements.Abstractions.ISQ;

[TestClass]
[TestSubject(typeof(Dimension))]
public sealed class DimensionFixture
{
    [TestMethod]
    public void InterfaceEquality_MatchesDimensionAndObjectEquality()
    {
        var first = new Dimension(1, 0, 0, 0, 0, 0, 0);
        IDimension firstInterface = first;
        IDimension equalInterface = new Dimension(1, 0, 0, 0, 0, 0, 0);

        Assert.IsTrue(firstInterface.Equals(equalInterface));
        Assert.IsTrue(first.Equals(equalInterface));
        Assert.AreEqual(first.Equals(equalInterface), firstInterface.Equals(equalInterface));
        Assert.AreEqual(first.GetHashCode(), equalInterface.GetHashCode());
    }

    [TestMethod]
    public void InterfaceEquality_RejectsNullDifferentExponentsAndOtherImplementations()
    {
        IDimension dimension = new Dimension(1, 0, 0, 0, 0, 0, 0);
        IDimension nullDimension = null!;

        Assert.IsFalse(dimension.Equals(nullDimension));
        Assert.IsFalse(dimension.Equals(new Dimension(0, 1, 0, 0, 0, 0, 0)));
        Assert.IsFalse(dimension.Equals(new AlternateDimension(new Dimension(1, 0, 0, 0, 0, 0, 0))));
    }

    [TestMethod]
    public void Equality_WorksInInterfaceTypedHashSet()
    {
        var dimensions = new HashSet<IDimension>
        {
            new Dimension(1, 0, 0, 0, 0, 0, 0),
            new Dimension(1, 0, 0, 0, 0, 0, 0),
            new Dimension(0, 1, 0, 0, 0, 0, 0)
        };

        Assert.AreEqual(2, dimensions.Count);
    }

    private sealed class AlternateDimension 
        : IDimension
    {
        private readonly Dimension _inner;

        public AlternateDimension(Dimension inner)
        {
            _inner = inner;
        }

        public int Rank => _inner.Rank;

        public bool IsDimensionless => _inner.IsDimensionless;

        public int GetExponent(BaseDimension baseDimension)
        {
            return _inner.GetExponent(baseDimension);
        }
        
        public Dimension Multiply(Dimension other)
        {
            return _inner.Multiply(other);
        }

        public Dimension Divide(Dimension other)
        {
            return _inner.Divide(other);
        }

        public Dimension Pow(int power)
        {
            return _inner.Pow(power);
        }

        public bool Equals(IDimension other)
        {
            return ReferenceEquals(this, other);
        }
    }

    [TestMethod]
    public void Constructor_ValidExponents_ShouldCreateInstance()
    {
        // Arrange
        var exponents = new[] { 1, 0, -1, 0, 0, 1, 0 };

        // Act
        var dimension = new Dimension(exponents);

        // Assert
        Assert.AreEqual(exponents.Length, dimension.Rank);
        foreach (BaseDimension baseDimension in Enum.GetValues(typeof(BaseDimension)))
        {
            Assert.AreEqual(exponents[(int)baseDimension], dimension.GetExponent(baseDimension));
        }
    }

    [TestMethod]
    public void Constructor_BaseDimensionExponents_ShouldCreateIndependentDimension()
    {
        // Arrange
        var baseDimensionExponents = new Dictionary<BaseDimension, int>
        {
            [BaseDimension.Length] = 2,
            [BaseDimension.Time] = -1
        };

        // Act
        var dimension = new Dimension(baseDimensionExponents);
        baseDimensionExponents[BaseDimension.Length] = 3;

        // Assert
        Assert.AreEqual(2, dimension.GetExponent(BaseDimension.Length));
        Assert.AreEqual(0, dimension.GetExponent(BaseDimension.Mass));
        Assert.AreEqual(-1, dimension.GetExponent(BaseDimension.Time));
    }

    [TestMethod]
    public void Constructor_NullExponents_ShouldThrowArgumentNullException()
    {
        // Act
        Assert.Throws<ArgumentNullException>(() => new Dimension((int[])null!));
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
        foreach (BaseDimension baseDimension in Enum.GetValues(typeof(BaseDimension)))
        {
            Assert.AreEqual(exponents[(int)baseDimension], dimension.GetExponent(baseDimension));
        }
    }
    
    [TestMethod]
    public void Zero_ShouldRepresentDimensionlessQuantity()
    {
        // Act
        var zero = Dimension.Zero;

        // Assert
        Assert.IsTrue(zero.IsDimensionless);
        foreach (BaseDimension baseDimension in Enum.GetValues(typeof(BaseDimension)))
        {
            Assert.AreEqual(0, zero.GetExponent(baseDimension));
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
        Assert.AreEqual(1, result.GetExponent(BaseDimension.Length));
        Assert.AreEqual(2, result.GetExponent(BaseDimension.Mass));
        Assert.AreEqual(1, result.GetExponent(BaseDimension.Time));
        Assert.AreEqual(1, result.GetExponent(BaseDimension.Temperature));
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
        Assert.AreEqual(1, result.GetExponent(BaseDimension.Length));
        Assert.AreEqual(1, result.GetExponent(BaseDimension.Mass));
        Assert.AreEqual(0, result.GetExponent(BaseDimension.Time));
        Assert.AreEqual(-1, result.GetExponent(BaseDimension.Temperature));
    }

    [TestMethod]
    public void Pow_ShouldMultiplyExponentsByPower()
    {
        // Arrange
        var dimension = new Dimension(1, -2, 3, 0, 0, 0, 0);

        // Act
        var result = dimension.Pow(2);

        // Assert
        Assert.AreEqual(2, result. GetExponent(BaseDimension.Length));
        Assert.AreEqual(-4, result.GetExponent(BaseDimension.Mass));
        Assert.AreEqual(6, result. GetExponent(BaseDimension.Time));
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