using System.Printing;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Controls;
using AnXinRent.Application.Receipts;
using AnXinRent.Domain;

namespace AnXinRent.App.Services;

public sealed class WpfReceiptPrinter:IReceiptPrinter
{
 public ReceiptPrintResult Print(ReceiptDto receipt,string paperSize)
 {
  if(!receipt.CanPrint)return new(false,null,"这笔收款已撤销，不能打印正常收据。");
  try
  {
   var dialog=new PrintDialog();
   if(dialog.ShowDialog()!=true)return new(false,null,"已取消打印，收款记录没有变化。");
   dialog.PrintTicket.PageMediaSize=new PageMediaSize(paperSize=="A5"?PageMediaSizeName.ISOA5:PageMediaSizeName.ISOA4);
   var document=Build(receipt,paperSize);var paginator=((IDocumentPaginatorSource)document).DocumentPaginator;paginator.PageSize=paperSize=="A5"?new Size(559,793):new Size(794,1123);
   dialog.PrintDocument(paginator,$"安心收租收据 {receipt.ReceiptNumber}");
   return new(true,dialog.PrintQueue?.Name??"Windows 打印机","打印任务已发送到打印机。");
  }
  catch(PrintQueueException ex){return new(false,null,$"打印机没有准备好：{ex.Message} 请检查电源、连接和 Windows 打印队列。 ");}
  catch(Exception){return new(false,null,"打印没有完成。请确认已安装打印机、打印服务正在运行，并重新尝试；收款记录不受影响。");}
 }
 private static FlowDocument Build(ReceiptDto x,string paper)
 {
  var doc=new FlowDocument{FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=paper=="A5"?14:16,PagePadding=new Thickness(paper=="A5"?38:65),ColumnWidth=double.PositiveInfinity};
  doc.Blocks.Add(new Paragraph(new Run(x.ReceiptTitle)){FontSize=24,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,4)});
  doc.Blocks.Add(new Paragraph(new Run("收 款 收 据")){FontSize=22,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,22)});
  var table=new Table{CellSpacing=0};for(var i=0;i<4;i++)table.Columns.Add(new TableColumn());var group=new TableRowGroup();table.RowGroups.Add(group);
  Add(group,"收据编号",x.ReceiptNumber,"收款日期",x.ReceivedDate.ToString("yyyy年M月d日"));Add(group,"交款人",x.TenantName,"房源",x.UnitName);Add(group,"收款方式",x.Method,"收款编号",x.PaymentNumber);
  doc.Blocks.Add(table);doc.Blocks.Add(new Paragraph(new Run("收款项目：\n"+x.ItemsText)){Margin=new Thickness(0,18,0,10),LineHeight=26});doc.Blocks.Add(new Paragraph(new Run($"合计：{x.AmountText}\n大写：{ChineseMoneyFormatter.Format(x.AmountCents)}")){FontWeight=FontWeights.Bold,LineHeight=28});
  doc.Blocks.Add(new Paragraph(new Run("收款人签字：________________     租客签字：________________")){Margin=new Thickness(0,35,0,25)});doc.Blocks.Add(new Paragraph(new Run("本收据仅证明收到上述款项，不是发票。")){Foreground=Brushes.DimGray,TextAlignment=TextAlignment.Center});if(x.PrintCount>0)doc.Blocks.Add(new Paragraph(new Run($"补打件（此前已打印 {x.PrintCount} 次）")){Foreground=Brushes.DarkRed,TextAlignment=TextAlignment.Center});return doc;
 }
 private static void Add(TableRowGroup group,string a,string b,string c,string d){var row=new TableRow();group.Rows.Add(row);foreach(var value in new[]{a,b,c,d})row.Cells.Add(new TableCell(new Paragraph(new Run(value))){Padding=new Thickness(7),BorderBrush=Brushes.Gray,BorderThickness=new Thickness(0.5)});}
}
