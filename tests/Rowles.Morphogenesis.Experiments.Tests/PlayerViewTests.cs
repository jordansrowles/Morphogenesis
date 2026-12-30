using Xunit;
using Rowles.Morphogenesis.Experiments.Tool.Playback;
using SharpConsoleUI;
using SharpConsoleUI.Core;
using SharpConsoleUI.Drivers;

namespace Rowles.Morphogenesis.Experiments.Tests;

public sealed class PlayerViewTests
{
    [Fact]
    public void RendersPlaysAndSeeks()
    {
        using HeadlessConsoleDriver driver = new(120, 40);
        ConsoleWindowSystem system = new(driver, Player.Options);
        using PlayerView view = new(system, [TestManifests.Read("E02-sorting")], 0);
        system.AddWindow(view.Window);
        WaitForSimulation(view);

        Press(view, ConsoleKey.End);
        string final = Render(system, driver);
        Assert.Contains("MCS 80/80", final);
        Assert.Contains("Heterotypic fraction", final);
        Assert.Contains('▀', final);

        Press(view, ConsoleKey.Home);
        Press(view, ConsoleKey.RightArrow);
        Assert.Contains("MCS 1/80", Render(system, driver));

        Press(view, ConsoleKey.V);
        Assert.Contains("Cell view", Render(system, driver));
    }

    [Fact]
    public void ClickingACellShowsItsDetails()
    {
        using HeadlessConsoleDriver driver = new(120, 40);
        ConsoleWindowSystem system = new(driver, Player.Options);
        using PlayerView view = new(system, [TestManifests.Read("E02-sorting")], 0);
        system.AddWindow(view.Window);

        // Mouse input is connected only while the system is hosted.
        using HostedSession session = system.BeginHosted();
        WaitForSimulation(view);
        Press(view, ConsoleKey.End);
        Render(system, driver);

        // The packed tissue covers the middle of the lattice, near the middle of the pane.
        driver.SimulateClick(new System.Drawing.Point(40, 18));
        string screen = Render(system, driver);

        Assert.NotEqual(0, view.SelectedCellId);
        Assert.Contains($"Cell {view.SelectedCellId}", screen);
        Assert.Contains("Target area", screen);
    }

    [Theory]
    [InlineData(ConsoleKey.Q, false)]
    [InlineData(ConsoleKey.Escape, false)]
    [InlineData(ConsoleKey.C, true)]
    public void QuitKeysStopTheSystem(ConsoleKey key, bool control)
    {
        using HeadlessConsoleDriver driver = new(120, 40);
        ConsoleWindowSystem system = new(driver, Player.Options);
        using PlayerView view = new(system, [TestManifests.Read("E00-single-cell-relaxation")], 0);
        system.AddWindow(view.Window);
        using HostedSession session = system.BeginHosted();
        Assert.True(session.Tick());

        Assert.True(view.HandleKey(new ConsoleKeyInfo('\0', key, shift: false, alt: false, control)));

        Assert.False(session.Tick());
    }

    [Fact]
    public void ComparisonUsesTheSameReplicateAndWrapsAround()
    {
        using HeadlessConsoleDriver driver = new(160, 45);
        ConsoleWindowSystem system = new(driver, Player.Options);
        ExperimentManifest control = TestManifests.Read("E02-control");
        using PlayerView view = new(system, [control, TestManifests.Read("E02-sorting")], 0);
        system.AddWindow(view.Window);
        WaitForSimulation(view);

        // Matched replicates start from the same tissue and then diverge.
        Assert.Equal(view.Trajectories[0][0].CellIds, view.Trajectories[1][0].CellIds);
        Assert.NotEqual(view.Trajectories[0][80].CellIds, view.Trajectories[1][80].CellIds);

        Press(view, ConsoleKey.P);
        Assert.Equal(control.ReplicateCount - 1, view.ReplicateIndex);
        Assert.All(view.Trajectories, trajectory => Assert.Equal(view.ReplicateIndex, trajectory.ReplicateIndex));
        string screen = Render(system, driver);
        Assert.Contains("E02-control-v1", screen);
        Assert.Contains("E02-sorting-v1", screen);
    }

    [Fact]
    public void ComparisonRejectsDifferentRunLengths()
    {
        using HeadlessConsoleDriver driver = new(120, 40);
        ConsoleWindowSystem system = new(driver, Player.Options);
        Assert.Throws<ArgumentException>(() => new PlayerView(
            system, [TestManifests.Read("E01-fluctuation-low"), TestManifests.Read("E02-sorting")], 0));
    }

    private static void Press(PlayerView view, ConsoleKey key) =>
        Assert.True(view.HandleKey(new ConsoleKeyInfo('\0', key, shift: false, alt: false, control: false)));

    private static void WaitForSimulation(PlayerView view) => Assert.True(SpinWait.SpinUntil(
        () => view.ReadyCount == view.Trajectories[0].FrameCount, TimeSpan.FromSeconds(30)));

    private static string Render(ConsoleWindowSystem system, HeadlessConsoleDriver driver)
    {
        for (int frame = 0; frame < 3; frame++)
        {
            system.ProcessOnce();
        }

        return string.Join('\n', driver.CaptureComposed()!.ToLines());
    }
}
