namespace AnXinRent.Application.Dashboard;
public sealed record DashboardSnapshot(long MonthDueCents,long MonthReceivedCents,long OutstandingCents,int VacantUnits,int OverdueBills,int ContractsExpiringSoon);
public interface IDashboardService{Task<DashboardSnapshot>GetAsync(DateOnly today,CancellationToken cancellationToken=default);}
