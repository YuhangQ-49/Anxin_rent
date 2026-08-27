namespace AnXinRent.Application.Operations;
public sealed record ActiveContractOption(Guid Id,string DisplayName,Guid TenantId,string TenantName,DateOnly EndDate);
public sealed record UtilityReadingDto(Guid Id,Guid ContractId,string ContractName,DateOnly ReadingDate,decimal WaterUsage,decimal ElectricUsage,long TotalCents,bool IsBilled,string?Notes){public string TotalText=>$"¥{TotalCents/100m:N2}";}
public sealed record SaveUtilityReadingRequest(Guid ContractId,DateOnly ReadingDate,decimal PreviousWater,decimal CurrentWater,long WaterPriceCents,decimal PreviousElectric,decimal CurrentElectric,long ElectricPriceCents,long OtherCents,string?Notes,bool CreateBills);
public sealed record RepairDto(Guid Id,Guid ContractId,string ContractName,DateOnly ReportedDate,string Category,string Description,long TotalCents,long LandlordCents,long TenantCents,bool TenantPaidVendorDirectly,bool HasBill,string?Notes){public string TotalText=>$"¥{TotalCents/100m:N2}";public string ResponsibilityText=>$"房东 ¥{LandlordCents/100m:N2} / 租客 ¥{TenantCents/100m:N2}";}
public sealed record SaveRepairRequest(Guid ContractId,DateOnly ReportedDate,DateOnly?RepairedDate,string Category,string Description,string?Vendor,long TotalCents,long LandlordCents,long TenantCents,bool TenantPaidVendorDirectly,string?Notes,bool CreateTenantBill);
public sealed record OverdueReminderDto(Guid BillId,string TenantName,string UnitName,string Phone,long OutstandingCents,int OverdueDays,string SuggestedMessage,DateTimeOffset?LastRemindedAt,DateOnly?PromiseDate){public string OutstandingText=>$"¥{OutstandingCents/100m:N2}";}
public sealed record SaveReminderRequest(Guid BillId,string Method,string Content,string?Reply,DateOnly?PromiseDate);
public sealed record MoveOutPreview(Guid ContractId,string ContractName,DateOnly ContractEnd,long OutstandingCents,long DepositBalanceCents,long CreditBalanceCents,long DamageCents,long RefundDueCents,long TenantOwesCents);
public sealed record ConfirmMoveOutRequest(Guid ContractId,DateOnly ActualMoveOutDate,long DamageCents,bool RefundPaid,string?Notes);
public interface IOperationsService
{
 Task<IReadOnlyList<ActiveContractOption>>ListActiveContractsAsync(CancellationToken cancellationToken=default);
 Task<IReadOnlyList<UtilityReadingDto>>ListUtilityReadingsAsync(CancellationToken cancellationToken=default);
 Task<UtilityReadingDto>SaveUtilityReadingAsync(SaveUtilityReadingRequest request,CancellationToken cancellationToken=default);
 Task<IReadOnlyList<RepairDto>>ListRepairsAsync(CancellationToken cancellationToken=default);
 Task<RepairDto>SaveRepairAsync(SaveRepairRequest request,CancellationToken cancellationToken=default);
 Task<IReadOnlyList<OverdueReminderDto>>ListOverdueRemindersAsync(DateOnly today,CancellationToken cancellationToken=default);
 Task SaveReminderAsync(SaveReminderRequest request,CancellationToken cancellationToken=default);
 Task<MoveOutPreview>PreviewMoveOutAsync(Guid contractId,long damageCents,CancellationToken cancellationToken=default);
 Task ConfirmMoveOutAsync(ConfirmMoveOutRequest request,CancellationToken cancellationToken=default);
}
