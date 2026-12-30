namespace Rowles.Morphogenesis.Energy;

/// <summary>What a copy would change.</summary>
/// <param name="Terms">The energy change.</param>
/// <param name="OldCellPerimeterDelta">The perimeter change of the cell that loses the site.</param>
/// <param name="NewCellPerimeterDelta">The perimeter change of the cell that gains the site.</param>
public readonly record struct MoveEvaluation(
    HamiltonianBreakdown Terms,
    int OldCellPerimeterDelta,
    int NewCellPerimeterDelta)
{
    /// <summary>The total energy change.</summary>
    public double Total => Terms.Total;
}
