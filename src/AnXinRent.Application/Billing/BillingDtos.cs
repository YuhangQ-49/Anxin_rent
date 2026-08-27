namespace AnXinRent.Application.Billing;

public sealed record BillDto(Guid Id,string Number,Guid ContractId,Guid TenantId,string TenantName,string UnitName,string Type,DateOnly PeriodStart,DateOnly PeriodEnd,DateOnly DueDate,long AmountDueCents,long AllocatedCents,string Status,string? Notes)
{ public long OutstandingCents=>Math.Max(0,AmountDueCents-AllocatedCents); public string TypeText=>Type switch{"Rent"=>"房租","Deposit"=>"押金","Repair"=>"维修费","Water"=>"水费","Electricity"=>"电费",_=>"其他费用"}; public string AmountText=>$"¥{AmountDueCents/100m:N2}"; public string OutstandingText=>$"¥{OutstandingCents/100m:N2}"; public string StatusText=>Status switch{"Paid"=>"已收","Partial"=>"部分已收","Overdue"=>"已逾期","Voided"=>"已作废",_=>"待收"}; }
public sealed record PaymentDto(Guid Id,string Number,Guid TenantId,string TenantName,DateOnly ReceivedDate,long AmountCents,string Method,string Status,long AllocatedCents,long CreditCents)
{public string AmountText=>$"¥{AmountCents/100m:N2}";public string StatusText=>Status=="Voided"?"已撤销":"已确认";}
public sealed record RegisterPaymentRequest(Guid RequestId,Guid TenantId,DateOnly ReceivedDate,long AmountCents,string Method,string? Reference,string? Notes,IReadOnlyList<Guid> BillIds);
public sealed record BillContractOption(Guid ContractId,Guid TenantId,string TenantName,string UnitName,string ContractNumber);
public sealed record CreateManualBillRequest(Guid RequestId,Guid ContractId,string Type,DateOnly PeriodStart,DateOnly PeriodEnd,DateOnly DueDate,long AmountCents,string Reason);
public sealed record FinanceSummary(long CurrentMonthDueCents,long CurrentMonthReceivedCents,long OutstandingCents,long DepositBalanceCents,long CreditBalanceCents,int OverdueCount);
