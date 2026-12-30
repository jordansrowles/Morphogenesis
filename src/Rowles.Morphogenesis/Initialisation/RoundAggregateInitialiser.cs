using Rowles.Morphogenesis.Experiments;
using Rowles.Morphogenesis.Experiments.Configuration;
using Rowles.Morphogenesis.Model;
using Rowles.Morphogenesis.Random;
using Rowles.StrictMaths;

namespace Rowles.Morphogenesis.Initialisation;

/// <summary>
/// Builds a round tissue of irregular cells. Cells grow outwards from random points in a disc, and a few passes that
/// restart each cell from its own centre even out their sizes.
/// </summary>
public static class RoundAggregateInitialiser
{
    private const int EveningPasses = 6;

    /// <summary>Builds the starting tissue.</summary>
    /// <param name="manifest">The experiment.</param>
    /// <param name="seed">The seed for random choices.</param>
    public static MorphogenesisState Create(ExperimentManifest manifest, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        manifest.Validate();
        int cellCount = manifest.Initialiser.CellCount;
        int[] disc = SelectDisc(manifest);
        Xoshiro256StarStar random = new(seed);
        for (int index = 0; index < cellCount; index++)
        {
            int other = index + random.NextInt(disc.Length - index);
            (disc[index], disc[other]) = (disc[other], disc[index]);
        }

        int[] starts = disc.AsSpan(0, cellCount).ToArray();
        int[] lattice = Grow(manifest, disc, starts);
        for (int pass = 0; pass < EveningPasses && cellCount > 1; pass++)
        {
            MoveToCentres(manifest, disc, lattice, starts);
            lattice = Grow(manifest, disc, starts);
        }

        return TissueInitialiser.CreateState(manifest, lattice, TissueInitialiser.AssignTypes(manifest, random, out _));
    }

    internal static bool Fits(InitialiserConfiguration initialiser, int width, int height)
    {
        double area = (double)initialiser.CellCount * initialiser.ApproximateTargetCellArea;
        return (2 * StrictMath.Sqrt(area / Math.PI)) + 1 <= Math.Min(width, height);
    }

    private static int[] SelectDisc(ExperimentManifest manifest)
    {
        int width = manifest.GridWidth;
        int height = manifest.GridHeight;
        int[] sites = new int[width * height];
        long[] distances = new long[sites.Length];
        for (int site = 0; site < sites.Length; site++)
        {
            // Doubled coordinates keep the distance to a centre between sites in whole numbers.
            long dx = (2L * (site % width)) - (width - 1);
            long dy = (2L * (site / width)) - (height - 1);
            sites[site] = site;
            distances[site] = (((dx * dx) + (dy * dy)) * sites.Length) + site;
        }

        Array.Sort(distances, sites);
        return sites.AsSpan(0, checked(manifest.Initialiser.CellCount * manifest.Initialiser.ApproximateTargetCellArea)).ToArray();
    }

    /// <summary>Claims sites nearest to each start first. Growth from neighbours keeps every cell connected.</summary>
    private static int[] Grow(ExperimentManifest manifest, int[] disc, int[] starts)
    {
        int width = manifest.GridWidth;
        int height = manifest.GridHeight;
        const int Unclaimed = -1;
        int[] lattice = new int[width * height];
        foreach (int site in disc)
        {
            lattice[site] = Unclaimed;
        }

        PriorityQueue<(int Site, int CellId), (long Distance, int Site, int CellId)> queue = new();
        for (int index = 0; index < starts.Length; index++)
        {
            queue.Enqueue((starts[index], index + 1), (0, starts[index], index + 1));
        }

        while (queue.TryDequeue(out (int Site, int CellId) claim, out _))
        {
            if (lattice[claim.Site] != Unclaimed)
            {
                continue;
            }

            lattice[claim.Site] = claim.CellId;
            int x = claim.Site % width;
            int y = claim.Site / width;
            Offer(x - 1, y, claim.CellId);
            Offer(x + 1, y, claim.CellId);
            Offer(x, y - 1, claim.CellId);
            Offer(x, y + 1, claim.CellId);
        }

        return lattice;

        void Offer(int x, int y, int cellId)
        {
            if ((uint)x < (uint)width && (uint)y < (uint)height && lattice[(y * width) + x] == Unclaimed)
            {
                int start = starts[cellId - 1];
                long dx = x - (start % width);
                long dy = y - (start / width);
                int site = (y * width) + x;
                queue.Enqueue((site, cellId), ((dx * dx) + (dy * dy), site, cellId));
            }
        }
    }

    private static void MoveToCentres(ExperimentManifest manifest, int[] disc, int[] lattice, int[] starts)
    {
        int width = manifest.GridWidth;
        long[] count = new long[starts.Length];
        long[] sumX = new long[starts.Length];
        long[] sumY = new long[starts.Length];
        foreach (int site in disc)
        {
            int cell = lattice[site] - 1;
            count[cell]++;
            sumX[cell] += site % width;
            sumY[cell] += site / width;
        }

        long[] best = new long[starts.Length];
        Array.Fill(best, long.MaxValue);
        foreach (int site in disc)
        {
            int cell = lattice[site] - 1;
            long dx = ((site % width) * count[cell]) - sumX[cell];
            long dy = ((site / width) * count[cell]) - sumY[cell];
            long distance = checked((dx * dx) + (dy * dy));
            if (distance < best[cell] || (distance == best[cell] && site < starts[cell]))
            {
                best[cell] = distance;
                starts[cell] = site;
            }
        }
    }
}
