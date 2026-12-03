
namespace HecklerBootloaderUnlocker.Core.Models;

public sealed class RootSession
{
    internal string Serial { get; }
    internal string Slot { get; }
    internal StagingResult Files { get; }
    internal IReadOnlyList<string> ExistingImages { get; }

    internal RootSession(string serial, string slot, StagingResult files, IReadOnlyList<string> existingImages)
    {
        Serial = serial;
        Slot = slot;
        Files = files;
        ExistingImages = existingImages;
    }
}
