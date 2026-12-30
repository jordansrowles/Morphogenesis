using Rowles.Morphogenesis.Experiments;
using Rowles.Morphogenesis.Initialisation;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Model;
using Rowles.Morphogenesis.Tests.Experiments;

namespace Rowles.Morphogenesis.Tests.Initialisation;

public sealed class TissueInitialiserTests
{
    [Fact]
    public void Round_aggregates_are_deterministic_and_fill_the_whole_disc()
    {
        ExperimentManifest manifest = CreateRound(cellCount: 40, cellArea: 30, size: 48);

        MorphogenesisState first = TissueInitialiser.Create(manifest, 5);
        MorphogenesisState second = TissueInitialiser.Create(manifest, 5);
        MorphogenesisState other = TissueInitialiser.Create(manifest, 6);

        first.ValidateInvariants();
        Assert.Equal(first.GetCellIdsCopy(), second.GetCellIdsCopy());
        Assert.NotEqual(first.GetCellIdsCopy(), other.GetCellIdsCopy());
        Assert.Equal(40 * 30, first.GetCellIdsCopy().Count(id => id != 0));
        Assert.Equal(20, Enumerable.Range(1, 40).Count(id => first.GetCellState(id).CellTypeId == 1));

        // The tissue is a disc: no occupied site is further from the centre than any empty site, within one site.
        double[] distances = [.. Enumerable.Range(0, 48 * 48).Select(site =>
            Math.Sqrt(Math.Pow((site % 48) - 23.5, 2) + Math.Pow((site / 48) - 23.5, 2)))];
        int[] lattice = first.GetCellIdsCopy();
        double furthestCell = distances.Where((_, site) => lattice[site] != 0).Max();
        double nearestMedium = distances.Where((_, site) => lattice[site] == 0).Min();
        Assert.True(furthestCell <= nearestMedium);
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void Round_aggregate_cells_have_similar_sizes(ulong seed)
    {
        MorphogenesisState state = TissueInitialiser.Create(CreateRound(cellCount: 40, cellArea: 30, size: 48), seed);

        int[] areas = [.. Enumerable.Range(1, 40).Select(id => state.GetCellState(id).Area)];

        Assert.InRange(areas.Min(), 10, 30);
        Assert.InRange(areas.Max(), 30, 60);
    }

    [Fact]
    public void A_round_aggregate_can_be_one_cell_or_cells_of_one_site()
    {
        MorphogenesisState single = TissueInitialiser.Create(CreateRound(cellCount: 1, cellArea: 81, size: 16), 1);
        MorphogenesisState tiny = TissueInitialiser.Create(CreateRound(cellCount: 20, cellArea: 1, size: 16), 1);

        Assert.Equal(81, single.GetCellState(1).Area);
        Assert.All(Enumerable.Range(1, 20), id => Assert.Equal(1, tiny.GetCellState(id).Area));
    }

    [Fact]
    public void A_round_aggregate_that_does_not_fit_is_rejected()
    {
        Assert.Throws<ArgumentException>(CreateRound(cellCount: 40, cellArea: 30, size: 39).Validate);
        CreateRound(cellCount: 40, cellArea: 30, size: 41).Validate();
    }

    [Fact]
    public void An_explicit_lattice_is_used_exactly()
    {
        ExperimentManifest manifest = CreateLattice(["2x0 2x1 1x0", "1x0 2x1 1x2 1x0", "1x0 3x2 1x0", "5x0"], [2, 1]);

        MorphogenesisState state = TissueInitialiser.Create(ExperimentManifest.FromJson(manifest.ToJson()), 9);

        Assert.Equal([0, 0, 1, 1, 0, 0, 1, 1, 2, 0, 0, 2, 2, 2, 0, 0, 0, 0, 0, 0], state.GetCellIdsCopy());
        Assert.Equal(2, state.GetCellState(1).CellTypeId);
        Assert.Equal(1, state.GetCellState(2).CellTypeId);
    }

    [Fact]
    public void Lattice_cells_without_types_get_the_configured_proportion()
    {
        ExperimentManifest manifest = CreateLattice(["2x1 2x2 1x0", "5x0", "2x3 2x4 1x0", "5x0"], types: null);

        MorphogenesisState state = TissueInitialiser.Create(manifest, 4);

        Assert.Equal(2, Enumerable.Range(1, 4).Count(id => state.GetCellState(id).CellTypeId == 1));
    }

    [Fact]
    public void Unusable_lattices_are_rejected()
    {
        ExperimentManifest valid = CreateLattice(["2x1 2x2 1x0", "5x0", "5x0", "5x0"], [1, 2]);
        valid.Validate();

        Assert.Throws<ArgumentException>(CreateLattice(["2x1 2x3 1x0", "5x0", "5x0", "5x0"], [1, 2, 1]).Validate);
        Assert.Throws<ArgumentException>(CreateLattice(["2x1 2x2 1x0", "5x0", "5x0"], [1, 2]).Validate);
        Assert.Throws<ArgumentException>(CreateLattice(["2x1 2x2 1x0", "5x0", "5x0", "5x0"], [1]).Validate);
        Assert.Throws<ArgumentException>(CreateLattice(["2x1 2x2 1x0", "5x0", "5x0", "5x0"], [1, 0]).Validate);
        Assert.Throws<ArgumentException>(CreateLattice(["2x1 2x2 1x0", "5x0", "5x0", "5x0"], [1, 3]).Validate);
        Assert.Throws<ArgumentException>((valid with { Initialiser = valid.Initialiser with { Lattice = null } }).Validate);
        Assert.Throws<ArgumentException>((valid with
        {
            Initialiser = valid.Initialiser with { Kind = InitialiserKind.PackedAggregate }
        }).Validate);
        Assert.Throws<ArgumentException>(() =>
            TissueInitialiser.Create(CreateLattice(["1x1 2x2 1x0 1x1", "5x0", "5x0", "5x0"], [1, 2]), 1));
    }

    [Fact]
    public void Each_type_uses_its_own_mechanics_or_the_shared_ones()
    {
        ExperimentManifest original = ExperimentManifestFactory.Create();
        CellMechanicsConfiguration own = new() { TargetArea = 9, AreaStiffness = 2, TargetPerimeter = 30, PerimeterStiffness = 0.5 };
        ExperimentManifest manifest = ExperimentManifest.FromJson((original with
        {
            CellTypes = [original.CellTypes[0], original.CellTypes[1], original.CellTypes[2] with { Mechanics = own }]
        }).ToJson());

        MorphogenesisState state = TissueInitialiser.Create(manifest, 1);

        foreach (int cellId in Enumerable.Range(1, 4))
        {
            CellState cell = state.GetCellState(cellId);
            CellMechanicsConfiguration expected = cell.CellTypeId == 2 ? own : original.Mechanics;
            Assert.Equal(expected.TargetArea, cell.TargetArea);
            Assert.Equal(expected.AreaStiffness, cell.AreaStiffness);
            Assert.Equal(expected.TargetPerimeter, cell.TargetPerimeter);
            Assert.Equal(expected.PerimeterStiffness, cell.PerimeterStiffness);
        }
    }

    private static ExperimentManifest CreateRound(int cellCount, int cellArea, int size)
    {
        ExperimentManifest manifest = ExperimentManifestFactory.Create();
        return manifest with
        {
            GridWidth = size,
            GridHeight = size,
            Initialiser = manifest.Initialiser with
            {
                Kind = InitialiserKind.RoundAggregate,
                CellCount = cellCount,
                ApproximateTargetCellArea = cellArea
            }
        };
    }

    private static ExperimentManifest CreateLattice(string[] rows, int[]? types)
    {
        ExperimentManifest manifest = ExperimentManifestFactory.Create();
        return manifest with
        {
            GridWidth = 5,
            GridHeight = 4,
            Initialiser = manifest.Initialiser with
            {
                Kind = InitialiserKind.Lattice,
                CellCount = types?.Length ?? 4,
                Lattice = new LatticeConfiguration { Rows = rows, CellTypeIds = types }
            }
        };
    }
}
