using System.Diagnostics;

namespace Rowles.Morphogenesis.Experiments.Tool;

/// <summary>Describes the source and SDK that a run was started from.</summary>
internal sealed record SourceProvenance(string? Commit, string TreeState, string? SdkVersion)
{
    internal static async Task<SourceProvenance> CaptureAsync()
    {
        string? commit = Environment.GetEnvironmentVariable("GITHUB_SHA") ??
            await RunCommandAsync("git", "rev-parse", "HEAD").ConfigureAwait(false);
        string? status = await RunCommandAsync("git", "status", "--porcelain").ConfigureAwait(false);
        string? sdkVersion = Environment.GetEnvironmentVariable("DOTNET_SDK_VERSION") ??
            await RunCommandAsync("dotnet", "--version").ConfigureAwait(false);
        return new SourceProvenance(
            commit, status is null ? "unknown" : status.Length == 0 ? "clean" : "dirty", sdkVersion);
    }

    private static async Task<string?> RunCommandAsync(string command, params string[] arguments)
    {
        using Process process = new();
        try
        {
            ProcessStartInfo startInfo = new(command)
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            process.StartInfo = startInfo;
            if (!process.Start())
            {
                return null;
            }

            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));
            try
            {
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Stop a timed-out child and its descendants, then wait again so no process is left running.
                KillProcessTree(process);
                using CancellationTokenSource killTimeout = new(TimeSpan.FromSeconds(5));
                try
                {
                    await process.WaitForExitAsync(killTimeout.Token).ConfigureAwait(false);
                    await outputTask.WaitAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
                catch (TimeoutException)
                {
                }

                return null;
            }

            string output = await outputTask.WaitAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
            return process.ExitCode == 0 ? output.Trim() : null;
        }
        catch (Exception)
        {
            KillProcessTree(process);
            return null;
        }
    }

    private static void KillProcessTree(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception)
        {
        }
    }
}
