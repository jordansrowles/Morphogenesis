using System.Globalization;
using Rowles.Morphogenesis.Measurements;
using Rowles.Morphogenesis.Model;
using SharpConsoleUI;
using SharpConsoleUI.Builders;
using SharpConsoleUI.Controls;
using SharpConsoleUI.Drawing;
using SharpConsoleUI.Layout;
using SharpConsoleUI.Parsing;

namespace Rowles.Morphogenesis.Experiments.Tool.Playback;

/// <summary>
/// The full-screen player. Every member runs on the UI thread; only <see cref="Trajectory.Simulate"/> runs elsewhere.
/// </summary>
internal sealed class PlayerView : IDisposable
{
    private const int MaximumGraphPoints = 200;
    private const int LargeStep = 10;
    private static readonly Color[] _seriesColours = [new(255, 209, 102), new(94, 234, 212)];

    private readonly ConsoleWindowSystem _windowSystem;
    private readonly ExperimentManifest[] _manifests;
    private readonly Trajectory[] _trajectories;
    private readonly CanvasControl[] _canvases;
    private readonly int _stride;
    private readonly int _replicateCount;
    private readonly PlaybackState _playback = new();
    private readonly MarkupControl _details = new([string.Empty]) { Wrap = true };
    private readonly MarkupControl _status = new([string.Empty]);
    private readonly LineGraphControl _graph;
    private readonly SliderControl _slider;
    private CancellationTokenSource _simulationCancellation = new();
    private LatticeView _view = LatticeView.Type;
    private int _replicateIndex;
    private int _selectedCellId;
    private int _selectedPane;
    private bool _isRefreshing;
    private int _shownReadyCount = -1;
    private int _shownPosition = -1;

    public PlayerView(ConsoleWindowSystem windowSystem, ExperimentManifest[] manifests, int replicateIndex)
    {
        ArgumentNullException.ThrowIfNull(windowSystem);
        ArgumentNullException.ThrowIfNull(manifests);
        ArgumentOutOfRangeException.ThrowIfZero(manifests.Length);
        if (manifests.Any(manifest => manifest.McsCount != manifests[0].McsCount))
        {
            throw new ArgumentException("Compared experiments must run for the same number of Monte Carlo steps.");
        }

        _windowSystem = windowSystem;
        _manifests = manifests;
        _replicateCount = manifests.Min(manifest => manifest.ReplicateCount);
        ArgumentOutOfRangeException.ThrowIfNegative(replicateIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(replicateIndex, _replicateCount);
        _replicateIndex = replicateIndex;
        _stride = manifests.Max(manifest => Trajectory.ChooseStride(
            manifest, Trajectory.DefaultFrameBudgetBytes / manifests.Length));
        _trajectories = new Trajectory[manifests.Length];
        _canvases = [.. Enumerable.Range(0, manifests.Length).Select(CreateCanvas)];
        StartSimulations();

        LineGraphBuilder graph = new LineGraphBuilder()
            .WithMode(LineGraphMode.Braille)
            .WithTitle("Heterotypic interface fraction")
            .WithHeight(8)
            .WithMinValue(0)
            .WithMaxValue(1)
            .WithYAxisLabels(true, "F1")
            .WithMaxDataPoints(MaximumGraphPoints)
            .WithAlignment(HorizontalAlignment.Stretch);
        for (int pane = 0; pane < manifests.Length; pane++)
        {
            graph.AddSeries(SeriesName(pane), _seriesColours[pane % _seriesColours.Length]);
        }

        _graph = graph.Build();
        _slider = new SliderBuilder()
            .WithRange(0, Math.Max(1, _trajectories[0].FrameCount - 1))
            .WithStep(1)
            .WithAlignment(HorizontalAlignment.Stretch)
            .OnValueChanged((_, value) =>
            {
                if (!_isRefreshing)
                {
                    SeekTo((int)Math.Round(value));
                }
            })
            .Build();
        Window = BuildWindow();
        Refresh();
    }

    public Window Window { get; }

    public PlaybackState Playback => _playback;

    public LatticeView View => _view;

    public int ReplicateIndex => _replicateIndex;

    public int SelectedCellId => _selectedCellId;

    public IReadOnlyList<Trajectory> Trajectories => _trajectories;

    /// <summary>The number of frames that every pane can show.</summary>
    public int ReadyCount => _trajectories.Min(trajectory => trajectory.ReadyCount);

    public void Tick(TimeSpan elapsed)
    {
        int ready = ReadyCount;
        _playback.Advance(elapsed, ready, _trajectories[0].FrameCount);
        if (_playback.Position != _shownPosition || ready != _shownReadyCount ||
            _trajectories.Any(trajectory => trajectory.Failure is not null))
        {
            Refresh();
        }
    }

    public bool HandleKey(ConsoleKeyInfo key)
    {
        switch (key.Key)
        {
            // The terminal is in raw mode, so Ctrl+C arrives as a key rather than a signal.
            case ConsoleKey.C when key.Modifiers.HasFlag(ConsoleModifiers.Control):
            case ConsoleKey.Q or ConsoleKey.Escape:
                _windowSystem.Shutdown();
                return true;
            case ConsoleKey.Spacebar:
                _playback.Toggle(_trajectories[0].FrameCount);
                break;
            case ConsoleKey.LeftArrow:
                SeekTo(_playback.Position - 1);
                break;
            case ConsoleKey.RightArrow:
                SeekTo(_playback.Position + 1);
                break;
            case ConsoleKey.PageUp:
                SeekTo(_playback.Position - LargeStep);
                break;
            case ConsoleKey.PageDown:
                SeekTo(_playback.Position + LargeStep);
                break;
            case ConsoleKey.Home:
                SeekTo(0);
                break;
            case ConsoleKey.End:
                SeekTo(int.MaxValue);
                break;
            case ConsoleKey.UpArrow:
                _playback.ChangeSpeed(1);
                break;
            case ConsoleKey.DownArrow:
                _playback.ChangeSpeed(-1);
                break;
            case ConsoleKey.V:
                _view = (LatticeView)(((int)_view + 1) % Enum.GetValues<LatticeView>().Length);
                break;
            case ConsoleKey.N:
                ChangeReplicate(1);
                break;
            case ConsoleKey.P:
                ChangeReplicate(-1);
                break;
            default:
                return false;
        }

        Refresh();
        return true;
    }

    public void SelectAt(int pane, int column, int row)
    {
        int cellId = 0;
        if (TryGetFrame(pane, out TrajectoryFrame? frame))
        {
            ExperimentManifest manifest = _manifests[pane];
            CanvasControl canvas = _canvases[pane];
            LatticeViewport viewport = LatticeViewport.Fit(
                manifest.GridWidth, manifest.GridHeight, canvas.CanvasWidth, canvas.CanvasHeight);
            if (viewport.TryGetSite(column, row * 2, out int x, out int y))
            {
                cellId = frame!.CellIds[(y * manifest.GridWidth) + x];
            }
        }

        _selectedPane = pane;
        _selectedCellId = cellId;
        Refresh();
    }

    public void Dispose()
    {
        // The token source is left to the collector because a simulation thread may still be reading its token.
        _simulationCancellation.Cancel();
    }

    private CanvasControl CreateCanvas(int pane)
    {
        CanvasControl canvas = new()
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Fill,
            AutoSize = true,
            AutoClear = true,
            BackgroundColor = LatticePainter.Background
        };
        canvas.Paint += (_, args) => Paint(pane, args.Graphics);
        canvas.CanvasMouseClick += (_, args) => SelectAt(pane, args.CanvasX, args.CanvasY);
        return canvas;
    }

    private Window BuildWindow()
    {
        int paneCount = _manifests.Length;
        GridControl sidebar = Controls.Grid()
            .Columns(GridLength.Star())
            .Rows(GridLength.Auto(), GridLength.Star())
            .RowGap(1)
            .WithAlignment(HorizontalAlignment.Stretch)
            .WithVerticalAlignment(VerticalAlignment.Fill)
            .Place(_graph, 0, 0)
            .Place(_details, 1, 0)
            .Build();
        GridBuilder grid = Controls.Grid()
            .Columns([.. Enumerable.Repeat(GridLength.Star(), paneCount), GridLength.Cells(38)])
            .Rows(GridLength.Auto(), GridLength.Star(), GridLength.Auto(), GridLength.Auto())
            .ColumnGap(1)
            .WithAlignment(HorizontalAlignment.Stretch)
            .WithVerticalAlignment(VerticalAlignment.Fill)
            .Place(sidebar, 0, paneCount, rowSpan: 2)
            .Place(_slider, 2, 0, colSpan: paneCount + 1)
            .Place(_status, 3, 0, colSpan: paneCount + 1);
        for (int pane = 0; pane < paneCount; pane++)
        {
            string colour = paneCount == 1 ? "white" : ToMarkup(_seriesColours[pane % _seriesColours.Length]);
            grid.Place(new MarkupControl([$"[bold {colour}]{MarkupParser.Escape(_manifests[pane].Name)}[/]"]), 0, pane);
            grid.Place(_canvases[pane], 1, pane);
        }

        Window window = new WindowBuilder(_windowSystem)
            .WithTitle("Morphogenesis")
            .Maximized()
            .Frameless()
            .WithColors(new Color(214, 222, 235), LatticePainter.Background)
            .AddControl(grid.Build())
            .WithWindowThreadOnUI(RunAsync)
            .Build();

        // Player keys are read before the slider can use them.
        window.PreviewKeyPressed += (_, args) => args.Handled = HandleKey(args.KeyInfo);
        return window;
    }

    private async Task RunAsync(Window window, CancellationToken cancellationToken)
    {
        long previous = TimeProvider.System.GetTimestamp();
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(25), cancellationToken);
            long now = TimeProvider.System.GetTimestamp();
            Tick(TimeProvider.System.GetElapsedTime(previous, now));
            previous = now;
        }
    }

    private void StartSimulations()
    {
        CancellationToken token = _simulationCancellation.Token;
        for (int pane = 0; pane < _manifests.Length; pane++)
        {
            Trajectory trajectory = new(_manifests[pane], _replicateIndex, _stride);
            _trajectories[pane] = trajectory;
            _ = Task.Run(() => trajectory.Simulate(token), CancellationToken.None);
        }
    }

    private void ChangeReplicate(int direction)
    {
        int next = (_replicateIndex + direction + _replicateCount) % _replicateCount;
        if (next == _replicateIndex)
        {
            return;
        }

        _simulationCancellation.Cancel();
        _simulationCancellation = new CancellationTokenSource();
        _replicateIndex = next;
        _selectedCellId = 0;
        _playback.Restart();
        StartSimulations();
    }

    private void SeekTo(int position)
    {
        _playback.Seek(position, ReadyCount);
        Refresh();
    }

    private bool TryGetFrame(int pane, out TrajectoryFrame? frame)
    {
        Trajectory trajectory = _trajectories[pane];
        frame = _playback.Position < trajectory.ReadyCount ? trajectory[_playback.Position] : null;
        return frame is not null;
    }

    private void Paint(int pane, CanvasGraphics graphics)
    {
        if (TryGetFrame(pane, out TrajectoryFrame? frame))
        {
            LatticePainter.Paint(
                graphics, _manifests[pane], frame!, _view, pane == _selectedPane ? _selectedCellId : 0);
        }
    }

    private void Refresh()
    {
        _isRefreshing = true;
        try
        {
            _shownPosition = _playback.Position;
            _shownReadyCount = ReadyCount;
            _slider.Value = _playback.Position;
            for (int pane = 0; pane < _trajectories.Length; pane++)
            {
                _graph.SetDataPoints(SeriesName(pane), GetGraphPoints(_trajectories[pane]));
                _canvases[pane].Refresh();
            }

            _details.SetContent(DescribeDetails());
            _status.SetContent([DescribeStatus()]);
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    private List<double> GetGraphPoints(Trajectory trajectory)
    {
        int count = Math.Min(_playback.Position + 1, trajectory.ReadyCount);
        int points = Math.Min(count, MaximumGraphPoints);
        List<double> values = new(points);
        for (int point = 0; point < points; point++)
        {
            int index = points == 1 ? 0 : (int)((long)point * (count - 1) / (points - 1));
            values.Add(trajectory[index].Measurements.HeterotypicInterfaceFraction);
        }

        return values;
    }

    private List<string> DescribeDetails()
    {
        List<string> lines = [];
        for (int pane = 0; pane < _trajectories.Length; pane++)
        {
            if (_trajectories.Length > 1)
            {
                lines.Add($"[bold {ToMarkup(_seriesColours[pane % _seriesColours.Length])}]{MarkupParser.Escape(_manifests[pane].ExperimentId)}[/]");
            }

            if (_trajectories[pane].Failure is { } failure)
            {
                lines.Add($"[red]Simulation failed: {MarkupParser.Escape(failure)}[/]");
            }

            if (TryGetFrame(pane, out TrajectoryFrame? frame))
            {
                TissueMeasurements measured = frame!.Measurements;
                lines.Add(Row("Heterotypic fraction", measured.HeterotypicInterfaceFraction, "F4"));
                lines.Add(Row("Cell interfaces", measured.TotalCellCellInterfaceCount, "F0"));
                lines.Add(Row("Mean cell area", measured.MeanCellArea, "F2"));
                lines.Add(Row("Mean cell perimeter", measured.MeanCellPerimeter, "F2"));
                lines.Add(Row("Type domains", measured.DomainsByType.Sum(domain => domain.DomainCount), "F0"));
            }

            lines.Add(string.Empty);
        }

        lines.AddRange(DescribeSelectedCell());
        return lines;
    }

    private IEnumerable<string> DescribeSelectedCell()
    {
        if (_selectedCellId == 0 || !TryGetFrame(_selectedPane, out TrajectoryFrame? frame))
        {
            return ["[dim]Click a cell to inspect it[/]"];
        }

        CellState cell = frame!.Cells[_selectedCellId];
        string type = _manifests[_selectedPane].CellTypes.First(definition => definition.TypeId == cell.CellTypeId).Name;
        return
        [
            $"[bold]Cell {_selectedCellId}[/], type {MarkupParser.Escape(type)}",
            Row("Area", cell.Area, "F0"),
            Row("Target area", cell.TargetArea, "F0"),
            Row("Perimeter", cell.Perimeter, "F0"),
            Row("Target perimeter", cell.TargetPerimeter, "F0")
        ];
    }

    private string DescribeStatus()
    {
        Trajectory first = _trajectories[0];
        long mcs = TryGetFrame(0, out TrajectoryFrame? frame) ? frame!.Mcs : 0;
        string state = _playback.IsPlaying ? "[green]Playing[/]" : "[yellow]Paused[/] ";
        string simulated = ReadyCount == first.FrameCount
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $"  [dim]simulating {100L * ReadyCount / first.FrameCount}%[/]");
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{state} MCS {mcs}/{first.Manifest.McsCount}  {_playback.Speed}x  replicate {_replicateIndex + 1}/{_replicateCount}  {_view} view{simulated}  [dim]Space play  ←→ step  ↑↓ speed  V view  N/P replicate  Q quit[/]");
    }

    private string SeriesName(int pane) => $"{pane + 1}";

    private static string Row(string label, double value, string format) =>
        $"{label,-22}{value.ToString(format, CultureInfo.InvariantCulture),10}";

    private static string ToMarkup(Color colour) =>
        string.Create(CultureInfo.InvariantCulture, $"rgb({colour.R},{colour.G},{colour.B})");
}
