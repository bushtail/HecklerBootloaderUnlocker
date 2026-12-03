using System.Diagnostics;
namespace HecklerBootloaderUnlocker.Core.Services;

internal class AndroidToolService
{
    internal static async Task<string> RunAsync(string executable, CancellationToken cancellationToken, params string[] arguments)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start {executable}.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill();
            }
            catch (InvalidOperationException) when (process.HasExited)
            {
            }

            throw;
        }

        var output = await stdout;
        var diagnostic = await stderr;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"{Path.GetFileName(executable)} failed. {(output + diagnostic).Trim()}");
        }

        return output + Environment.NewLine + diagnostic;
    }

    internal static async Task<string> GetDeviceAsync(string adb, CancellationToken cancellationToken)
    {
        var output = await RunAsync(adb, cancellationToken, "devices");
        var devices = Lines(output).Where(line => line.EndsWith("\tdevice", StringComparison.Ordinal)).ToArray();
        if (devices.Length != 1)
        {
            throw new InvalidOperationException("Connect and authorize one phone over USB.");
        }

        return devices[0].Split('\t')[0];
    }

    internal static string[] Lines(string output) => output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToArray();
}
