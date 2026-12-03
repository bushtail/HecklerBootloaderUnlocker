namespace HecklerBootloaderUnlocker.Core.Services;

internal static class UnlockPartitions
{
    internal static readonly (string Partition, string Stock)[] StockMappings =
    [
        ("splloader.bin", "u-boot-spl-16k-ufs-sign.bin"),
        ("uboot.bin", "lk-sign.bin"),
        ("sml_a.bin", "sml-sign.bin"),
        ("teecfg_a.bin", "teecfg-sign.bin"),
        ("trustos_a.bin", "tos-sign.bin")
    ];
}
