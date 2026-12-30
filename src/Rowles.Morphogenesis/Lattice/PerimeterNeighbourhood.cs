namespace Rowles.Morphogenesis.Lattice;

/// <summary>The neighbours that count towards a cell perimeter.</summary>
public enum PerimeterNeighbourhood
{
    /// <summary>The four sites that share an edge.</summary>
    VonNeumann,

    /// <summary>The eight surrounding sites.</summary>
    Moore
}
