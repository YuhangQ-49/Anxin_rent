using AnXinRent.Application.Statistics;
using AnXinRent.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Statistics;

public sealed class SqliteStatisticsService(AppDataPaths paths):IStatisticsService
{
 private readonly DbContextOptions<AnXinRentDbContext>_options=SqliteOptionsFactory.Create(paths);
 public async Task<StatisticsReport>GetAsync(DateOnly today,CancellationToken token=default)
 {
  await using var db=new AnXinRentDbContext(_options);var payments=await db.Payments.AsNoTracking().Where(x=>x.Status!="Voided").ToListAsync(token);var bills=await db.Bills.AsNoTracking().Where(x=>x.Status!="Voided").ToListAsync(token);var allocations=await db.PaymentAllocations.AsNoTracking().Where(x=>!x.IsVoided).GroupBy(x=>x.BillId).Select(x=>new{x.Key,Value=x.Sum(y=>y.AmountCents)}).ToDictionaryAsync(x=>x.Key,x=>x.Value,token);var contracts=await db.Contracts.AsNoTracking().ToDictionaryAsync(x=>x.Id,token);var units=await db.RentalUnits.AsNoTracking().ToDictionaryAsync(x=>x.Id,token);var properties=await db.Properties.AsNoTracking().ToDictionaryAsync(x=>x.Id,token);var repairs=await db.RepairRecords.AsNoTracking().ToListAsync(token);
  var monthStart=new DateOnly(today.Year,today.Month,1);var months=Enumerable.Range(0,12).Select(i=>monthStart.AddMonths(i-11)).Select(start=>new MonthlyIncomeDto(start.ToString("yyyy年MM月"),payments.Where(x=>x.ReceivedDate>=start&&x.ReceivedDate<start.AddMonths(1)).Sum(x=>x.AmountCents))).ToList();
  var outstandingRows=bills.Select(x=>new{Bill=x,Outstanding=Math.Max(0,x.OriginalAmountCents-x.DiscountCents-allocations.GetValueOrDefault(x.Id))}).Where(x=>x.Outstanding>0).Select(x=>new{Property=PropertyForContract(x.Bill.ContractId,contracts,units,properties),x.Outstanding}).GroupBy(x=>x.Property).Select(x=>new PropertyOutstandingDto(x.Key,x.Sum(y=>y.Outstanding),x.Count())).OrderByDescending(x=>x.OutstandingCents).ToList();
  var repairRows=repairs.Select(x=>new{Repair=x,Property=PropertyForContract(x.ContractId,contracts,units,properties)}).GroupBy(x=>x.Property).Select(x=>new RepairStatisticsDto(x.Key,x.Count(),x.Sum(y=>y.Repair.TotalCents),x.Sum(y=>y.Repair.LandlordCents),x.Sum(y=>y.Repair.TenantCents))).OrderByDescending(x=>x.TotalCents).ToList();
  var deposits=await db.DepositTransactions.AsNoTracking().Where(x=>!x.IsVoided).SumAsync(x=>(long?)x.AmountCents,token)??0;return new(payments.Where(x=>x.ReceivedDate>=monthStart&&x.ReceivedDate<monthStart.AddMonths(1)).Sum(x=>x.AmountCents),outstandingRows.Sum(x=>x.OutstandingCents),deposits,repairs.Where(x=>x.ReportedDate.Year==today.Year).Sum(x=>x.LandlordCents),months,outstandingRows,repairRows);
 }
 private static string PropertyForContract(Guid id,IReadOnlyDictionary<Guid,ContractRecord>contracts,IReadOnlyDictionary<Guid,RentalUnitRecord>units,IReadOnlyDictionary<Guid,PropertyRecord>properties){if(!contracts.TryGetValue(id,out var contract)||!units.TryGetValue(contract.RentalUnitId,out var unit)||!properties.TryGetValue(unit.PropertyId,out var property))return "未知房源";return property.Name;}
}
