using System.Buffers.Binary;
using HecklerBootloaderUnlocker.Core.Cache;
namespace HecklerBootloaderUnlocker.Core.Services;

internal class BootImageVerificationService
{
    internal static async Task VerifyPatchedBootAsync(string stockPath, string patchedPath, CancellationToken cancellationToken)
    {
        await FileVerificationService.RequireHashAsync(stockPath, AssetHash.BOOT_IMG, cancellationToken);

        await using var stock = File.OpenRead(stockPath);
        await using var patched = File.OpenRead(patchedPath);
        if (patched.Length != FirmwareExtractionService.BootSize)
        {
            throw new InvalidDataException("Unexpected patched boot image size.");
        }

        var stockHeader = new byte[4096];
        var patchedHeader = new byte[4096];
        await stock.ReadExactlyAsync(stockHeader, cancellationToken);
        await patched.ReadExactlyAsync(patchedHeader, cancellationToken);

        var kernelSize = BinaryPrimitives.ReadInt32LittleEndian(stockHeader.AsSpan(8, 4));
        var ramdiskSize = BinaryPrimitives.ReadInt32LittleEndian(patchedHeader.AsSpan(12, 4));
        var ramdiskOffset = 4096L + ((kernelSize + 4095L) & ~4095L);
        if (!patchedHeader.AsSpan(0, 12).SequenceEqual(stockHeader.AsSpan(0, 12))
            || !patchedHeader.AsSpan(16, 28).SequenceEqual(stockHeader.AsSpan(16, 28))
            || ramdiskSize <= 0 || ramdiskOffset + ramdiskSize > patched.Length)
        {
            throw new InvalidDataException("Patched boot header does not match stock firmware.");
        }

        if (!await ContentsMatchAsync(stock, patched, kernelSize, cancellationToken))
        {
            throw new InvalidDataException("Patched boot kernel differs from stock.");
        }

        var stockRamdiskSize = BinaryPrimitives.ReadInt32LittleEndian(stockHeader.AsSpan(12, 4));
        stock.Position = ramdiskOffset;
        patched.Position = ramdiskOffset;
        if (ramdiskSize == stockRamdiskSize && await ContentsMatchAsync(stock, patched, ramdiskSize, cancellationToken))
        {
            throw new InvalidDataException("The stock ramdisk was not patched.");
        }
    }

    private static async Task<bool> ContentsMatchAsync(Stream left, Stream right, int bytes, CancellationToken cancellationToken)
    {
        var leftBuffer = new byte[1024 * 1024];
        var rightBuffer = new byte[leftBuffer.Length];

        while (bytes > 0)
        {
            var count = Math.Min(bytes, leftBuffer.Length);
            await left.ReadExactlyAsync(leftBuffer.AsMemory(0, count), cancellationToken);
            await right.ReadExactlyAsync(rightBuffer.AsMemory(0, count), cancellationToken);

            if (!leftBuffer.AsSpan(0, count).SequenceEqual(rightBuffer.AsSpan(0, count)))
            {
                return false;
            }

            bytes -= count;
        }

        return true;
    }
}
