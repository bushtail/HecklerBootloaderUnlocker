using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using HecklerBootloaderUnlocker.Core.Constants;

namespace HecklerBootloaderUnlocker.Desktop.Views;

public partial class SDKLicenseWindow : Window
{
    public SDKLicenseWindow()
    {
        InitializeComponent();
    }

    private void OnDeny(object? sender, RoutedEventArgs e) => Close(false);

    private void OnAccept(object? sender, RoutedEventArgs e) => Close(true);

    private void OnLicense(object? sender, RoutedEventArgs e)
    {
        using var process = Process.Start(new ProcessStartInfo(AssetUrl.ANDROID_PLATFORM_TOOLS_LICENSE)
        {
            UseShellExecute = true
        });
    }
}
