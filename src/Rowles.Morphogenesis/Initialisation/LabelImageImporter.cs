using Rowles.Morphogenesis.Experiments.Configuration;
using Rowles.Morphogenesis.Lattice;

namespace Rowles.Morphogenesis.Initialisation;

/// <summary>Turns a segmented image, where every cell has its own label and 0 is background, into a lattice.</summary>
public static class LabelImageImporter
{
    /// <param name="labels">One label per pixel in row order. Labels need not be contiguous.</param>
    /// <param name="width">The image width in pixels.</param>
    /// <param name="typeIds">Optional cell type per pixel. Each cell takes its most common type.</param>
    public static LabelImageImport Import(ReadOnlySpan<int> labels, int width, ReadOnlySpan<int> typeIds = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        if (labels.IsEmpty || labels.Length % width != 0)
        {
            throw new ArgumentException("The label count must be a positive multiple of the image width.", nameof(labels));
        }

        if (!typeIds.IsEmpty && typeIds.Length != labels.Length)
        {
            throw new ArgumentException("The type image must have the same size as the label image.", nameof(typeIds));
        }

        int[] fragments = new int[labels.Length];
        SortedDictionary<int, (int Fragment, int Area)> largest = [];
        HashSet<int> split = [];
        int removedSites = 0;
        int fragmentCount = 0;
        Stack<int> pending = new();
        for (int site = 0; site < labels.Length; site++)
        {
            int label = labels[site];
            if (label < 0)
            {
                throw new ArgumentException("Labels cannot be negative.", nameof(labels));
            }

            if (label == 0 || fragments[site] != 0)
            {
                continue;
            }

            int area = Fill(labels, width, site, ++fragmentCount, fragments, pending);
            if (largest.TryGetValue(label, out (int Fragment, int Area) best))
            {
                split.Add(label);
                removedSites += Math.Min(area, best.Area);
            }

            if (area > best.Area)
            {
                largest[label] = (fragmentCount, area);
            }
        }

        if (largest.Count == 0)
        {
            throw new ArgumentException("The label image contains no cells.", nameof(labels));
        }

        int[] cellByFragment = new int[fragmentCount + 1];
        int cellId = 0;
        foreach ((int fragment, _) in largest.Values)
        {
            cellByFragment[fragment] = ++cellId;
        }

        int[] lattice = new int[labels.Length];
        for (int site = 0; site < lattice.Length; site++)
        {
            lattice[site] = cellByFragment[fragments[site]];
        }

        return new LabelImageImport(
            width,
            labels.Length / width,
            new LatticeConfiguration
            {
                Rows = LatticeRows.Encode(lattice, width),
                CellTypeIds = typeIds.IsEmpty ? null : FindTypes(lattice, typeIds, cellId)
            },
            cellId,
            split.Count,
            removedSites);
    }

    private static int Fill(
        ReadOnlySpan<int> labels, int width, int start, int fragment, int[] fragments, Stack<int> pending)
    {
        int area = 0;
        fragments[start] = fragment;
        pending.Push(start);
        while (pending.TryPop(out int site))
        {
            area++;
            int x = site % width;
            if (x > 0)
            {
                Visit(labels, site - 1);
            }

            if (x < width - 1)
            {
                Visit(labels, site + 1);
            }

            if (site >= width)
            {
                Visit(labels, site - width);
            }

            if (site < labels.Length - width)
            {
                Visit(labels, site + width);
            }
        }

        return area;

        void Visit(ReadOnlySpan<int> image, int site)
        {
            if (fragments[site] == 0 && image[site] == image[start])
            {
                fragments[site] = fragment;
                pending.Push(site);
            }
        }
    }

    private static int[] FindTypes(int[] lattice, ReadOnlySpan<int> typeIds, int cellCount)
    {
        Dictionary<int, int>[] votes = new Dictionary<int, int>[cellCount];
        for (int site = 0; site < lattice.Length; site++)
        {
            if (lattice[site] > 0)
            {
                Dictionary<int, int> cell = votes[lattice[site] - 1] ??= [];
                cell[typeIds[site]] = cell.GetValueOrDefault(typeIds[site]) + 1;
            }
        }

        return [.. votes.Select(cell => cell.OrderByDescending(vote => vote.Value).ThenBy(vote => vote.Key).First().Key)];
    }
}
