namespace dotNeat.Physics.Measurements.Abstractions.ISQ;

/// <summary>
/// Represents the identification of various physical quantities used in the
/// International System of Quantities (ISQ).
/// The enumeration includes a comprehensive set of physical quantities,
/// which are categorized as scalar, vector, or tensor quantities.
/// These quantities cover a range of physical properties such as mechanics,
/// thermodynamics, electromagnetism, and more.
/// Each member of this enum corresponds to a specific measurable quantity
/// in physics, enabling standardized representation and manipulation of
/// those quantities across the application.
/// </summary>
public enum QuantityId
{
    Absement,
    AbsorbedDoseRate,
    Acceleration,
    Action,
    AmountOfSubstance,
    Angle,
    AngularAcceleration,
    AngularMomentum,
    AngularVelocity,
    Area,
    AreaDensity,
    
    Capacitance,
    CatalyticActivityConcentration,
    CentrifugalForce,
    ChemicalPotential,
    Crackle,
    CurrentDensity,
    
    Density, // or VolumeDensity
    Displacement,
    DoseEquivalent,
    DynamicViscosity,
    
    ElectricCharge,
    ElectricChargeDensity,
    ElectricConductance,
    ElectricConductivity,
    ElectricCurrent,
    ElectricDipoleMoment,
    ElectricDisplacementField,
    ElectricFieldStrength,
    ElectricPotential,
    ElectricResistance,
    ElectricResistivity,
    ElectricSusceptibility,
    Energy,
    EnergyDensity,
    Entropy,
    
    Force,
    Frequency,
    
    GravitationalFieldStrength,
    
    HalfLife,
    Heat,
    HeatCapacity,
    HeatFluxDensity,
    
    Illuminance,
    Impedance,
    Impulse,
    Inductance,
    Irradiance,
    Intensity,
    
    Jerk,
    
    KineticEnergy,
    
    Length,
    LinearDensity,
    LuminousIntensity,
    LuminousFlux,
    
    MachNumber,
    MagneticFieldStrength,
    MagneticFlux,
    MagneticFluxDensity,
    MagneticMoment,
    Magnetization,
    Mass,
    MassFraction,
    MeanLifetime,
    MolarConcentration,
    MolarEnergy,
    MolarEntropy,
    MolarHeatCapacity,
    MomentOfInertia,
    Momentum,
    
    OpticalPower,
    
    Permeability,
    Permittivity,
    PlaneAngle,
    Pop,
    PotentialEnergy,
    Power,
    Pressure,
    PressureGradiant,
    
    Radioactivity,
    RadiationDose,
    Radiance,
    RadiantIntensity,
    ReactionRate,
    RefractiveIndex,
    Reluctance,
    
    Snap,
    SolidAngle,
    SpecificEnergy,
    SpecificHeatCapacity,
    SpecificVolume,
    Speed,
    Spin,
    Strain,
    Stress,
    SurfaceTension,
    
    Temperature,
    TemperatureGradiant,
    Time,
    ThermalConductance,
    ThermalConductivity,
    ThermalResistance,
    ThermalResistivity,
    Torque,
    
    Velocity,
    Viscosity,
    Volume,
    VolumetricFlowRate,
    
    WaveLength,
    WaveNumber,
    WaveVector,
    Weight,
    Work,
    
    YoungsModulus,
    
    SpringConstant,
}
