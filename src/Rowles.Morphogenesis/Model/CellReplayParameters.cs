namespace Rowles.Morphogenesis.Model;

/// <summary>One cell of a replay record, as it was when the run started.</summary>
/// <param name="CellId">The cell ID, from 1. ID 0 is the medium.</param>
/// <param name="CellTypeId">The cell type ID, which indexes the contact-energy matrix.</param>
/// <param name="TargetArea">The preferred area in lattice sites.</param>
/// <param name="AreaStiffness">The energy per squared difference from the target area.</param>
/// <param name="TargetPerimeter">The preferred perimeter.</param>
/// <param name="PerimeterStiffness">The energy per squared difference from the target perimeter.</param>
public readonly record struct CellReplayParameters(
    int CellId,
    int CellTypeId,
    double TargetArea,
    double AreaStiffness,
    double TargetPerimeter,
    double PerimeterStiffness);
