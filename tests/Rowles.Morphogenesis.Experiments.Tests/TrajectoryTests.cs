using Xunit;
using Rowles.Morphogenesis.Experiments.Execution;
using Rowles.Morphogenesis.Experiments.Results;
using Rowles.Morphogenesis.Experiments.Tool.Playback;
using Rowles.Morphogenesis.Snapshots;

namespace Rowles.Morphogenesis.Experiments.Tests;

public sealed class TrajectoryTests
{
    [Theory]
    [InlineData("E00-single-cell-relaxation", 0)]
    [InlineData("E02-control", 3)]
    [InlineData("E02-sorting", 3)]
    [InlineData("E03-engulfment", 1)]
    public void EveryFrameMatchesTheHeadlessRun(string name, int replicateIndex)
    {
        ExperimentManifest manifest = TestManifests.Read(name);
        manifest = manifest with { Measurements = manifest.Measurements with { SnapshotEveryMcs = 1, EveryMcs = 1 } };
        ExperimentReplicateResult headless = ExperimentRunner.RunReplicate(manifest, replicateIndex);

        Trajectory trajectory = new(manifest, replicateIndex, stride: 1);
        trajectory.Simulate();

        Assert.Null(trajectory.Failure);
        Assert.Equal(manifest.McsCount + 1, trajectory.ReadyCount);
        Assert.Equal(headless.Snapshots.Length, trajectory.ReadyCount);
        for (int index = 0; index < trajectory.ReadyCount; index++)
        {
            ExperimentSnapshot snapshot = headless.Snapshots[index];
            Assert.Equal(snapshot.Mcs, trajectory[index].Mcs);
            Assert.Equal(snapshot.CellIds, trajectory[index].CellIds);
        }

        Assert.Equal(
            headless.FinalMeasurements!.HeterotypicInterfaceFraction,
            trajectory[trajectory.ReadyCount - 1].Measurements.HeterotypicInterfaceFraction);
    }

    [Fact]
    public void StrideKeepsTheFirstAndFinalStates()
    {
        ExperimentManifest manifest = TestManifests.Read("E02-sorting");
        Trajectory every = new(manifest, 0, stride: 1);
        Trajectory sparse = new(manifest, 0, stride: 32);
        every.Simulate();
        sparse.Simulate();

        Assert.Equal([0L, 32L, 64L, 80L], Enumerable.Range(0, sparse.ReadyCount).Select(index => sparse[index].Mcs));
        Assert.Equal(every[every.ReadyCount - 1].CellIds, sparse[sparse.ReadyCount - 1].CellIds);
    }

    [Fact]
    public void StrideGrowsOnlyWhenTheBudgetIsTooSmall()
    {
        ExperimentManifest manifest = TestManifests.Read("E02-sorting");

        Assert.Equal(1, Trajectory.ChooseStride(manifest));
        Assert.True(Trajectory.ChooseStride(manifest, budgetBytes: 100_000) > 1);
        Assert.True(Trajectory.ChooseStride(manifest, budgetBytes: 1) >= manifest.McsCount);
    }

    [Fact]
    public void CancellationStopsWithoutReportingAFailure()
    {
        Trajectory trajectory = new(TestManifests.Read("E02-sorting"), 0, stride: 1);
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        trajectory.Simulate(cancellation.Token);

        Assert.Equal(1, trajectory.ReadyCount);
        Assert.Null(trajectory.Failure);
        Assert.Throws<ArgumentOutOfRangeException>(() => trajectory[1]);
    }
}
