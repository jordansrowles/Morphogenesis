using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Model;
using Rowles.StrictMaths;

namespace Rowles.Morphogenesis.Measurements;

/// <summary>Measures every cell in one state.</summary>
public static class CellMeasurementCalculator
{
    /// <summary>
    /// Returns one measurement per cell in cell ID order. Cells that cross a periodic edge are unwrapped first. A cell
    /// that wraps right round the lattice and meets itself has no unique centroid or axes.
    /// </summary>
    /// <param name="state">The state to measure.</param>
    /// <param name="neighbourhood">The neighbours that count as contacts.</param>
    public static CellMeasurement[] Measure(MorphogenesisState state, ContactCouplingNeighbourhood neighbourhood)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!Enum.IsDefined(neighbourhood))
        {
            throw new ArgumentOutOfRangeException(nameof(neighbourhood));
        }

        Contacts[] contacts = CountContacts(state, neighbourhood);
        List<CellMeasurement> measurements = [];
        bool[] visited = new bool[state.SiteCount];
        bool[] measured = new bool[state.CellCapacity];
        Queue<(int Site, int X, int Y)> queue = new();
        for (int site = 0; site < state.SiteCount; site++)
        {
            int cellId = state.Lattice[site];
            if (cellId == 0 || measured[cellId])
            {
                continue;
            }

            measured[cellId] = true;
            Moments moments = CollectMoments(state, site, cellId, visited, queue);
            measurements.Add(CreateMeasurement(state, state.GetCellState(cellId), moments, contacts[cellId]));
        }

        measurements.Sort((first, second) => first.CellId.CompareTo(second.CellId));
        return [.. measurements];
    }

    private static Moments CollectMoments(
        MorphogenesisState state,
        int firstSite,
        int cellId,
        bool[] visited,
        Queue<(int Site, int X, int Y)> queue)
    {
        ConnectivityAdjacency adjacency = state.Configuration.Conventions.ConnectivityAdjacency;
        Moments moments = default;
        visited[firstSite] = true;
        queue.Enqueue((firstSite, firstSite % state.Width, firstSite / state.Width));
        while (queue.TryDequeue(out (int Site, int X, int Y) current))
        {
            moments.Count++;
            moments.X += current.X;
            moments.Y += current.Y;
            moments.XX += (long)current.X * current.X;
            moments.YY += (long)current.Y * current.Y;
            moments.XY += (long)current.X * current.Y;
            for (int offset = 0; offset < StencilGeometry.Count(adjacency); offset++)
            {
                StencilGeometry.ConnectivityOffset(adjacency, offset, out int dx, out int dy);
                int neighbour = state.Resolve(current.Site, dx, dy);
                if (neighbour >= 0 && !visited[neighbour] && state.Lattice[neighbour] == cellId)
                {
                    visited[neighbour] = true;
                    queue.Enqueue((neighbour, current.X + dx, current.Y + dy));
                }
            }
        }

        return moments;
    }

    private static CellMeasurement CreateMeasurement(
        MorphogenesisState state,
        CellState cell,
        Moments moments,
        Contacts contacts)
    {
        double count = moments.Count;
        double x = moments.X / count;
        double y = moments.Y / count;

        // Each site is a unit square, which adds 1/12 to the variance along both axes.
        double varianceX = ((moments.XX - (moments.X * x)) / count) + (1.0 / 12);
        double varianceY = ((moments.YY - (moments.Y * y)) / count) + (1.0 / 12);
        double covariance = (moments.XY - (moments.X * y)) / count;
        double middle = (varianceX + varianceY) / 2;
        double halfDifference = (varianceX - varianceY) / 2;
        double spread = StrictMath.Sqrt((halfDifference * halfDifference) + (covariance * covariance));
        double major = 4 * StrictMath.Sqrt(middle + spread);
        double minor = 4 * StrictMath.Sqrt(Math.Max(0, middle - spread));
        (double axisX, double axisY) = GetMajorAxis(halfDifference, covariance, spread);

        return new CellMeasurement
        {
            CellId = cell.CellId,
            CellTypeId = cell.CellTypeId,
            Area = cell.Area,
            Perimeter = cell.Perimeter,
            CentroidX = Wrap(x, state.Width),
            CentroidY = Wrap(y, state.Height),
            MajorAxisLength = major,
            MinorAxisLength = minor,
            MajorAxisX = axisX,
            MajorAxisY = axisY,
            AspectRatio = major / minor,
            ShapeIndex = cell.Perimeter / StrictMath.Sqrt(cell.Area),
            NeighbourCount = contacts.Neighbours?.Count ?? 0,
            MediumContactCount = contacts.Medium,
            SameTypeContactCount = contacts.SameType,
            OtherTypeContactCount = contacts.OtherType
        };
    }

    private static (double X, double Y) GetMajorAxis(double halfDifference, double covariance, double spread)
    {
        if (covariance == 0)
        {
            return halfDifference >= 0 ? (1, 0) : (0, 1);
        }

        // Use the eigenvector form that adds two values of the same sign.
        (double x, double y) = halfDifference >= 0
            ? (halfDifference + spread, covariance)
            : (covariance, spread - halfDifference);
        double length = StrictMath.Sqrt((x * x) + (y * y));
        return x < 0 ? (-x / length, -y / length) : (x / length, y / length);
    }

    private static double Wrap(double value, int size) =>
        value < 0 ? value + size : value >= size ? value - size : value;

    private static Contacts[] CountContacts(MorphogenesisState state, ContactCouplingNeighbourhood neighbourhood)
    {
        Contacts[] contacts = new Contacts[state.CellCapacity];
        for (int site = 0; site < state.SiteCount; site++)
        {
            int cellId = state.Lattice[site];
            if (cellId == 0)
            {
                continue;
            }

            ref Contacts cell = ref contacts[cellId];
            for (int offset = 0; offset < StencilGeometry.Count(neighbourhood); offset++)
            {
                StencilGeometry.ContactOffset(neighbourhood, offset, out int dx, out int dy);
                int neighbour = state.Resolve(site, dx, dy);
                if (neighbour < 0 || state.Lattice[neighbour] == cellId)
                {
                    continue;
                }

                int neighbourId = state.Lattice[neighbour];
                if (neighbourId == 0)
                {
                    cell.Medium++;
                    continue;
                }

                (cell.Neighbours ??= []).Add(neighbourId);
                if (state.CellTypeId(neighbourId) == state.CellTypeId(cellId))
                {
                    cell.SameType++;
                }
                else
                {
                    cell.OtherType++;
                }
            }
        }

        return contacts;
    }

    private struct Moments
    {
        internal long Count;
        internal long X;
        internal long Y;
        internal long XX;
        internal long YY;
        internal long XY;
    }

    private struct Contacts
    {
        internal int Medium;
        internal int SameType;
        internal int OtherType;
        internal HashSet<int>? Neighbours;
    }
}
