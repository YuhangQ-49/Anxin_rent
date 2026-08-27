using Microsoft.Win32;
namespace AnXinRent.App.Services;
public sealed class WpfFileDialogService:IFileDialogService
{
 public string?ChooseSaveBackup(){var d=new SaveFileDialog{Title="保存安心收租完整备份",Filter="安心收租备份 (*.anxinbackup)|*.anxinbackup",FileName=$"安心收租-完整备份-{DateTime.Now:yyyyMMdd-HHmm}.anxinbackup",AddExtension=true};return d.ShowDialog()==true?d.FileName:null;}
 public string?ChooseOpenBackup(){var d=new OpenFileDialog{Title="选择要恢复的安心收租备份",Filter="安心收租备份 (*.anxinbackup)|*.anxinbackup",CheckFileExists=true};return d.ShowDialog()==true?d.FileName:null;}
 public string?ChooseSaveExcel(){var d=new SaveFileDialog{Title="导出安心收租数据",Filter="Excel 工作簿 (*.xlsx)|*.xlsx",FileName=$"安心收租-数据导出-{DateTime.Now:yyyyMMdd}.xlsx",AddExtension=true};return d.ShowDialog()==true?d.FileName:null;}
 public IReadOnlyList<string>ChooseAttachments(){var d=new OpenFileDialog{Title="选择要保存到安心收租的附件",Filter="支持的附件 (*.pdf;*.jpg;*.jpeg;*.png)|*.pdf;*.jpg;*.jpeg;*.png",Multiselect=true,CheckFileExists=true};return d.ShowDialog()==true?d.FileNames:[];}
 public string?ChooseFolder(string title){var d=new OpenFolderDialog{Title=title,Multiselect=false};return d.ShowDialog()==true?d.FolderName:null;}
}
