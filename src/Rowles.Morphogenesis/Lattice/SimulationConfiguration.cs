namespace Rowles.Morphogenesis.Lattice;

/// <summary>The boundary and neighbourhoods of a simulation.</summary>
/// <param name="BoundaryMode">What happens at the lattice edges.</param>
/// <param name="Conventions">The neighbourhoods.</param>
public readonly record struct SimulationConfiguration(
    BoundaryMode BoundaryMode,
    LatticeConventions Conventions)
{
    /// <summary>Joined edges with the canonical neighbourhoods.</summary>
    public static SimulationConfiguration PeriodicCanonical { get; } = new(
        BoundaryMode.Periodic,
        LatticeConventions.Canonical);

    /// <summary>Walls with the canonical neighbourhoods.</summary>
    public static SimulationConfiguration WallCanonical { get; } = new(
        BoundaryMode.Wall,
        LatticeConventions.Canonical);
}
