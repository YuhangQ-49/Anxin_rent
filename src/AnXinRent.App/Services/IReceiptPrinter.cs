using AnXinRent.Application.Receipts;
namespace AnXinRent.App.Services;
public sealed record ReceiptPrintResult(bool Printed,string? PrinterName,string Message);
public interface IReceiptPrinter{ReceiptPrintResult Print(ReceiptDto receipt,string paperSize);}
