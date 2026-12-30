using Rowles.Morphogenesis.Checkpoints;
using Rowles.Morphogenesis.Dynamics;
using Rowles.Morphogenesis.Dynamics.Acceleration;
using Rowles.Morphogenesis.Experiments;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Random;
using Rowles.Morphogenesis.Tests.Experiments;

namespace Rowles.Morphogenesis.Tests.Checkpoints;

public sealed class SimulationCheckpointTests
{
    [Theory]
    [InlineData(ExperimentKernel.CanonicalSerial, BoundaryMode.Periodic)]
    [InlineData(ExperimentKernel.CanonicalSerial, BoundaryMode.Wall)]
    [InlineData(ExperimentKernel.BorderSites, BoundaryMode.Periodic)]
    [InlineData(ExperimentKernel.BorderSites, BoundaryMode.Wall)]
    [InlineData(ExperimentKernel.DirectedInterface, BoundaryMode.Periodic)]
    [InlineData(ExperimentKernel.DirectedInterface, BoundaryMode.Wall)]
    public void A_simulation_restored_at_every_step_never_leaves_the_original_trajectory(
        ExperimentKernel kernel, BoundaryMode boundary)
    {
        ExperimentManifest manifest = CreateManifest(kernel, boundary);
        ICellularPottsSimulation original = ExperimentSimulationFactory.Create(manifest, 0).Simulation;
        ICellularPottsSimulation restored = ExperimentSimulationFactory.Create(manifest, 0).Simulation;
        int accepted = 0;
        for (int step = 0; step < 60; step++)
        {
            restored = SimulationCheckpoint.FromJson(restored.CreateCheckpoint().ToJson()).Restore();

            McsSummary expected = original.RunMcs();
            Assert.Equal(expected, restored.RunMcs());
            accepted += expected.Accepted;
            Assert.Equal(original.State.GetCellIdsCopy(), restored.State.GetCellIdsCopy());
        }

        restored.State.ValidateInvariants();
        Assert.True(accepted > 100);
        Assert.Equal(original.CreateCheckpoint().ToJson(), restored.CreateCheckpoint().ToJson());
    }

    [Theory]
    [InlineData(ProposalSpaceKind.BorderSites)]
    [InlineData(ProposalSpaceKind.DirectedInterface)]
    public void An_event_kernel_can_be_saved_between_waiting_attempts(ProposalSpaceKind kind)
    {
        EventClockSimulation original = Create();
        EventClockSimulation restored = Create();
        for (int step = 0; step < 400; step++)
        {
            original.Advance(7);
            restored.Advance(7);
            restored = Assert.IsType<EventClockSimulation>(restored.CreateCheckpoint().Restore());
        }

        Assert.Equal(original.CreateCheckpoint().ToJson(), restored.CreateCheckpoint().ToJson());
        Assert.Equal(original.EnergyRejections, restored.EnergyRejections);
        Assert.Equal(original.SkippedNoOpAttempts, restored.SkippedNoOpAttempts);

        EventClockSimulation Create() => new(
            ExperimentSimulationFactory.Create(CreateManifest(ExperimentKernel.CanonicalSerial, BoundaryMode.Periodic), 0).Simulation.State,
            seed: 11,
            fluctuationAmplitude: 8,
            kind);
    }

    [Fact]
    public void A_checkpoint_is_not_affected_by_later_steps()
    {
        ICellularPottsSimulation simulation = ExperimentSimulationFactory
            .Create(CreateManifest(ExperimentKernel.CanonicalSerial, BoundaryMode.Periodic), 0).Simulation;
        SimulationCheckpoint checkpoint = simulation.CreateCheckpoint();
        string before = checkpoint.ToJson();

        simulation.RunMcs();
        checkpoint.Restore().RunMcs();

        Assert.Equal(before, checkpoint.ToJson());
    }

    [Fact]
    public void Unsupported_or_damaged_checkpoints_are_rejected()
    {
        SimulationCheckpoint serial = Capture(ExperimentKernel.CanonicalSerial);
        SimulationCheckpoint border = Capture(ExperimentKernel.BorderSites);

        Assert.Throws<NotSupportedException>(() => (serial with { SchemaVersion = 2 }).Restore());
        Assert.Throws<NotSupportedException>(() => (serial with { KernelId = "other" }).Restore());
        Assert.Throws<NotSupportedException>(() => (serial with { RandomAlgorithm = "other" }).Restore());
        Assert.Throws<NotSupportedException>(() => (border with { EventClock = null }).Restore());
        Assert.Throws<ArgumentException>(() => (serial with { RandomState = default }).Restore());
        Assert.Throws<ArgumentException>(() => (serial with { AttemptCount = -1 }).Restore());
        Assert.Throws<ArgumentException>(() => (serial with { Lattice = serial.Lattice[1..] }).Restore());
        int[] sites = border.EventClock!.BorderSites;
        Assert.Throws<ArgumentException>(() =>
            (border with { EventClock = border.EventClock with { BorderSites = [.. sites[1..], sites[1]] } }).Restore());
    }

    [Fact]
    public void A_custom_random_source_cannot_be_saved()
    {
        SerialSimulation simulation = new(
            ExperimentSimulationFactory.Create(ExperimentManifestFactory.Create(), 0).Simulation.State,
            new ConstantRandom(),
            fluctuationAmplitude: 1);

        Assert.Throws<InvalidOperationException>(simulation.CreateCheckpoint);
    }

    private static SimulationCheckpoint Capture(ExperimentKernel kernel) =>
        ExperimentSimulationFactory.Create(CreateManifest(kernel, BoundaryMode.Periodic), 0).Simulation.CreateCheckpoint();

    private static ExperimentManifest CreateManifest(ExperimentKernel kernel, BoundaryMode boundary)
    {
        ExperimentManifest manifest = ExperimentManifestFactory.Create();
        return manifest with
        {
            Kernel = kernel,
            BoundaryMode = boundary,
            Initialiser = manifest.Initialiser with { CellCount = 12, ApproximateTargetCellArea = 16 },
            Mechanics = manifest.Mechanics with { TargetArea = 16, TargetPerimeter = 44 }
        };
    }

    private sealed class ConstantRandom : IRandomSource
    {
        public int NextInt(int exclusiveUpperBound) => 0;

        public double NextDouble() => 0;
    }
}
