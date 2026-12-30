using Rowles.Morphogenesis.Lattice;

namespace Rowles.Morphogenesis.Model;

/// <summary>
/// The starting point, seed and length of a serial run. It rebuilds the run from its first attempt with
/// <see cref="Dynamics.SerialSimulation.FromReplayRecord"/>.
/// </summary>
public sealed class SimulationReplayRecord
{
    private readonly CellReplayParameters[] _cells;
    private readonly double[,] _contactEnergies;
    private readonly int[] _cellIds;

    internal SimulationReplayRecord(
        int width,
        int height,
        int[] initialCellIds,
        IReadOnlyList<CellReplayParameters> cells,
        double[,] contactEnergies,
        BoundaryMode boundaryMode,
        LatticeConventions conventions,
        ulong seed,
        string randomAlgorithm,
        double fluctuationAmplitude,
        long attemptCount,
        long completedMcs)
    {
        ArgumentNullException.ThrowIfNull(initialCellIds);
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(contactEnergies);
        ArgumentException.ThrowIfNullOrWhiteSpace(randomAlgorithm);

        Width = width;
        Height = height;
        BoundaryMode = boundaryMode;
        Conventions = conventions;
        Seed = seed;
        RandomAlgorithm = randomAlgorithm;
        KernelVersion = SerialKernelVersion;
        ReplayFormatVersion = CurrentReplayFormatVersion;
        FluctuationAmplitude = fluctuationAmplitude;
        AttemptCount = attemptCount;
        CompletedMcs = completedMcs;
        _cellIds = (int[])initialCellIds.Clone();
        _cells = cells.ToArray();
        _contactEnergies = (double[,])contactEnergies.Clone();
    }

    /// <summary>The model version that this library records.</summary>
    public const string SerialKernelVersion = "serial-cpm-v1";

    /// <summary>The record format that this library reads and writes.</summary>
    public const string CurrentReplayFormatVersion = "morphogenesis-replay-v1";

    /// <summary>The lattice width in sites.</summary>
    public int Width { get; }

    /// <summary>The lattice height in sites.</summary>
    public int Height { get; }

    /// <summary>What happens at the lattice edges.</summary>
    public BoundaryMode BoundaryMode { get; }

    /// <summary>The neighbourhoods.</summary>
    public LatticeConventions Conventions { get; }

    /// <summary>The seed of the random generator.</summary>
    public ulong Seed { get; }

    /// <summary>The name of the random generator.</summary>
    public string RandomAlgorithm { get; }

    /// <summary>The model version of the recorded run.</summary>
    public string KernelVersion { get; }

    /// <summary>The format version of this record.</summary>
    public string ReplayFormatVersion { get; }

    /// <summary>The fluctuation amplitude of the recorded run.</summary>
    public double FluctuationAmplitude { get; }

    /// <summary>
    /// Number of serial <c>Attempt()</c> calls already executed by the recorded run.
    /// This is the authoritative replay length.
    /// </summary>
    public long AttemptCount { get; }

    /// <summary>
    /// Number of completed <c>RunMcs()</c> calls in the recorded run.
    /// This is progress metadata only; run replay is defined by <see cref="AttemptCount"/>.
    /// </summary>
    public long CompletedMcs { get; }

    /// <summary>A copy of the cells as they were when the run started.</summary>
    public CellReplayParameters[] Cells => (CellReplayParameters[])_cells.Clone();

    /// <summary>A copy of the contact energies between cell types.</summary>
    public double[,] ContactEnergies => (double[,])_contactEnergies.Clone();

    /// <summary>
    /// Initial lattice cell IDs for the run, not the lattice state at record creation time.
    /// </summary>
    public int[] CellIds => (int[])_cellIds.Clone();
}
