using System.Diagnostics;
using System.IO.Compression;
using HecklerBootloaderUnlocker.Core.Cache;
using HecklerBootloaderUnlocker.Core.Localization;
using HecklerBootloaderUnlocker.Core.Staging;
using SharpCompress.Archives.Rar;

namespace HecklerBootloaderUnlocker.Core.Services;

public static class StockRecoveryService
{
    private const long FirmwareLength = 2_800_302_392;
    private const long PacLength = 3_449_512_082;
    private const long UpgradeToolLength = 22_999_959;
    private const string PacName = "g2239uuf_v1_ga_ym_g3plus_t_Natv-user-gms_QOGIRL6_SIGN.pac";
    private const string ToolArchiveRoot = "Download_R27.24.5203/Bin/";

    public static async Task RestoreAsync(string root, IProgress<StagingUpdate>? progress, CancellationToken cancellationToken)
    {
        var package = await PrepareAsync(root, progress, cancellationToken);

        for (var attempt = 1; attempt <= 12; attempt++)
        {
            StagingProgress.Report(progress, Strings.Get("ReconnectForStockRecovery"));
            await Task.Delay(TimeSpan.FromSeconds(8), cancellationToken);
            StagingProgress.Report(progress, Strings.Get("RestoringStockFirmware"));

            var output = await RunFlasherAsync(package, cancellationToken);
            if (output.Contains("Download Result = Passed", StringComparison.OrdinalIgnoreCase))
            {
                StagingProgress.Report(progress, Strings.Get("StockRecoveryComplete"), 100);
                return;
            }

            if (output.Contains("PS2262", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            throw new InvalidOperationException(Strings.Format("StockRecoveryFailed", LastMeaningfulLine(output)));
        }

        throw new InvalidOperationException(Strings.Get("StockRecoveryReconnectFailed"));
    }

    private static async Task<RecoveryPackage> PrepareAsync(string root, IProgress<StagingUpdate>? progress, CancellationToken cancellationToken)
    {
        var cache = Path.Combine(root, "cache");
        var recovery = Path.Combine(root, "recovery");
        var tool = Path.Combine(recovery, "tool");
        Directory.CreateDirectory(cache);
        Directory.CreateDirectory(recovery);

        var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        var firmwareArchive = await AssetFetchService.DownloadAssetAsync(
            AssetUrl.G3_PLUS_FIRMWARE,
            Path.Combine(cache, "UMIDIGI_G3_Plus_V1-0_20240122.zip"),
            AssetHash.UMIDIGI_G3_PLUS_V1_0_20240122_ZIP,
            FirmwareLength,
            progress,
            cancellationToken,
            Path.Combine(downloads, "UMIDIGI_G3_Plus_V1-0_20240122.zip"));
        var toolArchive = await AssetFetchService.DownloadAssetAsync(
            AssetUrl.SPD_UPGRADE_TOOL,
            Path.Combine(cache, "SPD_Upgrade_Tool_R27.22.4204.rar"),
            AssetHash.SPD_UPGRADE_TOOL_R27_22_4204_RAR,
            UpgradeToolLength,
            progress,
            cancellationToken,
            Path.Combine(downloads, "SPD_Upgrade_Tool_R27.22.4204.rar"));

        var pac = Path.Combine(recovery, PacName);
        await ExtractPacAsync(firmwareArchive, pac, progress, cancellationToken);
        var executable = await ExtractToolAsync(toolArchive, tool, progress, cancellationToken);
        return new RecoveryPackage(executable, pac);
    }

    private static async Task ExtractPacAsync(string archivePath, string output, IProgress<StagingUpdate>? progress, CancellationToken cancellationToken)
    {
        if (File.Exists(output) && new FileInfo(output).Length == PacLength)
        {
            return;
        }

        StagingProgress.Report(progress, Strings.Get("ExtractingStockFirmware"));
        var partial = output + ".part";
        File.Delete(partial);

        try
        {
            await using var archive = await ZipFile.OpenReadAsync(archivePath, cancellationToken);
            var entry = archive.Entries.SingleOrDefault(candidate => candidate.Name.Equals(PacName, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidDataException(Strings.Get("FirmwareMissingPac"));

            if (entry.Length != PacLength)
            {
                throw new InvalidDataException(Strings.Get("InvalidRecoveryPac"));
            }

            await using var input = await entry.OpenAsync(cancellationToken);
            await using var target = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 1024, true);
            await input.CopyToAsync(target, cancellationToken);
            await target.FlushAsync(cancellationToken);
            File.Move(partial, output, true);
        }
        finally
        {
            File.Delete(partial);
        }
    }

    private static async Task<string> ExtractToolAsync(string archivePath, string destination, IProgress<StagingUpdate>? progress, CancellationToken cancellationToken)
    {
        var executable = Path.Combine(destination, "CmdDloader.exe");
        var marker = Path.Combine(destination, ".complete");
        if (File.Exists(marker) && File.Exists(executable)
            && (await File.ReadAllTextAsync(marker, cancellationToken)).Equals(AssetHash.SPD_UPGRADE_TOOL_R27_22_4204_RAR, StringComparison.OrdinalIgnoreCase)
            && FileVerificationService.HashFile(executable).Equals(AssetHash.CMD_DLOADER_EXE, StringComparison.OrdinalIgnoreCase))
        {
            await EnableRepartitionAsync(destination, cancellationToken);
            return executable;
        }

        StagingProgress.Report(progress, Strings.Get("ExtractingRecoveryTool"));
        Directory.CreateDirectory(destination);
        File.Delete(marker);
        
        var root = Path.GetFullPath(destination) + Path.DirectorySeparatorChar;

        using var archive = RarArchive.OpenArchive(archivePath);
        foreach (var entry in archive.Entries.Where(entry => !entry.IsDirectory))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var key = entry.Key?.Replace('\\', '/');
            
            if (key is null || !key.StartsWith(ToolArchiveRoot, StringComparison.Ordinal))
            {
                continue;
            }

            var relative = key[ToolArchiveRoot.Length..].Replace('/', Path.DirectorySeparatorChar);
            var targetPath = Path.GetFullPath(Path.Combine(destination, relative));
            
            if (!targetPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(Strings.Get("UnsafeRecoveryToolPath"));
            }

            Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
            await using var input = await entry.OpenEntryStreamAsync(cancellationToken);
            await using var target = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 1024, true);
            await input.CopyToAsync(target, cancellationToken);
        }

        await FileVerificationService.RequireHashAsync(executable, AssetHash.CMD_DLOADER_EXE, cancellationToken);
        await EnableRepartitionAsync(destination, cancellationToken);
        await File.WriteAllTextAsync(marker, AssetHash.SPD_UPGRADE_TOOL_R27_22_4204_RAR, cancellationToken);
        
        return executable;
    }

    private static async Task EnableRepartitionAsync(string toolDirectory, CancellationToken cancellationToken)
    {
        var configuration = Path.Combine(toolDirectory, "Setting", "UpgradeDownload.ini");
        
        if (!File.Exists(configuration))
        {
            throw new InvalidDataException(Strings.Get("RecoveryToolMissingConfiguration"));
        }

        var lines = await File.ReadAllLinesAsync(configuration, cancellationToken);
        var settingIndex = Array.FindIndex(lines, line => line.Trim().StartsWith("Repartition=", StringComparison.OrdinalIgnoreCase));
        if (settingIndex < 0)
        {
            throw new InvalidDataException(Strings.Get("RecoveryToolMissingRepartitionSetting"));
        }

        var indentationLength = lines[settingIndex].Length - lines[settingIndex].TrimStart().Length;
        lines[settingIndex] = lines[settingIndex][..indentationLength] + "Repartition=1";
        await File.WriteAllLinesAsync(configuration, lines, cancellationToken);
    }

    private static async Task<string> RunFlasherAsync(RecoveryPackage package, CancellationToken cancellationToken)
    {
        var info = new ProcessStartInfo(package.Executable)
        {
            WorkingDirectory = Path.GetDirectoryName(package.Executable)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var argument in new[]
        {
            "-Pac",
            package.Pac,
            "-Version",
            "2",
            "-Port",
            "0",
            "-Timeout",
            "600000",
            "-Reset",
            "-EZMode"
        })
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info) ?? throw new InvalidOperationException(Strings.Get("CouldNotStartRecoveryTool"));
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var diagnostic = process.StandardError.ReadToEndAsync(cancellationToken);

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            throw;
        }

        return await output + Environment.NewLine + await diagnostic;
    }

    private static string LastMeaningfulLine(string output)
    {
        var lines = AndroidToolService.Lines(output);
        
        return lines.LastOrDefault(line => line.Contains("Download Result", StringComparison.OrdinalIgnoreCase) || line.Contains("error", StringComparison.OrdinalIgnoreCase))
            ?? lines.LastOrDefault()
            ?? Strings.Get("UnknownRecoveryError");
    }

    private sealed record RecoveryPackage(string Executable, string Pac);
}
