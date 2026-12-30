using System.Globalization;
using System.Text;

namespace Rowles.Morphogenesis.Lattice;

/// <summary>Converts a lattice to and from compact text rows such as <c>12x0 4x1 4x2</c>.</summary>
public static class LatticeRows
{
    /// <summary>Converts cell IDs to one string per row.</summary>
    /// <param name="cellIds">The cell ID of every site, row by row.</param>
    /// <param name="width">The lattice width in sites.</param>
    public static string[] Encode(ReadOnlySpan<int> cellIds, int width)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        if (cellIds.Length % width != 0)
        {
            throw new ArgumentException("The lattice length must be a multiple of its width.", nameof(cellIds));
        }

        string[] rows = new string[cellIds.Length / width];
        StringBuilder text = new();
        for (int y = 0; y < rows.Length; y++)
        {
            ReadOnlySpan<int> row = cellIds.Slice(y * width, width);
            text.Clear();
            int start = 0;
            for (int x = 1; x <= width; x++)
            {
                if (x < width && row[x] == row[start])
                {
                    continue;
                }

                if (start > 0)
                {
                    text.Append(' ');
                }

                text.Append(CultureInfo.InvariantCulture, $"{x - start}x{row[start]}");
                start = x;
            }

            rows[y] = text.ToString();
        }

        return rows;
    }

    /// <summary>Converts text rows to cell IDs.</summary>
    /// <param name="rows">One string per lattice row.</param>
    /// <param name="width">The lattice width in sites.</param>
    /// <param name="height">The lattice height in sites.</param>
    /// <returns>The cell ID of every site, row by row.</returns>
    /// <exception cref="ArgumentException">A row is malformed or has the wrong length, or there are too few or too many rows.</exception>
    public static int[] Decode(IReadOnlyList<string> rows, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count != height)
        {
            throw new ArgumentException($"The lattice has {rows.Count} rows; expected {height}.", nameof(rows));
        }

        int[] cellIds = new int[checked(width * height)];
        for (int y = 0; y < height; y++)
        {
            string row = rows[y] ?? throw new ArgumentException($"Lattice row {y} is null.", nameof(rows));
            int x = 0;
            foreach (Range range in row.AsSpan().Split(' '))
            {
                ReadOnlySpan<char> run = row.AsSpan(range);
                int separator = run.IndexOf('x');
                if (separator < 0 ||
                    !int.TryParse(run[..separator], NumberStyles.None, CultureInfo.InvariantCulture, out int count) ||
                    !int.TryParse(run[(separator + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out int cellId) ||
                    count < 1 || count > width - x)
                {
                    throw new ArgumentException($"Lattice row {y} contains an invalid run '{run}'.", nameof(rows));
                }

                cellIds.AsSpan((y * width) + x, count).Fill(cellId);
                x += count;
            }

            if (x != width)
            {
                throw new ArgumentException($"Lattice row {y} covers {x} sites; expected {width}.", nameof(rows));
            }
        }

        return cellIds;
    }
}
