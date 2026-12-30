using System.Text.Json.Serialization;

namespace Rowles.Morphogenesis.Experiments.Configuration;

/// <summary>An explicit starting lattice.</summary>
public sealed record LatticeConfiguration
{
    /// <summary>
    /// One string per lattice row, each a list of <c>count x cell-ID</c> runs such as <c>12x0 4x1 4x2</c>.
    /// Cell ID 0 is the medium.
    /// </summary>
    public required string[] Rows { get; init; }

    /// <summary>
    /// The type of each cell, starting with cell 1. When omitted, types A and B are assigned at random in the
    /// configured proportion.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int[]? CellTypeIds { get; init; }
}
