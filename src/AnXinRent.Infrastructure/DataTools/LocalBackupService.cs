using System.IO.Compression;using System.Text.Json;using AnXinRent.Application.DataTools;using AnXinRent.Infrastructure.Data;using Microsoft.Data.Sqlite;using Microsoft.EntityFrameworkCore;
namespace AnXinRent.Infrastructure.DataTools;
public sealed class LocalBackupService(AppDataPaths paths):IBackupService
{
 public string DefaultBackupDirectory=>paths.BackupsDirectory;
 public async Task<BackupResult>CreateBackupAsync(string destinationPath,CancellationToken token=default)
 {
  paths.EnsureDirectories();var full=Path.GetFullPath(destinationPath);Directory.CreateDirectory(Path.GetDirectoryName(full)!);var temp=full+".tmp";if(File.Exists(temp))File.Delete(temp);var snapshot=Path.Combine(Path.GetTempPath(),$"anxin-{Guid.NewGuid():N}.db");
  try{await SnapshotDatabase(snapshot,token);await using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true))using(var zip=new ZipArchive(stream,ZipArchiveMode.Create)){var manifest=zip.CreateEntry("manifest.json");await using(var writer=new StreamWriter(manifest.Open()))await writer.WriteAsync(JsonSerializer.Serialize(new{product="安心收租",formatVersion=1,createdAtUtc=DateTimeOffset.UtcNow}).AsMemory(),token);zip.CreateEntryFromFile(snapshot,"data/anxin-rent.db",CompressionLevel.Optimal);if(Directory.Exists(paths.AttachmentsDirectory))foreach(var file in Directory.EnumerateFiles(paths.AttachmentsDirectory,"*",SearchOption.AllDirectories)){var relative=Path.GetRelativePath(paths.AttachmentsDirectory,file).Replace('\\','/');zip.CreateEntryFromFile(file,$"attachments/{relative}",CompressionLevel.Optimal);}}File.Move(temp,full,true);var info=new FileInfo(full);return new(full,info.CreationTimeUtc,info.Length);}finally{if(File.Exists(snapshot))File.Delete(snapshot);if(File.Exists(temp))File.Delete(temp);}
 }
 public async Task<BackupResult>CreateAutomaticBackupAsync(CancellationToken token=default)
 {
  paths.EnsureDirectories();var file=Path.Combine(paths.BackupsDirectory,$"安心收租-自动备份-{DateTime.Now:yyyyMMdd-HHmmss}.anxinbackup");var result=await CreateBackupAsync(file,token);var old=Directory.GetFiles(paths.BackupsDirectory,"*.anxinbackup").OrderByDescending(File.GetCreationTimeUtc).Skip(30);foreach(var item in old)File.Delete(item);
  try
  {
   var options=SqliteOptionsFactory.Create(paths);await using var db=new AnXinRentDbContext(options);var second=await db.AppSettings.AsNoTracking().Where(x=>x.Key=="second_backup_directory").Select(x=>x.Value).SingleOrDefaultAsync(token);
   if(!string.IsNullOrWhiteSpace(second)){Directory.CreateDirectory(second);var copy=Path.Combine(second,Path.GetFileName(file));var temp=copy+".tmp";File.Copy(file,temp,true);File.Move(temp,copy,true);foreach(var item in Directory.GetFiles(second,"安心收租-自动备份-*.anxinbackup").OrderByDescending(File.GetCreationTimeUtc).Skip(60))File.Delete(item);}
  }
  catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException){/* 第二位置不可用时，本机备份仍然有效。 */}
  return result;
 }
 public async Task RestoreAsync(string backupPath,CancellationToken token=default)
 {
  var full=Path.GetFullPath(backupPath);if(!File.Exists(full))throw new InvalidOperationException("找不到所选备份文件。");paths.EnsureDirectories();var staging=Path.Combine(Path.GetTempPath(),$"anxin-restore-{Guid.NewGuid():N}");Directory.CreateDirectory(staging);
  try{using(var zip=ZipFile.OpenRead(full)){var manifest=zip.GetEntry("manifest.json")??throw new InvalidOperationException("这不是安心收租的完整备份：缺少版本信息。");using(var reader=new StreamReader(manifest.Open())){var text=await reader.ReadToEndAsync(token);using var json=JsonDocument.Parse(text);if(json.RootElement.GetProperty("formatVersion").GetInt32()!=1)throw new InvalidOperationException("备份版本暂不支持，请升级软件后再恢复。");}var database=zip.GetEntry("data/anxin-rent.db")??throw new InvalidOperationException("备份中缺少数据库，不能恢复。");foreach(var entry in zip.Entries){var target=Path.GetFullPath(Path.Combine(staging,entry.FullName.Replace('/',Path.DirectorySeparatorChar)));if(!target.StartsWith(Path.GetFullPath(staging)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("备份包含不安全的文件路径。");if(string.IsNullOrEmpty(entry.Name)){Directory.CreateDirectory(target);continue;}Directory.CreateDirectory(Path.GetDirectoryName(target)!);entry.ExtractToFile(target,true);}}
   await CreateAutomaticBackupAsync(token);File.Copy(Path.Combine(staging,"data","anxin-rent.db"),paths.DatabasePath,true);var attachments=Path.Combine(staging,"attachments");if(Directory.Exists(attachments)){Directory.CreateDirectory(paths.AttachmentsDirectory);foreach(var file in Directory.EnumerateFiles(attachments,"*",SearchOption.AllDirectories)){var target=Path.Combine(paths.AttachmentsDirectory,Path.GetRelativePath(attachments,file));Directory.CreateDirectory(Path.GetDirectoryName(target)!);File.Copy(file,target,true);}}
  }finally{if(Directory.Exists(staging))Directory.Delete(staging,true);}
 }
 private async Task SnapshotDatabase(string destination,CancellationToken token){var sourceString=new SqliteConnectionStringBuilder{DataSource=paths.DatabasePath,Mode=SqliteOpenMode.ReadOnly,Pooling=false}.ToString();var targetString=new SqliteConnectionStringBuilder{DataSource=destination,Pooling=false}.ToString();await using var source=new SqliteConnection(sourceString);await using var target=new SqliteConnection(targetString);await source.OpenAsync(token);await target.OpenAsync(token);source.BackupDatabase(target);}
}
