using System.Collections.ObjectModel;
using AnXinRent.Application.Dashboard;

namespace AnXinRent.App.ViewModels;

public sealed class DashboardPageViewModel : ObservableViewModel
{
    private readonly IDashboardService _service;private string _taskTitle="正在读取今日事项…",_taskHint="";
    public DashboardPageViewModel(IDashboardService service){_service=service;}
    public ObservableCollection<DashboardMetric> Metrics { get; } = [];
    public string TaskTitle{get=>_taskTitle;private set=>SetField(ref _taskTitle,value);}public string TaskHint{get=>_taskHint;private set=>SetField(ref _taskHint,value);}
    public async Task RefreshAsync(){try{var x=await _service.GetAsync(DateOnly.FromDateTime(DateTime.Today));Metrics.Clear();Metrics.Add(new("本月应收",$"¥{x.MonthDueCents/100m:N2}","本月应交的房租","#1976A3"));Metrics.Add(new("本月已收",$"¥{x.MonthReceivedCents/100m:N2}","本月实际收到","#238A77"));Metrics.Add(new("当前欠款",$"¥{x.OutstandingCents/100m:N2}","所有还没收回的款项","#D97745"));Metrics.Add(new("空置单元",x.VacantUnits.ToString(),"整套或合租房间","#6B7280"));TaskTitle=x.OverdueBills+x.ContractsExpiringSoon==0?"今天没有待办事项":$"{x.OverdueBills} 张逾期账单，{x.ContractsExpiringSoon} 份合同即将到期";TaskHint=x.OverdueBills+x.ContractsExpiringSoon==0?"账单与合同都在正常范围内。":"请进入账单收款或合同页面查看详情。";}catch{TaskTitle="首页数据暂时读取失败";TaskHint="其他页面仍可使用，请稍后返回首页重试。";}}
}
