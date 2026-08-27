using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using AnXinRent.App.Services;
using AnXinRent.Application.Landlords;
using AnXinRent.Application.Properties;

namespace AnXinRent.App.ViewModels;

public sealed class PropertiesPageViewModel : ObservableViewModel
{
    private readonly IPropertyService _properties;
    private readonly ILandlordProfileService _landlords;
    private readonly IDialogService _dialogs;
    private PropertyDto? _selectedProperty;
    private LandlordProfileDto? _selectedLandlord;
    private string _name = string.Empty;
    private string _address = string.Empty;
    private bool _isSharedRental;
    private string _roomNames = string.Empty;
    private string _monthlyRentYuan = string.Empty;
    private string _depositYuan = string.Empty;
    private bool _includeArchived;
    private bool _isBusy;
    private string _statusMessage = "新增房源前，请先选择房东并填写房源名称和地址。";

    public PropertiesPageViewModel(IPropertyService properties, ILandlordProfileService landlords, IDialogService dialogs)
    {
        _properties = properties;
        _landlords = landlords;
        _dialogs = dialogs;
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync());
        NewCommand = new RelayCommand(_ => BeginNew());
        SaveCommand = new AsyncRelayCommand(_ => SaveAsync(), _ => CanSave);
        ArchiveCommand = new AsyncRelayCommand(_ => ArchiveAsync(), _ => CanArchive);
    }

    public ObservableCollection<PropertyDto> Properties { get; } = [];
    public ObservableCollection<LandlordProfileDto> Landlords { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand NewCommand { get; }
    public AsyncRelayCommand SaveCommand { get; }
    public AsyncRelayCommand ArchiveCommand { get; }

    public PropertyDto? SelectedProperty
    {
        get => _selectedProperty;
        set
        {
            if (!SetField(ref _selectedProperty, value)) return;
            if (value is not null)
            {
                SelectedLandlord = Landlords.FirstOrDefault(x => x.Id == value.LandlordProfileId);
                Name = value.Name;
                Address = value.Address;
                IsSharedRental = value.IsSharedRental;
                RoomNames = value.IsSharedRental ? string.Join(Environment.NewLine, value.Units.Select(unit => unit.Name)) : string.Empty;
                MonthlyRentYuan = value.Units.Count == 0 ? string.Empty : (value.Units[0].MonthlyRentCents / 100m).ToString("0.##");
                DepositYuan = value.Units.Count == 0 ? string.Empty : (value.Units[0].DepositCents / 100m).ToString("0.##");
                StatusMessage = value.IsArchived ? "这套房源已归档，仅供查看历史。" : "正在编辑这套房源。";
            }
            RaiseCommandStates();
        }
    }

    public LandlordProfileDto? SelectedLandlord { get => _selectedLandlord; set { if (SetField(ref _selectedLandlord, value)) RaiseCommandStates(); } }
    public string Name { get => _name; set { if (SetField(ref _name, value)) RaiseCommandStates(); } }
    public string Address { get => _address; set { if (SetField(ref _address, value)) RaiseCommandStates(); } }
    public bool IsSharedRental { get => _isSharedRental; set { if (SetField(ref _isSharedRental, value)) RaisePropertyChanged(nameof(RoomNamesVisibility)); } }
    public string RoomNames { get => _roomNames; set => SetField(ref _roomNames, value); }
    public string MonthlyRentYuan { get => _monthlyRentYuan; set => SetField(ref _monthlyRentYuan, value); }
    public string DepositYuan { get => _depositYuan; set => SetField(ref _depositYuan, value); }
    public System.Windows.Visibility RoomNamesVisibility => IsSharedRental ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    public bool IncludeArchived { get => _includeArchived; set { if (SetField(ref _includeArchived, value)) RefreshCommand.Execute(null); } }
    public bool IsBusy { get => _isBusy; private set { if (SetField(ref _isBusy, value)) RaiseCommandStates(); } }
    public string StatusMessage { get => _statusMessage; private set => SetField(ref _statusMessage, value); }
    public bool CanSave => !IsBusy && SelectedLandlord is not null && !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Address) && (SelectedProperty is null || !SelectedProperty.IsArchived);
    public bool CanArchive => !IsBusy && SelectedProperty is { IsArchived: false };

    public async Task RefreshAsync()
    {
        await RunAsync(async () =>
        {
            var selectedId = SelectedProperty?.Id;
            var owners = await _landlords.ListAsync(includeInactive: false);
            Landlords.Clear(); foreach (var owner in owners) Landlords.Add(owner);
            var items = await _properties.ListAsync(IncludeArchived);
            Properties.Clear(); foreach (var item in items) Properties.Add(item);
            SelectedProperty = Properties.FirstOrDefault(item => item.Id == selectedId) ?? Properties.FirstOrDefault();
            if (SelectedProperty is null) BeginNew();
            StatusMessage = Properties.Count == 0 ? "还没有房源，请在右侧录入第一套。" : $"已读取 {Properties.Count} 套房源。";
        });
    }

    private void BeginNew()
    {
        SelectedProperty = null;
        SelectedLandlord = Landlords.FirstOrDefault(owner => owner.IsDefault) ?? Landlords.FirstOrDefault();
        Name = Address = RoomNames = MonthlyRentYuan = DepositYuan = string.Empty;
        IsSharedRental = false;
        StatusMessage = Landlords.Count == 0 ? "请先到“房东资料”新增一份房东资料。" : "正在新增房源。";
        RaiseCommandStates();
    }

    private async Task SaveAsync()
    {
        await RunAsync(async () =>
        {
            var rent = ParseMoney(MonthlyRentYuan, "月租金");
            var deposit = ParseMoney(DepositYuan, "押金", allowEmpty: true);
            var rooms = RoomNames.Split(['\r', '\n', '，', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var saved = await _properties.SaveAsync(new SavePropertyRequest(
                SelectedProperty?.Id, SelectedLandlord!.Id, Name, Address, IsSharedRental, rooms, rent, deposit));
            await ReloadAndSelectAsync(saved.Id);
            StatusMessage = "房源已保存。关闭软件再打开，资料仍会保留。";
        });
    }

    private async Task ArchiveAsync()
    {
        var item = SelectedProperty;
        if (item is null || !_dialogs.Confirm($"确定归档“{item.Name}”吗？\n\n历史资料会保留，但新增合同时不再显示。", "归档房源")) return;
        await RunAsync(async () => { await _properties.ArchiveAsync(item.Id); await RefreshAsync(); StatusMessage = $"“{item.Name}”已归档。"; });
    }

    private async Task ReloadAndSelectAsync(Guid id)
    {
        var items = await _properties.ListAsync(IncludeArchived);
        Properties.Clear(); foreach (var item in items) Properties.Add(item);
        SelectedProperty = Properties.FirstOrDefault(item => item.Id == id);
    }

    private static long ParseMoney(string text, string fieldName, bool allowEmpty = false)
    {
        if (allowEmpty && string.IsNullOrWhiteSpace(text)) return 0;
        if (!decimal.TryParse(text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out var value) || value < 0)
            throw new ArgumentException($"{fieldName}请输入正确的非负金额，例如 3500。");
        return checked((long)Math.Round(value * 100m, MidpointRounding.AwayFromZero));
    }

    private async Task RunAsync(Func<Task> action)
    {
        IsBusy = true;
        try { await action(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or OverflowException) { StatusMessage = ex.Message; }
        catch { StatusMessage = "操作没有完成，请重试；如果仍然失败，请导出诊断资料。"; }
        finally { IsBusy = false; }
    }

    private void RaiseCommandStates()
    {
        SaveCommand.RaiseCanExecuteChanged(); ArchiveCommand.RaiseCanExecuteChanged();
        RaisePropertyChanged(nameof(CanSave)); RaisePropertyChanged(nameof(CanArchive));
    }
}
