

using HecklerBootloaderUnlocker.Core.Models;

namespace HecklerBootloaderUnlocker.Core.Utilities;

public static class StagingProgress
{
    internal static void Report(IProgress<StagingUpdate>? progress, string message, double? percent = null) => progress?.Report(new StagingUpdate(message, percent));
}
