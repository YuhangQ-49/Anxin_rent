using System.Collections.ObjectModel;
using System.Windows.Input;
using AnXinRent.App.Services;
using AnXinRent.Application.Tenants;

namespace AnXinRent.App.ViewModels;

public sealed class TenantsPageViewModel : ObservableViewModel
{
    private readonly ITenantService _service; private readonly IDialogService _dialogs;
    private TenantDto? _selected; private string _name="", _phone="", _idType="身份证", _idNumber="", _emergency="", _cohabitants="", _occupants="1", _wechat="", _vehicles="", _pets="", _notes="", _status="录入租客基本资料；证件号码在列表中会自动隐藏中间部分。"; private bool _includeArchived, _busy;
    public TenantsPageViewModel(ITenantService service, IDialogService dialogs) { _service=service; _dialogs=dialogs; RefreshCommand=new AsyncRelayCommand(_=>RefreshAsync()); NewCommand=new RelayCommand(_=>New()); SaveCommand=new AsyncRelayCommand(_=>SaveAsync(),_=>CanSave); ArchiveCommand=new AsyncRelayCommand(_=>ArchiveAsync(),_=>CanArchive); }
    public ObservableCollection<TenantDto> Tenants { get; }=[];
    public ICommand RefreshCommand{get;} public ICommand NewCommand{get;} public AsyncRelayCommand SaveCommand{get;} public AsyncRelayCommand ArchiveCommand{get;}
    public TenantDto? Selected { get=>_selected; set { if(!SetField(ref _selected,value))return; if(value is not null){Name=value.Name;Phone=value.Phone??"";IdType=value.IdDocumentType??"身份证";IdNumber="";Emergency=value.EmergencyContact??"";Cohabitants=value.Cohabitants??"";Occupants=value.OccupantCount.ToString();Wechat=value.WeChatNote??"";Vehicles=value.Vehicles??"";Pets=value.Pets??"";Notes=value.Notes??"";Status=value.IsArchived?"这位租客已归档。":"正在编辑租客；证件号码留空表示不修改。";} Raise(); } }
    public string Name{get=>_name;set{if(SetField(ref _name,value))Raise();}} public string Phone{get=>_phone;set=>SetField(ref _phone,value);} public string IdType{get=>_idType;set=>SetField(ref _idType,value);} public string IdNumber{get=>_idNumber;set=>SetField(ref _idNumber,value);} public string Emergency{get=>_emergency;set=>SetField(ref _emergency,value);} public string Cohabitants{get=>_cohabitants;set=>SetField(ref _cohabitants,value);} public string Occupants{get=>_occupants;set=>SetField(ref _occupants,value);} public string Wechat{get=>_wechat;set=>SetField(ref _wechat,value);} public string Vehicles{get=>_vehicles;set=>SetField(ref _vehicles,value);} public string Pets{get=>_pets;set=>SetField(ref _pets,value);} public string Notes{get=>_notes;set=>SetField(ref _notes,value);} public bool IncludeArchived{get=>_includeArchived;set{if(SetField(ref _includeArchived,value))RefreshCommand.Execute(null);}} public string Status{get=>_status;private set=>SetField(ref _status,value);} public bool Busy{get=>_busy;private set{if(SetField(ref _busy,value))Raise();}}
    public bool CanSave=>!Busy&&!string.IsNullOrWhiteSpace(Name)&&(Selected is null||!Selected.IsArchived); public bool CanArchive=>!Busy&&Selected is {IsArchived:false};
    public async Task RefreshAsync()=>await Run(async()=>{var id=Selected?.Id;var data=await _service.ListAsync(IncludeArchived);Tenants.Clear();foreach(var x in data)Tenants.Add(x);Selected=Tenants.FirstOrDefault(x=>x.Id==id)??Tenants.FirstOrDefault();if(Selected is null)New();Status=Tenants.Count==0?"还没有租客，请在右侧录入。":$"已读取 {Tenants.Count} 位租客。";});
    private void New(){Selected=null;Name=Phone=IdNumber=Emergency=Cohabitants=Wechat=Vehicles=Pets=Notes="";IdType="身份证";Occupants="1";Status="正在新增租客。";Raise();}
    private async Task SaveAsync()=>await Run(async()=>{if(!int.TryParse(Occupants,out var count))throw new ArgumentException("入住人数请输入整数。");var saved=await _service.SaveAsync(new(Selected?.Id,Name,Phone,IdType,string.IsNullOrWhiteSpace(IdNumber)&&Selected is not null?null:IdNumber,Emergency,Cohabitants,count,Wechat,Vehicles,Pets,Notes));await Reload(saved.Id);Status="租客资料已保存。";});
    private async Task ArchiveAsync(){var x=Selected;if(x is null||!_dialogs.Confirm($"确定归档“{x.Name}”吗？历史合同不会删除。","归档租客"))return;await Run(async()=>{await _service.ArchiveAsync(x.Id);await RefreshAsync();Status=$"“{x.Name}”已归档。";});}
    private async Task Reload(Guid id){var data=await _service.ListAsync(IncludeArchived);Tenants.Clear();foreach(var x in data)Tenants.Add(x);Selected=Tenants.FirstOrDefault(x=>x.Id==id);}
    private async Task Run(Func<Task> action){Busy=true;try{await action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException){Status=ex.Message;}catch{Status="操作没有完成，请重试。";}finally{Busy=false;}}
    private void Raise(){SaveCommand.RaiseCanExecuteChanged();ArchiveCommand.RaiseCanExecuteChanged();RaisePropertyChanged(nameof(CanSave));RaisePropertyChanged(nameof(CanArchive));}
}
