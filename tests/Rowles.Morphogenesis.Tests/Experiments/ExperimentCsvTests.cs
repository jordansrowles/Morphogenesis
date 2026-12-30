using System.Globalization;
using Rowles.Morphogenesis.Experiments;
using Rowles.Morphogenesis.Measurements;

namespace Rowles.Morphogenesis.Tests.Experiments;

public sealed class ExperimentCsvTests
{
    [Fact]
    public void Tables_have_one_row_per_observation_and_keep_exact_values()
    {
        ExperimentManifest manifest = ExperimentManifestFactory.Create();
        manifest = manifest with
        {
            CellTypes = [manifest.CellTypes[0], manifest.CellTypes[1] with { Name = "Root, \"outer\"" }, manifest.CellTypes[2]],
            Measurements = manifest.Measurements with { IncludeCells = true }
        };
        ExperimentEnsembleResult result = ExperimentRunner.Run(manifest);
        CultureInfo culture = CultureInfo.CurrentCulture;
        string samples, cells;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            samples = Write(ExperimentCsv.WriteSamples, result);
            cells = Write(ExperimentCsv.WriteCells, result);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        string[] sampleRows = samples.TrimEnd('\n').Split('\n');
        string[] cellRows = cells.TrimEnd('\n').Split('\n');
        Assert.Equal(1 + (3 * 3), sampleRows.Length);
        Assert.Equal(1 + (3 * 3 * 4), cellRows.Length);
        Assert.All(sampleRows, row => Assert.Equal(21, row.Split(',').Length));
        string[] header = sampleRows[0].Split(',');
        string[] last = sampleRows[^1].Split(',');
        TissueMeasurements final = result.Replicates[2].FinalMeasurements!;
        Assert.Equal("3", last[Array.IndexOf(header, "replicate")]);
        Assert.Equal("4", last[Array.IndexOf(header, "mcs")]);
        Assert.Equal(
            final.MeanCellPerimeter,
            double.Parse(last[Array.IndexOf(header, "mean_cell_perimeter")], CultureInfo.InvariantCulture));
        Assert.Contains(cellRows, row => row.Contains(",\"Root, \"\"outer\"\"\",", StringComparison.Ordinal));
        Assert.All(cellRows, row => Assert.Equal(25, row.Replace("Root, ", "Root ", StringComparison.Ordinal).Split(',').Length));
    }

    private static string Write(Action<TextWriter, ExperimentEnsembleResult> write, ExperimentEnsembleResult result)
    {
        using StringWriter writer = new();
        write(writer, result);
        return writer.ToString();
    }
}
