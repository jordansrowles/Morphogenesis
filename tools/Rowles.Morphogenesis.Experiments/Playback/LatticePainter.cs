using Rowles.Morphogenesis.Lattice;
using SharpConsoleUI;
using SharpConsoleUI.Drawing;

namespace Rowles.Morphogenesis.Experiments.Tool.Playback;

/// <summary>Draws one lattice frame with half-block characters.</summary>
internal static class LatticePainter
{
    public static readonly Color Background = new(13, 17, 23);

    private static readonly Color _medium = new(27, 33, 42);
    private static readonly Color _selected = new(255, 255, 255);
    private static readonly Color _heterotypicInterface = new(255, 209, 102);
    private static readonly Color _otherInterface = new(76, 88, 104);
    private static readonly Color _typeA = new(239, 108, 74);
    private static readonly Color _typeB = new(64, 156, 255);

    public static void Paint(
        CanvasGraphics graphics,
        ExperimentManifest manifest,
        TrajectoryFrame frame,
        LatticeView view,
        int selectedCellId)
    {
        LatticeViewport viewport = LatticeViewport.Fit(
            manifest.GridWidth, manifest.GridHeight, graphics.Width, graphics.Height);
        for (int row = 0; row < graphics.Height; row++)
        {
            for (int column = 0; column < graphics.Width; column++)
            {
                Color upper = GetPixel(viewport, manifest, frame, view, selectedCellId, column, row * 2);
                Color lower = GetPixel(viewport, manifest, frame, view, selectedCellId, column, (row * 2) + 1);
                graphics.SetNarrowCell(column, row, '▀', upper, lower);
            }
        }
    }

    public static Color GetPixel(
        LatticeViewport viewport,
        ExperimentManifest manifest,
        TrajectoryFrame frame,
        LatticeView view,
        int selectedCellId,
        int pixelX,
        int pixelY)
    {
        if (!viewport.TryGetSite(pixelX, pixelY, out int x, out int y))
        {
            return Background;
        }

        int cellId = frame.CellIds[(y * manifest.GridWidth) + x];
        int right = viewport.IsLastColumn(pixelX) ? GetNeighbour(manifest, frame, x + 1, y, cellId) : cellId;
        int below = viewport.IsLastRow(pixelY) ? GetNeighbour(manifest, frame, x, y + 1, cellId) : cellId;
        bool isEdge = viewport.SampleStep == 1 && (right != cellId || below != cellId);

        if (view == LatticeView.Interface && isEdge)
        {
            return IsHeterotypic(frame, cellId, right) || IsHeterotypic(frame, cellId, below)
                ? _heterotypicInterface
                : _otherInterface;
        }

        if (cellId == 0)
        {
            return _medium;
        }

        if (cellId == selectedCellId)
        {
            return isEdge ? Shade(_selected, 0.6) : _selected;
        }

        Color colour = view == LatticeView.Cell ? GetCellColour(cellId) : GetTypeColour(manifest, frame, cellId);
        return view == LatticeView.Interface ? Shade(colour, 0.35) : isEdge ? Shade(colour, 0.55) : colour;
    }

    private static int GetNeighbour(ExperimentManifest manifest, TrajectoryFrame frame, int x, int y, int cellId)
    {
        if (x >= manifest.GridWidth || y >= manifest.GridHeight)
        {
            if (manifest.BoundaryMode != BoundaryMode.Periodic)
            {
                return cellId;
            }

            x %= manifest.GridWidth;
            y %= manifest.GridHeight;
        }

        return frame.CellIds[(y * manifest.GridWidth) + x];
    }

    private static bool IsHeterotypic(TrajectoryFrame frame, int first, int second) =>
        first != 0 && second != 0 && frame.Cells[first].CellTypeId != frame.Cells[second].CellTypeId;

    private static Color GetTypeColour(ExperimentManifest manifest, TrajectoryFrame frame, int cellId)
    {
        int typeId = frame.Cells[cellId].CellTypeId;
        return typeId == manifest.Initialiser.TypeAId ? _typeA
            : typeId == manifest.Initialiser.TypeBId ? _typeB
            : GetCellColour(typeId);
    }

    private static Color GetCellColour(int cellId)
    {
        // Golden-angle hues keep neighbouring cell IDs apart.
        double hue = cellId * 137.508 % 360 / 60;
        double secondary = 1 - Math.Abs((hue % 2) - 1);
        (double red, double green, double blue) = (int)hue switch
        {
            0 => (1.0, secondary, 0.0),
            1 => (secondary, 1.0, 0.0),
            2 => (0.0, 1.0, secondary),
            3 => (0.0, secondary, 1.0),
            4 => (secondary, 0.0, 1.0),
            _ => (1.0, 0.0, secondary)
        };
        return new Color(ToChannel(red), ToChannel(green), ToChannel(blue));

        static byte ToChannel(double value) => (byte)(70 + (value * 160));
    }

    private static Color Shade(Color colour, double factor) =>
        new((byte)(colour.R * factor), (byte)(colour.G * factor), (byte)(colour.B * factor));
}
