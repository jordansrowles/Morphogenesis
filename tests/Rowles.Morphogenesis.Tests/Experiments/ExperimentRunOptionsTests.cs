using System.Text.Json;
using Rowles.Morphogenesis.Dynamics.Acceleration;
using Rowles.Morphogenesis.Experiments;

namespace Rowles.Morphogenesis.Tests.Experiments;

public sealed class ExperimentRunOptionsTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("morphogenesis-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void Parallel_replicates_give_the_sequential_result()
    {
        ExperimentManifest manifest = CreateManifest(ExperimentKernel.CanonicalSerial) with { ReplicateCount = 12 };
        List<int> progress = [];

        ExperimentEnsembleResult sequential = ExperimentRunner.Run(manifest);
        ExperimentEnsembleResult parallel = ExperimentRunner.Run(manifest, new ExperimentRunOptions
        {
            MaxParallelism = 4,
            Progress = (completed, _) => progress.Add(completed)
        });

        AssertSameScience(sequential, parallel);
        Assert.Equal(Enumerable.Range(1, 12), progress);
        Assert.Equal(1, sequential.Metadata.Parallelism);
        Assert.Equal(4, parallel.Metadata.Parallelism);
        ExperimentEnsembleResult.FromJson(parallel.ToJson());
    }

    [Theory]
    [InlineData(ExperimentKernel.CanonicalSerial, "canonical-serial-v1")]
    [InlineData(ExperimentKernel.BorderSites, "border-geometric-v1")]
    [InlineData(ExperimentKernel.DirectedInterface, "directed-interface-geometric-v1")]
    public void The_manifest_selects_the_kernel(ExperimentKernel kernel, string kernelId)
    {
        ExperimentEnsembleResult result = ExperimentRunner.Run(CreateManifest(kernel));

        Assert.Equal(kernelId, result.Metadata.KernelId);
        Assert.Equal(3, result.Summary.SuccessfulReplicates);
        Assert.All(result.Replicates, replicate => Assert.Equal(16 * 16 * 6, replicate.AttemptCount));
        ExperimentEnsembleResult.FromJson(result.ToJson());
        ExperimentEnsembleResult mislabelled = result with { Metadata = result.Metadata with { KernelId = "other" } };
        Assert.Throws<JsonException>(() => ExperimentEnsembleResult.FromJson(mislabelled.ToJson()));
    }

    [Fact]
    public void An_event_kernel_from_a_manifest_matches_direct_use()
    {
        ExperimentManifest manifest = CreateManifest(ExperimentKernel.BorderSites);
        ExperimentSimulationInstance instance = ExperimentSimulationFactory.Create(manifest, 0);
        EventClockSimulation direct = new(
            ExperimentSimulationFactory.Create(manifest with { Kernel = ExperimentKernel.CanonicalSerial }, 0).Simulation.State,
            instance.DynamicsSeed,
            manifest.FluctuationAmplitude,
            ProposalSpaceKind.BorderSites);

        for (int step = 0; step < 10; step++)
        {
            Assert.Equal(direct.RunMcs(), instance.Simulation.RunMcs());
        }

        Assert.Equal(direct.State.GetCellIdsCopy(), instance.Simulation.State.GetCellIdsCopy());
    }

    [Theory]
    [InlineData(ExperimentKernel.CanonicalSerial, 1)]
    [InlineData(ExperimentKernel.BorderSites, 1)]
    [InlineData(ExperimentKernel.DirectedInterface, 3)]
    public void A_run_stopped_after_every_step_gives_the_uninterrupted_result(ExperimentKernel kernel, int parallelism)
    {
        ExperimentManifest manifest = CreateManifest(kernel);

        // A cancelled token stops each attempt after one step, so this resumes at every step of every replicate.
        ExperimentRunOptions options = new()
        {
            CheckpointDirectory = _directory,
            MaxParallelism = parallelism,
            CancellationToken = new CancellationToken(canceled: true)
        };
        int stops = 0;
        ExperimentEnsembleResult? resumed = null;
        while (resumed is null)
        {
            try
            {
                resumed = ExperimentRunner.Run(manifest, options);
            }
            catch (OperationCanceledException)
            {
                Assert.InRange(++stops, 1, 100);
            }
        }

        Assert.True(stops >= manifest.McsCount - 1);
        AssertSameScience(ExperimentRunner.Run(manifest), resumed);
        ExperimentRunner.DeleteCheckpoints(manifest, options);
        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Fact]
    public void Finished_replicates_are_reused_when_more_are_requested()
    {
        ExperimentManifest manifest = CreateManifest(ExperimentKernel.CanonicalSerial);
        ExperimentRunOptions options = new() { CheckpointDirectory = _directory, CheckpointEveryMcs = 2 };

        ExperimentEnsembleResult first = ExperimentRunner.Run(manifest, options);
        ExperimentEnsembleResult extended = ExperimentRunner.Run(manifest with { ReplicateCount = 5 }, options);

        AssertSameScience(ExperimentRunner.Run(manifest with { ReplicateCount = 5 }), extended);
        Assert.Equal(
            first.Replicates.Select(replicate => replicate.ElapsedMilliseconds),
            extended.Replicates.Take(3).Select(replicate => replicate.ElapsedMilliseconds));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Checkpoints_from_another_experiment_or_version_are_refused(int parallelism)
    {
        ExperimentManifest manifest = CreateManifest(ExperimentKernel.CanonicalSerial);
        ExperimentRunOptions options = new()
        {
            CheckpointDirectory = _directory,
            SoftwareCommit = "first",
            MaxParallelism = parallelism
        };
        ExperimentRunner.Run(manifest, options);

        Assert.Throws<InvalidDataException>(() => ExperimentRunner.Run(manifest with { FluctuationAmplitude = 9 }, options));
        Assert.Throws<InvalidDataException>(() => ExperimentRunner.Run(manifest, options with { SoftwareCommit = "second" }));
        File.WriteAllText(Directory.GetFiles(_directory).Order().First(), "{");
        Assert.Throws<InvalidDataException>(() => ExperimentRunner.Run(manifest, options));
    }

    [Fact]
    public void Invalid_options_are_rejected()
    {
        ExperimentManifest manifest = CreateManifest(ExperimentKernel.CanonicalSerial);

        Assert.Throws<ArgumentOutOfRangeException>(() => ExperimentRunner.Run(manifest, new ExperimentRunOptions { MaxParallelism = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExperimentRunner.Run(
            manifest, new ExperimentRunOptions { CheckpointDirectory = _directory, CheckpointEveryMcs = 0 }));
    }

    private static ExperimentManifest CreateManifest(ExperimentKernel kernel)
    {
        ExperimentManifest manifest = ExperimentManifestFactory.Create();
        return manifest with
        {
            Kernel = kernel,
            McsCount = 6,
            Initialiser = manifest.Initialiser with { CellCount = 9 },
            Measurements = manifest.Measurements with { IncludeCells = true, SnapshotEveryMcs = 3 }
        };
    }

    private static void AssertSameScience(ExperimentEnsembleResult expected, ExperimentEnsembleResult actual)
    {
        Assert.Equal(expected.Summary.FinalMetricStatistics, actual.Summary.FinalMetricStatistics);
        Assert.Equal(expected.Replicates.Length, actual.Replicates.Length);
        for (int index = 0; index < expected.Replicates.Length; index++)
        {
            Assert.Equal(Normalise(expected.Replicates[index]), Normalise(actual.Replicates[index]));
        }

        static string Normalise(ExperimentReplicateResult replicate) => JsonSerializer.Serialize(
            replicate with { ElapsedMilliseconds = 0, MeasurementMilliseconds = 0, AllocatedBytes = 0 },
            ExperimentManifest.CreateSerialiserOptions());
    }
}
