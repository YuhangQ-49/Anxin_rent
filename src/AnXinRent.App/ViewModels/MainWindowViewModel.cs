using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using AnXinRent.Application.Dashboard;

namespace AnXinRent.App.ViewModels;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private string _currentPageTitle = "首页";
    private string _statusMessage = "当前是开发中的首个可运行版本：首页展示已经完成，资料录入和收款操作正在继续开发。";

    public MainWindowViewModel()
    {
        NavigateCommand = new RelayCommand(Navigate);
        SearchCommand = new RelayCommand(_ => ShowDevelopingMessage("搜索"));
        RegisterPaymentCommand = new RelayCommand(_ => ShowDevelopingMessage("登记收款"));
        AddFirstPropertyCommand = new RelayCommand(_ => OpenNextStep("房源", "录入第一套房"));
        StartWizardCommand = new RelayCommand(_ => OpenNextStep("房源", "首次使用向导"));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Greeting => $"晚上好，今天是 {DateTime.Today:yyyy年M月d日}";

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

    public ObservableCollection<DashboardMetric> Metrics { get; } =
    [
        new("本月应收", "¥0.00", "本月应交的全部款项", "#1976A3"),
        new("本月已收", "¥0.00", "本月实际收到", "#238A77"),
        new("当前欠款", "¥0.00", "所有还没收回的款项", "#D97745"),
        new("空置单元", "0", "整套或合租房间", "#6B7280"),
    ];

    public ObservableCollection<string> NavigationItems { get; } =
    [
        "首页", "房源", "租客", "合同", "账单收款", "收据打印", "数据导出", "设置"
    ];

    private void Navigate(object? parameter)
    {
        var page = parameter as string ?? "首页";
        CurrentPageTitle = page;
        StatusMessage = page == "首页"
            ? "已返回首页。当前开发版本可查看首页；其他业务页面会按开发计划逐步接入。"
            : $"已选择“{page}”。这个业务页面尚未开发完成，当前不能录入或修改正式资料。";
    }

    private void ShowDevelopingMessage(string feature)
    {
        StatusMessage = $"“{feature}”尚未开发完成，当前按钮只用于说明入口位置，不会保存任何资料。";
    }

    private void OpenNextStep(string page, string feature)
    {
        CurrentPageTitle = page;
        StatusMessage = $"已选择“{feature}”。房东和房源录入是接下来正在开发的功能，当前版本还不能保存资料。";
    }

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
