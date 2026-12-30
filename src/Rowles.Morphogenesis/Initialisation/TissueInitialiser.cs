using Rowles.Morphogenesis.Experiments;
using Rowles.Morphogenesis.Experiments.Configuration;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Model;
using Rowles.Morphogenesis.Random;

namespace Rowles.Morphogenesis.Initialisation;

/// <summary>Builds the starting tissue that a manifest describes.</summary>
public static class TissueInitialiser
{
    /// <summary>Builds the starting tissue.</summary>
    /// <param name="manifest">The experiment.</param>
    /// <param name="seed">The seed for random choices.</param>
    public static MorphogenesisState Create(ExperimentManifest manifest, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        return manifest.Initialiser.Kind switch
        {
            InitialiserKind.PackedAggregate => PackedAggregateInitialiser.Create(manifest, seed).State,
            InitialiserKind.RoundAggregate => RoundAggregateInitialiser.Create(manifest, seed),
            InitialiserKind.Lattice => CreateFromLattice(manifest, seed),
            _ => throw new ArgumentException("The initialiser kind is unsupported.", nameof(manifest))
        };
    }

    /// <summary>Assigns the configured number of type A cells and shuffles the order.</summary>
    internal static int[] AssignTypes(ExperimentManifest manifest, Xoshiro256StarStar random, out int typeACount)
    {
        InitialiserConfiguration initialiser = manifest.Initialiser;
        typeACount = (int)Math.Floor((initialiser.CellCount * initialiser.TypeAProportion) + 0.5);
        int[] cellTypes = new int[initialiser.CellCount];
        Array.Fill(cellTypes, initialiser.TypeAId);
        if (initialiser.TypeBId is int typeBId)
        {
            cellTypes.AsSpan(typeACount).Fill(typeBId);
        }

        for (int index = cellTypes.Length - 1; index > 0; index--)
        {
            int other = random.NextInt(index + 1);
            (cellTypes[index], cellTypes[other]) = (cellTypes[other], cellTypes[index]);
        }

        return cellTypes;
    }

    internal static MorphogenesisState CreateState(ExperimentManifest manifest, int[] lattice, int[] cellTypes)
    {
        CellDefinition[] cells = new CellDefinition[cellTypes.Length];
        for (int index = 0; index < cells.Length; index++)
        {
            CellMechanicsConfiguration mechanics = manifest.GetMechanics(cellTypes[index]);
            cells[index] = new CellDefinition(
                index + 1,
                cellTypes[index],
                mechanics.TargetArea,
                mechanics.AreaStiffness,
                mechanics.TargetPerimeter,
                mechanics.PerimeterStiffness);
        }

        MorphogenesisState state = new(
            manifest.GridWidth,
            manifest.GridHeight,
            lattice,
            cells,
            ContactEnergyMatrix.FromRows(manifest.ContactEnergies),
            new SimulationConfiguration(
                manifest.BoundaryMode,
                new LatticeConventions(
                    manifest.CopyNeighbourhood,
                    manifest.ContactCouplingNeighbourhood,
                    manifest.PerimeterNeighbourhood,
                    manifest.ConnectivityAdjacency)));
        state.ValidateInvariants();
        return state;
    }

    private static MorphogenesisState CreateFromLattice(ExperimentManifest manifest, ulong seed)
    {
        manifest.Validate();
        LatticeConfiguration lattice = manifest.Initialiser.Lattice!;
        int[] cellTypes = lattice.CellTypeIds ?? AssignTypes(manifest, new Xoshiro256StarStar(seed), out _);
        return CreateState(
            manifest, LatticeRows.Decode(lattice.Rows, manifest.GridWidth, manifest.GridHeight), cellTypes);
    }
}
