using System.Collections.ObjectModel;
using AnXinRent.Application.Dashboard;

namespace AnXinRent.App.ViewModels;

public sealed class MainWindowViewModel
{
    public string Greeting => $"晚上好，今天是 {DateTime.Today:yyyy年M月d日}";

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
}
