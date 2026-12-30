using Rowles.Morphogenesis.Measurements;
using Rowles.Morphogenesis.Model;

namespace Rowles.Morphogenesis.Experiments.Tool.Playback;

/// <summary>One retained lattice state. <paramref name="Cells"/> is indexed by cell ID.</summary>
internal sealed record TrajectoryFrame(long Mcs, int[] CellIds, CellState[] Cells, TissueMeasurements Measurements);
