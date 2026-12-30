using System.Runtime.InteropServices;
using Rowles.Morphogenesis.Experiments.Configuration;
using Rowles.Morphogenesis.Experiments.Execution;
using Rowles.Morphogenesis.Experiments.Random;
using Rowles.Morphogenesis.Experiments.Results;

namespace Rowles.Morphogenesis.Experiments.Tool;

/// <summary>Runs an experiment, saves its raw result and prints a summary.</summary>
internal static class RunCommand
{
    internal static async Task<int> ExecuteAsync(ReadOnlyMemory<string> args)
    {
        CommandOptions options = new(
            args.Span,
            positionalCount: 1,
            ["--output", "--replicates", "--parallel", "--checkpoint-dir", "--checkpoint-every"],
            "--csv");
        string? checkpointDirectory = options.GetPath("--checkpoint-dir");
        int? checkpointEveryMcs = options.GetCount("--checkpoint-every");
        if (checkpointEveryMcs is not null && checkpointDirectory is null)
        {
            throw new ArgumentException("--checkpoint-every needs --checkpoint-dir.");
        }

        ExperimentManifest manifest = ExperimentManifest.ReadJson(Path.GetFullPath(options.Positional[0]));
        manifest = manifest with { ReplicateCount = options.GetCount("--replicates") ?? manifest.ReplicateCount };
        string outputPath = options.GetPath("--output") ??
            Path.GetFullPath(Path.Combine("artifacts", "experiments", $"{manifest.ExperimentId}.json"));

        // Capture provenance before running so that the result describes the source it was started from.
        SourceProvenance source = await SourceProvenance.CaptureAsync().ConfigureAwait(false);
        using CancellationTokenSource cancellation = new();
        using PosixSignalRegistration interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
        using PosixSignalRegistration terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);
        int progressInterval = Math.Max(1, manifest.ReplicateCount / 10);
        ExperimentRunOptions runOptions = new()
        {
            MaxParallelism = options.GetCount("--parallel") ?? Environment.ProcessorCount,
            SoftwareCommit = source.Commit,
            SourceTreeState = source.TreeState,
            SdkVersion = source.SdkVersion,
            CheckpointDirectory = checkpointDirectory,
            CancellationToken = cancellation.Token,
            CheckpointEveryMcs = checkpointEveryMcs ?? new ExperimentRunOptions().CheckpointEveryMcs,
            Progress = (completed, total) =>
            {
                if (completed % progressInterval == 0 || completed == total)
                {
                    Console.WriteLine($"Replicates: {completed}/{total}");
                }
            }
        };

        PrintHeader(manifest, source);
        ExperimentEnsembleResult result;
        try
        {
            result = ExperimentRunner.Run(manifest, runOptions);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine(checkpointDirectory is null
                ? "Stopped. Nothing was saved."
                : "Stopped. Repeat the same command to continue.");
            return 130;
        }

        Save(result, outputPath, options.HasFlag("--csv"));
        PrintSummary(result, outputPath);
        if (result.Summary.FailedReplicates > 0)
        {
            return 2;
        }

        ExperimentRunner.DeleteCheckpoints(manifest, runOptions);
        return 0;

        // The first signal stops after the current step. A second one ends the process at once.
        void Stop(PosixSignalContext context)
        {
            context.Cancel = !cancellation.IsCancellationRequested;
            cancellation.Cancel();
        }
    }

    private static void Save(ExperimentEnsembleResult result, string outputPath, bool writeCsv)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(outputPath, result.ToJson());
        if (!writeCsv)
        {
            return;
        }

        WriteCsv(".samples.csv", ExperimentCsv.WriteSamples);
        if (result.Manifest.Measurements.IncludeCells)
        {
            WriteCsv(".cells.csv", ExperimentCsv.WriteCells);
        }

        void WriteCsv(string extension, Action<TextWriter, ExperimentEnsembleResult> write)
        {
            string path = Path.ChangeExtension(outputPath, extension);
            using StreamWriter writer = new(path);
            write(writer, result);
            Console.WriteLine($"Table: {path}");
        }
    }

    private static void PrintHeader(ExperimentManifest manifest, SourceProvenance source)
    {
        Console.WriteLine($"Experiment: {manifest.ExperimentId} - {manifest.Name}");
        Console.WriteLine($"Schema: {manifest.SchemaVersion}; kernel: {manifest.Kernel.GetKernelId()}; source commit: {source.Commit ?? "unknown"} ({source.TreeState} tree)");
        Console.WriteLine($"Runtime: {Environment.Version}; SDK: {source.SdkVersion ?? "unknown"}; OS: {Environment.OSVersion}; architecture: {RuntimeInformation.ProcessArchitecture}");
        Console.WriteLine($"Grid: {manifest.GridWidth}x{manifest.GridHeight}; boundary: {manifest.BoundaryMode}; copy: {manifest.CopyNeighbourhood}; contact: {manifest.ContactCouplingNeighbourhood}; perimeter: {manifest.PerimeterNeighbourhood}; connectivity: {manifest.ConnectivityAdjacency}");
        Console.WriteLine($"MCS: {manifest.McsCount}; layout: {manifest.Initialiser.Kind}; cells: {manifest.Initialiser.CellCount}; initial area: {manifest.Initialiser.ApproximateTargetCellArea}; fluctuation amplitude: {manifest.FluctuationAmplitude}; replicates: {manifest.ReplicateCount}");
        Console.WriteLine($"Contact matrix: {System.Text.Json.JsonSerializer.Serialize(manifest.ContactEnergies)}");
        Console.WriteLine($"Random: {ExperimentRandomMetadata.Current.Algorithm}; seed derivation: {ExperimentRandomMetadata.Current.SeedDerivationScheme}.");
    }

    private static void PrintSummary(ExperimentEnsembleResult result, string outputPath)
    {
        ExperimentEnsembleSummary summary = result.Summary;
        Console.WriteLine($"Completed: {summary.SuccessfulReplicates}/{summary.AttemptedReplicates}; failed: {summary.FailedReplicates}");
        foreach (ExperimentReplicateResult replicate in result.Replicates.Where(replicate => replicate.Failure is not null).Take(5))
        {
            Console.WriteLine($"{replicate.ReplicateId} failed: {replicate.Failure}");
        }

        PrintMetric("Final heterotypic interface fraction", summary.FinalMetricStatistics["heterotypic-interface-fraction"]);
        PrintMetric("Accepted attempt fraction", summary.FinalMetricStatistics["accepted-attempt-fraction"]);
        double seconds = result.ElapsedMilliseconds / 1000;
        long attempts = result.Replicates.Sum(replicate => replicate.AttemptCount);
        double measurementMilliseconds = result.Replicates.Sum(replicate => replicate.MeasurementMilliseconds);
        long connectivityFallbacks = result.Replicates.Sum(replicate => replicate.ConnectivityFallbackCount);
        Console.WriteLine($"Performance: {(seconds <= 0 ? 0 : attempts / seconds):F0} attempts/s with {result.Metadata.Parallelism} at a time; {result.AllocatedBytes} allocated bytes; {measurementMilliseconds:F2} ms measured; {connectivityFallbacks} connectivity fallbacks.");
        Console.WriteLine($"Wall time: {result.ElapsedMilliseconds:F2} ms. Result file: {outputPath}");
    }

    private static void PrintMetric(string name, MetricStatistics metric) =>
        Console.WriteLine($"{name} (n={metric.Count}): mean={metric.Mean:F4}, median={metric.Median:F4}, sample SD={metric.SampleStandardDeviation:F4}, min={metric.Minimum:F4}, max={metric.Maximum:F4}");
}
