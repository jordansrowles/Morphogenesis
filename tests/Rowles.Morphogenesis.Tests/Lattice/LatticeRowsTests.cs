using Rowles.Morphogenesis.Lattice;

namespace Rowles.Morphogenesis.Tests.Lattice;

public sealed class LatticeRowsTests
{
    [Fact]
    public void Rows_round_trip_every_site()
    {
        int[] lattice = [0, 0, 1, 1, 12, 0, 0, 0, 0, 0, 3, 2, 3, 2, 3];

        string[] rows = LatticeRows.Encode(lattice, width: 5);

        Assert.Equal(["2x0 2x1 1x12", "5x0", "1x3 1x2 1x3 1x2 1x3"], rows);
        Assert.Equal(lattice, LatticeRows.Decode(rows, width: 5, height: 3));
    }

    [Theory]
    [InlineData("4x0")]
    [InlineData("6x0")]
    [InlineData("4x0 2x1")]
    [InlineData("5x-1")]
    [InlineData("0x1 5x0")]
    [InlineData("5")]
    [InlineData("5x")]
    [InlineData("")]
    [InlineData("4x0  1x1")]
    [InlineData("99999999999x0")]
    public void Malformed_rows_are_rejected(string row) =>
        Assert.Throws<ArgumentException>(() => LatticeRows.Decode([row], width: 5, height: 1));
}
