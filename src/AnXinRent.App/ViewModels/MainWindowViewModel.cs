using System.Collections.ObjectModel;
using System.Windows.Input;

namespace AnXinRent.App.ViewModels;

public sealed record NavigationItem(string Title, bool IsReady);

public sealed class MainWindowViewModel : ObservableViewModel
{
    private readonly DashboardPageViewModel _dashboardPage;
    private readonly LandlordProfilesPageViewModel _landlordProfilesPage;
    private readonly PropertiesPageViewModel _propertiesPage;
    private readonly TenantsPageViewModel _tenantsPage;
    private readonly ContractsPageViewModel _contractsPage;
    private readonly BillingPageViewModel _billingPage;
    private readonly ReceiptsPageViewModel _receiptsPage;
    private readonly SearchPageViewModel _searchPage;
    private readonly DataToolsPageViewModel _dataToolsPage;
    private readonly OperationsPageViewModel _operationsPage;
    private readonly AttachmentsPageViewModel _attachmentsPage;
    private readonly SettingsPageViewModel _settingsPage;
    private readonly StatisticsPageViewModel _statisticsPage;
    private object _currentPage;
    private string _currentPageTitle = "首页";
    private string _statusMessage = "首页已经可用。请先进入“房东资料”建立收据抬头，再录入房源。";

    public MainWindowViewModel(DashboardPageViewModel dashboardPage, LandlordProfilesPageViewModel landlordProfilesPage, PropertiesPageViewModel propertiesPage, TenantsPageViewModel tenantsPage, ContractsPageViewModel contractsPage, BillingPageViewModel billingPage, ReceiptsPageViewModel receiptsPage, SearchPageViewModel searchPage, DataToolsPageViewModel dataToolsPage, OperationsPageViewModel operationsPage, AttachmentsPageViewModel attachmentsPage, StatisticsPageViewModel statisticsPage, SettingsPageViewModel settingsPage)
    {
        _dashboardPage=dashboardPage;
        _landlordProfilesPage = landlordProfilesPage;
        _propertiesPage = propertiesPage;
        _tenantsPage = tenantsPage;
        _contractsPage = contractsPage;
        _billingPage = billingPage;
        _receiptsPage = receiptsPage;
        _searchPage=searchPage;_dataToolsPage=dataToolsPage;
        _operationsPage=operationsPage;
        _attachmentsPage=attachmentsPage;
        _settingsPage=settingsPage;
        _statisticsPage=statisticsPage;
        _currentPage = _dashboardPage;
        NavigateCommand = new AsyncRelayCommand(NavigateAsync);
        SearchCommand = new RelayCommand(_ => OpenSearch());
        RegisterPaymentCommand = new AsyncRelayCommand(_ => OpenBillingAsync());
        AddFirstPropertyCommand = new AsyncRelayCommand(_ => OpenLandlordsAsync("录入房源前，请先确认房东资料。"));
        StartWizardCommand = new AsyncRelayCommand(_ => OpenLandlordsAsync("首次使用从房东资料开始，保存后再录入房源。"));
    }

    public string Greeting => $"晚上好，今天是 {DateTime.Today:yyyy年M月d日}";

    public object CurrentPage
    {
        get => _currentPage;
        private set => SetField(ref _currentPage, value);
    }

    public string CurrentPageTitle
    {
        get => _currentPageTitle;
        private set => SetField(ref _currentPageTitle, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetField(ref _statusMessage, value);
    }

    public ICommand NavigateCommand { get; }
    public ICommand SearchCommand { get; }
    public ICommand RegisterPaymentCommand { get; }
    public ICommand AddFirstPropertyCommand { get; }
    public ICommand StartWizardCommand { get; }

    public ObservableCollection<NavigationItem> NavigationItems { get; } =
    [
        new("首页", true),
        new("房东资料", true),
        new("房源", true),
        new("租客", true),
        new("合同", true),
        new("账单收款", true),
        new("收据打印", true),
        new("水电抄表", true),
        new("维修记录", true),
        new("催租", true),
        new("退租结算", true),
        new("附件资料", true),
        new("统计报表", true),
        new("数据导出", true),
        new("设置", true),
    ];

    private async Task NavigateAsync(object? parameter)
    {
        if (parameter is not NavigationItem item)
        {
            return;
        }

        CurrentPageTitle = item.Title;
        if (item.Title == "首页")
        {
            CurrentPage = _dashboardPage;
            StatusMessage = "已返回首页。当前数字会在房源、合同和收款功能接入后自动更新。";
            await _dashboardPage.RefreshAsync();return;
        }

        if (item.Title == "房东资料")
        {
            CurrentPage = _landlordProfilesPage;
            StatusMessage = "房东资料已经可以真实保存；默认房东将用于新房源和收据抬头。";
            await _landlordProfilesPage.RefreshAsync();
            return;
        }

        if (item.Title == "房源")
        {
            CurrentPage = _propertiesPage;
            StatusMessage = "房源资料会真实保存到这台电脑；支持整租、合租和归档。";
            await _propertiesPage.RefreshAsync();
            return;
        }

        if (item.Title == "租客")
        {
            CurrentPage = _tenantsPage; StatusMessage = "租客资料会真实保存；证件号码只脱敏显示。";
            await _tenantsPage.RefreshAsync(); return;
        }

        if (item.Title == "合同")
        {
            CurrentPage = _contractsPage; StatusMessage = "合同会检查房间和日期冲突；草稿不会占用房间。";
            await _contractsPage.RefreshAsync(); return;
        }

        if (item.Title == "账单收款")
        {
            await OpenBillingAsync(); return;
        }
        if(item.Title=="收据打印")
        {
            CurrentPageTitle="收据打印";CurrentPage=_receiptsPage;StatusMessage="收据使用收款确认时的资料快照；补打不会新增收款。";await _receiptsPage.RefreshAsync();return;
        }
        if(item.Title=="数据导出")
        {
            CurrentPageTitle="数据导出与备份";CurrentPage=_dataToolsPage;StatusMessage="Excel 用于查看；完整备份可恢复全部本地资料和附件。";return;
        }
        if(item.Title=="附件资料"){CurrentPageTitle="附件资料";CurrentPage=_attachmentsPage;StatusMessage="附件会复制到本地受管理目录，并随完整备份一起保存。";await _attachmentsPage.RefreshAsync();return;}
        if(item.Title=="统计报表"){CurrentPageTitle="统计报表";CurrentPage=_statisticsPage;StatusMessage="汇总近 12 个月收款、房源未收和维修费用。";await _statisticsPage.RefreshAsync();return;}
        if(item.Title=="设置"){CurrentPageTitle="设置";CurrentPage=_settingsPage;StatusMessage="可设置启动密码、大字体和第二备份位置。";await _settingsPage.LoadAsync();return;}
        var operationsTab=item.Title switch{"水电抄表"=>0,"维修记录"=>1,"催租"=>2,"退租结算"=>3,_=>-1};
        if(operationsTab>=0){CurrentPageTitle=item.Title;CurrentPage=_operationsPage;_operationsPage.SelectedTabIndex=operationsTab;StatusMessage="水电、维修、催租和退租资料都与发生时的合同关联，退租后历史仍会保留。";await _operationsPage.RefreshAsync();return;}

        CurrentPage = new PlaceholderPageViewModel(
            item.Title,
            $"“{item.Title}”正在按开发计划实现，当前不会保存任何资料。已经完成的页面会在左侧明确标记。" );
        StatusMessage = $"“{item.Title}”尚未完成。您现在可以使用首页和房东资料。";
    }

    private void ShowDevelopingMessage(string feature)
    {
        StatusMessage = $"“{feature}”尚未开发完成，当前不会保存任何资料。";
    }

    private async Task OpenBillingAsync()
    {
        CurrentPageTitle="账单收款";CurrentPage=_billingPage;StatusMessage="账单与收款会真实保存；多收金额单独记为多收款，撤销后余额自动恢复。";await _billingPage.RefreshAsync();
    }
    private void OpenSearch(){CurrentPageTitle="搜索";CurrentPage=_searchPage;StatusMessage="可搜索房源、租客、合同和账单；身份证号码不会参与模糊搜索。";}

    private async Task OpenLandlordsAsync(string message)
    {
        CurrentPageTitle = "房东资料";
        CurrentPage = _landlordProfilesPage;
        StatusMessage = message;
        await _landlordProfilesPage.RefreshAsync();
    }
}
