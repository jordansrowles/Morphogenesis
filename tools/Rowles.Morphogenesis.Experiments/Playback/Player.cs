using SharpConsoleUI;
using SharpConsoleUI.Configuration;
using SharpConsoleUI.Drivers;

namespace Rowles.Morphogenesis.Experiments.Tool.Playback;

internal static class Player
{
    public static ConsoleWindowSystemOptions Options { get; } = new(ShowTopPanel: false, ShowBottomPanel: false);

    public static int Run(ExperimentManifest[] manifests, int replicateIndex)
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            throw new InvalidOperationException("Playback needs an interactive terminal. Use the run command for headless output.");
        }

        ConsoleWindowSystem windowSystem = new(new NetConsoleDriver(RenderMode.Buffer), Options);
        using PlayerView view = new(windowSystem, manifests, replicateIndex);
        ConsoleCancelEventHandler cancel = (_, args) =>
        {
            args.Cancel = true;
            windowSystem.Shutdown();
        };
        Console.CancelKeyPress += cancel;
        try
        {
            windowSystem.AddWindow(view.Window);
            return windowSystem.Run();
        }
        finally
        {
            Console.CancelKeyPress -= cancel;
        }
    }
}
