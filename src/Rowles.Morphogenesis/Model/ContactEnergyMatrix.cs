namespace Rowles.Morphogenesis.Model;

/// <summary>A symmetric table of contact energies between cell types. Type 0 is the medium.</summary>
public sealed class ContactEnergyMatrix
{
    private readonly double[] _values;

    /// <summary>Copies the energies from a square array.</summary>
    /// <param name="values">The energies, indexed by two cell type IDs.</param>
    /// <exception cref="ArgumentException">The array is empty, not square, not symmetric or contains a value that is not finite.</exception>
    public ContactEnergyMatrix(double[,] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        int rows = values.GetLength(0);
        int columns = values.GetLength(1);
        if (rows == 0 || rows != columns)
        {
            throw new ArgumentException("The contact-energy matrix must be a non-empty square matrix.", nameof(values));
        }

        TypeCount = rows;
        _values = new double[checked(rows * rows)];
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < rows; column++)
            {
                double value = values[row, column];
                if (!double.IsFinite(value))
                {
                    throw new ArgumentException("Contact energies must be finite.", nameof(values));
                }

                if (value != values[column, row])
                {
                    throw new ArgumentException("The contact-energy matrix must be symmetric.", nameof(values));
                }

                _values[row * rows + column] = value;
            }
        }
    }

    internal ReadOnlySpan<double> Values => _values;

    /// <summary>The number of cell types, including the medium.</summary>
    public int TypeCount { get; }

    /// <summary>The energy of one contact between two types.</summary>
    /// <param name="firstType">A cell type ID.</param>
    /// <param name="secondType">A cell type ID.</param>
    public double this[int firstType, int secondType]
    {
        get
        {
            if ((uint)firstType >= (uint)TypeCount)
            {
                throw new ArgumentOutOfRangeException(nameof(firstType));
            }

            if ((uint)secondType >= (uint)TypeCount)
            {
                throw new ArgumentOutOfRangeException(nameof(secondType));
            }

            return _values[firstType * TypeCount + secondType];
        }
    }

    /// <summary>Creates a matrix from rows of equal length.</summary>
    public static ContactEnergyMatrix FromRows(IReadOnlyList<double[]> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        double[,] values = new double[rows.Count, rows.Count];
        for (int row = 0; row < rows.Count; row++)
        {
            if (rows[row] is null || rows[row].Length != rows.Count)
            {
                throw new ArgumentException("The contact-energy matrix must be square.", nameof(rows));
            }

            for (int column = 0; column < rows.Count; column++)
            {
                values[row, column] = rows[row][column];
            }
        }

        return new ContactEnergyMatrix(values);
    }

    /// <summary>Copies the energies to an array of rows.</summary>
    public double[][] ToRows()
    {
        double[][] rows = new double[TypeCount][];
        for (int row = 0; row < TypeCount; row++)
        {
            rows[row] = _values.AsSpan(row * TypeCount, TypeCount).ToArray();
        }

        return rows;
    }

    /// <summary>Copies the energies to a two-dimensional array.</summary>
    public double[,] ToArray()
    {
        double[,] result = new double[TypeCount, TypeCount];
        for (int row = 0; row < TypeCount; row++)
        {
            for (int column = 0; column < TypeCount; column++)
            {
                result[row, column] = _values[row * TypeCount + column];
            }
        }

        return result;
    }
}
