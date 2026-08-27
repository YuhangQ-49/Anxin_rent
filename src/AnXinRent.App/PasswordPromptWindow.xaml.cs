using System.Windows;
using System.Windows.Input;
using AnXinRent.Application.Settings;

namespace AnXinRent.App;

public partial class PasswordPromptWindow : Window
{
    private readonly IAppSettingsService _settings;
    private bool _resetArmed;
    public PasswordPromptWindow(IAppSettingsService settings) { _settings = settings; InitializeComponent(); Loaded += (_, _) => PasswordInput.Focus(); }
    private async void Login_Click(object sender, RoutedEventArgs e) => await TryLoginAsync();
    private async void PasswordInput_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) await TryLoginAsync(); }
    private async Task TryLoginAsync()
    {
        if (await _settings.VerifyPasswordAsync(PasswordInput.Password)) { DialogResult = true; return; }
        MessageText.Text = "密码不正确，请重新输入。"; PasswordInput.Clear(); PasswordInput.Focus();
    }
    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (!_resetArmed) { _resetArmed = true; MessageText.Text = "再次点击“忘记密码”将清除这台电脑上的启动密码，不会删除业务资料。"; return; }
        await _settings.ResetPasswordOnThisComputerAsync(); DialogResult = true;
    }
}
