using Rowles.Morphogenesis.Measurements;
using Rowles.Morphogenesis.Snapshots;

namespace Rowles.Morphogenesis.Experiments.Results;

/// <summary>The result of one replicate.</summary>
/// <param name="ExperimentId">The experiment ID from the manifest.</param>
/// <param name="ReplicateId">The experiment ID and the replicate number, which starts at 1.</param>
/// <param name="ReplicateIndex">The replicate index, from 0.</param>
/// <param name="Seed">The replicate seed.</param>
/// <param name="InitialisationSeed">The seed of the starting tissue.</param>
/// <param name="DynamicsSeed">The seed of the simulation.</param>
/// <param name="Status">Whether the replicate finished.</param>
/// <param name="Failure">The error of a failed replicate.</param>
/// <param name="Samples">The measurements in time order.</param>
/// <param name="FinalMeasurements">The measurement at the last step, or null when the replicate did not reach it.</param>
/// <param name="Snapshots">The lattice snapshots in time order.</param>
/// <param name="AttemptCount">All copy attempts, including skipped ones.</param>
/// <param name="AcceptedAttemptCount">Attempts that changed the lattice.</param>
/// <param name="RejectedAttemptCount">Attempts that were not allowed or not accepted.</param>
/// <param name="NoOpAttemptCount">Attempts that could not change anything.</param>
/// <param name="ConnectivityFallbackCount">Attempts that needed a full search to check that a cell stays in one piece.</param>
/// <param name="ElapsedMilliseconds">The running time, including measurements.</param>
/// <param name="AllocatedBytes">The managed memory allocated.</param>
/// <param name="MeasurementMilliseconds">The time spent on measurements.</param>
public sealed record ExperimentReplicateResult(
    string ExperimentId,
    string ReplicateId,
    int ReplicateIndex,
    ulong Seed,
    ulong InitialisationSeed,
    ulong DynamicsSeed,
    ReplicateRunStatus Status,
    string? Failure,
    MeasurementSample[] Samples,
    TissueMeasurements? FinalMeasurements,
    ExperimentSnapshot[] Snapshots,
    long AttemptCount,
    long AcceptedAttemptCount,
    long RejectedAttemptCount,
    long NoOpAttemptCount,
    long ConnectivityFallbackCount,
    double ElapsedMilliseconds,
    long AllocatedBytes,
    double MeasurementMilliseconds);
