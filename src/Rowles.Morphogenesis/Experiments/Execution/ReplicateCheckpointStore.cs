using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Rowles.Morphogenesis.Experiments.Results;
using Rowles.Morphogenesis.Serialisation;

namespace Rowles.Morphogenesis.Experiments.Execution;

/// <summary>Reads and writes one checkpoint file per replicate.</summary>
internal sealed class ReplicateCheckpointStore
{
    private readonly string _directory;
    private readonly string _experimentId;
    private readonly string _identity;

    internal ReplicateCheckpointStore(string directory, int everyMcs, ExperimentManifest manifest, string? softwareCommit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentOutOfRangeException.ThrowIfLessThan(everyMcs, 1);
        _directory = Path.GetFullPath(directory);
        EveryMcs = everyMcs;
        _experimentId = manifest.ExperimentId;

        // The replicate count does not affect a replicate, so more replicates can be added to an existing directory.
        string identity = $"{(manifest with { ReplicateCount = 1 }).ToJson()}\n{softwareCommit}";
        _identity = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        Directory.CreateDirectory(_directory);
    }

    internal int EveryMcs { get; }

    internal ReplicateCheckpoint? Read(int replicateIndex)
    {
        string path = GetPath(replicateIndex);
        if (!File.Exists(path))
        {
            return null;
        }

        ReplicateCheckpoint checkpoint;
        try
        {
            checkpoint = JsonSerializer.Deserialize(File.ReadAllText(path), CheckpointJsonContext.Instance.ReplicateCheckpoint)
                ?? throw new JsonException("The checkpoint was JSON null.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Checkpoint '{path}' is not readable. {exception.Message}", exception);
        }

        if (checkpoint.SchemaVersion != ReplicateCheckpoint.CurrentSchemaVersion || checkpoint.RunIdentity != _identity ||
            checkpoint.ReplicateIndex != replicateIndex || (checkpoint.Result is null) == (checkpoint.Simulation is null))
        {
            throw new InvalidDataException(
                $"Checkpoint '{path}' belongs to a different manifest or software version. Use another checkpoint directory.");
        }

        return checkpoint;
    }

    internal void Write(ReplicateCheckpoint checkpoint)
    {
        string path = GetPath(checkpoint.ReplicateIndex);
        string temporary = path + ".tmp";
        string json = JsonSerializer.Serialize(
            checkpoint with { SchemaVersion = ReplicateCheckpoint.CurrentSchemaVersion, RunIdentity = _identity },
            CheckpointJsonContext.Instance.ReplicateCheckpoint);

        // Replacing the file in one step means an interruption leaves the previous checkpoint intact.
        File.WriteAllText(temporary, json);
        File.Move(temporary, path, overwrite: true);
    }

    internal void Delete(int replicateIndex) => File.Delete(GetPath(replicateIndex));

    private string GetPath(int replicateIndex) =>
        Path.Combine(_directory, $"{_experimentId}-r{replicateIndex + 1:D4}.checkpoint.json");
}
