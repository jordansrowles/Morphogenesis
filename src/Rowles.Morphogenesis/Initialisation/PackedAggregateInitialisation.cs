using Rowles.Morphogenesis.Model;

namespace Rowles.Morphogenesis.Initialisation;

/// <summary>A packed starting tissue and its dimensions.</summary>
/// <param name="State">The starting state.</param>
/// <param name="TypeACellCount">The number of cells of type A.</param>
/// <param name="TypeBCellCount">The number of cells of type B.</param>
/// <param name="ActualCellArea">The area of each cell in sites.</param>
/// <param name="CellWidth">The width of each cell.</param>
/// <param name="CellHeight">The height of each cell.</param>
/// <param name="AggregateWidth">The width of the space for the cells.</param>
/// <param name="AggregateHeight">The height of the space for the cells.</param>
public sealed record PackedAggregateInitialisation(
    MorphogenesisState State,
    int TypeACellCount,
    int TypeBCellCount,
    int ActualCellArea,
    int CellWidth,
    int CellHeight,
    int AggregateWidth,
    int AggregateHeight);
