using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using HecklerBootloaderUnlocker.Core.Constants;
using HecklerBootloaderUnlocker.Core.Localization;
using HecklerBootloaderUnlocker.Core.Services;
using HecklerBootloaderUnlocker.Core.Models;

namespace HecklerBootloaderUnlocker.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly AssetStagingService _assetStagingService = new();
    private readonly RootService _rootService = new();

    private CancellationTokenSource? _operation;
    private long _operationId;
    private StagingResult? _files;
    private RootSession? _rootSession;
    private UnlockSession? _unlockSession;

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OnPrepareClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (SdkLicenseCheck.IsChecked != true)
            {
                StatusText.Text = Strings.Get("AcceptSdkFirst");
                return;
            }

            var includeMagisk = MagiskCheck.IsChecked == true;
            await RunAsync(async (progress, cancellationToken) =>
            {
                _files = await _assetStagingService.PrepareAsync(true, progress, cancellationToken, includeMagisk);
                _rootSession = null;
                _unlockSession = null;
                return Strings.Get(includeMagisk ? "ConnectUnlockedPhone" : "FilesReady");
            });
        }
        catch (Exception ex)
        {
            Trace.TraceError($"{nameof(OnPrepareClick)}: {ex}");
        }
    }

    private async void OnPreflightClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_files is not { } files)
            {
                return;
            }

            if (BackupCheck.IsChecked != true)
            {
                StatusText.Text = Strings.Get("ConfirmBackup");
                return;
            }

            await RunAsync(async (progress, cancellationToken) =>
            {
                _unlockSession = await UnlockService.PreflightAsync(files, progress, cancellationToken);
                return Strings.Get("StockPartitionsMatch");
            }, initialMessage: Strings.Get("CheckingConnectedPhone"));
        }
        catch (Exception ex)
        {
            Trace.TraceError($"{nameof(OnPreflightClick)}: {ex}");
        }
    }

    private async void OnUnlockClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_unlockSession is not { } session || BackupCheck.IsChecked != true)
            {
                return;
            }

            await RunAsync(async (progress, cancellationToken) =>
            {
                var log = await UnlockService.UnlockAsync(session, progress, cancellationToken);
                _unlockSession = null;
                return Strings.Format("PayloadSent", log);
            }, initialMessage: Strings.Get("PowerOffAgain"));
        }
        catch (Exception ex)
        {
            Trace.TraceError($"{nameof(OnUnlockClick)}: {ex}");
        }
    }

    private async void OnSendClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_files is not { } files)
            {
                return;
            }

            await RunAsync(async (progress, cancellationToken) =>
            {
                _rootSession = await RootService.StageAsync(files, progress, cancellationToken);
                return Strings.Get("PatchBootInstructions");
            });
        }
        catch (Exception ex)
        {
            Trace.TraceError($"{nameof(OnSendClick)}: {ex}");
            StatusText.Text = ex.Message;
        }
    }

    private async void OnFlashClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_rootSession is not { } session)
            {
                return;
            }

            await RunAsync(async (progress, cancellationToken) =>
            {
                await _rootService.FlashAsync(session, progress, cancellationToken);
                _rootSession = null;
                return Strings.Get("PhoneRebooting");
            }, canCancel: false);
        }
        catch (Exception ex)
        {
            Trace.TraceError($"{nameof(OnFlashClick)}: {ex}");
            StatusText.Text = ex.Message;
        }
    }

    private async Task RunAsync(Func<IProgress<StagingUpdate>, CancellationToken, Task<string>> action, bool canCancel = true, string? initialMessage = null)
    {
        if (_operation is not null)
        {
            return;
        }

        using var operation = new CancellationTokenSource();
        var operationId = ++_operationId;
        _operation = operation;
        PrepareButton.IsEnabled = false;
        MagiskCheck.IsEnabled = false;
        SdkLicenseCheck.IsEnabled = false;
        SendButton.IsEnabled = false;
        FlashButton.IsEnabled = false;
        PreflightButton.IsEnabled = false;
        UnlockButton.IsEnabled = false;
        DriverButton.IsEnabled = false;
        AdvancedButton.IsEnabled = false;
        CancelButton.IsEnabled = canCancel;
        ProgressBar.IsVisible = true;
        ProgressBar.IsIndeterminate = true;
        StatusText.Text = initialMessage ?? Strings.Get("Working");

        var progress = new Progress<StagingUpdate>(update =>
        {
            if (_operationId != operationId)
            {
                return;
            }

            StatusText.Text = update.Message;
            ProgressBar.IsIndeterminate = update.Percent is null;
            ProgressBar.Value = Math.Clamp(update.Percent ?? 0, 0, 100);
        });

        try
        {
            StatusText.Text = await action(progress, operation.Token);
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested)
        {
            StatusText.Text = Strings.Get("Cancelled");
        }
        catch (Exception exception)
        {
            Trace.TraceError($"{nameof(RunAsync)}: {exception}");
            StatusText.Text = exception.Message;
        }
        finally
        {
            _operation = null;
            ProgressBar.IsVisible = false;
            CancelButton.IsEnabled = false;
            PrepareButton.IsEnabled = true;
            MagiskCheck.IsEnabled = true;
            SdkLicenseCheck.IsEnabled = true;
            RootActions.IsVisible = _files?.MajiskAPKPath is not null;
            SendButton.IsEnabled = RootActions.IsVisible;
            FlashButton.IsEnabled = _rootSession is not null;
            UnlockActions.IsVisible = _files?.SPDDumpPath is not null;
            PreflightButton.IsEnabled = UnlockActions.IsVisible;
            UnlockButton.IsEnabled = _unlockSession is not null;
            DriverButton.IsEnabled = _files?.DriverArchivePath is not null;
            AdvancedButton.IsEnabled = true;
        }
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => _operation?.Cancel();

    private void OnReadLicenseClick(object? sender, RoutedEventArgs e) => Open(AssetUrl.ANDROID_PLATFORM_TOOLS_LICENSE);

    private void OnDriverClick(object? sender, RoutedEventArgs e)
    {
        if (_files?.DriverArchivePath is { } path)
        {
            Open(path);
        }
    }

    private void OnOpenFolderClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(AssetStagingService.DefaultRoot);
            Open(AssetStagingService.DefaultRoot);
        }
        catch (Exception exception)
        {
            Trace.TraceError($"{nameof(OnOpenFolderClick)}: {exception}");
            StatusText.Text = exception.Message;
        }
    }

    private async void OnAdvancedSettingsClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            await new AdvancedSettingsWindow(_files).ShowDialog(this);
        }
        catch (Exception exception)
        {
            Trace.TraceError($"{nameof(OnAdvancedSettingsClick)}: {exception}");
            StatusText.Text = exception.Message;
        }
    }

    private void Open(string path)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            Trace.TraceError($"{nameof(Open)}: {exception}");
            StatusText.Text = exception.Message;
        }
    }
}
