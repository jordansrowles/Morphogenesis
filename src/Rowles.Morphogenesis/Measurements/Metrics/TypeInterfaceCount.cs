namespace Rowles.Morphogenesis.Measurements.Metrics;

/// <summary>The number of contacts of one cell type.</summary>
/// <param name="TypeId">The cell type ID.</param>
/// <param name="Count">The number of neighbouring site pairs.</param>
public sealed record TypeInterfaceCount(int TypeId, long Count);
