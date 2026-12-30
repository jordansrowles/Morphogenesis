using System.Text.Json.Serialization;
using Rowles.Morphogenesis.Checkpoints;
using Rowles.Morphogenesis.Snapshots;

namespace Rowles.Morphogenesis.Experiments.Results;

/// <summary>The progress of one replicate: either a running simulation or a finished result.</summary>
internal sealed record ReplicateCheckpoint
{
    internal const int CurrentSchemaVersion = 1;

    public required int SchemaVersion { get; init; }

    /// <summary>SHA-256 of the manifest (without the replicate count) and the software commit.</summary>
    public required string RunIdentity { get; init; }

    public required int ReplicateIndex { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExperimentReplicateResult? Result { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SimulationCheckpoint? Simulation { get; init; }

    public MeasurementSample[] Samples { get; init; } = [];

    public ExperimentSnapshot[] Snapshots { get; init; } = [];

    public long AcceptedAttemptCount { get; init; }

    public long RejectedAttemptCount { get; init; }

    public long NoOpAttemptCount { get; init; }

    public double ElapsedMilliseconds { get; init; }

    public double MeasurementMilliseconds { get; init; }

    public long AllocatedBytes { get; init; }
}
