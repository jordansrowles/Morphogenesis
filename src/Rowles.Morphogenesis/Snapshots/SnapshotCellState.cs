namespace Rowles.Morphogenesis.Snapshots;

/// <summary>The state of one cell in a snapshot.</summary>
/// <param name="CellId">The cell ID, from 1. ID 0 is the medium.</param>
/// <param name="CellTypeId">The cell type ID, which indexes the contact-energy matrix.</param>
/// <param name="IsAlive">Whether the cell exists.</param>
/// <param name="Area">The current area in lattice sites.</param>
/// <param name="Perimeter">The current perimeter in the configured perimeter neighbourhood.</param>
/// <param name="TargetArea">The preferred area in lattice sites.</param>
/// <param name="AreaStiffness">The energy per squared difference from the target area.</param>
/// <param name="TargetPerimeter">The preferred perimeter.</param>
/// <param name="PerimeterStiffness">The energy per squared difference from the target perimeter.</param>
public sealed record SnapshotCellState(
    int CellId,
    int CellTypeId,
    bool IsAlive,
    int Area,
    int Perimeter,
    double TargetArea,
    double AreaStiffness,
    double TargetPerimeter,
    double PerimeterStiffness);
