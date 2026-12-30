using Rowles.Morphogenesis.Dynamics;
using Rowles.Morphogenesis.Experiments;
using Rowles.Morphogenesis.Initialisation;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Model;
using Rowles.Morphogenesis.Random;

namespace Rowles.Morphogenesis.Tests.Golden;

/// <summary>
/// Pins complete canonical trajectories, including wall boundaries and large grids that the reference model does not cover.
/// Each hash covers every random draw, attempt result, energy bit pattern and final cell state for three seeds.
/// </summary>
public sealed class TrajectoryHashTests
{
    [Theory]
    [InlineData("E00-single-cell-relaxation.json", false, 0, 0, "6372AAFC45E542D7")]
    [InlineData("E02-control.json", false, 0, 0, "CA27EB010956F3BF")]
    [InlineData("E02-sorting.json", false, 0, 0, "21EDFD21F776DC44")]
    [InlineData("E01-fluctuation-high.json", false, 0, 0, "5E3D9C3152BA5CE4")]
    [InlineData("E02-control.json", true, 0, 0, "265ACCFFE4904170")]
    [InlineData("E02-sorting-perturbation.json", true, 0, 0, "61A70CA44058CC0C")]
    [InlineData("E02-control.json", false, 32, 64, "BDDBC7AC210F3F32")]
    [InlineData("E02-control.json", false, 64, 64, "13E6B43B86927563")]
    [InlineData("E02-control.json", false, 128, 256, "A27AC318B7D4E7D0")]
    [InlineData("E02-control.json", false, 256, 1024, "1B45D11727EAFE35")]
    public void Canonical_trajectory_matches_the_recorded_hash(
        string manifestName, bool wall, int width, int cellCount, string expected)
    {
        ExperimentManifest manifest = ExperimentManifest.ReadJson(Path.Combine(
            AppContext.BaseDirectory, "experiments", "canonical", manifestName));
        manifest = manifest with { BoundaryMode = wall ? BoundaryMode.Wall : BoundaryMode.Periodic };
        if (width > 0)
        {
            manifest = manifest with
            {
                GridWidth = width,
                GridHeight = width,
                Initialiser = manifest.Initialiser with { CellCount = cellCount }
            };
        }

        TrajectoryHash hash = new();
        foreach (ulong seed in new ulong[] { 17, 123, 20260929 })
        {
            MorphogenesisState state = PackedAggregateInitialiser.Create(manifest, seed).State;
            SerialSimulation simulation = new(state, new HashingRandom(seed, hash), manifest.FluctuationAmplitude);
            int attempts = 1024 + 2 * state.SiteCount;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                hash.Add(simulation.Attempt());
            }

            hash.Add(simulation.ConnectivityFallbackCount);
            foreach (int cellId in state.GetCellIdsCopy())
            {
                hash.Add(cellId);
            }

            for (int cellId = 1; cellId <= manifest.Initialiser.CellCount; cellId++)
            {
                CellState cell = state.GetCellState(cellId);
                hash.Add(cell.CellTypeId);
                hash.Add(cell.Area);
                hash.Add(cell.Perimeter);
            }
        }

        Assert.Equal(expected, hash.ToString());
    }

    private sealed class TrajectoryHash
    {
        private ulong _value = 14695981039346656037UL;

        internal void Add(long value) => _value = unchecked((_value ^ (ulong)value) * 1099511628211UL);

        internal void Add(double value) => Add(BitConverter.DoubleToInt64Bits(value));

        internal void Add(AttemptResult result)
        {
            Add(result.TargetIndex);
            Add(result.SourceIndex);
            Add(result.OldCellId);
            Add(result.NewCellId);
            Add((long)result.Status);
            Add((long)result.RejectionReason);
            Add(result.DeltaH.Contact);
            Add(result.DeltaH.Area);
            Add(result.DeltaH.Perimeter);
            Add(result.AcceptanceProbability ?? -1);
            Add(result.AcceptanceRandomValue ?? -1);
        }

        public override string ToString() => _value.ToString("X16", System.Globalization.CultureInfo.InvariantCulture);
    }

    private sealed class HashingRandom(ulong seed, TrajectoryHash hash) : IRandomSource
    {
        private readonly Xoshiro256StarStar _random = new(seed);

        public int NextInt(int exclusiveUpperBound)
        {
            int value = _random.NextInt(exclusiveUpperBound);
            hash.Add(exclusiveUpperBound);
            hash.Add(value);
            return value;
        }

        public double NextDouble()
        {
            double value = _random.NextDouble();
            hash.Add(value);
            return value;
        }
    }
}
