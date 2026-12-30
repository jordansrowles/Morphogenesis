using Rowles.Morphogenesis.Experiments;
using Rowles.Morphogenesis.Random;
using Rowles.StrictMaths;

namespace Rowles.Morphogenesis.Initialisation;

/// <summary>Builds a compact deterministic rectangle of connected cells and shuffles their A/B labels.</summary>
public static class PackedAggregateInitialiser
{
    /// <summary>Builds the starting tissue.</summary>
    /// <param name="manifest">The experiment.</param>
    /// <param name="seed">The seed for random choices.</param>
    public static PackedAggregateInitialisation Create(ExperimentManifest manifest, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        manifest.Validate();

        (int cellWidth, int cellHeight, int columns, int rows) = SelectPacking(manifest);
        int aggregateWidth = checked(cellWidth * columns);
        int aggregateHeight = checked(cellHeight * rows);
        int startX = (manifest.GridWidth - aggregateWidth) / 2;
        int startY = (manifest.GridHeight - aggregateHeight) / 2;
        int[] lattice = new int[checked(manifest.GridWidth * manifest.GridHeight)];

        int[] cellTypes = TissueInitialiser.AssignTypes(manifest, new Xoshiro256StarStar(seed), out int typeACount);
        for (int cellIndex = 0; cellIndex < cellTypes.Length; cellIndex++)
        {
            int cellId = cellIndex + 1;
            int cellRow = cellIndex / columns;
            int cellColumn = cellIndex % columns;
            int firstX = startX + cellColumn * cellWidth;
            int firstY = startY + cellRow * cellHeight;
            for (int y = firstY; y < firstY + cellHeight; y++)
            {
                for (int x = firstX; x < firstX + cellWidth; x++)
                {
                    int site = y * manifest.GridWidth + x;
                    if (lattice[site] != 0)
                    {
                        throw new InvalidOperationException("Packed aggregate construction produced overlapping cell IDs.");
                    }

                    lattice[site] = cellId;
                }
            }
        }

        return new PackedAggregateInitialisation(
            TissueInitialiser.CreateState(manifest, lattice, cellTypes),
            typeACount,
            cellTypes.Length - typeACount,
            checked(cellWidth * cellHeight),
            cellWidth,
            cellHeight,
            aggregateWidth,
            aggregateHeight);
    }

    private static (int CellWidth, int CellHeight, int Columns, int Rows) SelectPacking(ExperimentManifest manifest)
    {
        int squareWidth = checked((int)Math.Ceiling(StrictMath.Sqrt(manifest.Initialiser.ApproximateTargetCellArea)));
        int squareHeight = checked((int)Math.Ceiling((double)manifest.Initialiser.ApproximateTargetCellArea / squareWidth));
        Packing? best = null;

        ConsiderOrientation(squareWidth, squareHeight);
        if (squareWidth != squareHeight)
        {
            ConsiderOrientation(squareHeight, squareWidth);
        }

        if (best is null)
        {
            throw new ArgumentException("The requested packed aggregate cannot fit on this lattice.", nameof(manifest));
        }

        return (best.Value.CellWidth, best.Value.CellHeight, best.Value.Columns, best.Value.Rows);

        void ConsiderOrientation(int cellWidth, int cellHeight)
        {
            for (int columns = 1; columns <= manifest.Initialiser.CellCount; columns++)
            {
                int rows = (int)(((long)manifest.Initialiser.CellCount + columns - 1) / columns);
                long aggregateWidth = (long)columns * cellWidth;
                long aggregateHeight = (long)rows * cellHeight;
                if (aggregateWidth > manifest.GridWidth || aggregateHeight > manifest.GridHeight)
                {
                    continue;
                }

                double aspectPenalty = Math.Abs(StrictMath.Log((double)aggregateWidth / aggregateHeight));
                double unusedSlotPenalty = (double)((long)rows * columns - manifest.Initialiser.CellCount) / manifest.Initialiser.CellCount;
                double score = aspectPenalty + unusedSlotPenalty * 0.05;
                Packing candidate = new(cellWidth, cellHeight, columns, rows, score);
                if (best is null || candidate.Score < best.Value.Score)
                {
                    best = candidate;
                }
            }
        }
    }

    private readonly record struct Packing(int CellWidth, int CellHeight, int Columns, int Rows, double Score);
}
