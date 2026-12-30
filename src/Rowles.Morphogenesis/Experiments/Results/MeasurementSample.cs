using System.Text.Json.Serialization;
using Rowles.Morphogenesis.Measurements;

namespace Rowles.Morphogenesis.Experiments.Results;

/// <summary>The measurements at one point in a run.</summary>
/// <param name="Mcs">The number of completed Monte Carlo steps.</param>
/// <param name="Metrics">Measurements of the whole tissue.</param>
/// <param name="Cells">One measurement per cell in ID order, when the manifest asks for them.</param>
public sealed record MeasurementSample(
    long Mcs,
    TissueMeasurements Metrics,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CellMeasurement[]? Cells = null);
