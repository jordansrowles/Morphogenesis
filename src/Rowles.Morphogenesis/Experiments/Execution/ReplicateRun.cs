using System.Diagnostics;
using Rowles.Morphogenesis.Dynamics;
using Rowles.Morphogenesis.Experiments.Configuration;
using Rowles.Morphogenesis.Experiments.Random;
using Rowles.Morphogenesis.Experiments.Results;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Measurements;
using Rowles.Morphogenesis.Snapshots;

namespace Rowles.Morphogenesis.Experiments.Execution;

/// <summary>Runs one replicate on the calling thread.</summary>
internal sealed class ReplicateRun(
    ExperimentManifest manifest,
    int replicateIndex,
    ReplicateCheckpointStore? store,
    CancellationToken cancellationToken)
{
    private readonly List<MeasurementSample> _samples = [];
    private readonly List<ExperimentSnapshot> _snapshots = [];
    private readonly Stopwatch _stopwatch = new();
    private readonly ulong _seed = ReplicateSeedDerivation.Derive(manifest.BaseSeed, replicateIndex);
    private readonly string _replicateId = $"{manifest.ExperimentId}-r{replicateIndex + 1:D4}";
    private ICellularPottsSimulation? _simulation;
    private CellTracker _tracker = new();
    private long _allocatedBefore;
    private long _earlierAllocatedBytes;
    private double _earlierMilliseconds;
    private double _earlierMeasurementMilliseconds;
    private long _measurementTicks;
    private long _accepted;
    private long _rejected;
    private long _noOps;

    internal ExperimentReplicateResult Execute()
    {
        // An unusable checkpoint is a mistake in the request, not a failed replicate, so it is not caught below.
        ReplicateCheckpoint? checkpoint = store?.Read(replicateIndex);
        if (checkpoint?.Result is not null)
        {
            return checkpoint.Result;
        }

        _allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        _stopwatch.Start();
        try
        {
            if (checkpoint is null)
            {
                Start();
            }
            else
            {
                Resume(checkpoint);
            }

            Simulate();
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested || exception is not OperationCanceledException)
        {
            return CreateResult(ReplicateRunStatus.Failed, $"{exception.GetType().Name}: {exception.Message}");
        }

        ExperimentReplicateResult result = CreateResult(ReplicateRunStatus.Succeeded, failure: null);
        store?.Write(new ReplicateCheckpoint
        {
            SchemaVersion = ReplicateCheckpoint.CurrentSchemaVersion,
            RunIdentity = string.Empty,
            ReplicateIndex = replicateIndex,
            Result = result
        });
        return result;
    }

    private void Start()
    {
        _simulation = ExperimentSimulationFactory.Create(manifest, replicateIndex).Simulation;
        if (manifest.Measurements.IncludeMcsZero || manifest.McsCount == 0)
        {
            Measure(0);
        }

        if (manifest.Measurements.SnapshotEveryMcs > 0)
        {
            CaptureSnapshot(0);
        }
    }

    private void Resume(ReplicateCheckpoint checkpoint)
    {
        _simulation = checkpoint.Simulation!.Restore();
        if (_simulation.KernelId != manifest.Kernel.GetKernelId() || _simulation.CompletedMcs > manifest.McsCount)
        {
            throw new InvalidDataException("The saved simulation does not belong to this manifest.");
        }

        _samples.AddRange(checkpoint.Samples);
        _snapshots.AddRange(checkpoint.Snapshots);
        _accepted = checkpoint.AcceptedAttemptCount;
        _rejected = checkpoint.RejectedAttemptCount;
        _noOps = checkpoint.NoOpAttemptCount;
        _earlierMilliseconds = checkpoint.ElapsedMilliseconds;
        _earlierMeasurementMilliseconds = checkpoint.MeasurementMilliseconds;
        _earlierAllocatedBytes = checkpoint.AllocatedBytes;
        if (_samples.LastOrDefault() is { Cells: { } cells } last)
        {
            _tracker = new CellTracker(last.Mcs, cells);
        }
    }

    private void Simulate()
    {
        MeasurementConfiguration measurements = manifest.Measurements;
        for (long mcs = _simulation!.CompletedMcs + 1; mcs <= manifest.McsCount; mcs++)
        {
            McsSummary summary = _simulation.RunMcs();
            _accepted += summary.Accepted;
            _rejected += summary.Rejected;
            _noOps += summary.NoOps;
            if (IsDue(mcs, measurements.ValidateInvariantsEveryMcs))
            {
                _simulation.State.ValidateInvariants();
            }

            if (IsDue(mcs, measurements.EveryMcs))
            {
                Measure(mcs);
            }

            if (IsDue(mcs, measurements.SnapshotEveryMcs))
            {
                CaptureSnapshot(mcs);
            }

            if (mcs == manifest.McsCount)
            {
                break;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                SaveProgress();
                throw new OperationCanceledException(cancellationToken);
            }

            if (mcs % store?.EveryMcs == 0)
            {
                SaveProgress();
            }
        }

        _simulation.State.ValidateInvariants();
    }

    private bool IsDue(long mcs, int cadence) => cadence > 0 && (mcs % cadence == 0 || mcs == manifest.McsCount);

    private void Measure(long mcs)
    {
        long started = Stopwatch.GetTimestamp();
        ContactCouplingNeighbourhood neighbourhood = manifest.Measurements.InterfaceNeighbourhood;
        TissueMeasurements metrics = TissueMeasurementCalculator.Measure(
            _simulation!.State, manifest.Initialiser.TypeAId, manifest.Initialiser.TypeBId, neighbourhood);
        CellMeasurement[]? cells = manifest.Measurements.IncludeCells
            ? _tracker.Measure(_simulation.State, neighbourhood, mcs)
            : null;
        _measurementTicks += Stopwatch.GetTimestamp() - started;
        _samples.Add(new MeasurementSample(mcs, metrics, cells));
    }

    private void CaptureSnapshot(long mcs) => _snapshots.Add(
        ExperimentSnapshot.Capture(manifest, _replicateId, replicateIndex, _seed, mcs, _simulation!.State));

    private void SaveProgress() => store?.Write(new ReplicateCheckpoint
    {
        SchemaVersion = ReplicateCheckpoint.CurrentSchemaVersion,
        RunIdentity = string.Empty,
        ReplicateIndex = replicateIndex,
        Simulation = _simulation!.CreateCheckpoint(),
        Samples = [.. _samples],
        Snapshots = [.. _snapshots],
        AcceptedAttemptCount = _accepted,
        RejectedAttemptCount = _rejected,
        NoOpAttemptCount = _noOps,
        ElapsedMilliseconds = ElapsedMilliseconds,
        MeasurementMilliseconds = MeasurementMilliseconds,
        AllocatedBytes = AllocatedBytes
    });

    private double ElapsedMilliseconds => _earlierMilliseconds + _stopwatch.Elapsed.TotalMilliseconds;

    private double MeasurementMilliseconds =>
        _earlierMeasurementMilliseconds + (_measurementTicks * 1000.0 / Stopwatch.Frequency);

    private long AllocatedBytes => _earlierAllocatedBytes + GC.GetAllocatedBytesForCurrentThread() - _allocatedBefore;

    private ExperimentReplicateResult CreateResult(ReplicateRunStatus status, string? failure) => new(
        manifest.ExperimentId,
        _replicateId,
        replicateIndex,
        _seed,
        ExperimentSeedDerivation.DeriveInitialisation(_seed),
        ExperimentSeedDerivation.DeriveDynamics(_seed),
        status,
        failure,
        [.. _samples],
        _samples.LastOrDefault() is { } last && last.Mcs == manifest.McsCount ? last.Metrics : null,
        [.. _snapshots],
        _simulation?.AttemptCount ?? 0,
        _accepted,
        _rejected,
        _noOps,
        _simulation?.ConnectivityFallbackCount ?? 0,
        ElapsedMilliseconds,
        AllocatedBytes,
        MeasurementMilliseconds);
}
