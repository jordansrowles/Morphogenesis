namespace Rowles.Morphogenesis.Experiments.Tool.Playback;

/// <summary>
/// Maps a terminal area to lattice sites. A character holds two square pixels, one above the other. Small lattices
/// are enlarged by a whole number and large lattices are sampled so that they fit.
/// </summary>
internal readonly record struct LatticeViewport(
    int GridWidth,
    int GridHeight,
    int Scale,
    int SampleStep,
    int OffsetX,
    int OffsetY)
{
    public static LatticeViewport Fit(int gridWidth, int gridHeight, int columns, int rows)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(gridWidth, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(gridHeight, 1);
        int pixelWidth = Math.Max(1, columns);
        int pixelHeight = Math.Max(1, rows) * 2;
        int scale = Math.Max(1, Math.Min(pixelWidth / gridWidth, pixelHeight / gridHeight));
        int sampleStep = Math.Max(1, Math.Max(
            (gridWidth + pixelWidth - 1) / pixelWidth,
            (gridHeight + pixelHeight - 1) / pixelHeight));
        int drawnWidth = (gridWidth + sampleStep - 1) / sampleStep * scale;
        int drawnHeight = (gridHeight + sampleStep - 1) / sampleStep * scale;

        // An even vertical offset keeps lattice rows aligned with character rows.
        return new LatticeViewport(
            gridWidth,
            gridHeight,
            scale,
            sampleStep,
            Math.Max(0, (pixelWidth - drawnWidth) / 2),
            Math.Max(0, (pixelHeight - drawnHeight) / 4 * 2));
    }

    public bool TryGetSite(int pixelX, int pixelY, out int x, out int y)
    {
        int localX = pixelX - OffsetX;
        int localY = pixelY - OffsetY;
        x = localX / Scale * SampleStep;
        y = localY / Scale * SampleStep;
        return localX >= 0 && localY >= 0 && x < GridWidth && y < GridHeight;
    }

    /// <summary>Returns true for the last pixel of an enlarged site, where a cell outline is drawn.</summary>
    public bool IsLastColumn(int pixelX) => (pixelX - OffsetX) % Scale == Scale - 1;

    public bool IsLastRow(int pixelY) => (pixelY - OffsetY) % Scale == Scale - 1;
}
