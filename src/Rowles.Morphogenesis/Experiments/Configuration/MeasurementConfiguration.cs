using System.Text.Json.Serialization;
using Rowles.Morphogenesis.Lattice;

namespace Rowles.Morphogenesis.Experiments.Configuration;

/// <summary>What an experiment records and when. The last step is always measured.</summary>
public sealed record MeasurementConfiguration
{
    /// <summary>Monte Carlo steps between measurements.</summary>
    public required int EveryMcs { get; init; }

    /// <summary>Whether to measure the starting tissue.</summary>
    public required bool IncludeMcsZero { get; init; }

    /// <summary>The neighbours that count as contacts in measurements.</summary>
    public required ContactCouplingNeighbourhood InterfaceNeighbourhood { get; init; }

    /// <summary>Monte Carlo steps between lattice snapshots, or 0 for none.</summary>
    public required int SnapshotEveryMcs { get; init; }

    /// <summary>Monte Carlo steps between consistency checks, or 0 to check only at the end.</summary>
    public required int ValidateInvariantsEveryMcs { get; init; }

    /// <summary>Also records the size, shape, contacts and movement of every cell.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IncludeCells { get; init; }
}
