using AnXinRent.Application.Billing;
using AnXinRent.Application.Contracts;
using AnXinRent.Application.Landlords;
using AnXinRent.Application.Properties;
using AnXinRent.Application.Tenants;
using AnXinRent.Infrastructure.Billing;
using AnXinRent.Infrastructure.Contracts;
using AnXinRent.Infrastructure.Data;
using AnXinRent.Infrastructure.Landlords;
using AnXinRent.Infrastructure.Properties;
using AnXinRent.Infrastructure.Tenants;
using Microsoft.Data.Sqlite;

namespace AnXinRent.Tests;

public sealed class BillingServiceTests:IDisposable
{
 private readonly string _dir=Path.Combine(Path.GetTempPath(),"AnXinRent.Tests",Guid.NewGuid().ToString("N"));
 [Fact] public async Task GenerateUpcoming_IsIdempotentAndRespectsCutoff()
 {
  var billing=await SeedAsync(new(2026,1,1),new(2026,12,31),new(2026,3,1));
  var first=await billing.GenerateUpcomingBillsAsync(new(2026,1,1),30);var second=await billing.GenerateUpcomingBillsAsync(new(2026,1,1),30);
  Assert.Equal(0,first);Assert.Equal(0,second);Assert.Empty(await billing.ListBillsAsync());
  Assert.Equal(2,await billing.GenerateUpcomingBillsAsync(new(2026,2,1),30));
  Assert.Equal(2,(await billing.ListBillsAsync()).Count);
 }
 [Fact] public async Task TwoPartialPayments_MoveBillFromPartialToPaid()
 {
  var billing=await SeedAsync(new(2026,1,1),new(2026,1,31),new(2026,1,1));await billing.GenerateUpcomingBillsAsync(new(2026,1,1));var bills=await billing.ListBillsAsync();var rent=bills.Single(x=>x.Type=="Rent");
  await billing.RegisterPaymentAsync(Pay(rent.TenantId,100000,[rent.Id]));Assert.Equal("Partial",(await billing.ListBillsAsync()).Single(x=>x.Id==rent.Id).Status);
  await billing.RegisterPaymentAsync(Pay(rent.TenantId,100000,[rent.Id]));Assert.Equal("Paid",(await billing.ListBillsAsync()).Single(x=>x.Id==rent.Id).Status);
 }
 [Fact] public async Task OnePayment_AllocatesMultipleBills_AndKeepsOverpaymentAsCredit()
 {
  var billing=await SeedAsync(new(2026,1,1),new(2026,1,31),new(2026,1,1));await billing.GenerateUpcomingBillsAsync(new(2026,1,1));var bills=await billing.ListBillsAsync();var due=bills.Sum(x=>x.OutstandingCents);var payment=await billing.RegisterPaymentAsync(Pay(bills[0].TenantId,due+50000,[]));
  Assert.Equal(due,payment.AllocatedCents);Assert.Equal(50000,payment.CreditCents);Assert.All(await billing.ListBillsAsync(),x=>Assert.Equal("Paid",x.Status));Assert.Equal(50000,(await billing.GetSummaryAsync(new(2026,1,1))).CreditBalanceCents);
 }
 [Fact] public async Task SamePaymentRequest_RetryCreatesOnlyOnePaymentAndOneReceipt()
 {
  var billing=await SeedAsync(new(2026,1,1),new(2026,1,31),new(2026,1,1));await billing.GenerateUpcomingBillsAsync(new(2026,1,1));var rent=(await billing.ListBillsAsync()).Single(x=>x.Type=="Rent");var request=new RegisterPaymentRequest(Guid.NewGuid(),rent.TenantId,new(2026,1,1),100000,"微信",null,null,[rent.Id]);var first=await billing.RegisterPaymentAsync(request);var retry=await billing.RegisterPaymentAsync(request);Assert.Equal(first.Id,retry.Id);Assert.Single(await billing.ListPaymentsAsync());
  await using var connection=new SqliteConnection($"Data Source={Path.Combine(_dir,"anxin-rent.db")};Pooling=False");await connection.OpenAsync();await using var command=connection.CreateCommand();command.CommandText="SELECT COUNT(*) FROM receipt_snapshots";Assert.Equal(1L,(long)(await command.ExecuteScalarAsync())!);
 }
 [Fact] public async Task VoidPayment_RestoresBillAndRemovesDepositAndCreditBalances()
 {
  var billing=await SeedAsync(new(2026,1,1),new(2026,1,31),new(2026,1,1));await billing.GenerateUpcomingBillsAsync(new(2026,1,1));var bills=await billing.ListBillsAsync();var payment=await billing.RegisterPaymentAsync(Pay(bills[0].TenantId,bills.Sum(x=>x.OutstandingCents)+10000,[]));Assert.True((await billing.GetSummaryAsync(new(2026,1,1))).DepositBalanceCents>0);
  await billing.VoidPaymentAsync(payment.Id,"重复录入");var summary=await billing.GetSummaryAsync(new(2026,1,1));Assert.Equal(0,summary.DepositBalanceCents);Assert.Equal(0,summary.CreditBalanceCents);Assert.All(await billing.ListBillsAsync(),x=>Assert.NotEqual("Paid",x.Status));Assert.Equal("Voided",Assert.Single(await billing.ListPaymentsAsync()).Status);
 }
 [Fact] public async Task ManualBill_IsIdempotent_AndDiscountAndVoidKeepAuditHistory()
 {
  var billing=await SeedAsync(new(2026,1,1),new(2026,12,31),new(2026,6,1));var contract=Assert.Single(await billing.ListContractOptionsAsync());var requestId=Guid.NewGuid();var request=new CreateManualBillRequest(requestId,contract.ContractId,"Repair",new(2026,1,10),new(2026,1,10),new(2026,1,15),50000,"更换门锁");
  var first=await billing.CreateManualBillAsync(request);var retry=await billing.CreateManualBillAsync(request);Assert.Equal(first.Id,retry.Id);Assert.Single(await billing.ListBillsAsync(),x=>x.Id==first.Id);
  await billing.ApplyDiscountAsync(first.Id,10000,"房东承担一部分");var adjusted=(await billing.ListBillsAsync()).Single(x=>x.Id==first.Id);Assert.Equal(40000,adjusted.AmountDueCents);
  await billing.VoidBillAsync(first.Id,"重复登记");Assert.Equal("Voided",(await billing.ListBillsAsync()).Single(x=>x.Id==first.Id).Status);
  await using var connection=new SqliteConnection($"Data Source={Path.Combine(_dir,"anxin-rent.db")};Pooling=False");await connection.OpenAsync();await using var command=connection.CreateCommand();command.CommandText="SELECT COUNT(*) FROM audit_logs";Assert.Equal(3L,(long)(await command.ExecuteScalarAsync())!);
 }
 [Fact] public async Task PaidBill_CannotBeVoidedOrDiscountedBelowReceivedAmount()
 {
  var billing=await SeedAsync(new(2026,1,1),new(2026,1,31),new(2026,1,1));await billing.GenerateUpcomingBillsAsync(new(2026,1,1));var rent=(await billing.ListBillsAsync()).Single(x=>x.Type=="Rent");await billing.RegisterPaymentAsync(Pay(rent.TenantId,100000,[rent.Id]));
  await Assert.ThrowsAsync<InvalidOperationException>(()=>billing.VoidBillAsync(rent.Id,"想删除"));await Assert.ThrowsAsync<InvalidOperationException>(()=>billing.ApplyDiscountAsync(rent.Id,150000,"减太多"));
 }
 private static RegisterPaymentRequest Pay(Guid tenant,long cents,IReadOnlyList<Guid> ids)=>new(Guid.NewGuid(),tenant,new(2026,1,1),cents,"微信",null,null,ids);
 private async Task<IBillingService> SeedAsync(DateOnly start,DateOnly end,DateOnly due)
 {
  var paths=new AppDataPaths(_dir);var store=new SqliteLandlordProfileService(paths);await store.InitializeAsync();var owner=await store.ProfileService.SaveAsync(new(null,"本人",null,null,true));var property=await new SqlitePropertyService(paths).SaveAsync(new(null,owner.Id,"测试房","测试路",false,[],200000,200000));var tenant=await new SqliteTenantService(paths).SaveAsync(new(null,"甲租客",null,null,null,null,null,1,null,null,null,null));await new SqliteContractService(paths).SaveAsync(new(null,null,property.Units[0].Id,tenant.Id,start,end,start,200000,200000,1,due,0,start,false,null));return new SqliteBillingService(paths);
 }
 public void Dispose(){if(Directory.Exists(_dir))Directory.Delete(_dir,true);}
}
