using Rowles.Morphogenesis.Initialisation;
using Rowles.Morphogenesis.Lattice;

namespace Rowles.Morphogenesis.Tests.Initialisation;

public sealed class LabelImageImporterTests
{
    [Fact]
    public void Labels_become_contiguous_cells_and_only_the_largest_piece_is_kept()
    {
        int[] labels =
        [
            900, 0, 7, 7, 7,
            0, 900, 900, 7, 0,
            7, 0, 900, 0, 30000,
            7, 7, 0, 0, 30000
        ];

        LabelImageImport import = LabelImageImporter.Import(labels, width: 5);

        // Label 7 has a piece of four and one of three; label 900 has a piece of three and a corner-only piece.
        Assert.Equal(
        [
            0, 0, 1, 1, 1,
            0, 2, 2, 1, 0,
            0, 0, 2, 0, 3,
            0, 0, 0, 0, 3
        ], LatticeRows.Decode(import.Lattice.Rows, 5, 4));
        Assert.Equal((5, 4, 3, 2, 4), (import.Width, import.Height, import.CellCount, import.SplitLabelCount, import.RemovedSiteCount));
        Assert.Null(import.Lattice.CellTypeIds);
    }

    [Fact]
    public void Each_cell_takes_its_most_common_type()
    {
        LabelImageImport import = LabelImageImporter.Import([1, 1, 1, 2, 2, 2], width: 3, [2, 2, 1, 1, 1, 0]);

        Assert.Equal([2, 1], import.Lattice.CellTypeIds!);
    }

    [Fact]
    public void Unusable_images_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => LabelImageImporter.Import([0, 0], width: 2));
        Assert.Throws<ArgumentException>(() => LabelImageImporter.Import([1, 1, 1], width: 2));
        Assert.Throws<ArgumentException>(() => LabelImageImporter.Import([1, -1], width: 2));
        Assert.Throws<ArgumentException>(() => LabelImageImporter.Import([1, 1], width: 2, [1]));
    }
}
