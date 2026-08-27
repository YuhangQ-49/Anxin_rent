namespace AnXinRent.Application.Receipts;
public interface IReceiptService{Task<IReadOnlyList<ReceiptDto>>ListAsync(CancellationToken cancellationToken=default);Task RecordPrintAsync(RecordReceiptPrintRequest request,CancellationToken cancellationToken=default);}
