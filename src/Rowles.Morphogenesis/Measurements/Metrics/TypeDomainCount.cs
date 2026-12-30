namespace Rowles.Morphogenesis.Measurements.Metrics;

/// <summary>The groups of touching cells of one type.</summary>
/// <param name="TypeId">The cell type ID.</param>
/// <param name="DomainCount">The number of separate groups.</param>
/// <param name="LargestDomainCellCount">The number of cells in the largest group.</param>
public sealed record TypeDomainCount(int TypeId, int DomainCount, int LargestDomainCellCount);
