
namespace HecklerBootloaderUnlocker.Core.Constants;

internal static class UnlockPartitions
{
    internal static IReadOnlyDictionary<string, string> StockMappings { get; } = new Dictionary<string, string>
    {
        ["splloader.bin"] = "u-boot-spl-16k-ufs-sign.bin",
        ["uboot.bin"] = "lk-sign.bin",
        ["sml_a.bin"] = "sml-sign.bin",
        ["teecfg_a.bin"] = "teecfg-sign.bin",
        ["trustos_a.bin"] = "tos-sign.bin"
    };
}
