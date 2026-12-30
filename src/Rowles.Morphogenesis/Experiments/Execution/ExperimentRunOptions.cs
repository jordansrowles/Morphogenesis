namespace Rowles.Morphogenesis.Experiments.Execution;

/// <summary>How to run an experiment. No option changes the scientific result.</summary>
public sealed record ExperimentRunOptions
{
    /// <summary>The order in which replicates start. Defaults to index order.</summary>
    public IReadOnlyList<int>? ExecutionOrder { get; init; }

    /// <summary>How many replicates may run at the same time.</summary>
    public int MaxParallelism { get; init; } = 1;

    /// <summary>Receives the completed and total replicate counts. Calls never overlap.</summary>
    public Action<int, int>? Progress { get; init; }

    public string? SoftwareCommit { get; init; }

    public string? SdkVersion { get; init; }

    public string SourceTreeState { get; init; } = "unknown";

    /// <summary>
    /// Saves each replicate in this directory while it runs. A later run with the same manifest, software commit and
    /// directory continues from the saved files and gives the same result as an uninterrupted run.
    /// </summary>
    public string? CheckpointDirectory { get; init; }

    /// <summary>MCS between checkpoints when <see cref="CheckpointDirectory"/> is set.</summary>
    public int CheckpointEveryMcs { get; init; } = 100;

    /// <summary>
    /// Stops the run after the current MCS with an <see cref="OperationCanceledException"/>. Progress is saved first
    /// when <see cref="CheckpointDirectory"/> is set.
    /// </summary>
    public CancellationToken CancellationToken { get; init; }
}
