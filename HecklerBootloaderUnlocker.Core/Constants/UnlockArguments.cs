
namespace HecklerBootloaderUnlocker.Core.Constants;

internal static class UnlockArguments
{
    internal static string[] Preflight =>
    [
        "--verbose",
        "0",
        "--wait",
        "300",
        "exec_addr",
        "0x65015f08",
        "fdl",
        "fdl1-dl.bin",
        "0x65000800",
        "fdl",
        "lk-fdl2-sign.bin",
        "0x9efffe00",
        "exec",
        "path",
        "backup",
        "r",
        "splloader",
        "r",
        "uboot",
        "r",
        "sml_a",
        "r",
        "teecfg_a",
        "r",
        "trustos_a",
        "reset"
    ];

    internal static string[] Unlock =>
    [
        "--verbose",
        "0",
        "--wait",
        "300",
        "exec_addr",
        "0x65015f08",
        "fdl",
        "fdl1-boot.bin",
        "0x65000800",
        "fdl",
        "fdl2-cboot.bin",
        "0x9efffe00",
        "fdl",
        "teecfg-sign.bin",
        "0xb003fe00",
        "fdl",
        "tos-sign.bin",
        "0xb005fe00",
        "fdl",
        "sml-sign.bin",
        "0xaffffe00",
        "exec"
    ];
}
