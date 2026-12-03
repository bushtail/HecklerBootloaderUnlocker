
namespace HecklerBootloaderUnlocker.Core.Constants;

public static class HashCache
{
    public static readonly Dictionary<string, string> FirmwareHashes = new(StringComparer.Ordinal)
    {
        ["fdl1-sign.bin"] = AssetHash.FDL1_SIGN_BIN,
        ["lk-fdl2-sign.bin"] = AssetHash.LK_FDL2_SIGN_BIN,
        ["lk-sign.bin"] = AssetHash.LK_SIGN_BIN,
        ["sml-sign.bin"] = AssetHash.SML_SIGN_BIN,
        ["teecfg-sign.bin"] = AssetHash.TEECFG_SIGN_BIN,
        ["tos-sign.bin"] = AssetHash.TOS_SIGN_BIN,
        ["u-boot-spl-16k-ufs-sign.bin"] = AssetHash.U_BOOT_SPL_16K_UFS_SIGN_BIN
    };

    public static readonly Dictionary<string, string> ToolHashes = new(StringComparer.Ordinal)
    {
        ["spd_dump.exe"] = AssetHash.SPD_DUMP_EXE,
        ["Channel9.dll"] = AssetHash.CHANNEL9_DLL,
        ["custom_exec_no_verify_65015f08.bin"] = AssetHash.CUSTOM_EXEC_NO_VERIFY_65015F08_BIN
    };

    public static readonly Dictionary<string, string> PatchedFileHashes = new(StringComparer.Ordinal)
    {
        ["fdl1-dl.bin"] = AssetHash.FDL1_DL_BIN,
        ["fdl1-boot.bin"] = AssetHash.FDL1_BOOT_BIN,
        ["fdl2-cboot.bin"] = AssetHash.FDL2_CBOOT_BIN
    };
}
