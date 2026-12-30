namespace Rowles.Morphogenesis.Model;

public readonly record struct CellState(
    int CellId,
    int CellTypeId,
    bool IsAlive,
    int Area,
    int Perimeter,
    double TargetArea,
    double AreaStiffness,
    double TargetPerimeter,
    double PerimeterStiffness);
