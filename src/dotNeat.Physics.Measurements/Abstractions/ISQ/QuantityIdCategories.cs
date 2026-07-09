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
/// For more info see <seealso cref="https://en.wikipedia.org/wiki/List_of_physical_quantities"/>
/// </remarks>
public static class QuantityIdCategories
{
    /// <summary>
    /// Let's use it to make basic invariant checks for quantity categorization in Debug mode/builds only.
    /// </summary>
    static QuantityIdCategories()
    {
#if DEBUG
        int totalQuantityIds = Enum.GetValues<QuantityId>().Length;
        
        Debug.Assert(
            AllQuantities.Length 
            == totalQuantityIds
        );
        
        Debug.Assert(
            BaseQuantities.Length 
            //+ SupplementaryQuantities.Length 
            + DerivedQuantities.Length 
            == totalQuantityIds
        );
        
        Debug.Assert(
            ScalarQuantities.Length 
            + VectorQuantities.Length 
            + TensorQuantities.Length 
            == totalQuantityIds
        );
#endif
    }

    /// <summary>
    /// Represents an array containing all available quantities defined in the
    /// <see cref="QuantityId"/> enumeration. This collection provides a comprehensive list
    /// of physical quantities and is useful for operations requiring access to the full
    /// set of predefined quantities.
    /// </summary>
    public static readonly QuantityId[] AllQuantities =
    [
        QuantityId.Absement,
        QuantityId.AbsorbedDoseRate,
        QuantityId.Acceleration,
        QuantityId.Action,
        QuantityId.AmountOfSubstance,
        QuantityId.Angle,
        QuantityId.AngularAcceleration,
        QuantityId.AngularMomentum,
        QuantityId.AngularVelocity,
        QuantityId.Area,
        QuantityId.AreaDensity,
    
        QuantityId.Capacitance,
        QuantityId.CatalyticActivityConcentration,
        QuantityId.CentrifugalForce,
        QuantityId.ChemicalPotential,
        QuantityId.Crackle,
        QuantityId.CurrentDensity,
    
        QuantityId.Density, // or VolumeDensity
        QuantityId.Displacement,
        QuantityId.DoseEquivalent,
        QuantityId.DynamicViscosity,
        
        QuantityId.ElectricCharge,
        QuantityId.ElectricChargeDensity,
        QuantityId.ElectricConductance,
        QuantityId.ElectricConductivity,
        QuantityId.ElectricCurrent,
        QuantityId.ElectricDipoleMoment,
        QuantityId.ElectricDisplacementField,
        QuantityId.ElectricFieldStrength,
        QuantityId.ElectricPotential,
        QuantityId.ElectricResistance,
        QuantityId.ElectricResistivity,
        QuantityId.ElectricSusceptibility,
        QuantityId.Energy,
        QuantityId.EnergyDensity,
        QuantityId.Entropy,
        
        QuantityId.Force,
        QuantityId.Frequency,
        
        QuantityId.GravitationalFieldStrength,
        
        QuantityId.HalfLife,
        QuantityId.Heat,
        QuantityId.HeatCapacity,
        QuantityId.HeatFluxDensity,
        
        QuantityId.Illuminance,
        QuantityId.Impedance,
        QuantityId.Impulse,
        QuantityId.Inductance,
        QuantityId.Irradiance,
        QuantityId.Intensity,
        
        QuantityId.Jerk,
        
        QuantityId.KineticEnergy,
        
        QuantityId.Length,
        QuantityId.LinearDensity,
        QuantityId.LuminousIntensity,
        QuantityId.LuminousFlux,
        
        QuantityId.MachNumber,
        QuantityId.MagneticFieldStrength,
        QuantityId.MagneticFlux,
        QuantityId.MagneticFluxDensity,
        QuantityId.MagneticMoment,
        QuantityId.Magnetization,
        QuantityId.Mass,
        QuantityId.MassFraction,
        QuantityId.MeanLifetime,
        QuantityId.MolarConcentration,
        QuantityId.MolarEnergy,
        QuantityId.MolarEntropy,
        QuantityId.MolarHeatCapacity,
        QuantityId.MomentOfInertia,
        QuantityId.Momentum,
        
        QuantityId.OpticalPower,
        
        QuantityId.Permeability,
        QuantityId.Permittivity,
        QuantityId.PlaneAngle,
        QuantityId.Pop,
        QuantityId.PotentialEnergy,
        QuantityId.Power,
        QuantityId.Pressure,
        QuantityId.PressureGradiant,
        
        QuantityId.Radioactivity,
        QuantityId.RadiationDose,
        QuantityId.Radiance,
        QuantityId.RadiantIntensity,
        QuantityId.ReactionRate,
        QuantityId.RefractiveIndex,
        QuantityId.Reluctance,
        
        QuantityId.Snap,
        QuantityId.SolidAngle,
        QuantityId.SpecificEnergy,
        QuantityId.SpecificHeatCapacity,
        QuantityId.SpecificVolume,
        QuantityId.Speed,
        QuantityId.Spin,
        QuantityId.Strain,
        QuantityId.Stress,
        QuantityId.SurfaceTension,
        
        QuantityId.Temperature,
        QuantityId.TemperatureGradiant,
        QuantityId.Time,
        QuantityId.ThermalConductance,
        QuantityId.ThermalConductivity,
        QuantityId.ThermalResistance,
        QuantityId.ThermalResistivity,
        QuantityId.Torque,
        
        QuantityId.Velocity,
        QuantityId.Viscosity,
        QuantityId.Volume,
        QuantityId.VolumetricFlowRate,
        
        QuantityId.WaveLength,
        QuantityId.WaveNumber,
        QuantityId.WaveVector,
        QuantityId.Weight,
        QuantityId.Work,
        
        QuantityId.YoungsModulus,
        
        QuantityId.SpringConstant,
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
    /// Represents an array containing quantities that are derived from base quantities
    /// as defined in the <see cref="QuantityId"/> enumeration. These quantities are
    /// computed or expressed with respect to the fundamental physical quantities and
    /// are utilized across various scientific and engineering calculations requiring
    /// derived metrics.
    /// </summary>
    public static readonly QuantityId[] DerivedQuantities =
    [
        QuantityId.Absement,
        QuantityId.AbsorbedDoseRate,
        QuantityId.Acceleration,
        QuantityId.Action,
        QuantityId.Angle,
        QuantityId.AngularAcceleration,
        QuantityId.AngularMomentum,
        QuantityId.AngularVelocity,
        QuantityId.Area,
        QuantityId.AreaDensity,
    
        QuantityId.Capacitance,
        QuantityId.CatalyticActivityConcentration,
        QuantityId.CentrifugalForce,
        QuantityId.ChemicalPotential,
        QuantityId.Crackle,
        QuantityId.CurrentDensity,
    
        QuantityId.Density, // or VolumeDensity
        QuantityId.Displacement,
        QuantityId.DoseEquivalent,
        QuantityId.DynamicViscosity,
        
        QuantityId.ElectricCharge,
        QuantityId.ElectricChargeDensity,
        QuantityId.ElectricConductance,
        QuantityId.ElectricConductivity,
        QuantityId.ElectricDipoleMoment,
        QuantityId.ElectricDisplacementField,
        QuantityId.ElectricFieldStrength,
        QuantityId.ElectricPotential,
        QuantityId.ElectricResistance,
        QuantityId.ElectricResistivity,
        QuantityId.ElectricSusceptibility,
        QuantityId.Energy,
        QuantityId.EnergyDensity,
        QuantityId.Entropy,
        
        QuantityId.Force,
        QuantityId.Frequency,
        
        QuantityId.GravitationalFieldStrength,
        
        QuantityId.HalfLife,
        QuantityId.Heat,
        QuantityId.HeatCapacity,
        QuantityId.HeatFluxDensity,
        
        QuantityId.Illuminance,
        QuantityId.Impedance,
        QuantityId.Impulse,
        QuantityId.Inductance,
        QuantityId.Irradiance,
        QuantityId.Intensity,
        
        QuantityId.Jerk,
        
        QuantityId.KineticEnergy,
        
        QuantityId.LinearDensity,
        QuantityId.LuminousFlux,
        
        QuantityId.MachNumber,
        QuantityId.MagneticFieldStrength,
        QuantityId.MagneticFlux,
        QuantityId.MagneticFluxDensity,
        QuantityId.MagneticMoment,
        QuantityId.Magnetization,
        QuantityId.MassFraction,
        QuantityId.MeanLifetime,
        QuantityId.MolarConcentration,
        QuantityId.MolarEnergy,
        QuantityId.MolarEntropy,
        QuantityId.MolarHeatCapacity,
        QuantityId.MomentOfInertia,
        QuantityId.Momentum,
        
        QuantityId.OpticalPower,
        
        QuantityId.Permeability,
        QuantityId.Permittivity,
        QuantityId.PlaneAngle,
        QuantityId.Pop,
        QuantityId.PotentialEnergy,
        QuantityId.Power,
        QuantityId.Pressure,
        QuantityId.PressureGradiant,
        
        QuantityId.Radioactivity,
        QuantityId.RadiationDose,
        QuantityId.Radiance,
        QuantityId.RadiantIntensity,
        QuantityId.ReactionRate,
        QuantityId.RefractiveIndex,
        QuantityId.Reluctance,
        
        QuantityId.Snap,
        QuantityId.SolidAngle,
        QuantityId.SpecificEnergy,
        QuantityId.SpecificHeatCapacity,
        QuantityId.SpecificVolume,
        QuantityId.Speed,
        QuantityId.Spin,
        QuantityId.Strain,
        QuantityId.Stress,
        QuantityId.SurfaceTension,
        
        QuantityId.TemperatureGradiant,
        QuantityId.ThermalConductance,
        QuantityId.ThermalConductivity,
        QuantityId.ThermalResistance,
        QuantityId.ThermalResistivity,
        QuantityId.Torque,
        
        QuantityId.Velocity,
        QuantityId.Viscosity,
        QuantityId.Volume,
        QuantityId.VolumetricFlowRate,
        
        QuantityId.WaveLength,
        QuantityId.WaveNumber,
        QuantityId.WaveVector,
        QuantityId.Weight,
        QuantityId.Work,
        
        QuantityId.YoungsModulus,
        
        QuantityId.SpringConstant,
    ];

    /// <summary>
    /// Represents an array of scalar quantities as defined by the <see cref="QuantityId"/> enumeration.
    /// This collection is specifically composed of quantities that are scalar in nature, making it
    /// suitable for use in scenarios where scalar-typed physical measurements are required.
    /// </summary>
    public static readonly QuantityId[] ScalarQuantities =
    [
        QuantityId.AbsorbedDoseRate,
        QuantityId.Action,
        QuantityId.AmountOfSubstance,
        QuantityId.Angle,
        QuantityId.AngularAcceleration,
        QuantityId.Area,
        QuantityId.AreaDensity,
    
        QuantityId.Capacitance,
        QuantityId.CatalyticActivityConcentration,
        QuantityId.ChemicalPotential,
        QuantityId.CurrentDensity,
    
        QuantityId.Density, // or VolumeDensity
        QuantityId.DoseEquivalent,
        
        QuantityId.ElectricCharge,
        QuantityId.ElectricChargeDensity,
        QuantityId.ElectricConductance,
        QuantityId.ElectricConductivity,
        QuantityId.ElectricCurrent,
        QuantityId.ElectricPotential,
        QuantityId.ElectricResistance,
        QuantityId.ElectricResistivity,
        QuantityId.ElectricSusceptibility,
        QuantityId.Energy,
        QuantityId.EnergyDensity,
        QuantityId.Entropy,
        
        QuantityId.Frequency,
        
        QuantityId.HalfLife,
        QuantityId.Heat,
        QuantityId.HeatCapacity,
        QuantityId.HeatFluxDensity,
        
        QuantityId.Illuminance,
        QuantityId.Impedance,
        QuantityId.Inductance,
        QuantityId.Irradiance,
        QuantityId.Intensity,
        
        QuantityId.KineticEnergy,
        
        QuantityId.Length,
        QuantityId.LinearDensity,
        QuantityId.LuminousIntensity,
        QuantityId.LuminousFlux,
        
        QuantityId.MachNumber,
        QuantityId.MagneticFlux,
        QuantityId.Mass,
        QuantityId.MassFraction,
        QuantityId.MeanLifetime,
        QuantityId.MolarConcentration,
        QuantityId.MolarEnergy,
        QuantityId.MolarEntropy,
        QuantityId.MolarHeatCapacity,
        QuantityId.MomentOfInertia,
        
        QuantityId.OpticalPower,
        
        QuantityId.Permeability,
        QuantityId.Permittivity,
        QuantityId.PlaneAngle,
        QuantityId.PotentialEnergy,
        QuantityId.Power,
        QuantityId.Pressure,
        
        QuantityId.Radioactivity,
        QuantityId.RadiationDose,
        QuantityId.Radiance,
        QuantityId.RadiantIntensity,
        QuantityId.ReactionRate,
        QuantityId.RefractiveIndex,
        QuantityId.Reluctance,
        
        QuantityId.SolidAngle,
        QuantityId.SpecificEnergy,
        QuantityId.SpecificHeatCapacity,
        QuantityId.SpecificVolume,
        QuantityId.Speed,
        QuantityId.Spin,
        QuantityId.Strain,
        QuantityId.Stress,
        QuantityId.SurfaceTension,
        
        QuantityId.Temperature,
        QuantityId.Time,
        QuantityId.ThermalConductance,
        QuantityId.ThermalConductivity,
        QuantityId.ThermalResistance,
        QuantityId.ThermalResistivity,
        
        QuantityId.Viscosity,
        QuantityId.Volume,
        QuantityId.VolumetricFlowRate,
        
        QuantityId.WaveLength,
        QuantityId.WaveNumber,
        QuantityId.Work,
        
        QuantityId.YoungsModulus,
        
        QuantityId.SpringConstant,
    ];

    /// <summary>
    /// Represents an array of quantities within the <see cref="QuantityId"/> enumeration
    /// that are classified as vector quantities. This collection includes all quantities
    /// that inherently possess both magnitude and direction, and is useful in contexts
    /// where vectorial properties are significant for computations or analyses.
    /// </summary>
    public static readonly QuantityId[] VectorQuantities =
    [
        QuantityId.Absement,
        QuantityId.Acceleration,
        QuantityId.AngularAcceleration,
        QuantityId.AngularMomentum,
        QuantityId.AngularVelocity,
        QuantityId.Area,
        QuantityId.AreaDensity,
    
        QuantityId.CentrifugalForce,
        QuantityId.Crackle,
        QuantityId.CurrentDensity,
    
        QuantityId.Displacement,
        
        QuantityId.ElectricDipoleMoment,
        QuantityId.ElectricDisplacementField,
        QuantityId.ElectricFieldStrength,
        
        QuantityId.Force,
        
        QuantityId.GravitationalFieldStrength,
        
        QuantityId.HalfLife,
        QuantityId.Heat,
        QuantityId.HeatCapacity,
        QuantityId.HeatFluxDensity,
        
        QuantityId.Impulse,
        
        QuantityId.Jerk,
        
        QuantityId.MagneticFieldStrength,
        QuantityId.MagneticFluxDensity,
        QuantityId.MagneticMoment,
        QuantityId.Magnetization,
        QuantityId.Momentum,
        
        QuantityId.Pop,
        QuantityId.PressureGradiant,
        
        QuantityId.Snap,

        QuantityId.TemperatureGradiant,
        QuantityId.Torque,
        
        QuantityId.Velocity,
        
        QuantityId.WaveVector,
        QuantityId.Weight,
        
    ];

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

}