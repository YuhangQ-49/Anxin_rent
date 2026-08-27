using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using AnXinRent.App.Services;
using AnXinRent.Application.Billing;

namespace AnXinRent.App.ViewModels;

public sealed record PaymentTenantOption(Guid Id,string Name);

public sealed class BillingPageViewModel:ObservableViewModel
{
 private readonly IBillingService _service;private readonly IDialogService _dialogs;private BillDto? _bill;private PaymentDto? _payment;private PaymentTenantOption? _tenant;private DateTime? _date=DateTime.Today;private string _amount="",_method="微信",_reference="",_notes="",_status="打开页面时会自动准备未来 30 天内的账单。";private bool _busy;
 public BillingPageViewModel(IBillingService service,IDialogService dialogs){_service=service;_dialogs=dialogs;RefreshCommand=new AsyncRelayCommand(_=>RefreshAsync());RegisterCommand=new AsyncRelayCommand(_=>RegisterAsync(),_=>CanRegister);VoidCommand=new AsyncRelayCommand(_=>VoidAsync(),_=>CanVoid);}
 public ObservableCollection<BillDto>Bills{get;}=[];public ObservableCollection<PaymentDto>Payments{get;}=[];public ObservableCollection<PaymentTenantOption>Tenants{get;}=[];public ObservableCollection<string>Methods{get;}=["微信","支付宝","银行转账","现金","其他"];
 public ICommand RefreshCommand{get;}public AsyncRelayCommand RegisterCommand{get;}public AsyncRelayCommand VoidCommand{get;}
 public BillDto? SelectedBill{get=>_bill;set{if(!SetField(ref _bill,value))return;if(value is not null){Tenant=Tenants.FirstOrDefault(x=>x.Id==value.TenantId);Amount=(value.OutstandingCents/100m).ToString("0.##");Status=$"将优先登记到“{value.TenantName}”的这张{value.TypeText}账单。";}Raise();}}
 public PaymentDto? SelectedPayment{get=>_payment;set{if(SetField(ref _payment,value))Raise();}}
 public PaymentTenantOption? Tenant{get=>_tenant;set{if(SetField(ref _tenant,value))Raise();}} public DateTime? PaymentDate{get=>_date;set=>SetField(ref _date,value);}public string Amount{get=>_amount;set{if(SetField(ref _amount,value))Raise();}}public string Method{get=>_method;set=>SetField(ref _method,value);}public string Reference{get=>_reference;set=>SetField(ref _reference,value);}public string Notes{get=>_notes;set=>SetField(ref _notes,value);}public string Status{get=>_status;private set=>SetField(ref _status,value);}public bool Busy{get=>_busy;private set{if(SetField(ref _busy,value))Raise();}}
 public bool CanRegister=>!Busy&&Tenant is not null&&!string.IsNullOrWhiteSpace(Amount)&&PaymentDate is not null;public bool CanVoid=>!Busy&&SelectedPayment is {Status:"Confirmed"};
 public async Task RefreshAsync()=>await Run(async()=>{var created=await _service.GenerateUpcomingBillsAsync(DateOnly.FromDateTime(DateTime.Today));var bills=await _service.ListBillsAsync();Bills.Clear();foreach(var x in bills)Bills.Add(x);Tenants.Clear();foreach(var x in bills.Where(x=>x.OutstandingCents>0).GroupBy(x=>x.TenantId).Select(x=>new PaymentTenantOption(x.Key,x.First().TenantName)).OrderBy(x=>x.Name))Tenants.Add(x);var payments=await _service.ListPaymentsAsync();Payments.Clear();foreach(var x in payments)Payments.Add(x);if(SelectedBill is null)SelectedBill=Bills.FirstOrDefault(x=>x.OutstandingCents>0);Status=created>0?$"已自动生成 {created} 张未来 30 天内的正式账单。":$"账单已是最新，共 {Bills.Count} 张。";});
 private async Task RegisterAsync()=>await Run(async()=>{if(!decimal.TryParse(Amount,NumberStyles.Number,CultureInfo.CurrentCulture,out var yuan)||yuan<=0)throw new ArgumentException("收款金额请输入大于 0 的正确金额。");var cents=checked((long)Math.Round(yuan*100m,MidpointRounding.AwayFromZero));var selected=SelectedBill is not null&&SelectedBill.TenantId==Tenant!.Id?[SelectedBill.Id]:Array.Empty<Guid>();var result=await _service.RegisterPaymentAsync(new(Tenant!.Id,DateOnly.FromDateTime(PaymentDate!.Value),cents,Method,Reference,Notes,selected));SelectedBill=null;Amount=Reference=Notes="";await RefreshAsync();Status=result.CreditCents>0?$"收款已保存，其中 ¥{result.CreditCents/100m:N2} 记为多收款。":"收款已保存并更新账单。";});
 private async Task VoidAsync(){var x=SelectedPayment;if(x is null||!_dialogs.Confirm($"确定撤销收款“{x.Number}”吗？\n账单未收金额会自动恢复。","撤销收款"))return;await Run(async()=>{await _service.VoidPaymentAsync(x.Id,"房东在收款页面确认撤销");SelectedPayment=null;await RefreshAsync();Status="收款已撤销，相关账单和余额已恢复。";});}
 private async Task Run(Func<Task> action){Busy=true;try{await action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException or OverflowException){Status=ex.Message;}catch{Status="操作没有完成，请重试。";}finally{Busy=false;}}
 private void Raise(){RegisterCommand.RaiseCanExecuteChanged();VoidCommand.RaiseCanExecuteChanged();RaisePropertyChanged(nameof(CanRegister));RaisePropertyChanged(nameof(CanVoid));}
}
