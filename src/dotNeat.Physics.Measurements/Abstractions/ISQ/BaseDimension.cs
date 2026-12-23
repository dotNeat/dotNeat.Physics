namespace dotNeat.Physics.Measurements.Abstractions.ISQ;

/// <summary>
///     Defines the seven base dimensions of the International System of Quantities (ISQ).
/// </summary>
public enum BaseDimension
{
    /// <summary>Dimension of spatial extent.</summary>
    Length = 0,

    /// <summary>Dimension of the amount of matter.</summary>
    Mass,

    /// <summary>Dimension of duration.</summary>
    Time,

    /// <summary>Dimension of thermodynamic temperature.</summary>
    Temperature,

    /// <summary>Dimension of electric current.</summary>
    ElectricCurrent,

    /// <summary>Dimension of amount of substance.</summary>
    AmountOfSubstance,

    /// <summary>Dimension of luminous intensity.</summary>
    LuminousIntensity
}