namespace AnXinRent.Application.Statistics;

public sealed record MonthlyIncomeDto(string Month,long ReceivedCents){public string ReceivedText=>$"¥{ReceivedCents/100m:N2}";}
public sealed record PropertyOutstandingDto(string PropertyName,long OutstandingCents,int BillCount){public string OutstandingText=>$"¥{OutstandingCents/100m:N2}";}
public sealed record RepairStatisticsDto(string PropertyName,int RepairCount,long TotalCents,long LandlordCents,long TenantCents){public string TotalText=>$"¥{TotalCents/100m:N2}";public string LandlordText=>$"¥{LandlordCents/100m:N2}";public string TenantText=>$"¥{TenantCents/100m:N2}";}
public sealed record StatisticsReport(long CurrentMonthReceivedCents,long TotalOutstandingCents,long DepositBalanceCents,long CurrentYearLandlordRepairCents,IReadOnlyList<MonthlyIncomeDto>MonthlyIncome,IReadOnlyList<PropertyOutstandingDto>PropertyOutstanding,IReadOnlyList<RepairStatisticsDto>Repairs)
{public string CurrentMonthReceivedText=>$"¥{CurrentMonthReceivedCents/100m:N2}";public string TotalOutstandingText=>$"¥{TotalOutstandingCents/100m:N2}";public string DepositBalanceText=>$"¥{DepositBalanceCents/100m:N2}";public string CurrentYearLandlordRepairText=>$"¥{CurrentYearLandlordRepairCents/100m:N2}";}
public interface IStatisticsService{Task<StatisticsReport>GetAsync(DateOnly today,CancellationToken cancellationToken=default);}
