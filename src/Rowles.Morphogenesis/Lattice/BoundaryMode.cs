namespace Rowles.Morphogenesis.Lattice;

/// <summary>What happens at the lattice edges.</summary>
public enum BoundaryMode
{
    /// <summary>Opposite edges are joined.</summary>
    Periodic,

    /// <summary>
    /// Sites outside the lattice cannot be copied. They count as medium for contact energy and as a border for
    /// perimeters.
    /// </summary>
    Wall
}
