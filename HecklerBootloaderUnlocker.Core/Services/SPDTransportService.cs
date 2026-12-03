using System.Diagnostics;
using System.Text;
using HecklerBootloaderUnlocker.Core.Staging;
namespace HecklerBootloaderUnlocker.Core.Services;

internal class SpdTransportService
{
    internal async Task<(int ExitCode, string Log)> RunAsync(string directory, string[] arguments,
        IProgress<StagingUpdate>? progress, CancellationToken cancellationToken, bool allowTimeout = false)
    {
        var info = new ProcessStartInfo(Path.Combine(directory, "spd_dump.exe"))
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        using var process = Process.Start(info) ?? throw new InvalidOperationException("Could not start spd_dump.exe.");
        var log = new StringBuilder();
        var sync = new object();
        void Append(string? line)
        {
            if (line is null) return;
            lock (sync) log.AppendLine(line);
            StagingProgress.Report(progress, line);
        }
        process.OutputDataReceived += (_, e) => Append(e.Data);
        process.ErrorDataReceived += (_, e) => Append(e.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(8));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
            process.WaitForExit();
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            process.WaitForExit();
            if (allowTimeout && !cancellationToken.IsCancellationRequested)
                return (-1, log.ToString());
            if (!cancellationToken.IsCancellationRequested)
                throw new TimeoutException("The download port did not finish within eight minutes.");
            throw;
        }

        return (process.ExitCode, log.ToString());
    }
}
