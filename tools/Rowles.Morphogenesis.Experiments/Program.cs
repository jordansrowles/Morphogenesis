using Rowles.Morphogenesis.Experiments.Tool.Import;
using Rowles.Morphogenesis.Experiments.Tool.Playback;

namespace Rowles.Morphogenesis.Experiments.Tool;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        try
        {
            switch (args.FirstOrDefault())
            {
                case "run":
                    return await RunCommand.ExecuteAsync(args.AsMemory(1)).ConfigureAwait(false);
                case "import":
                    return ImportCommand.Execute(args.AsSpan(1));
                case "play":
                    return Play(args.AsSpan(1), manifestCount: 1);
                case "compare":
                    return Play(args.AsSpan(1), manifestCount: 2);
                case "--help" or "-h" or "help":
                    PrintUsage();
                    return 0;
                default:
                    PrintUsage();
                    return 1;
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Experiment command failed: {exception.GetType().Name}: {exception.Message}");
            return 1;
        }
    }

    private static int Play(ReadOnlySpan<string> args, int manifestCount)
    {
        CommandOptions options = new(args, manifestCount, ["--replicate"]);
        ExperimentManifest[] manifests = [.. options.Positional.Select(path => ExperimentManifest.ReadJson(Path.GetFullPath(path)))];
        int replicate = options.GetCount("--replicate", manifests.Min(manifest => manifest.ReplicateCount)) ?? 1;
        return Player.Run(manifests, replicate - 1);
    }

    private static void PrintUsage() => Console.WriteLine("""
        Usage: dotnet run --project tools/Rowles.Morphogenesis.Experiments -- <command>

          run <manifest.json>                    Run every replicate and save the result as JSON.
              --output <result.json>             Default: artifacts/experiments/<experiment-id>.json
              --replicates <count>               Override the number of replicates.
              --parallel <count>                 Replicates to run at once. Default: one per processor.
              --csv                              Also write CSV tables next to the result.
              --checkpoint-dir <directory>       Save progress. Repeat the same command to continue.
              --checkpoint-every <mcs>           Steps between saves. Default: 100.

          play <manifest.json>                   Watch one replicate.
          compare <first.json> <second.json>     Watch two experiments side by side.
              --replicate <number>               Default: 1.

          import <labels.png>                    Make a manifest that starts from a segmented image.
              --template <manifest.json>         Supplies everything except the grid and the cells.
              --output <manifest.json>           The new manifest. It must not exist yet.
              --types <types.png>                Cell type ID for each pixel. Default: random types.
              --id <experiment-id>               Default: the output file name.
        """);
}
