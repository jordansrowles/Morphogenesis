namespace Rowles.Morphogenesis.Experiments.Configuration;

/// <summary>The layout of the starting tissue.</summary>
public enum InitialiserKind
{
    /// <summary>A compact block of equal rectangular cells.</summary>
    PackedAggregate,

    /// <summary>A round tissue of irregular cells. With one cell, a single round cell.</summary>
    RoundAggregate,

    /// <summary>An explicit lattice stored in the manifest, for example from an imported label image.</summary>
    Lattice
}
