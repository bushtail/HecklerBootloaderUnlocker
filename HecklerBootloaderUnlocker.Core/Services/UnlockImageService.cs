using System.Buffers.Binary;
using HecklerBootloaderUnlocker.Core.Cache;
namespace HecklerBootloaderUnlocker.Core.Services;

public class UnlockImageService
{
    public void Prepare(string images, string destination)
    {
        Directory.CreateDirectory(destination);

        foreach (var (name, hash) in HashCache.FirmwareHashes)
        {
            var source = Path.Combine(images, name);
            if (!FileVerificationService.HashFile(source).Equals(hash, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"Firmware mismatch: {name}.");
            }

            File.Copy(source, Path.Combine(destination, name), true);
        }

        var fdl1 = File.ReadAllBytes(Path.Combine(images, "fdl1-sign.bin"));
        if (fdl1.Length != 60200) throw new InvalidDataException("Unexpected FDL1 length.");
        Expect(fdl1, 0xA410, 0x940000A8, 0x34000040, 0x14000000);
        for (var offset = 0xA410; offset <= 0xA418; offset += 4) Write(fdl1, offset, 0xD503201F);
        Save(destination, "fdl1-dl.bin", fdl1);

        var boot = (byte[])fdl1.Clone();
        Expect(boot, 0xA41C, 0xF90017A0, 0x11080273, 0xD63F0260, 0xF94017A0);
        Write(boot, 0xA41C, 0x11080273);
        Write(boot, 0xA420, 0xD2800000u | (1u << 21) | (0xB006u << 5));
        Write(boot, 0xA424, 0xD2800000u | (1u << 21) | (0xB004u << 5) | 1u);
        Write(boot, 0xA428, 0xD63F0260);
        Expect(boot, 0xA69C, 0x52802040);
        Write(boot, 0xA69C, 0x52802080);
        Save(destination, "fdl1-boot.bin", boot);

        var cboot = File.ReadAllBytes(Path.Combine(images, "lk-sign.bin"));
        if (cboot.Length != 1038472) throw new InvalidDataException("Unexpected U-Boot length.");
        Expect(cboot, 0x60C0, 0x71006EBF);
        Write(cboot, 0x60C0, 0x52800020);
        Write(cboot, 0x60C4, Branch(0x94000000, 0x9F005EC4, 0x9F05FA18));
        Write(cboot, 0x60C8, Branch(0x14000000, 0x9F005EC8, 0x9F005F04));
        for (var offset = 0x60CC; offset <= 0x60D8; offset += 4) Write(cboot, offset, 0xD503201F);
        Save(destination, "fdl2-cboot.bin", cboot);
    }

    private static void Save(string directory, string name, byte[] data)
    {
        var path = Path.Combine(directory, name);
        File.WriteAllBytes(path, data);
        if (!FileVerificationService.HashFile(path).Equals(HashCache.PatchedFileHashes[name], StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Generated image mismatch: {name}.");
        }
    }

    private static uint Branch(uint opcode, uint from, uint target)
    {
        var delta = (long)target - from;
        if (delta % 4 != 0 || delta / 4 is < -(1 << 25) or >= (1 << 25))
        {
            throw new InvalidDataException("ARM64 branch out of range.");
        }

        return opcode | ((uint)(delta / 4) & 0x03FFFFFF);
    }

    private static void Expect(byte[] data, int offset, params uint[] words)
    {
        for (var index = 0; index < words.Length; index++)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + index * 4, 4)) != words[index])
            {
                throw new InvalidDataException($"Unexpected firmware instruction at 0x{offset + index * 4:X}.");
            }
        }
    }

    private static void Write(byte[] data, int offset, uint word) => BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset, 4), word);
}