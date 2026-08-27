using System.Collections.ObjectModel;
using System.Windows.Input;
using AnXinRent.App.Services;
using AnXinRent.Application.Landlords;

namespace AnXinRent.App.ViewModels;

public sealed class LandlordProfilesPageViewModel : ObservableViewModel
{
    private readonly ILandlordProfileService _service;
    private readonly IDialogService _dialogService;
    private LandlordProfileDto? _selectedProfile;
    private string _name = string.Empty;
    private string _phone = string.Empty;
    private string _receiptTitle = string.Empty;
    private bool _makeDefault;
    private bool _includeInactive = true;
    private bool _isBusy;
    private string _statusMessage = "先建立至少一份房东资料，房源和收据将使用这里的名称。";

    public LandlordProfilesPageViewModel(
        ILandlordProfileService service,
        IDialogService dialogService)
    {
        _service = service;
        _dialogService = dialogService;
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync());
        NewCommand = new RelayCommand(_ => BeginNew());
        SaveCommand = new AsyncRelayCommand(_ => SaveAsync(), _ => CanSave);
        SetDefaultCommand = new AsyncRelayCommand(_ => SetDefaultAsync(), _ => CanEditSelected);
        DeactivateCommand = new AsyncRelayCommand(_ => DeactivateAsync(), _ => CanEditSelected);
    }

    public ObservableCollection<LandlordProfileDto> Profiles { get; } = [];

    public LandlordProfileDto? SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            if (!SetField(ref _selectedProfile, value))
            {
                return;
            }

            if (value is not null)
            {
                Name = value.Name;
                Phone = value.Phone ?? string.Empty;
                ReceiptTitle = value.ReceiptTitle ?? string.Empty;
                MakeDefault = value.IsDefault;
                StatusMessage = value.IsActive
                    ? "正在编辑这份房东资料。"
                    : "这份资料已停用，仅供查看历史记录。";
            }

            RaiseCommandStates();
        }
    }

    public string Name
    {
        get => _name;
        set
        {
            if (SetField(ref _name, value))
            {
                RaiseCommandStates();
            }
        }
    }

    public string Phone
    {
        get => _phone;
        set => SetField(ref _phone, value);
    }

    public string ReceiptTitle
    {
        get => _receiptTitle;
        set => SetField(ref _receiptTitle, value);
    }

    public bool MakeDefault
    {
        get => _makeDefault;
        set => SetField(ref _makeDefault, value);
    }

    public bool IncludeInactive
    {
        get => _includeInactive;
        set
        {
            if (SetField(ref _includeInactive, value))
            {
                RefreshCommand.Execute(null);
            }
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetField(ref _isBusy, value))
            {
                RaiseCommandStates();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetField(ref _statusMessage, value);
    }

    public bool CanSave => !IsBusy
        && !string.IsNullOrWhiteSpace(Name)
        && (SelectedProfile is null || SelectedProfile.IsActive);

    public bool CanEditSelected => !IsBusy && SelectedProfile is { IsActive: true };

    public ICommand RefreshCommand { get; }
    public ICommand NewCommand { get; }
    public AsyncRelayCommand SaveCommand { get; }
    public AsyncRelayCommand SetDefaultCommand { get; }
    public AsyncRelayCommand DeactivateCommand { get; }

    public async Task RefreshAsync()
    {
        await RunAsync(async () =>
        {
            var selectedId = SelectedProfile?.Id;
            var profiles = await _service.ListAsync(IncludeInactive);
            Profiles.Clear();
            foreach (var profile in profiles)
            {
                Profiles.Add(profile);
            }

            SelectedProfile = Profiles.FirstOrDefault(profile => profile.Id == selectedId)
                ?? Profiles.FirstOrDefault();
            StatusMessage = Profiles.Count == 0
                ? "还没有房东资料，请在右侧填写后保存。"
                : $"已读取 {Profiles.Count} 份房东资料。";
        });
    }

    private void BeginNew()
    {
        SelectedProfile = null;
        Name = string.Empty;
        Phone = string.Empty;
        ReceiptTitle = string.Empty;
        MakeDefault = Profiles.All(profile => !profile.IsActive);
        StatusMessage = "正在新增房东资料，填写名称后即可保存。";
    }

    private async Task SaveAsync()
    {
        await RunAsync(async () =>
        {
            var saved = await _service.SaveAsync(new SaveLandlordProfileRequest(
                SelectedProfile?.Id,
                Name,
                Phone,
                ReceiptTitle,
                MakeDefault));
            await ReloadAndSelectAsync(saved.Id);
            StatusMessage = "房东资料已保存。关闭软件再打开，资料仍会保留。";
        });
    }

    private async Task SetDefaultAsync()
    {
        var profile = SelectedProfile;
        if (profile is null)
        {
            return;
        }

        await RunAsync(async () =>
        {
            await _service.SetDefaultAsync(profile.Id);
            await ReloadAndSelectAsync(profile.Id);
            StatusMessage = $"“{profile.Name}”已设为默认房东。";
        });
    }

    private async Task DeactivateAsync()
    {
        var profile = SelectedProfile;
        if (profile is null || !_dialogService.Confirm(
                $"确定停用“{profile.Name}”吗？\n\n历史资料仍会保留，但新房源不能再选择它。",
                "停用房东资料"))
        {
            return;
        }

        await RunAsync(async () =>
        {
            await _service.DeactivateAsync(profile.Id);
            await ReloadAndSelectAsync(profile.Id);
            StatusMessage = $"“{profile.Name}”已停用，历史资料仍然保留。";
        });
    }

    private async Task ReloadAndSelectAsync(Guid selectedId)
    {
        var profiles = await _service.ListAsync(IncludeInactive);
        Profiles.Clear();
        foreach (var item in profiles)
        {
            Profiles.Add(item);
        }

        SelectedProfile = Profiles.FirstOrDefault(profile => profile.Id == selectedId);
    }

    private async Task RunAsync(Func<Task> action)
    {
        IsBusy = true;
        try
        {
            await action();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            StatusMessage = exception.Message;
        }
        catch (Exception)
        {
            StatusMessage = "操作没有完成。请稍后重试；如果仍然失败，请导出诊断资料。";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void RaiseCommandStates()
    {
        SaveCommand.RaiseCanExecuteChanged();
        SetDefaultCommand.RaiseCanExecuteChanged();
        DeactivateCommand.RaiseCanExecuteChanged();
        RaisePropertyChanged(nameof(CanSave));
        RaisePropertyChanged(nameof(CanEditSelected));
    }
}
