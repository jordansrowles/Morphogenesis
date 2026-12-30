using Rowles.Morphogenesis.Experiments.Configuration;

namespace Rowles.Morphogenesis.Initialisation;

/// <summary>An imported lattice and what the import changed.</summary>
/// <param name="Width">The lattice width.</param>
/// <param name="Height">The lattice height.</param>
/// <param name="Lattice">The lattice with contiguous cell IDs.</param>
/// <param name="CellCount">The number of cells.</param>
/// <param name="SplitLabelCount">Labels that covered separate areas. Only the largest area is kept.</param>
/// <param name="RemovedSiteCount">Sites turned into medium because they belonged to a smaller area.</param>
public sealed record LabelImageImport(
    int Width,
    int Height,
    LatticeConfiguration Lattice,
    int CellCount,
    int SplitLabelCount,
    int RemovedSiteCount);
