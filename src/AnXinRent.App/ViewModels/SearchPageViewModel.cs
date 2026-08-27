using System.Collections.ObjectModel;using System.Windows.Input;using AnXinRent.Application.DataTools;
namespace AnXinRent.App.ViewModels;
public sealed class SearchPageViewModel:ObservableViewModel
{
 private readonly ISearchService _service;private string _query="",_status="可按房源名称、地址、租客姓名、手机号、合同编号或账单编号查找。";private bool _busy;
 public SearchPageViewModel(ISearchService service){_service=service;SearchCommand=new AsyncRelayCommand(_=>SearchAsync(),_=>!Busy&&!string.IsNullOrWhiteSpace(Query));}
 public ObservableCollection<SearchResultDto>Results{get;}=[];public AsyncRelayCommand SearchCommand{get;}public string Query{get=>_query;set{if(SetField(ref _query,value))SearchCommand.RaiseCanExecuteChanged();}}public string Status{get=>_status;private set=>SetField(ref _status,value);}public bool Busy{get=>_busy;private set{if(SetField(ref _busy,value))SearchCommand.RaiseCanExecuteChanged();}}
 public async Task SearchAsync(){Busy=true;try{var data=await _service.SearchAsync(Query);Results.Clear();foreach(var x in data)Results.Add(x);Status=data.Count==0?"没有找到匹配资料。":$"找到 {data.Count} 条结果。";}catch{Status="搜索没有完成，请重试。";}finally{Busy=false;}}
}
