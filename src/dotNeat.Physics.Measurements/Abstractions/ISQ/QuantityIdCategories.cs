using System.Diagnostics;

namespace dotNeat.Physics.Measurements.Abstractions.ISQ;

/// <summary>
/// Represents a static class that provides a categorization mechanism for quantity identifiers
/// used in the context of International System of Quantities (ISQ).
/// </summary>
/// <remarks>
/// This class is designed to categorize identifiers associated with different physical quantities.
/// It serves as part of an abstraction layer for managing and organizing measurements
/// within the ISQ framework.
/// The intent of this class is to provide a systematic way to group and access quantities
/// based on predefined categories.
/// For more info see https://en.wikipedia.org/wiki/List_of_physical_quantities.
/// </remarks>
public static class QuantityIdCategories
{
    /// <summary>
    /// Let's use it to make basic invariant checks for quantity categorization in Debug mode/builds only.
    /// </summary>
    static QuantityIdCategories()
    {
#if DEBUG
        
        ValidateNoDuplicates(nameof(AllQuantities), AllQuantities);
        ValidateNoDuplicates(nameof(BaseQuantities), BaseQuantities);
        ValidateNoDuplicates(nameof(SupplementaryQuantities), SupplementaryQuantities);
        ValidateNoDuplicates(nameof(DerivedQuantities), DerivedQuantities);
        ValidateNoDuplicates(nameof(ScalarQuantities), ScalarQuantities);
        ValidateNoDuplicates(nameof(VectorQuantities), VectorQuantities);
        ValidateNoDuplicates(nameof(TensorQuantities), TensorQuantities);

        ValidateSubset(nameof(BaseQuantities), BaseQuantities);
        ValidateSubset(nameof(SupplementaryQuantities), SupplementaryQuantities);
        ValidateSubset(nameof(DerivedQuantities), DerivedQuantities);
        ValidateSubset(nameof(ScalarQuantities), ScalarQuantities);
        ValidateSubset(nameof(VectorQuantities), VectorQuantities);
        ValidateSubset(nameof(TensorQuantities), TensorQuantities);

        var scalarVectorOverlap = ScalarQuantities.Intersect(VectorQuantities).ToArray();
        var scalarTensorOverlap = ScalarQuantities.Intersect(TensorQuantities).ToArray();
        var vectorTensorOverlap = VectorQuantities.Intersect(TensorQuantities).ToArray();

        Debug.Assert(
            scalarVectorOverlap.Length == 0,
            $"ScalarQuantities and VectorQuantities overlap: {string.Join(", ", scalarVectorOverlap)}"
        );

        Debug.Assert(
            scalarTensorOverlap.Length == 0,
            $"ScalarQuantities and TensorQuantities overlap: {string.Join(", ", scalarTensorOverlap)}"
        );

        Debug.Assert(
            vectorTensorOverlap.Length == 0,
            $"VectorQuantities and TensorQuantities overlap: {string.Join(", ", vectorTensorOverlap)}"
        );

        var classifiedQuantities = ScalarQuantities
            .Concat(VectorQuantities)
            .Concat(TensorQuantities)
            .ToArray();

        var missingClassifications = AllQuantities
            .Except(classifiedQuantities)
            .ToArray();

        var extraClassifications = classifiedQuantities
            .Except(AllQuantities)
            .ToArray();

        Debug.Assert(
            missingClassifications.Length == 0,
            $"Missing scalar/vector/tensor classifications: {string.Join(", ", missingClassifications)}"
        );

        Debug.Assert(
            extraClassifications.Length == 0,
            $"Unknown scalar/vector/tensor classifications: {string.Join(", ", extraClassifications)}"
        );

        Debug.Assert(
            classifiedQuantities.Length == AllQuantities.Length,
            "ScalarQuantities + VectorQuantities + TensorQuantities should equal all QuantityIds."
        );

        var baseAndSupplementalAndDerived = BaseQuantities
            .Concat(SupplementaryQuantities)
            .Concat(DerivedQuantities)
            .ToArray();

        Debug.Assert(
            baseAndSupplementalAndDerived.Length == AllQuantities.Length,
            "BaseQuantities + DerivedQuantities should equal all QuantityIds."
        );

#endif
    }

    /// <summary>
    /// Represents an array containing all available quantities defined in the
    /// <see cref="QuantityId"/> enumeration. This collection provides a comprehensive list
    /// of physical quantities and is useful for operations requiring access to the full
    /// set of predefined quantities.
    /// </summary>
    public static readonly QuantityId[] AllQuantities = Enum.GetValues<QuantityId>();

    /// <summary>
    /// Represents an array containing supplementary quantities within the
    /// International System of Quantities (ISQ). This collection includes
    /// quantities that complement the primary set, specifically
    /// <see cref="QuantityId.PlaneAngle"/> and <see cref="QuantityId.SolidAngle"/>.
    /// These quantities are significant in describing angular measurements
    /// in both two and three-dimensional spaces.
    /// </summary>
    public static readonly QuantityId[] SupplementaryQuantities =
    [
        QuantityId.PlaneAngle,
        QuantityId.SolidAngle
    ];

    /// <summary>
    /// Represents an array containing the fundamental quantities defined in the
    /// <see cref="QuantityId"/> enumeration. These base quantities serve as the foundational
    /// units of measurement in the International System of Quantities (ISQ) and include:
    /// Length, Mass, Time, Temperature, Electric Current, Amount of Substance,
    /// and Luminous Intensity. Useful for operations involving core physical quantities.
    /// </summary>
    public static readonly QuantityId[] BaseQuantities =
    [
        QuantityId.Length,
        QuantityId.Mass,
        QuantityId.Time,
        QuantityId.Temperature,
        QuantityId.ElectricCurrent,
        QuantityId.AmountOfSubstance,
        QuantityId.LuminousIntensity
    ];

    /// <summary>
    /// Represents an array containing quantities that are derived from base quantities
    /// as defined in the <see cref="QuantityId"/> enumeration. These quantities are
    /// computed or expressed with respect to the fundamental physical quantities and
    /// are used across various scientific and engineering calculations requiring
    /// derived metrics.
    /// </summary>
    public static readonly QuantityId[] DerivedQuantities = AllQuantities
        .Except(BaseQuantities)
        .Except(SupplementaryQuantities)
        .ToArray();
    
    /// <summary>
    /// Represents an array of quantities that are categorized as tensor quantities
    /// within the <see cref="QuantityId"/> enumeration. Tensor quantities typically
    /// refer to physical properties that have directionality and higher-dimensional
    /// representations, such as moments of inertia, stress, and electric susceptibility.
    /// </summary>
    public static readonly QuantityId[] TensorQuantities =
    [
        QuantityId.MomentOfInertia,
        QuantityId.Stress,
        QuantityId.ElectricSusceptibility
    ];

    /// <summary>
    /// Represents an array of quantities within the <see cref="QuantityId"/> enumeration
    /// that are classified as vector quantities. This collection includes all quantities
    /// that inherently possess both magnitude and direction and is useful in contexts
    /// where vectorial properties are significant for computations or analyses.
    /// </summary>
    public static readonly QuantityId[] VectorQuantities =
    [
        QuantityId.Absement,
        QuantityId.Acceleration,
        QuantityId.AngularAcceleration,
        QuantityId.AngularMomentum,
        QuantityId.AngularVelocity,
    
        QuantityId.CentrifugalForce,
        QuantityId.Crackle,
        QuantityId.CurrentDensity,
    
        QuantityId.Displacement,
        
        QuantityId.ElectricDipoleMoment,
        QuantityId.ElectricDisplacementField,
        QuantityId.ElectricFieldStrength,
        
        QuantityId.Force,
        
        QuantityId.GravitationalFieldStrength,
        
        QuantityId.Impulse,
        
        QuantityId.Jerk,
        
        QuantityId.MagneticFieldStrength,
        QuantityId.MagneticFluxDensity,
        QuantityId.MagneticMoment,
        QuantityId.Magnetization,
        QuantityId.Momentum,
        
        QuantityId.Pop,
        QuantityId.PressureGradient,
        
        QuantityId.Snap,

        QuantityId.TemperatureGradient,
        QuantityId.Torque,
        
        QuantityId.Velocity,
        
        QuantityId.WaveVector,
        QuantityId.Weight,
        
    ];
    
    /// <summary>
    /// Represents an array of scalar quantities as defined by the <see cref="QuantityId"/> enumeration.
    /// This collection is specifically composed of quantities that are scalar in nature, making it
    /// suitable for use in scenarios where scalar-typed physical measurements are required.
    /// </summary>
    public static readonly QuantityId[] ScalarQuantities =
        AllQuantities
            .Except(VectorQuantities)
            .Except(TensorQuantities)
            .ToArray();

    [Conditional("DEBUG")]
    private static void ValidateSubset(string categoryName, QuantityId[] values)
    {
        var unknownValues = values
            .Except(AllQuantities)
            .ToArray();

        Debug.Assert(
            unknownValues.Length == 0,
            $"{categoryName} contains values not defined in QuantityId: {string.Join(", ", unknownValues)}"
        );
    }
    
    [Conditional("DEBUG")]
    private static void ValidateNoDuplicates(string categoryName, QuantityId[] values)
    {
        var duplicates = values
            .GroupBy(value => value)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();

        Debug.Assert(
            duplicates.Length == 0,
            $"{categoryName} contains duplicate values: {string.Join(", ", duplicates)}"
        );
    }
    
}