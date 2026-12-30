namespace Rowles.Morphogenesis.Model;

public readonly record struct CellDefinition(
    int CellId,
    int CellTypeId,
    double TargetArea,
    double AreaStiffness,
    double TargetPerimeter,
    double PerimeterStiffness);
