using System.IO.Compression;using AnXinRent.Application.Landlords;using AnXinRent.Infrastructure.Data;using AnXinRent.Infrastructure.DataTools;using AnXinRent.Infrastructure.Landlords;
namespace AnXinRent.Tests;
public sealed class DataSafetyTests:IDisposable
{
 private readonly string _dir=Path.Combine(Path.GetTempPath(),"AnXinRent.Tests",Guid.NewGuid().ToString("N"));
 [Fact]public async Task BackupAndRestore_ReturnsDatabaseToSnapshot()
 {
  var paths=new AppDataPaths(_dir);var store=new SqliteLandlordProfileService(paths);await store.InitializeAsync();await store.ProfileService.SaveAsync(new(null,"备份前房东",null,null,true));var backup=Path.Combine(_dir,"safe.anxinbackup");var service=new LocalBackupService(paths);await service.CreateBackupAsync(backup);await store.ProfileService.SaveAsync(new(null,"备份后新增",null,null,false));Assert.Equal(2,(await store.ProfileService.ListAsync()).Count);
  await service.RestoreAsync(backup);var restarted=new SqliteLandlordProfileService(paths);await restarted.InitializeAsync();var profile=Assert.Single(await restarted.ProfileService.ListAsync());Assert.Equal("备份前房东",profile.Name);
 }
 [Fact]public async Task ExcelExport_IsValidOpenXmlZipAndOmitsIdentityHeader()
 {
  var paths=new AppDataPaths(_dir);var store=new SqliteLandlordProfileService(paths);await store.InitializeAsync();await store.ProfileService.SaveAsync(new(null,"本人",null,null,true));var file=Path.Combine(_dir,"export.xlsx");await new SimpleExcelExportService(paths).ExportExcelAsync(file);using var zip=ZipFile.OpenRead(file);Assert.NotNull(zip.GetEntry("xl/workbook.xml"));Assert.Equal(6,zip.Entries.Count(x=>x.FullName.StartsWith("xl/worksheets/")));var all=string.Join("",zip.Entries.Where(x=>x.FullName.EndsWith(".xml")).Select(Read));Assert.DoesNotContain("身份证号码",all);
 }
 [Fact]public async Task Restore_RejectsUnrecognizedArchiveWithoutOverwritingData()
 {
  var paths=new AppDataPaths(_dir);var store=new SqliteLandlordProfileService(paths);await store.InitializeAsync();await store.ProfileService.SaveAsync(new(null,"安全资料",null,null,true));var bad=Path.Combine(_dir,"bad.anxinbackup");using(var zip=ZipFile.Open(bad,ZipArchiveMode.Create))zip.CreateEntry("random.txt");await Assert.ThrowsAsync<InvalidOperationException>(()=>new LocalBackupService(paths).RestoreAsync(bad));Assert.Equal("安全资料",Assert.Single(await store.ProfileService.ListAsync()).Name);
 }
 private static string Read(ZipArchiveEntry entry){using var reader=new StreamReader(entry.Open());return reader.ReadToEnd();}
 public void Dispose(){if(Directory.Exists(_dir))Directory.Delete(_dir,true);}
}
