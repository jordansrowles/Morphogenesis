using Rowles.Morphogenesis.Experiments;

namespace Rowles.Morphogenesis.Tests.Scientific;

public sealed class TissuePatternScientificTests
{
    private const string OuterShareOfA = "medium-interface-fraction.type-1";
    private const string Heterotypic = "heterotypic-interface-fraction";

    [Fact]
    [Trait("Category", "Scientific")]
    public void E03_the_type_with_cheaper_medium_contact_surrounds_the_other()
    {
        ExperimentEnsembleResult control = RunReduced("E03-control.json");
        ExperimentEnsembleResult engulfment = RunReduced("E03-engulfment.json");

        AssertSameStart(control, engulfment);
        MetricStatistics controlShare = control.Summary.FinalMetricStatistics[OuterShareOfA];
        MetricStatistics engulfmentShare = engulfment.Summary.FinalMetricStatistics[OuterShareOfA];
        Assert.True(engulfmentShare.Median >= 0.85, $"Type A had {engulfmentShare.Median:F3} of the outer contacts.");
        Assert.True(engulfmentShare.Minimum > controlShare.Maximum);
        Assert.True(engulfment.Summary.FinalMetricStatistics[Heterotypic].Maximum <
            control.Summary.FinalMetricStatistics[Heterotypic].Minimum);
    }

    [Fact]
    [Trait("Category", "Scientific")]
    public void E04_cells_that_prefer_unlike_neighbours_mix()
    {
        ExperimentEnsembleResult control = RunReduced("E03-control.json");
        ExperimentEnsembleResult checkerboard = RunReduced("E04-checkerboard.json");

        AssertSameStart(control, checkerboard);
        MetricStatistics mixed = checkerboard.Summary.FinalMetricStatistics[Heterotypic];
        Assert.True(mixed.Minimum > control.Summary.FinalMetricStatistics[Heterotypic].Maximum + 0.2);
        Assert.True(mixed.Median >= 0.85, $"The heterotypic fraction was {mixed.Median:F3}.");
    }

    private static ExperimentEnsembleResult RunReduced(string name)
    {
        ExperimentManifest manifest = ExperimentManifest.ReadJson(
            Path.Combine(AppContext.BaseDirectory, "experiments", "canonical", name));
        ExperimentEnsembleResult result = ExperimentRunner.Run(
            manifest with { McsCount = 150, ReplicateCount = 8 },
            new ExperimentRunOptions { MaxParallelism = 2 });
        Assert.Equal(8, result.Summary.SuccessfulReplicates);
        return result;
    }

    private static void AssertSameStart(ExperimentEnsembleResult first, ExperimentEnsembleResult second)
    {
        Assert.Equal(first.ReplicateSeeds, second.ReplicateSeeds);
        Assert.Equal(
            first.Replicates.Select(replicate => replicate.Samples[0].Metrics.HeterotypicInterfaceCount),
            second.Replicates.Select(replicate => replicate.Samples[0].Metrics.HeterotypicInterfaceCount));
    }
}
