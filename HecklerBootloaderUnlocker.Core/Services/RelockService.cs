using HecklerBootloaderUnlocker.Core.Cache;
using HecklerBootloaderUnlocker.Core.Localization;
using HecklerBootloaderUnlocker.Core.Staging;

namespace HecklerBootloaderUnlocker.Core.Services;

public static class RelockService
{
    public static async Task RelockAsync(StagingResult files, bool stockFirmwareRestored, IProgress<StagingUpdate>? progress, CancellationToken cancellationToken)
    {
        if (!stockFirmwareRestored)
        {
            throw new InvalidOperationException(Strings.Get("StockRecoveryRequired"));
        }

        var fastbootDevices = await GetFastbootDevicesAsync(files.FastbootPath, cancellationToken);

        switch (fastbootDevices.Length)
        {
            case > 1:
            {
                throw new InvalidOperationException(Strings.Get("FastbootPhoneChanged"));
            }            
            case 1:
            {
                StagingProgress.Report(progress, Strings.Get("UsingConnectedFastboot"));
                await SendRelockRequestAsync(files.FastbootPath, fastbootDevices[0], progress, cancellationToken);
                return;
            }
        }

        var serial = await AndroidToolService.GetDeviceAsync(files.ADBPath, cancellationToken);
        var fingerprint = await GetPropertyAsync(files.ADBPath, serial, "ro.build.fingerprint", cancellationToken);

        if (fingerprint != DeviceFingerprint.G3_PLUS_FINGERPRINT)
        {
            throw new InvalidOperationException(Strings.Get("StockFirmwareRequiredForRelock"));
        }

        var locked = await GetPropertyAsync(files.ADBPath, serial, "ro.boot.flash.locked", cancellationToken);

        if (locked != "0")
        {
            throw new InvalidOperationException(Strings.Get("BootloaderAlreadyLocked"));
        }

        StagingProgress.Report(progress, Strings.Get("RebootingBootloader"));
        await AndroidToolService.RunAsync(files.ADBPath, cancellationToken, "-s", serial, "reboot", "bootloader");

        StagingProgress.Report(progress, Strings.Get("WaitingForFastboot"));
        var fastbootSerial = await WaitForFastbootAsync(files.FastbootPath, cancellationToken);
        await SendRelockRequestAsync(files.FastbootPath, fastbootSerial, progress, cancellationToken);
    }

    private static async Task SendRelockRequestAsync(string fastboot, string serial, IProgress<StagingUpdate>? progress, CancellationToken cancellationToken)
    {
        await RequireFastbootValueAsync(fastboot, serial, "unlocked", "yes", cancellationToken);

        StagingProgress.Report(progress, Strings.Get("SendingRelockRequest"));
        using var commandTimeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await AndroidToolService.RunAsync(fastboot, commandTimeout.Token, "-s", serial, "flashing", "lock");
    }

    private static async Task<string> GetPropertyAsync(string adb, string serial, string name, CancellationToken cancellationToken)
    {
        var output = await AndroidToolService.RunAsync(adb, cancellationToken, "-s", serial, "shell", "getprop", name);
        return AndroidToolService.Lines(output).FirstOrDefault() ?? string.Empty;
    }

    private static async Task<string> WaitForFastbootAsync(string fastboot, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(90));

        try
        {
            while (true)
            {
                var devices = await GetFastbootDevicesAsync(fastboot, timeout.Token);

                if (devices.Length == 1)
                {
                    return devices[0];
                }

                if (devices.Length > 0)
                {
                    throw new InvalidOperationException(Strings.Get("FastbootPhoneChanged"));
                }

                await Task.Delay(TimeSpan.FromSeconds(1), timeout.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException(Strings.Get("FastbootTimeout"));
        }
    }

    private static async Task<string[]> GetFastbootDevicesAsync(string fastboot, CancellationToken cancellationToken)
    {
        var output = await AndroidToolService.RunAsync(fastboot, cancellationToken, "devices");

        return
        [
            .. AndroidToolService.Lines(output)
                .Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(fields => fields.Length >= 2 && fields[1].Equals("fastboot", StringComparison.OrdinalIgnoreCase))
                .Select(fields => fields[0])
        ];
    }

    private static async Task RequireFastbootValueAsync(string fastboot, string serial, string key, string value, CancellationToken cancellationToken)
    {
        var output = await AndroidToolService.RunAsync(fastboot, cancellationToken, "-s", serial, "getvar", key);
        var lines = AndroidToolService.Lines(output);

        if (lines.Contains($"{key}: {value}", StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        // The G3 Plus BootROM implements `getvar unlocked` but returns an empty value.
        if (key == "unlocked" && lines.Contains("unlocked:", StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        throw new InvalidOperationException(Strings.Format("UnexpectedFastbootValue", key));
    }
}
