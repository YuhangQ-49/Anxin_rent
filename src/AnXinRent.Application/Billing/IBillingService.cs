namespace AnXinRent.Application.Billing;
public interface IBillingService
{
 Task<int> GenerateUpcomingBillsAsync(DateOnly today,int daysAhead=30,CancellationToken cancellationToken=default);
 Task<IReadOnlyList<BillDto>> ListBillsAsync(bool includePaid=true,CancellationToken cancellationToken=default);
 Task<IReadOnlyList<PaymentDto>> ListPaymentsAsync(CancellationToken cancellationToken=default);
 Task<IReadOnlyList<BillContractOption>> ListContractOptionsAsync(CancellationToken cancellationToken=default);
 Task<BillDto> CreateManualBillAsync(CreateManualBillRequest request,CancellationToken cancellationToken=default);
 Task ApplyDiscountAsync(Guid billId,long discountCents,string reason,CancellationToken cancellationToken=default);
 Task VoidBillAsync(Guid billId,string reason,CancellationToken cancellationToken=default);
 Task<PaymentDto> RegisterPaymentAsync(RegisterPaymentRequest request,CancellationToken cancellationToken=default);
 Task VoidPaymentAsync(Guid paymentId,string reason,CancellationToken cancellationToken=default);
 Task<FinanceSummary> GetSummaryAsync(DateOnly today,CancellationToken cancellationToken=default);
}
