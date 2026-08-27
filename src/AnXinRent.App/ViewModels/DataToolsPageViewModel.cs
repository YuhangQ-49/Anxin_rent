using System.IO;using System.Windows.Input;using AnXinRent.App.Services;using AnXinRent.Application.DataTools;
namespace AnXinRent.App.ViewModels;
public sealed class DataToolsPageViewModel:ObservableViewModel
{
 private readonly IDataExportService _export;private readonly IBackupService _backup;private readonly IFileDialogService _files;private readonly IDialogService _dialogs;private bool _busy;private string _status="建议定期把完整备份保存到 U 盘或其他磁盘。Excel 只用于查看，不可恢复数据。";
 public DataToolsPageViewModel(IDataExportService export,IBackupService backup,IFileDialogService files,IDialogService dialogs){_export=export;_backup=backup;_files=files;_dialogs=dialogs;ExportCommand=new AsyncRelayCommand(_=>ExportAsync(),_=>!Busy);BackupCommand=new AsyncRelayCommand(_=>BackupAsync(),_=>!Busy);RestoreCommand=new AsyncRelayCommand(_=>RestoreAsync(),_=>!Busy);}
 public AsyncRelayCommand ExportCommand{get;}public AsyncRelayCommand BackupCommand{get;}public AsyncRelayCommand RestoreCommand{get;}public bool Busy{get=>_busy;private set{if(SetField(ref _busy,value))Raise();}}public string Status{get=>_status;private set=>SetField(ref _status,value);}
 private async Task ExportAsync(){var path=_files.ChooseSaveExcel();if(path is null){Status="已取消导出。";return;}await Run(async()=>{await _export.ExportExcelAsync(path);Status=$"Excel 已导出到：{path}\n默认不包含身份证号码。";});}
 private async Task BackupAsync(){var path=_files.ChooseSaveBackup();if(path is null){Status="已取消备份。";return;}await Run(async()=>{var result=await _backup.CreateBackupAsync(path);Status=$"完整备份已保存：{result.FilePath}\n大小：{result.SizeBytes/1024d:N1} KB";});}
 private async Task RestoreAsync(){var path=_files.ChooseOpenBackup();if(path is null){Status="已取消恢复。";return;}if(!_dialogs.Confirm("恢复会用备份中的资料覆盖当前资料。\n\n系统会先自动备份当前资料。确定继续吗？","确认恢复备份"))return;await Run(async()=>{await _backup.RestoreAsync(path);Status="恢复完成。请关闭并重新打开安心收租，以读取恢复后的全部资料。";});}
 private async Task Run(Func<Task>action){Busy=true;try{await action();}catch(Exception ex)when(ex is InvalidOperationException or IOException or UnauthorizedAccessException){Status=ex.Message;}catch{Status="操作没有完成。请检查文件位置是否可用后重试。";}finally{Busy=false;}}
 private void Raise(){ExportCommand.RaiseCanExecuteChanged();BackupCommand.RaiseCanExecuteChanged();RestoreCommand.RaiseCanExecuteChanged();}
}
