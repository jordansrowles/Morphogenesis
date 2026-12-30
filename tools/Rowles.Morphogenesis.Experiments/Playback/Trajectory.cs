using System.Runtime.CompilerServices;
using Rowles.Morphogenesis.Experiments.Execution;
using Rowles.Morphogenesis.Measurements;
using Rowles.Morphogenesis.Model;

namespace Rowles.Morphogenesis.Experiments.Tool.Playback;

/// <summary>
/// Re-runs one deterministic replicate and keeps its frames in memory. One thread simulates while another reads
/// the frames published so far.
/// </summary>
internal sealed class Trajectory
{
    public const long DefaultFrameBudgetBytes = 512L * 1024 * 1024;

    private readonly TrajectoryFrame[] _frames;
    private int _readyCount;
    private volatile string? _failure;

    public Trajectory(ExperimentManifest manifest, int replicateIndex, int stride)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentOutOfRangeException.ThrowIfNegative(replicateIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(replicateIndex, manifest.ReplicateCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, 1);
        Manifest = manifest;
        ReplicateIndex = replicateIndex;
        Stride = stride;
        _frames = new TrajectoryFrame[GetFrameCount(manifest.McsCount, stride)];
    }

    public ExperimentManifest Manifest { get; }

    public int ReplicateIndex { get; }

    /// <summary>The number of Monte Carlo steps between retained frames.</summary>
    public int Stride { get; }

    public int FrameCount => _frames.Length;

    public int ReadyCount => Volatile.Read(ref _readyCount);

    public string? Failure => _failure;

    public TrajectoryFrame this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, ReadyCount);
            return _frames[index];
        }
    }

    /// <summary>Returns the smallest stride that keeps a whole replicate within the memory budget.</summary>
    public static int ChooseStride(ExperimentManifest manifest, long budgetBytes = DefaultFrameBudgetBytes)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        long frameBytes = ((long)manifest.GridWidth * manifest.GridHeight * sizeof(int)) +
            ((manifest.Initialiser.CellCount + 1L) * Unsafe.SizeOf<CellState>());
        long affordableFrames = Math.Max(2, budgetBytes / frameBytes);
        int stride = 1;
        while (GetFrameCount(manifest.McsCount, stride) > affordableFrames)
        {
            stride = checked(stride * 2);
        }

        return stride;
    }

    public void Simulate(CancellationToken cancellationToken = default)
    {
        try
        {
            ExperimentSimulationInstance instance = ExperimentSimulationFactory.Create(Manifest, ReplicateIndex);
            MorphogenesisState state = instance.Simulation.State;
            Publish(0, state);
            for (long mcs = 1; mcs <= Manifest.McsCount; mcs++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                instance.Simulation.RunMcs();
                if (mcs == Manifest.McsCount)
                {
                    state.ValidateInvariants();
                }

                if (mcs % Stride == 0 || mcs == Manifest.McsCount)
                {
                    Publish(mcs, state);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _failure = $"{exception.GetType().Name}: {exception.Message}";
        }
    }

    private static int GetFrameCount(int mcsCount, int stride) =>
        checked(1 + (mcsCount / stride) + (mcsCount % stride == 0 ? 0 : 1));

    private void Publish(long mcs, MorphogenesisState state)
    {
        CellState[] cells = new CellState[state.CellCapacity];
        for (int cellId = 1; cellId < cells.Length; cellId++)
        {
            if (state.TryGetCellState(cellId, out CellState cell))
            {
                cells[cellId] = cell;
            }
        }

        TissueMeasurements measurements = TissueMeasurementCalculator.Measure(
            state,
            Manifest.Initialiser.TypeAId,
            Manifest.Initialiser.TypeBId,
            Manifest.Measurements.InterfaceNeighbourhood);
        int index = _readyCount;
        _frames[index] = new TrajectoryFrame(mcs, state.GetCellIdsCopy(), cells, measurements);

        // The release write makes the completed frame visible before its index becomes readable.
        Volatile.Write(ref _readyCount, index + 1);
    }
}
