using Rowles.Morphogenesis.Measurements.Metrics;

namespace Rowles.Morphogenesis.Measurements;

/// <summary>Contacts, sizes and domains of a whole tissue. Medium contacts are reported separately.</summary>
/// <param name="HeterotypicInterfaceCount">Contacts between cells of different types.</param>
/// <param name="TotalCellCellInterfaceCount">All contacts between different cells.</param>
/// <param name="HeterotypicInterfaceFraction">The share of cell contacts that are between different types, or 0 when there are none.</param>
/// <param name="HomotypicInterfacesByType">Contacts between different cells of the same type, for each type.</param>
/// <param name="TypeACellCount">The number of cells of type A.</param>
/// <param name="TypeBCellCount">The number of cells of type B.</param>
/// <param name="MeanCellArea">The mean cell area in sites.</param>
/// <param name="MinimumCellArea">The smallest cell area.</param>
/// <param name="MaximumCellArea">The largest cell area.</param>
/// <param name="MeanCellPerimeter">The mean cell perimeter.</param>
/// <param name="MinimumCellPerimeter">The smallest cell perimeter.</param>
/// <param name="MaximumCellPerimeter">The largest cell perimeter.</param>
/// <param name="DomainsByType">The groups of touching cells, for each type.</param>
/// <param name="MediumInterfacesByType">Contacts with the medium, for each type.</param>
public sealed record TissueMeasurements(
    long HeterotypicInterfaceCount,
    long TotalCellCellInterfaceCount,
    double HeterotypicInterfaceFraction,
    TypeInterfaceCount[] HomotypicInterfacesByType,
    int TypeACellCount,
    int TypeBCellCount,
    double MeanCellArea,
    int MinimumCellArea,
    int MaximumCellArea,
    double MeanCellPerimeter,
    int MinimumCellPerimeter,
    int MaximumCellPerimeter,
    TypeDomainCount[] DomainsByType,
    TypeInterfaceCount[] MediumInterfacesByType);
