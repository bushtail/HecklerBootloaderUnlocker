using JetBrains.Annotations;

namespace HecklerBootloaderUnlocker.Core.Models;

public sealed record StagingResult(string Root, string ADBPath, [UsedImplicitly] string FastbootPath, string? SPDDumpPath, string DriverArchivePath, string? MajiskAPKPath, string? StockBootPath);
