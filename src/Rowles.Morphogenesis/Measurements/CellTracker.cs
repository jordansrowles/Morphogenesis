using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Model;
using Rowles.StrictMaths;

namespace Rowles.Morphogenesis.Measurements;

/// <summary>
/// Measures cells repeatedly and adds their movement. On a periodic lattice, a cell must move less than half the
/// lattice between two measurements.
/// </summary>
public sealed class CellTracker
{
    private readonly Dictionary<int, CellMeasurement> _previous = [];
    private long _previousMcs = -1;

    /// <summary>Starts without earlier measurements. The first measurement has no movement.</summary>
    public CellTracker()
    {
    }

    /// <summary>Continues from an earlier measurement.</summary>
    /// <param name="mcs">The Monte Carlo step of the earlier measurement.</param>
    /// <param name="measurements">The earlier measurement of every cell.</param>
    public CellTracker(long mcs, IEnumerable<CellMeasurement> measurements)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(mcs);
        ArgumentNullException.ThrowIfNull(measurements);
        _previousMcs = mcs;
        foreach (CellMeasurement measurement in measurements)
        {
            _previous.Add(measurement.CellId, measurement);
        }
    }

    /// <summary>Measures every cell and adds its movement since the earlier measurements.</summary>
    /// <param name="state">The state to measure.</param>
    /// <param name="neighbourhood">The neighbours that count as contacts.</param>
    /// <param name="mcs">The current Monte Carlo step. It must be later than the previous one.</param>
    public CellMeasurement[] Measure(MorphogenesisState state, ContactCouplingNeighbourhood neighbourhood, long mcs)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(mcs, _previousMcs);
        CellMeasurement[] measurements = CellMeasurementCalculator.Measure(state, neighbourhood);
        bool periodic = state.Configuration.BoundaryMode == BoundaryMode.Periodic;
        for (int index = 0; index < measurements.Length; index++)
        {
            CellMeasurement current = measurements[index];
            if (_previous.TryGetValue(current.CellId, out CellMeasurement? previous))
            {
                double dx = GetStep(previous.CentroidX, current.CentroidX, state.Width, periodic);
                double dy = GetStep(previous.CentroidY, current.CentroidY, state.Height, periodic);
                double distance = StrictMath.Sqrt((dx * dx) + (dy * dy));
                measurements[index] = current with
                {
                    DisplacementX = previous.DisplacementX + dx,
                    DisplacementY = previous.DisplacementY + dy,
                    PathLength = previous.PathLength + distance,
                    Speed = distance / (mcs - _previousMcs)
                };
            }
        }

        _previous.Clear();
        foreach (CellMeasurement measurement in measurements)
        {
            _previous.Add(measurement.CellId, measurement);
        }

        _previousMcs = mcs;
        return measurements;
    }

    private static double GetStep(double from, double to, int size, bool periodic)
    {
        double step = to - from;
        if (periodic)
        {
            if (step > size / 2.0)
            {
                step -= size;
            }
            else if (step < -size / 2.0)
            {
                step += size;
            }
        }

        return step;
    }
}
