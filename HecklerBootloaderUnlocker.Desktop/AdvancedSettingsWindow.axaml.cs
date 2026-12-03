using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using HecklerBootloaderUnlocker.Core.Localization;
using HecklerBootloaderUnlocker.Core.Services;
using HecklerBootloaderUnlocker.Core.Staging;

namespace HecklerBootloaderUnlocker.Program;

public partial class AdvancedSettingsWindow : Window
{
    private readonly StagingResult? _files;
    private bool _running;
    private bool _stockFirmwareRestored;

    public AdvancedSettingsWindow(StagingResult? files)
    {
        _files = files;
        InitializeComponent();

        if (_files is not null)
        {
            StatusText.Text = Strings.Get("RelockReady");
        }
    }

    private void OnRelockConfirmationClick(object? sender, RoutedEventArgs e)
    {
        RestoreButton.IsEnabled = !_running && _files is not null && RelockConfirmation.IsChecked == true;
        RelockButton.IsEnabled = RestoreButton.IsEnabled && _stockFirmwareRestored;
    }

    private async void OnRestoreClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_running || _files is null || RelockConfirmation.IsChecked != true)
            {
                return;
            }

            SetRunning(true);
            StatusText.Text = Strings.Get("PreparingStockRecovery");
            await StockRecoveryService.RestoreAsync(_files.Root, new Progress<StagingUpdate>(update => StatusText.Text = update.Message), CancellationToken.None);
            _stockFirmwareRestored = true;
            StatusText.Text = Strings.Get("StockRecoveryComplete");
        }
        catch (Exception exception)
        {
            Trace.TraceError($"{nameof(OnRestoreClick)}: {exception}");
            StatusText.Text = exception.Message;
        }
        finally
        {
            SetRunning(false);
        }
    }

    private async void OnRelockClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_running || _files is null || RelockConfirmation.IsChecked != true)
            {
                return;
            }

            SetRunning(true);
            StatusText.Text = Strings.Get("CheckingRelockPhone");
            await RelockService.RelockAsync(_files, _stockFirmwareRestored, new Progress<StagingUpdate>(update => StatusText.Text = update.Message), CancellationToken.None);
            StatusText.Text = Strings.Get("ConfirmRelockOnPhone");
        }
        catch (Exception exception)
        {
            Trace.TraceError($"{nameof(OnRelockClick)}: {exception}");
            StatusText.Text = exception.Message;
        }
        finally
        {
            SetRunning(false);
        }
    }

    private void SetRunning(bool running)
    {
        _running = running;
        ProgressBar.IsVisible = running;
        RelockConfirmation.IsEnabled = !running;
        RestoreButton.IsEnabled = !running && _files is not null && RelockConfirmation.IsChecked == true;
        RelockButton.IsEnabled = RestoreButton.IsEnabled && _stockFirmwareRestored;
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_running)
        {
            e.Cancel = true;
        }
    }
}
