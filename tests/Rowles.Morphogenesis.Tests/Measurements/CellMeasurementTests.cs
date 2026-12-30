using Rowles.Morphogenesis.Dynamics;
using Rowles.Morphogenesis.Experiments;
using Rowles.Morphogenesis.Initialisation;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Measurements;
using Rowles.Morphogenesis.Model;
using Rowles.Morphogenesis.Tests.Experiments;

namespace Rowles.Morphogenesis.Tests.Measurements;

public sealed class CellMeasurementTests
{
    [Theory]
    [InlineData(6, 2, 1, 0)]
    [InlineData(2, 6, 0, 1)]
    public void A_rectangle_has_the_axes_of_its_equivalent_ellipse(int width, int height, double axisX, double axisY)
    {
        CellMeasurement cell = MeasureSingle((x, y) => x >= 3 && x < 3 + width && y >= 4 && y < 4 + height);

        // A uniform rectangle of side s has variance s²/12, so its axis is 4s/√12.
        Assert.Equal(4 * 6 / Math.Sqrt(12), cell.MajorAxisLength, 12);
        Assert.Equal(4 * 2 / Math.Sqrt(12), cell.MinorAxisLength, 12);
        Assert.Equal(3, cell.AspectRatio, 12);
        Assert.Equal((axisX, axisY), (cell.MajorAxisX, cell.MajorAxisY));
        Assert.Equal(3 + ((width - 1) / 2.0), cell.CentroidX, 12);
        Assert.Equal(4 + ((height - 1) / 2.0), cell.CentroidY, 12);
        Assert.Equal(cell.Perimeter / Math.Sqrt(12), cell.ShapeIndex, 12);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void A_diagonal_staircase_points_along_the_diagonal(int direction)
    {
        CellMeasurement cell = MeasureSingle((x, y) =>
        {
            int row = direction > 0 ? y : 15 - y;
            return x is >= 3 and < 10 && (row == x || row == x + 1);
        });

        Assert.Equal(Math.Sqrt(0.5), cell.MajorAxisX, 1);
        Assert.Equal(direction * Math.Sqrt(0.5), cell.MajorAxisY, 1);
        Assert.Equal(1, (cell.MajorAxisX * cell.MajorAxisX) + (cell.MajorAxisY * cell.MajorAxisY), 12);
        Assert.True(cell.AspectRatio > 3);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-3, 0)]
    [InlineData(0, -5)]
    [InlineData(-3, -5)]
    [InlineData(9, 8)]
    public void Shape_does_not_change_when_a_cell_crosses_a_periodic_edge(int shiftX, int shiftY)
    {
        static bool Contains(int x, int y) => (x is >= 2 and < 8 && y is >= 3 and < 6) || (x == 2 && y is >= 6 and < 9);
        CellMeasurement expected = MeasureSingle(Contains);
        CellMeasurement actual = MeasureSingle((x, y) => Contains(Modulo(x - shiftX), Modulo(y - shiftY)));

        Assert.Equal(expected.MajorAxisLength, actual.MajorAxisLength, 10);
        Assert.Equal(expected.MinorAxisLength, actual.MinorAxisLength, 10);
        Assert.Equal(expected.MajorAxisX, actual.MajorAxisX, 10);
        Assert.Equal(expected.MajorAxisY, actual.MajorAxisY, 10);
        Assert.Equal((expected.CentroidX + shiftX + 16) % 16, actual.CentroidX, 10);
        Assert.Equal((expected.CentroidY + shiftY + 16) % 16, actual.CentroidY, 10);
    }

    [Fact]
    public void Contacts_are_counted_by_kind_and_agree_with_the_tissue_measurement()
    {
        ExperimentManifest manifest = ExperimentManifestFactory.Create();
        manifest = manifest with { Initialiser = manifest.Initialiser with { CellCount = 12 } };
        MorphogenesisState state = TissueInitialiser.Create(manifest, 3);
        SerialSimulation simulation = new(state, seed: 8, fluctuationAmplitude: 8);
        for (int step = 0; step < 20; step++)
        {
            simulation.RunMcs();
        }

        foreach (ContactCouplingNeighbourhood neighbourhood in Enum.GetValues<ContactCouplingNeighbourhood>())
        {
            CellMeasurement[] cells = CellMeasurementCalculator.Measure(state, neighbourhood);
            TissueMeasurements tissue = TissueMeasurementCalculator.Measure(state, 1, 2, neighbourhood);

            // Every contact between two cells is seen from both sides.
            Assert.Equal(Enumerable.Range(1, 12), cells.Select(cell => cell.CellId));
            Assert.Equal(2 * tissue.HeterotypicInterfaceCount, cells.Sum(cell => (long)cell.OtherTypeContactCount));
            Assert.Equal(
                2 * tissue.HomotypicInterfacesByType.Sum(count => count.Count),
                cells.Sum(cell => (long)cell.SameTypeContactCount));
            foreach (int typeId in new[] { 1, 2 })
            {
                Assert.Equal(
                    tissue.MediumInterfacesByType[typeId - 1].Count,
                    cells.Where(cell => cell.CellTypeId == typeId).Sum(cell => (long)cell.MediumContactCount));
            }

            foreach (CellMeasurement cell in cells)
            {
                AssertMatchesDirectCalculation(state, cell, neighbourhood);
            }
        }
    }

    [Fact]
    public void Movement_follows_a_cell_across_a_periodic_edge()
    {
        CellTracker tracker = new();
        CellMeasurement start = Assert.Single(tracker.Measure(CreateSquare(13, 5), ContactCouplingNeighbourhood.Moore, 0));
        CellMeasurement middle = Assert.Single(tracker.Measure(CreateSquare(1, 8), ContactCouplingNeighbourhood.Moore, 10));

        // Continuing from saved measurements gives the same totals.
        CellMeasurement end = Assert.Single(new CellTracker(10, [middle])
            .Measure(CreateSquare(13, 8), ContactCouplingNeighbourhood.Moore, 12));

        Assert.Equal((0, 0, 0, 0), (start.DisplacementX, start.DisplacementY, start.PathLength, start.Speed));
        Assert.Equal((4, 3, 5, 0.5), (middle.DisplacementX, middle.DisplacementY, middle.PathLength, middle.Speed));
        Assert.Equal((0, 3, 9, 2), (end.DisplacementX, end.DisplacementY, end.PathLength, end.Speed));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            tracker.Measure(CreateSquare(1, 8), ContactCouplingNeighbourhood.Moore, 10));
    }

    private static void AssertMatchesDirectCalculation(
        MorphogenesisState state, CellMeasurement cell, ContactCouplingNeighbourhood neighbourhood)
    {
        HashSet<int> neighbours = [];
        int medium = 0;
        for (int site = 0; site < state.SiteCount; site++)
        {
            if (state.CellIdAt(site % state.Width, site / state.Width) != cell.CellId)
            {
                continue;
            }

            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = (site % state.Width) + dx;
                    int y = (site / state.Width) + dy;
                    if ((neighbourhood == ContactCouplingNeighbourhood.VonNeumann && dx != 0 && dy != 0) ||
                        x < 0 || y < 0 || x >= state.Width || y >= state.Height)
                    {
                        continue;
                    }

                    int other = state.CellIdAt(x, y);
                    if (other == 0)
                    {
                        medium++;
                    }
                    else if (other != cell.CellId)
                    {
                        neighbours.Add(other);
                    }
                }
            }
        }

        Assert.Equal(neighbours.Count, cell.NeighbourCount);
        Assert.Equal(medium, cell.MediumContactCount);
        Assert.Equal(state.GetCellState(cell.CellId).Area, cell.Area);
    }

    private static MorphogenesisState CreateSquare(int left, int top) =>
        CreateState((x, y) => Modulo(x - left) < 3 && Modulo(y - top) < 3);

    private static CellMeasurement MeasureSingle(Func<int, int, bool> contains) =>
        Assert.Single(CellMeasurementCalculator.Measure(CreateState(contains), ContactCouplingNeighbourhood.Moore));

    private static MorphogenesisState CreateState(Func<int, int, bool> contains) => new(
        16,
        16,
        [.. Enumerable.Range(0, 256).Select(site => contains(site % 16, site / 16) ? 1 : 0)],
        [new CellDefinition(1, 1, 12, 1, 30, 0.1)],
        new ContactEnergyMatrix(new double[,] { { 0, 10 }, { 10, 2 } }),
        SimulationConfiguration.PeriodicCanonical);

    private static int Modulo(int value) => (value + 32) % 16;
}
