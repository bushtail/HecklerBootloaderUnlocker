using Avalonia.Controls;
using Avalonia.Interactivity;

namespace HecklerBootloaderUnlocker.Desktop.Views;

public partial class DownloadModeInstructionsWindow : Window
{
    public DownloadModeInstructionsWindow()
    {
        InitializeComponent();
    }

    private void OnOk(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
