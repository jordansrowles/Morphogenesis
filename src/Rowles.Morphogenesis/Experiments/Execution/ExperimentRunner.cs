using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Rowles.Morphogenesis.Dynamics;
using Rowles.Morphogenesis.Experiments.Configuration;
using Rowles.Morphogenesis.Experiments.Random;
using Rowles.Morphogenesis.Experiments.Results;

namespace Rowles.Morphogenesis.Experiments.Execution;

/// <summary>Runs the independent replicates of an experiment.</summary>
public static class ExperimentRunner
{
    /// <summary>
    /// Runs every replicate. A replicate that fails is recorded in the result and does not stop the others.
    /// </summary>
    /// <param name="manifest">The experiment.</param>
    /// <param name="options">How to run it, or null for the defaults.</param>
    /// <exception cref="OperationCanceledException">The run was cancelled through <see cref="ExperimentRunOptions.CancellationToken"/>.</exception>
    public static ExperimentEnsembleResult Run(ExperimentManifest manifest, ExperimentRunOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        manifest.Validate();
        options ??= new ExperimentRunOptions();
        ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxParallelism, 1);
        int[] order = options.ExecutionOrder?.ToArray() ?? [.. Enumerable.Range(0, manifest.ReplicateCount)];
        ValidateExecutionOrder(order, manifest.ReplicateCount);
        ReplicateCheckpointStore? store = CreateStore(manifest, options);

        ExperimentReplicateResult[] replicates = new ExperimentReplicateResult[manifest.ReplicateCount];
        int parallelism = Math.Min(options.MaxParallelism, order.Length);
        int completed = 0;
        Lock progressLock = new();
        long allocatedBefore = GC.GetTotalAllocatedBytes(precise: false);
        Stopwatch stopwatch = Stopwatch.StartNew();
        if (parallelism == 1)
        {
            foreach (int replicateIndex in order)
            {
                RunOne(replicateIndex);
            }
        }
        else
        {
            try
            {
                Parallel.ForEach(
                    Partitioner.Create(order, EnumerablePartitionerOptions.NoBuffering),
                    new ParallelOptions { MaxDegreeOfParallelism = parallelism },
                    RunOne);
            }
            catch (AggregateException exception)
            {
                // Replicate failures are results. What reaches here is a cancellation, an unusable checkpoint
                // or a failed callback.
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(exception.InnerExceptions[0]);
            }
        }

        stopwatch.Stop();
        return new ExperimentEnsembleResult(
            manifest,
            new ExperimentRunMetadata(
                typeof(SerialSimulation).Assembly.GetName().Version?.ToString() ?? "unknown",
                options.SoftwareCommit,
                Environment.Version.ToString(),
                options.SdkVersion,
                RuntimeInformation.OSDescription,
                RuntimeInformation.ProcessArchitecture.ToString(),
                manifest.Kernel.GetKernelId(),
                options.SourceTreeState,
                parallelism),
            ExperimentRandomMetadata.Current,
            [.. replicates.Select(replicate => replicate.Seed)],
            replicates,
            ExperimentEnsembleSummary.Create(manifest, replicates),
            stopwatch.Elapsed.TotalMilliseconds,
            Math.Max(0, GC.GetTotalAllocatedBytes(precise: false) - allocatedBefore));

        void RunOne(int replicateIndex)
        {
            replicates[replicateIndex] = new ReplicateRun(manifest, replicateIndex, store, options.CancellationToken).Execute();
            lock (progressLock)
            {
                options.Progress?.Invoke(++completed, order.Length);
            }
        }
    }

    /// <summary>Runs one replicate on the calling thread.</summary>
    /// <param name="manifest">The experiment.</param>
    /// <param name="replicateIndex">The replicate index, from 0.</param>
    public static ExperimentReplicateResult RunReplicate(ExperimentManifest manifest, int replicateIndex)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        manifest.Validate();
        if ((uint)replicateIndex >= (uint)manifest.ReplicateCount)
        {
            throw new ArgumentOutOfRangeException(nameof(replicateIndex));
        }

        return new ReplicateRun(manifest, replicateIndex, store: null, CancellationToken.None).Execute();
    }

    /// <summary>Deletes the checkpoint files of this run. Call it once the result has been saved.</summary>
    public static void DeleteCheckpoints(ExperimentManifest manifest, ExperimentRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(options);
        ReplicateCheckpointStore? store = CreateStore(manifest, options);
        for (int index = 0; store is not null && index < manifest.ReplicateCount; index++)
        {
            store.Delete(index);
        }
    }

    private static ReplicateCheckpointStore? CreateStore(ExperimentManifest manifest, ExperimentRunOptions options) =>
        options.CheckpointDirectory is null
            ? null
            : new ReplicateCheckpointStore(
                options.CheckpointDirectory, options.CheckpointEveryMcs, manifest, options.SoftwareCommit);

    private static void ValidateExecutionOrder(int[] order, int replicateCount)
    {
        if (order.Length != replicateCount)
        {
            throw new ArgumentException("Execution order must include every replicate exactly once.", nameof(order));
        }

        bool[] seen = new bool[replicateCount];
        foreach (int index in order)
        {
            if ((uint)index >= (uint)replicateCount || seen[index])
            {
                throw new ArgumentException("Execution order must be a permutation of all replicate indices.", nameof(order));
            }

            seen[index] = true;
        }
    }
}
