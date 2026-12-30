namespace Rowles.Morphogenesis.Experiments.Tests;

internal static class TestManifests
{
    public static ExperimentManifest Read(string name) =>
        ExperimentManifest.ReadJson(Path.Combine(AppContext.BaseDirectory, "Canonical", $"{name}.json"));
}
