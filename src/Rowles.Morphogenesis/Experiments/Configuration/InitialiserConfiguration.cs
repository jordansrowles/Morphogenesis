using System.Text.Json.Serialization;

namespace Rowles.Morphogenesis.Experiments.Configuration;

public sealed record InitialiserConfiguration
{
    public required InitialiserKind Kind { get; init; }

    public required int CellCount { get; init; }

    public required int ApproximateTargetCellArea { get; init; }

    public required int TypeAId { get; init; }

    /// <summary>The second cell type. Omit it for a tissue with one cell type.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? TypeBId { get; init; }

    /// <summary>The share of cells that get type A. It must be 1 when there is no type B.</summary>
    public required double TypeAProportion { get; init; }

    /// <summary>The starting lattice. Required for <see cref="InitialiserKind.Lattice"/> and not allowed otherwise.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LatticeConfiguration? Lattice { get; init; }
}
