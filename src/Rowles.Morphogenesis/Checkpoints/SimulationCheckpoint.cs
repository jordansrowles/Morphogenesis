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
    public const int CurrentSchemaVersion = 1;

    public required int SchemaVersion { get; init; }

    public required string KernelId { get; init; }

    public required string RandomAlgorithm { get; init; }

    public required RandomGeneratorState RandomState { get; init; }

    public required int GridWidth { get; init; }

    public required int GridHeight { get; init; }

    public required BoundaryMode BoundaryMode { get; init; }

    public required CopyNeighbourhood CopyNeighbourhood { get; init; }

    public required ContactCouplingNeighbourhood ContactCouplingNeighbourhood { get; init; }

    public required PerimeterNeighbourhood PerimeterNeighbourhood { get; init; }

    public required ConnectivityAdjacency ConnectivityAdjacency { get; init; }

    public required double FluctuationAmplitude { get; init; }

    public required double[][] ContactEnergies { get; init; }

    public required CellDefinition[] Cells { get; init; }

    /// <summary>The lattice in the row format of <see cref="LatticeRows"/>.</summary>
    public required string[] Lattice { get; init; }

    public required long AttemptCount { get; init; }

    public required long CompletedMcs { get; init; }

    public required long ConnectivityFallbackCount { get; init; }

    /// <summary>Extra state of an event kernel; null for the canonical serial kernel.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public EventClockState? EventClock { get; init; }

    public string ToJson() => JsonSerializer.Serialize(this, CheckpointJsonContext.Instance.SimulationCheckpoint);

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
