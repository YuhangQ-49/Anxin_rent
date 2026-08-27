using System.Collections.ObjectModel;
using AnXinRent.Application.Statistics;

namespace AnXinRent.App.ViewModels;

public sealed class StatisticsPageViewModel(IStatisticsService service):ObservableViewModel
{
 private string _month="¥0.00",_outstanding="¥0.00",_deposits="¥0.00",_repairs="¥0.00",_status="正在统计本机资料……";private bool _busy;
 public ObservableCollection<MonthlyIncomeDto>MonthlyIncome{get;}=[];public ObservableCollection<PropertyOutstandingDto>PropertyOutstanding{get;}=[];public ObservableCollection<RepairStatisticsDto>Repairs{get;}=[];public string CurrentMonthReceived{get=>_month;private set=>SetField(ref _month,value);}public string TotalOutstanding{get=>_outstanding;private set=>SetField(ref _outstanding,value);}public string DepositBalance{get=>_deposits;private set=>SetField(ref _deposits,value);}public string CurrentYearRepairs{get=>_repairs;private set=>SetField(ref _repairs,value);}public string Status{get=>_status;private set=>SetField(ref _status,value);}public bool Busy{get=>_busy;private set=>SetField(ref _busy,value);}
 public async Task RefreshAsync(){Busy=true;try{var report=await service.GetAsync(DateOnly.FromDateTime(DateTime.Today));CurrentMonthReceived=report.CurrentMonthReceivedText;TotalOutstanding=report.TotalOutstandingText;DepositBalance=report.DepositBalanceText;CurrentYearRepairs=report.CurrentYearLandlordRepairText;MonthlyIncome.Clear();foreach(var x in report.MonthlyIncome)MonthlyIncome.Add(x);PropertyOutstanding.Clear();foreach(var x in report.PropertyOutstanding)PropertyOutstanding.Add(x);Repairs.Clear();foreach(var x in report.Repairs)Repairs.Add(x);Status=$"统计更新时间：{DateTime.Now:yyyy-MM-dd HH:mm}。金额来自已保存的账单、收款、押金和维修记录。";}catch{Status="统计暂时没有完成，请稍后刷新。";}finally{Busy=false;}}
}
