namespace Rowles.Morphogenesis.Lattice;

/// <summary>The neighbourhoods that a simulation uses.</summary>
/// <param name="CopyNeighbourhood">The neighbours that a site can copy.</param>
/// <param name="ContactCouplingNeighbourhood">The neighbours that count towards contact energy.</param>
/// <param name="PerimeterNeighbourhood">The neighbours that count towards a cell perimeter.</param>
/// <param name="ConnectivityAdjacency">The neighbours that hold a cell together.</param>
public readonly record struct LatticeConventions(
    CopyNeighbourhood CopyNeighbourhood,
    ContactCouplingNeighbourhood ContactCouplingNeighbourhood,
    PerimeterNeighbourhood PerimeterNeighbourhood,
    ConnectivityAdjacency ConnectivityAdjacency)
{
    /// <summary>Eight neighbours for contacts and perimeters, and four for copying and connectivity.</summary>
    public static LatticeConventions Canonical { get; } = new(
        CopyNeighbourhood.VonNeumann,
        ContactCouplingNeighbourhood.Moore,
        PerimeterNeighbourhood.Moore,
        ConnectivityAdjacency.VonNeumann);
}
