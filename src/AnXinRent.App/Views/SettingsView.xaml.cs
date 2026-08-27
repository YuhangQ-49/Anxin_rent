using System.Windows;
using System.Windows.Controls;
using AnXinRent.App.ViewModels;

namespace AnXinRent.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();
    private async void SetPassword_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsPageViewModel vm) await vm.SetPasswordAsync(CurrentPassword.Password, NewPassword.Password, ConfirmPassword.Password);
        NewPassword.Clear(); ConfirmPassword.Clear();
    }
    private async void DisablePassword_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsPageViewModel vm) await vm.DisablePasswordAsync(CurrentPassword.Password);
        CurrentPassword.Clear();
    }
}
