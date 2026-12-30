using System.Globalization;
using Rowles.Morphogenesis.Measurements;

namespace Rowles.Morphogenesis.Experiments.Results;

/// <summary>Writes results as CSV tables with one observation per row, ready for R, pandas or a spreadsheet.</summary>
public static class ExperimentCsv
{
    /// <summary>Writes one row per replicate and measured MCS.</summary>
    public static void WriteSamples(TextWriter writer, ExperimentEnsembleResult result)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(result);
        WriteRow(writer,
        [
            "experiment_id", "replicate", "seed", "mcs", "heterotypic_interface_count",
            "total_cell_cell_interface_count", "heterotypic_interface_fraction", "type_a_cell_count",
            "type_b_cell_count", "mean_cell_area", "minimum_cell_area", "maximum_cell_area", "mean_cell_perimeter",
            "minimum_cell_perimeter", "maximum_cell_perimeter",
            .. result.Manifest.CellTypes.Skip(1).SelectMany(type => new object[]
            {
                $"type_{type.TypeId}_homotypic_interface_count",
                $"type_{type.TypeId}_domain_count",
                $"type_{type.TypeId}_largest_domain_cell_count",
                $"type_{type.TypeId}_medium_interface_count"
            })
        ]);
        foreach (ExperimentReplicateResult replicate in result.Replicates)
        {
            foreach (MeasurementSample sample in replicate.Samples)
            {
                TissueMeasurements metrics = sample.Metrics;
                WriteRow(writer,
                [
                    replicate.ExperimentId, replicate.ReplicateIndex + 1, replicate.Seed, sample.Mcs,
                    metrics.HeterotypicInterfaceCount, metrics.TotalCellCellInterfaceCount,
                    metrics.HeterotypicInterfaceFraction, metrics.TypeACellCount, metrics.TypeBCellCount,
                    metrics.MeanCellArea, metrics.MinimumCellArea, metrics.MaximumCellArea, metrics.MeanCellPerimeter,
                    metrics.MinimumCellPerimeter, metrics.MaximumCellPerimeter,
                    .. metrics.HomotypicInterfacesByType
                        .Zip(metrics.DomainsByType, metrics.MediumInterfacesByType)
                        .SelectMany(type => new object[]
                        {
                            type.First.Count, type.Second.DomainCount, type.Second.LargestDomainCellCount, type.Third.Count
                        })
                ]);
            }
        }
    }

    /// <summary>Writes one row per replicate, measured MCS and cell. Needs cell measurements in the result.</summary>
    public static void WriteCells(TextWriter writer, ExperimentEnsembleResult result)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(result);
        WriteRow(writer,
        [
            "experiment_id", "replicate", "seed", "mcs", "cell_id", "cell_type_id", "cell_type", "area", "perimeter",
            "centroid_x", "centroid_y", "major_axis_length", "minor_axis_length", "major_axis_x", "major_axis_y",
            "aspect_ratio", "shape_index", "neighbour_count", "medium_contact_count", "same_type_contact_count",
            "other_type_contact_count", "displacement_x", "displacement_y", "path_length", "speed"
        ]);
        foreach (ExperimentReplicateResult replicate in result.Replicates)
        {
            foreach (MeasurementSample sample in replicate.Samples)
            {
                foreach (CellMeasurement cell in sample.Cells ?? [])
                {
                    WriteRow(writer,
                    [
                        replicate.ExperimentId, replicate.ReplicateIndex + 1, replicate.Seed, sample.Mcs, cell.CellId,
                        cell.CellTypeId, result.Manifest.CellTypes[cell.CellTypeId].Name, cell.Area, cell.Perimeter,
                        cell.CentroidX, cell.CentroidY, cell.MajorAxisLength, cell.MinorAxisLength, cell.MajorAxisX,
                        cell.MajorAxisY, cell.AspectRatio, cell.ShapeIndex, cell.NeighbourCount,
                        cell.MediumContactCount, cell.SameTypeContactCount, cell.OtherTypeContactCount,
                        cell.DisplacementX, cell.DisplacementY, cell.PathLength, cell.Speed
                    ]);
                }
            }
        }
    }

    private static void WriteRow(TextWriter writer, ReadOnlySpan<object> values)
    {
        for (int index = 0; index < values.Length; index++)
        {
            if (index > 0)
            {
                writer.Write(',');
            }

            string text = Convert.ToString(values[index], CultureInfo.InvariantCulture) ?? string.Empty;
            writer.Write(text.AsSpan().ContainsAny(",\"\r\n") ? $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : text);
        }

        writer.Write('\n');
    }
}
