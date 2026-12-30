using System.Text.Json.Serialization;

namespace Rowles.Morphogenesis.Experiments.Configuration;

/// <summary>The starting tissue of an experiment.</summary>
public sealed record InitialiserConfiguration
{
    /// <summary>The layout.</summary>
    public required InitialiserKind Kind { get; init; }

    /// <summary>The number of cells.</summary>
    public required int CellCount { get; init; }

    /// <summary>The intended starting area of each cell in sites. Layouts may round it.</summary>
    public required int ApproximateTargetCellArea { get; init; }

    /// <summary>The first cell type.</summary>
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
