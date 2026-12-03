using HecklerBootloaderUnlocker.Core.Cache;
using HecklerBootloaderUnlocker.Core.Staging;
namespace HecklerBootloaderUnlocker.Core.Services;

public class UnlockService
{
    private readonly SpdTransportService _transport = new();

    public async Task<UnlockSession> PreflightAsync(StagingResult files,
        IProgress<StagingUpdate>? progress, CancellationToken cancellationToken)
    {
        var directory = RequirePreparedDirectory(files);
        var serial = await AndroidToolService.GetDeviceAsync(files.ADBPath, cancellationToken);
        var device = await GetPropertyAsync(files.ADBPath, serial, "ro.product.device", cancellationToken);
        var locked = await GetPropertyAsync(files.ADBPath, serial, "ro.boot.flash.locked", cancellationToken);
        if (device != "G3_Plus" || locked != "1")
            throw new InvalidOperationException("Connect a locked G3 Plus with USB debugging enabled.");

        VerifyAssets(directory);
        var backup = Path.Combine(directory, "backup");
        Directory.CreateDirectory(backup);
        foreach (var name in new[] { "splloader.bin", "uboot.bin", "sml_a.bin", "teecfg_a.bin", "trustos_a.bin" })
            File.Delete(Path.Combine(backup, name));

        var args = new[] {
            "--verbose", "0", "--wait", "300", "exec_addr", "0x65015f08",
            "fdl", "fdl1-dl.bin", "0x65000800",
            "fdl", "lk-fdl2-sign.bin", "0x9efffe00",
            "exec", "path", "backup", "r", "splloader", "r", "uboot",
            "r", "sml_a", "r", "teecfg_a", "r", "trustos_a", "reset"
        };
        StagingProgress.Report(progress, "Power off and unplug. Hold Volume Down while connecting USB.");
        var (exitCode, log) = await _transport.RunAsync(directory, args, progress, cancellationToken);
        File.WriteAllText(Path.Combine(directory, "preflight.log"), log);
        if (exitCode != 0 || !log.Contains("Device is using slot a", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Read-only preflight failed or slot A was not active.");

        foreach (var (partition, stock) in new[] {
            ("splloader.bin", "u-boot-spl-16k-ufs-sign.bin"),
            ("uboot.bin", "lk-sign.bin"),
            ("sml_a.bin", "sml-sign.bin"),
            ("teecfg_a.bin", "teecfg-sign.bin"),
            ("trustos_a.bin", "tos-sign.bin")
        })
            VerifyPartition(Path.Combine(backup, partition), Path.Combine(directory, stock));

        return new UnlockSession(serial, directory);
    }

    public async Task<string> UnlockAsync(UnlockSession session,
        IProgress<StagingUpdate>? progress, CancellationToken cancellationToken)
    {
        VerifyAssets(session.PreparedDirectory);
        var args = new[] {
            "--verbose", "0", "--wait", "300", "exec_addr", "0x65015f08",
            "fdl", "fdl1-boot.bin", "0x65000800",
            "fdl", "fdl2-cboot.bin", "0x9efffe00",
            "fdl", "teecfg-sign.bin", "0xb003fe00",
            "fdl", "tos-sign.bin", "0xb005fe00",
            "fdl", "sml-sign.bin", "0xaffffe00",
            "exec"
        };
        var (exitCode, log) = await _transport.RunAsync(session.PreparedDirectory, args, progress, cancellationToken, allowTimeout: true);
        var path = Path.Combine(session.PreparedDirectory, $"unlock-{DateTime.Now:yyyyMMdd-HHmmss}.log");
        File.WriteAllText(path, log);
        if (!log.Contains("SEND sml-sign.bin to 0xaffffe00", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"SML was not sent. Transport exit {exitCode}. See {path}.");

        return path;
    }

    private static string RequirePreparedDirectory(StagingResult files)
    {
        var directory = Path.Combine(files.Root, "prepared");
        if (files.SPDDumpPath is null || !Path.GetFullPath(files.SPDDumpPath).Equals(
                Path.GetFullPath(Path.Combine(directory, "spd_dump.exe")), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Prepare unlock files first.");
        return directory;
    }

    private static void VerifyAssets(string directory)
    {
        foreach (var (name, hash) in HashCache.FirmwareHashes.Concat(HashCache.ToolHashes).Concat(HashCache.PatchedFileHashes))
        {
            var path = Path.Combine(directory, name);
            if (!File.Exists(path) || !FileVerificationService.HashFile(path).Equals(hash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Unlock asset mismatch: {name}.");
        }
    }

    private static void VerifyPartition(string partitionPath, string stockPath)
    {
        if (!File.Exists(partitionPath)) throw new FileNotFoundException("Partition backup is missing.", partitionPath);
        var partition = File.ReadAllBytes(partitionPath);
        var stock = File.ReadAllBytes(stockPath);
        if (partition.Length < stock.Length || !partition.AsSpan(0, stock.Length).SequenceEqual(stock) ||
            partition.AsSpan(stock.Length).IndexOfAnyExcept((byte)0) >= 0)
            throw new InvalidDataException($"{Path.GetFileName(partitionPath)} differs from stock firmware.");
    }

    private static async Task<string> GetPropertyAsync(string adb, string serial, string property, CancellationToken cancellationToken)
    {
        var result = await AndroidToolService.RunAsync(adb, cancellationToken, "-s", serial, "shell", "getprop", property);
        return AndroidToolService.Lines(result).FirstOrDefault() ?? string.Empty;
    }
}
