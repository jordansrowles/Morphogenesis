namespace Rowles.Morphogenesis.Measurements;

/// <summary>The size, shape, contacts and movement of one cell. Lengths are in lattice sites.</summary>
public sealed record CellMeasurement
{
    /// <summary>The cell ID.</summary>
    public required int CellId { get; init; }

    /// <summary>The cell type ID.</summary>
    public required int CellTypeId { get; init; }

    /// <summary>The number of sites.</summary>
    public required int Area { get; init; }

    /// <summary>Perimeter in the configured perimeter neighbourhood.</summary>
    public required int Perimeter { get; init; }

    /// <summary>X coordinate of the mean site position.</summary>
    public required double CentroidX { get; init; }

    /// <summary>Y coordinate of the mean site position.</summary>
    public required double CentroidY { get; init; }

    /// <summary>Full length of the longest axis of the ellipse with the same second moments as the cell.</summary>
    public required double MajorAxisLength { get; init; }

    /// <summary>Full length of the shortest axis of the same ellipse.</summary>
    public required double MinorAxisLength { get; init; }

    /// <summary>X component of the unit vector along the longest axis. It is never negative.</summary>
    public required double MajorAxisX { get; init; }

    /// <summary>Y component of the unit vector along the longest axis.</summary>
    public required double MajorAxisY { get; init; }

    /// <summary>The longest axis divided by the shortest.</summary>
    public required double AspectRatio { get; init; }

    /// <summary>Perimeter divided by the square root of the area.</summary>
    public required double ShapeIndex { get; init; }

    /// <summary>Number of different cells that this cell touches.</summary>
    public required int NeighbourCount { get; init; }

    /// <summary>Contacts with the medium, in neighbouring site pairs.</summary>
    public required int MediumContactCount { get; init; }

    /// <summary>Contacts with other cells of the same type, in neighbouring site pairs.</summary>
    public required int SameTypeContactCount { get; init; }

    /// <summary>Contacts with cells of other types, in neighbouring site pairs.</summary>
    public required int OtherTypeContactCount { get; init; }

    /// <summary>Centroid movement since the first measurement, following the cell across periodic edges.</summary>
    public double DisplacementX { get; init; }

    /// <summary>Vertical part of the same movement.</summary>
    public double DisplacementY { get; init; }

    /// <summary>Total distance travelled between measurements since the first one.</summary>
    public double PathLength { get; init; }

    /// <summary>Distance moved since the previous measurement, divided by the MCS between them.</summary>
    public double Speed { get; init; }
}
