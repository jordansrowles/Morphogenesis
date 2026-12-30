using Xunit;
using Rowles.Morphogenesis.Experiments.Tool.Playback;

namespace Rowles.Morphogenesis.Experiments.Tests;

public sealed class LatticeViewportTests
{
    [Theory]
    [InlineData(32, 32, 32, 16)]
    [InlineData(32, 32, 100, 40)]
    [InlineData(36, 20, 50, 33)]
    public void EnlargedLatticeShowsEverySiteEqually(int width, int height, int columns, int rows)
    {
        LatticeViewport viewport = LatticeViewport.Fit(width, height, columns, rows);
        int[] counts = CountSites(viewport, columns, rows);

        Assert.Equal(1, viewport.SampleStep);
        Assert.All(counts, count => Assert.Equal(viewport.Scale * viewport.Scale, count));
    }

    [Theory]
    [InlineData(200, 200, 80, 24)]
    [InlineData(512, 512, 120, 40)]
    [InlineData(33, 10, 32, 16)]
    public void OversizedLatticeIsSampledAcrossItsWholeExtent(int width, int height, int columns, int rows)
    {
        LatticeViewport viewport = LatticeViewport.Fit(width, height, columns, rows);
        int[] counts = CountSites(viewport, columns, rows);
        int step = viewport.SampleStep;

        Assert.True(step > 1);
        for (int site = 0; site < counts.Length; site++)
        {
            bool isSampled = site % width % step == 0 && site / width % step == 0;
            Assert.Equal(isSampled ? 1 : 0, counts[site]);
        }
    }

    private static int[] CountSites(LatticeViewport viewport, int columns, int rows)
    {
        int[] counts = new int[viewport.GridWidth * viewport.GridHeight];
        for (int pixelY = 0; pixelY < rows * 2; pixelY++)
        {
            for (int pixelX = 0; pixelX < columns; pixelX++)
            {
                if (viewport.TryGetSite(pixelX, pixelY, out int x, out int y))
                {
                    counts[(y * viewport.GridWidth) + x]++;
                }
            }
        }

        return counts;
    }
}
