using AnXinRent.Application.Billing;
using AnXinRent.Domain;
using AnXinRent.Domain.Renting;
using AnXinRent.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Billing;

public sealed class SqliteBillingService(AppDataPaths paths):IBillingService
{
 private readonly DbContextOptions<AnXinRentDbContext> _options=SqliteOptionsFactory.Create(paths);
 public async Task<int> GenerateUpcomingBillsAsync(DateOnly today,int daysAhead=30,CancellationToken cancellationToken=default)
 {
  if(daysAhead is <0 or >365)throw new ArgumentOutOfRangeException(nameof(daysAhead));
  await using var db=new AnXinRentDbContext(_options);await using var tx=await db.Database.BeginTransactionAsync(cancellationToken);var cutoff=today.AddDays(daysAhead);var count=0;
  var contracts=await db.Contracts.Where(x=>x.Status=="Active"||x.Status=="Pending").ToListAsync(cancellationToken);
  foreach(var c in contracts)
  {
   var periods=RecurringChargeScheduleGenerator.Generate(c.StartDate,c.EndDate,new Money(c.MonthlyRentCents),c.PaymentIntervalMonths,c.FirstDueDate);
   foreach(var p in periods.Where(x=>x.DueDate<=cutoff&&x.End>=c.ActivationDate))
   {
    if(await db.Bills.AnyAsync(x=>x.ContractId==c.Id&&x.Type=="Rent"&&x.PeriodStart==p.Start&&x.PeriodEnd==p.End,cancellationToken))continue;
    var start=p.Start<c.ActivationDate?c.ActivationDate:p.Start;var amount=p.SuggestedRent.Cents;
    if(start>p.Start){var full=p.End.DayNumber-p.Start.DayNumber+1;var actual=p.End.DayNumber-start.DayNumber+1;amount=(long)Math.Round(amount*(decimal)actual/full,MidpointRounding.AwayFromZero);}
    db.Bills.Add(NewBill(c.Id,"Rent",start,p.End,p.DueDate,amount,p.RequiresLandlordConfirmation?"不足完整周期，金额为按实际天数计算的建议值。":null));count++;
   }
   if(c.DepositCents>0&&c.FirstDueDate<=cutoff&&!await db.Bills.AnyAsync(x=>x.ContractId==c.Id&&x.Type=="Deposit",cancellationToken)){db.Bills.Add(NewBill(c.Id,"Deposit",c.StartDate,c.StartDate,c.FirstDueDate,c.DepositCents,null));count++;}
  }
  await db.SaveChangesAsync(cancellationToken);await tx.CommitAsync(cancellationToken);return count;
 }
 public async Task<IReadOnlyList<BillDto>> ListBillsAsync(bool includePaid=true,CancellationToken cancellationToken=default)
 {
  await using var db=new AnXinRentDbContext(_options);var bills=await db.Bills.AsNoTracking().OrderBy(x=>x.DueDate).ToListAsync(cancellationToken);var allocations=await db.PaymentAllocations.AsNoTracking().Where(x=>!x.IsVoided).GroupBy(x=>x.BillId).Select(x=>new{x.Key,Amount=x.Sum(y=>y.AmountCents)}).ToDictionaryAsync(x=>x.Key,x=>x.Amount,cancellationToken);var contracts=await db.Contracts.AsNoTracking().ToDictionaryAsync(x=>x.Id,cancellationToken);var tenants=await db.Tenants.AsNoTracking().ToDictionaryAsync(x=>x.Id,x=>x.Name,cancellationToken);var units=await UnitNames(db,cancellationToken);var today=DateOnly.FromDateTime(DateTime.Today);
  var result=bills.Select(b=>{var a=allocations.GetValueOrDefault(b.Id);var status=BillStatus(b,a,today);var c=contracts[b.ContractId];return new BillDto(b.Id,b.Number,b.ContractId,c.TenantId,tenants[c.TenantId],units[c.RentalUnitId],b.Type,b.PeriodStart,b.PeriodEnd,b.DueDate,b.OriginalAmountCents-b.DiscountCents,a,status,b.Notes);}).ToList();return includePaid?result:result.Where(x=>x.OutstandingCents>0&&x.Status!="Voided").ToList();
 }
 public async Task<IReadOnlyList<PaymentDto>> ListPaymentsAsync(CancellationToken cancellationToken=default)
 {
  await using var db=new AnXinRentDbContext(_options);var payments=(await db.Payments.AsNoTracking().ToListAsync(cancellationToken)).OrderByDescending(x=>x.ReceivedDate).ThenByDescending(x=>x.CreatedAtUtc).ToList();var names=await db.Tenants.AsNoTracking().ToDictionaryAsync(x=>x.Id,x=>x.Name,cancellationToken);var alloc=await db.PaymentAllocations.AsNoTracking().Where(x=>!x.IsVoided).GroupBy(x=>x.PaymentId).Select(x=>new{x.Key,Value=x.Sum(y=>y.AmountCents)}).ToDictionaryAsync(x=>x.Key,x=>x.Value,cancellationToken);var credits=await db.TenantCreditTransactions.AsNoTracking().Where(x=>!x.IsVoided&&x.PaymentId!=null).GroupBy(x=>x.PaymentId!.Value).Select(x=>new{x.Key,Value=x.Sum(y=>y.AmountCents)}).ToDictionaryAsync(x=>x.Key,x=>x.Value,cancellationToken);return payments.Select(x=>new PaymentDto(x.Id,x.Number,x.TenantId,names.GetValueOrDefault(x.TenantId,"未知租客"),x.ReceivedDate,x.AmountCents,x.Method,x.Status,alloc.GetValueOrDefault(x.Id),credits.GetValueOrDefault(x.Id))).ToList();
 }
 public async Task<PaymentDto> RegisterPaymentAsync(RegisterPaymentRequest request,CancellationToken cancellationToken=default)
 {
  if(request.AmountCents<=0)throw new ArgumentException("收款金额必须大于 0。");if(string.IsNullOrWhiteSpace(request.Method))throw new ArgumentException("请选择收款方式。");
  await using var db=new AnXinRentDbContext(_options);await using var tx=await db.Database.BeginTransactionAsync(cancellationToken);var tenant=await db.Tenants.SingleOrDefaultAsync(x=>x.Id==request.TenantId&&!x.IsArchived,cancellationToken)??throw new InvalidOperationException("找不到这位租客。");var now=DateTimeOffset.UtcNow;var payment=new PaymentRecord{Id=Guid.NewGuid(),Number=await NextPaymentNumber(db,cancellationToken),TenantId=tenant.Id,ReceivedDate=request.ReceivedDate,AmountCents=request.AmountCents,Method=request.Method.Trim(),Reference=request.Reference?.Trim(),Notes=request.Notes?.Trim(),CreatedAtUtc=now,UpdatedAtUtc=now};db.Payments.Add(payment);
  var bills=await db.Bills.Where(x=>x.Status!="Voided"&&db.Contracts.Any(c=>c.Id==x.ContractId&&c.TenantId==tenant.Id)&&(request.BillIds.Count==0||request.BillIds.Contains(x.Id))).OrderBy(x=>x.DueDate).ToListAsync(cancellationToken);var existing=await db.PaymentAllocations.Where(x=>!x.IsVoided&&bills.Select(b=>b.Id).Contains(x.BillId)).GroupBy(x=>x.BillId).Select(x=>new{x.Key,Value=x.Sum(y=>y.AmountCents)}).ToDictionaryAsync(x=>x.Key,x=>x.Value,cancellationToken);var remaining=request.AmountCents;long allocated=0;var receiptItems=new List<(BillRecord Bill,long Amount)>();
  foreach(var bill in bills){var outstanding=Math.Max(0,bill.OriginalAmountCents-bill.DiscountCents-existing.GetValueOrDefault(bill.Id));var amount=Math.Min(remaining,outstanding);if(amount<=0)continue;db.PaymentAllocations.Add(new(){Id=Guid.NewGuid(),PaymentId=payment.Id,BillId=bill.Id,AmountCents=amount,CreatedAtUtc=now});receiptItems.Add((bill,amount));if(bill.Type=="Deposit")db.DepositTransactions.Add(new(){Id=Guid.NewGuid(),ContractId=bill.ContractId,PaymentId=payment.Id,AmountCents=amount,CreatedAtUtc=now});remaining-=amount;allocated+=amount;if(remaining==0)break;}
  if(remaining>0)db.TenantCreditTransactions.Add(new(){Id=Guid.NewGuid(),TenantId=tenant.Id,PaymentId=payment.Id,AmountCents=remaining,CreatedAtUtc=now});
  var receiptContext=await GetReceiptContextAsync(db,receiptItems.FirstOrDefault().Bill,cancellationToken);var sequence=await db.ReceiptSnapshots.CountAsync(x=>x.LandlordProfileId==receiptContext.Landlord.Id,cancellationToken)+1;var itemLines=receiptItems.Select(x=>$"{TypeText(x.Bill.Type)} {x.Bill.PeriodStart:yyyy-MM-dd}至{x.Bill.PeriodEnd:yyyy-MM-dd}：¥{x.Amount/100m:N2}").ToList();if(remaining>0)itemLines.Add($"多收款：¥{remaining/100m:N2}");db.ReceiptSnapshots.Add(new(){Id=Guid.NewGuid(),PaymentId=payment.Id,LandlordProfileId=receiptContext.Landlord.Id,Sequence=sequence,ReceiptNumber=$"SJ-{DateTime.Today:yyyy}-{sequence:000000}",LandlordName=receiptContext.Landlord.Name,ReceiptTitle=receiptContext.Landlord.ReceiptTitle??receiptContext.Landlord.Name,TenantName=tenant.Name,UnitName=receiptContext.UnitName,PaymentNumber=payment.Number,ReceivedDate=payment.ReceivedDate,AmountCents=payment.AmountCents,Method=payment.Method,ItemsText=string.Join(Environment.NewLine,itemLines),CreatedAtUtc=now});
  await db.SaveChangesAsync(cancellationToken);await tx.CommitAsync(cancellationToken);return new(payment.Id,payment.Number,tenant.Id,tenant.Name,payment.ReceivedDate,payment.AmountCents,payment.Method,payment.Status,allocated,remaining);
 }
 public async Task VoidPaymentAsync(Guid paymentId,string reason,CancellationToken cancellationToken=default)
 {
  if(string.IsNullOrWhiteSpace(reason))throw new ArgumentException("请填写撤销原因。");await using var db=new AnXinRentDbContext(_options);await using var tx=await db.Database.BeginTransactionAsync(cancellationToken);var p=await db.Payments.SingleOrDefaultAsync(x=>x.Id==paymentId,cancellationToken)??throw new InvalidOperationException("找不到这笔收款。");if(p.Status=="Voided")return;p.Status="Voided";p.Notes=$"{p.Notes}\n撤销原因：{reason.Trim()}".Trim();p.UpdatedAtUtc=DateTimeOffset.UtcNow;foreach(var x in await db.PaymentAllocations.Where(x=>x.PaymentId==paymentId).ToListAsync(cancellationToken))x.IsVoided=true;foreach(var x in await db.DepositTransactions.Where(x=>x.PaymentId==paymentId).ToListAsync(cancellationToken))x.IsVoided=true;foreach(var x in await db.TenantCreditTransactions.Where(x=>x.PaymentId==paymentId).ToListAsync(cancellationToken))x.IsVoided=true;await db.SaveChangesAsync(cancellationToken);await tx.CommitAsync(cancellationToken);
 }
 public async Task<FinanceSummary> GetSummaryAsync(DateOnly today,CancellationToken cancellationToken=default){var bills=await ListBillsAsync(true,cancellationToken);var payments=await ListPaymentsAsync(cancellationToken);var deposits=await BalanceDeposits(cancellationToken);var credits=await BalanceCredits(cancellationToken);var monthStart=new DateOnly(today.Year,today.Month,1);var monthEnd=monthStart.AddMonths(1).AddDays(-1);return new(bills.Where(x=>x.Type=="Rent"&&x.DueDate>=monthStart&&x.DueDate<=monthEnd&&x.Status!="Voided").Sum(x=>x.AmountDueCents),payments.Where(x=>x.Status!="Voided"&&x.ReceivedDate>=monthStart&&x.ReceivedDate<=monthEnd).Sum(x=>x.AmountCents),bills.Where(x=>x.Status!="Voided").Sum(x=>x.OutstandingCents),deposits,credits,bills.Count(x=>x.Status=="Overdue"));}
 private async Task<long> BalanceDeposits(CancellationToken token){await using var db=new AnXinRentDbContext(_options);return await db.DepositTransactions.Where(x=>!x.IsVoided).SumAsync(x=>(long?)x.AmountCents,token)??0;}
 private async Task<long> BalanceCredits(CancellationToken token){await using var db=new AnXinRentDbContext(_options);return await db.TenantCreditTransactions.Where(x=>!x.IsVoided).SumAsync(x=>(long?)x.AmountCents,token)??0;}
 private static BillRecord NewBill(Guid contract,string type,DateOnly start,DateOnly end,DateOnly due,long cents,string? notes){var id=Guid.NewGuid();return new(){Id=id,Number=$"ZD-{DateTime.UtcNow:yyyyMMdd}-{id.ToString("N")[..6].ToUpperInvariant()}",ContractId=contract,Type=type,PeriodStart=start,PeriodEnd=end,DueDate=due,OriginalAmountCents=cents,Notes=notes,CreatedAtUtc=DateTimeOffset.UtcNow,UpdatedAtUtc=DateTimeOffset.UtcNow};}
 private static string BillStatus(BillRecord b,long allocated,DateOnly today)=>b.Status=="Voided"?"Voided":allocated>=b.OriginalAmountCents-b.DiscountCents?"Paid":allocated>0?"Partial":today>b.DueDate?"Overdue":"Pending";
 private static async Task<string> NextPaymentNumber(AnXinRentDbContext db,CancellationToken token){var prefix=$"SK-{DateTime.Today:yyyyMMdd}-";var count=await db.Payments.CountAsync(x=>x.Number.StartsWith(prefix),token);return $"{prefix}{count+1:000}";}
 private static async Task<Dictionary<Guid,string>> UnitNames(AnXinRentDbContext db,CancellationToken token){var props=await db.Properties.AsNoTracking().ToDictionaryAsync(x=>x.Id,token);return (await db.RentalUnits.AsNoTracking().ToListAsync(token)).ToDictionary(x=>x.Id,x=>props.TryGetValue(x.PropertyId,out var p)?$"{p.Name} · {x.Name}":x.Name);}
 private static string TypeText(string type)=>type switch{"Rent"=>"房租","Deposit"=>"押金","Repair"=>"维修费","Water"=>"水费","Electricity"=>"电费",_=>"其他费用"};
 private static async Task<(LandlordProfileRecord Landlord,string UnitName)> GetReceiptContextAsync(AnXinRentDbContext db,BillRecord? bill,CancellationToken token){PropertyRecord? property=null;RentalUnitRecord? unit=null;if(bill is not null){var contract=await db.Contracts.SingleAsync(x=>x.Id==bill.ContractId,token);unit=await db.RentalUnits.SingleAsync(x=>x.Id==contract.RentalUnitId,token);property=await db.Properties.SingleAsync(x=>x.Id==unit.PropertyId,token);}var landlord=property is null?await db.LandlordProfiles.OrderByDescending(x=>x.IsDefault).FirstAsync(token):await db.LandlordProfiles.SingleAsync(x=>x.Id==property.LandlordProfileId,token);return(landlord,property is null?"未指定房源":$"{property.Name} · {unit!.Name}");}
}
