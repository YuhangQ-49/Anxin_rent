using System.Windows;

namespace AnXinRent.App.Services;

public sealed class WpfDialogService : IDialogService
{
    public bool Confirm(string message, string title) => MessageBox.Show(
        message,
        title,
        MessageBoxButton.YesNo,
        MessageBoxImage.Warning,
        MessageBoxResult.No) == MessageBoxResult.Yes;
}
