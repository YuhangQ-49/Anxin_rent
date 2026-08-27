namespace AnXinRent.Application.Receipts;
public sealed record ReceiptDto(Guid Id,Guid PaymentId,string ReceiptNumber,string ReceiptTitle,string LandlordName,string TenantName,string UnitName,string PaymentNumber,DateOnly ReceivedDate,long AmountCents,string Method,string ItemsText,string PaymentStatus,int PrintCount,DateTimeOffset CreatedAtUtc)
{public bool CanPrint=>PaymentStatus=="Confirmed";public string AmountText=>$"¥{AmountCents/100m:N2}";public string PrintState=>PrintCount==0?"未打印":$"已打印 {PrintCount} 次";}
public sealed record RecordReceiptPrintRequest(Guid ReceiptId,string PrinterName,int Copies,string PaperSize);
