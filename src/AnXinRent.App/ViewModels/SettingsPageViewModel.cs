using System.Windows;
using System.Windows.Input;
using System.IO;
using AnXinRent.App.Services;
using AnXinRent.Application.Settings;

namespace AnXinRent.App.ViewModels;

public sealed class SettingsPageViewModel : ObservableViewModel
{
    private readonly IAppSettingsService _settings;
    private readonly IFileDialogService _files;
    private bool _hasPassword;
    private bool _largeFont;
    private string? _secondBackupDirectory;
    private string _status = "启动密码只防止他人直接打开软件，不会加密电脑中的数据文件。";

    public SettingsPageViewModel(IAppSettingsService settings, IFileDialogService files, string dataDirectory)
    {
        _settings = settings;
        _files = files;
        DataDirectory = dataDirectory;
        ChooseBackupFolderCommand = new AsyncRelayCommand(_ => ChooseBackupFolderAsync());
        ClearBackupFolderCommand = new AsyncRelayCommand(_ => ClearBackupFolderAsync());
    }

    public string DataDirectory { get; }
    public bool HasPassword { get => _hasPassword; private set => SetField(ref _hasPassword, value); }
    public bool LargeFont
    {
        get => _largeFont;
        set
        {
            if (!SetField(ref _largeFont, value)) return;
            _ = SaveLargeFontAsync(value);
        }
    }
    public string? SecondBackupDirectory { get => _secondBackupDirectory; private set => SetField(ref _secondBackupDirectory, value); }
    public string Status { get => _status; private set => SetField(ref _status, value); }
    public ICommand ChooseBackupFolderCommand { get; }
    public ICommand ClearBackupFolderCommand { get; }

    public async Task LoadAsync()
    {
        var current = await _settings.GetAsync();
        _hasPassword = current.HasPassword;
        _largeFont = current.LargeFont;
        _secondBackupDirectory = current.SecondBackupDirectory;
        RaisePropertyChanged(nameof(HasPassword));
        RaisePropertyChanged(nameof(LargeFont));
        RaisePropertyChanged(nameof(SecondBackupDirectory));
    }

    public async Task SetPasswordAsync(string currentPassword, string newPassword, string confirmation)
    {
        if (newPassword != confirmation) { Status = "两次输入的新密码不一致，请重新输入。"; return; }
        try
        {
            await _settings.SetPasswordAsync(currentPassword, newPassword);
            HasPassword = true;
            Status = "启动密码已保存，下次打开安心收租时生效。";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { Status = ex.Message; }
    }

    public async Task DisablePasswordAsync(string currentPassword)
    {
        try
        {
            await _settings.DisablePasswordAsync(currentPassword);
            HasPassword = false;
            Status = "启动密码已关闭。";
        }
        catch (InvalidOperationException ex) { Status = ex.Message; }
    }

    private async Task SaveLargeFontAsync(bool enabled)
    {
        await _settings.SetLargeFontAsync(enabled);
        if (System.Windows.Application.Current.MainWindow is not null) System.Windows.Application.Current.MainWindow.FontSize = enabled ? 18 : 15;
        Status = enabled ? "大字体已开启。" : "已恢复标准字体。";
    }

    private async Task ChooseBackupFolderAsync()
    {
        var folder = _files.ChooseFolder("选择第二备份位置（建议使用 U 盘或其他磁盘）");
        if (folder is null) return;
        try { await _settings.SetSecondBackupDirectoryAsync(folder); SecondBackupDirectory = folder; Status = "第二备份位置已保存，以后的每日自动备份会同时复制到这里。"; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { Status = $"不能使用这个位置：{ex.Message}"; }
    }

    private async Task ClearBackupFolderAsync()
    {
        await _settings.SetSecondBackupDirectoryAsync(null);
        SecondBackupDirectory = null;
        Status = "第二备份位置已清除，本机自动备份仍会继续。";
    }
}
