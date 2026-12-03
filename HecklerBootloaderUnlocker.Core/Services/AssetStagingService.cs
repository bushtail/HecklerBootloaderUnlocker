using HecklerBootloaderUnlocker.Core.Staging;
namespace HecklerBootloaderUnlocker.Core.Services;

public class AssetPreparationService
{
    public static readonly string DefaultRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HecklerBootloaderUnlocker");
    
    private const long FirmwareLength = 2_800_302_392;
    private readonly string _root;

    public AssetPreparationService(string? root = null) => _root = root ?? DefaultRoot;

    public async Task<StagingResult> PrepareAsync(bool androidSdkLicenseAccepted, IProgress<StagingUpdate>? progress, CancellationToken cancellationToken, bool includeMajisk = false)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("This package currently does not support non-Windows devices.");
        }

        if (!androidSdkLicenseAccepted)
        {
            throw new InvalidOperationException("Accept Google's Android SDK license before downloading Android Platform Tools.");
        }

        var cacheDir = Path.Combine(_root, "cache");
        var imgDir = Path.Combine(_root, "img");
        var toolsDir = Path.Combine(_root, "tools");
        var stagedDir = Path.Combine(_root, "staged");

        Directory.CreateDirectory(cacheDir);
        Directory.CreateDirectory(imgDir);
        Directory.CreateDirectory(toolsDir);
        Directory.CreateDirectory(stagedDir);
        
        var platformArchive = 
    }
}
