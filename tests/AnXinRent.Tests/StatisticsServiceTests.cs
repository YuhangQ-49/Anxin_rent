using AnXinRent.Application.Billing;
using AnXinRent.Application.Contracts;
using AnXinRent.Application.Landlords;
using AnXinRent.Application.Operations;
using AnXinRent.Application.Properties;
using AnXinRent.Application.Tenants;
using AnXinRent.Infrastructure.Billing;
using AnXinRent.Infrastructure.Contracts;
using AnXinRent.Infrastructure.Data;
using AnXinRent.Infrastructure.Landlords;
using AnXinRent.Infrastructure.Operations;
using AnXinRent.Infrastructure.Properties;
using AnXinRent.Infrastructure.Statistics;
using AnXinRent.Infrastructure.Tenants;

namespace AnXinRent.Tests;

public sealed class StatisticsServiceTests:IDisposable
{
 private readonly string _dir=Path.Combine(Path.GetTempPath(),"AnXinRent.Tests",Guid.NewGuid().ToString("N"));
 [Fact]public async Task Report_AggregatesIncomeOutstandingDepositAndRepairsByProperty()
 {
  var paths=new AppDataPaths(_dir);var store=new SqliteLandlordProfileService(paths);await store.InitializeAsync();var owner=await store.ProfileService.SaveAsync(new(null,"本人",null,null,true));var property=await new SqlitePropertyService(paths).SaveAsync(new(null,owner.Id,"朝阳小屋","测试路",false,[],200000,100000));var tenant=await new SqliteTenantService(paths).SaveAsync(new(null,"甲租客",null,null,null,null,null,1,null,null,null,null));var contract=await new SqliteContractService(paths).SaveAsync(new(null,null,property.Units[0].Id,tenant.Id,new(2026,1,1),new(2026,12,31),new(2026,1,1),200000,100000,1,new(2026,1,1),0,new(2026,1,1),false,null));
  var billing=new SqliteBillingService(paths);await billing.GenerateUpcomingBillsAsync(new(2026,1,1));var bills=await billing.ListBillsAsync();await billing.RegisterPaymentAsync(new(Guid.NewGuid(),tenant.Id,new(2026,1,5),150000,"微信",null,null,[bills.Single(x=>x.Type=="Rent").Id]));await new SqliteOperationsService(paths).SaveRepairAsync(new(contract.Id,new(2026,1,6),new(2026,1,6),"门锁","更换门锁",null,30000,20000,10000,false,null,false));
  var report=await new SqliteStatisticsService(paths).GetAsync(new(2026,1,20));Assert.Equal(150000,report.CurrentMonthReceivedCents);Assert.Equal(12,report.MonthlyIncome.Count);Assert.Equal("朝阳小屋",Assert.Single(report.PropertyOutstanding).PropertyName);Assert.Equal(1,Assert.Single(report.Repairs).RepairCount);Assert.Equal(20000,report.CurrentYearLandlordRepairCents);
 }
 public void Dispose(){if(Directory.Exists(_dir))Directory.Delete(_dir,true);}
}
