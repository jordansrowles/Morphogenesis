using System.Text.Json;
using System.Text.Json.Serialization;
using Rowles.Morphogenesis.Checkpoints;
using Rowles.Morphogenesis.Experiments;
using Rowles.Morphogenesis.Experiments.Results;

namespace Rowles.Morphogenesis.Serialisation;

/// <summary>Checkpoints are written often and read by programs, so they are not indented.</summary>
[JsonSerializable(typeof(SimulationCheckpoint))]
[JsonSerializable(typeof(ReplicateCheckpoint))]
internal partial class CheckpointJsonContext : JsonSerializerContext
{
    internal static CheckpointJsonContext Instance { get; } =
        new(new JsonSerializerOptions(ExperimentManifest.CreateSerialiserOptions()) { WriteIndented = false });
}
