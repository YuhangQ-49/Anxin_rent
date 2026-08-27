using AnXinRent.Application.Billing;using AnXinRent.Application.Dashboard;using AnXinRent.Infrastructure.Billing;using AnXinRent.Infrastructure.Data;using Microsoft.EntityFrameworkCore;
namespace AnXinRent.Infrastructure.Dashboard;
public sealed class SqliteDashboardService(AppDataPaths paths):IDashboardService
{
 private readonly DbContextOptions<AnXinRentDbContext>_options=SqliteOptionsFactory.Create(paths);private readonly IBillingService _billing=new SqliteBillingService(paths);
 public async Task<DashboardSnapshot>GetAsync(DateOnly today,CancellationToken token=default){await _billing.GenerateUpcomingBillsAsync(today,30,token);var finance=await _billing.GetSummaryAsync(today,token);await using var db=new AnXinRentDbContext(_options);var units=await db.RentalUnits.CountAsync(x=>!x.IsArchived,token);var occupied=await db.Contracts.Where(x=>(x.Status=="Active"||x.Status=="Pending")&&x.StartDate<=today&&x.EndDate>=today).Select(x=>x.RentalUnitId).Distinct().CountAsync(token);var expiring=await db.Contracts.CountAsync(x=>x.Status=="Active"&&x.EndDate>=today&&x.EndDate<=today.AddDays(30),token);return new(finance.CurrentMonthDueCents,finance.CurrentMonthReceivedCents,finance.OutstandingCents,Math.Max(0,units-occupied),finance.OverdueCount,expiring);}
}
