namespace Rowles.Morphogenesis.Experiments.Configuration;

/// <summary>The preferred size and shape of a cell, and how strongly it keeps to them.</summary>
public sealed record CellMechanicsConfiguration
{
    /// <summary>The preferred area in lattice sites.</summary>
    public required double TargetArea { get; init; }

    /// <summary>The energy per squared difference from the target area.</summary>
    public required double AreaStiffness { get; init; }

    /// <summary>The preferred perimeter.</summary>
    public required double TargetPerimeter { get; init; }

    /// <summary>The energy per squared difference from the target perimeter.</summary>
    public required double PerimeterStiffness { get; init; }
}
