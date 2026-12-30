using Rowles.StrictMaths;

namespace Rowles.Morphogenesis.Experiments.Results;

/// <summary>Statistics over successful final measurements; failed replicates are counted separately.</summary>
/// <param name="Count">The number of values.</param>
/// <param name="Mean">The mean.</param>
/// <param name="Median">The median.</param>
/// <param name="SampleStandardDeviation">The sample standard deviation, or 0 for fewer than two values.</param>
/// <param name="Minimum">The lowest value.</param>
/// <param name="Maximum">The highest value.</param>
public sealed record MetricStatistics(
    int Count,
    double Mean,
    double Median,
    double SampleStandardDeviation,
    double Minimum,
    double Maximum)
{
    /// <summary>Calculates the statistics of some values. All of them are 0 when there are no values.</summary>
    /// <param name="source">Finite values in any order.</param>
    public static MetricStatistics From(IEnumerable<double> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        double[] values = source.Order().ToArray();
        if (values.Any(value => !double.IsFinite(value)))
        {
            throw new ArgumentException("Metric statistics require finite values.", nameof(source));
        }

        if (values.Length == 0)
        {
            return new MetricStatistics(0, 0, 0, 0, 0, 0);
        }

        double mean = values.Average();
        double median = values.Length % 2 == 0
            ? (values[values.Length / 2 - 1] + values[values.Length / 2]) / 2
            : values[values.Length / 2];
        double variance = values.Length < 2
            ? 0
            : values.Sum(value => (value - mean) * (value - mean)) / (values.Length - 1);
        return new MetricStatistics(values.Length, mean, median, StrictMath.Sqrt(variance), values[0], values[^1]);
    }
}
