using System.Text.Json;
using System.Text.Json.Serialization;
using Rowles.Morphogenesis.Dynamics;
using Rowles.Morphogenesis.Dynamics.Acceleration;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Model;
using Rowles.Morphogenesis.Random;
using Rowles.Morphogenesis.Serialisation;

namespace Rowles.Morphogenesis.Checkpoints;

/// <summary>
/// The complete state of a running simulation. A restored simulation continues with exactly the trajectory that the
/// original would have followed.
/// </summary>
public sealed record SimulationCheckpoint
{
    /// <summary>The checkpoint version that this library reads and writes.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>The version of this checkpoint.</summary>
    public required int SchemaVersion { get; init; }

    /// <summary>The kernel of the saved simulation.</summary>
    public required string KernelId { get; init; }

    /// <summary>The name of the random generator.</summary>
    public required string RandomAlgorithm { get; init; }

    /// <summary>The state of the random generator.</summary>
    public required RandomGeneratorState RandomState { get; init; }

    /// <summary>The lattice width in sites.</summary>
    public required int GridWidth { get; init; }

    /// <summary>The lattice height in sites.</summary>
    public required int GridHeight { get; init; }

    /// <summary>What happens at the lattice edges.</summary>
    public required BoundaryMode BoundaryMode { get; init; }

    /// <summary>The neighbours that a site can copy.</summary>
    public required CopyNeighbourhood CopyNeighbourhood { get; init; }

    /// <summary>The neighbours that count towards contact energy.</summary>
    public required ContactCouplingNeighbourhood ContactCouplingNeighbourhood { get; init; }

    /// <summary>The neighbours that count towards a cell perimeter.</summary>
    public required PerimeterNeighbourhood PerimeterNeighbourhood { get; init; }

    /// <summary>The neighbours that hold a cell together.</summary>
    public required ConnectivityAdjacency ConnectivityAdjacency { get; init; }

    /// <summary>The fluctuation amplitude.</summary>
    public required double FluctuationAmplitude { get; init; }

    /// <summary>The contact energies between cell types, as rows.</summary>
    public required double[][] ContactEnergies { get; init; }

    /// <summary>The cells on the lattice.</summary>
    public required CellDefinition[] Cells { get; init; }

    /// <summary>The lattice in the row format of <see cref="LatticeRows"/>.</summary>
    public required string[] Lattice { get; init; }

    /// <summary>All copy attempts so far, including skipped ones.</summary>
    public required long AttemptCount { get; init; }

    /// <summary>Completed Monte Carlo steps.</summary>
    public required long CompletedMcs { get; init; }

    /// <summary>Attempts that needed a full search to check that a cell stays in one piece.</summary>
    public required long ConnectivityFallbackCount { get; init; }

    /// <summary>Extra state of an event kernel; null for the canonical serial kernel.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public EventClockState? EventClock { get; init; }

    /// <summary>Converts the checkpoint to JSON.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, CheckpointJsonContext.Instance.SimulationCheckpoint);

    /// <summary>Reads a checkpoint from JSON. <see cref="Restore"/> checks its contents.</summary>
    /// <param name="json">JSON from <see cref="ToJson"/>.</param>
    public static SimulationCheckpoint FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        return JsonSerializer.Deserialize(json, CheckpointJsonContext.Instance.SimulationCheckpoint)
            ?? throw new JsonException("The simulation checkpoint was JSON null.");
    }

    /// <summary>Rebuilds the simulation. The restored simulation does not share state with this checkpoint.</summary>
    public ICellularPottsSimulation Restore()
    {
        if (SchemaVersion != CurrentSchemaVersion)
        {
            throw new NotSupportedException($"Checkpoint schema version {SchemaVersion} is not supported.");
        }

        if (RandomAlgorithm != Xoshiro256StarStar.AlgorithmName)
        {
            throw new NotSupportedException($"Checkpoint random algorithm '{RandomAlgorithm}' is not supported.");
        }

        if (AttemptCount < 0 || CompletedMcs < 0 || ConnectivityFallbackCount < 0 || Lattice is null || Cells is null ||
            ContactEnergies is null || ContactEnergies.Any(row => row is null || row.Length != ContactEnergies.Length))
        {
            throw new ArgumentException("The checkpoint counters or arrays are invalid.");
        }

        MorphogenesisState state = new(
            GridWidth,
            GridHeight,
            LatticeRows.Decode(Lattice, GridWidth, GridHeight),
            Cells,
            ContactEnergyMatrix.FromRows(ContactEnergies),
            new SimulationConfiguration(BoundaryMode, new LatticeConventions(
                CopyNeighbourhood, ContactCouplingNeighbourhood, PerimeterNeighbourhood, ConnectivityAdjacency)));
        Xoshiro256StarStar random = new(RandomState);
        if (KernelId == SerialSimulation.KernelId && EventClock is null)
        {
            return SerialSimulation.Restore(
                state, random, FluctuationAmplitude, AttemptCount, CompletedMcs, ConnectivityFallbackCount);
        }

        foreach (ProposalSpaceKind kind in Enum.GetValues<ProposalSpaceKind>())
        {
            if (KernelId == EventClockSimulation.GetKernelId(kind) && EventClock is not null)
            {
                return EventClockSimulation.Restore(
                    state, random, FluctuationAmplitude, kind, EventClock, AttemptCount, ConnectivityFallbackCount);
            }
        }

        throw new NotSupportedException($"Checkpoint kernel '{KernelId}' is not supported or has the wrong state.");
    }

    internal static SimulationCheckpoint Capture(
        ICellularPottsSimulation simulation,
        IRandomSource random,
        double fluctuationAmplitude,
        EventClockState? eventClock)
    {
        if (random is not Xoshiro256StarStar generator)
        {
            throw new InvalidOperationException("Checkpoints need the xoshiro256** random source.");
        }

        MorphogenesisState state = simulation.State;
        List<CellDefinition> cells = [];
        for (int cellId = 1; cellId < state.CellCapacity; cellId++)
        {
            if (state.TryGetCellState(cellId, out CellState cell))
            {
                cells.Add(new CellDefinition(
                    cellId, cell.CellTypeId, cell.TargetArea, cell.AreaStiffness, cell.TargetPerimeter, cell.PerimeterStiffness));
            }
        }

        LatticeConventions conventions = state.Configuration.Conventions;
        return new SimulationCheckpoint
        {
            SchemaVersion = CurrentSchemaVersion,
            KernelId = simulation.KernelId,
            RandomAlgorithm = Xoshiro256StarStar.AlgorithmName,
            RandomState = generator.CaptureState(),
            GridWidth = state.Width,
            GridHeight = state.Height,
            BoundaryMode = state.Configuration.BoundaryMode,
            CopyNeighbourhood = conventions.CopyNeighbourhood,
            ContactCouplingNeighbourhood = conventions.ContactCouplingNeighbourhood,
            PerimeterNeighbourhood = conventions.PerimeterNeighbourhood,
            ConnectivityAdjacency = conventions.ConnectivityAdjacency,
            FluctuationAmplitude = fluctuationAmplitude,
            ContactEnergies = state.ContactEnergies.ToRows(),
            Cells = [.. cells],
            Lattice = LatticeRows.Encode(state.Lattice, state.Width),
            AttemptCount = simulation.AttemptCount,
            CompletedMcs = simulation.CompletedMcs,
            ConnectivityFallbackCount = simulation.ConnectivityFallbackCount,
            EventClock = eventClock
        };
    }
}
