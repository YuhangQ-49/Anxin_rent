using AnXinRent.Application.Landlords;using AnXinRent.Infrastructure.Attachments;using AnXinRent.Infrastructure.Data;using AnXinRent.Infrastructure.Landlords;using AnXinRent.Infrastructure.Tenants;
namespace AnXinRent.Tests;
public sealed class AttachmentServiceTests:IDisposable
{
 private readonly string _dir=Path.Combine(Path.GetTempPath(),"AnXinRent.Tests",Guid.NewGuid().ToString("N"));
 [Fact]public async Task Add_CopiesAllowedFileIntoManagedDirectory()
 {var(paths,service,owner)=await Create();var source=Path.Combine(_dir,"contract.pdf");await File.WriteAllTextAsync(source,"synthetic pdf test");var saved=await service.AddAsync(owner.OwnerType,owner.OwnerId,source);File.Delete(source);Assert.True(File.Exists(saved.ManagedPath));Assert.StartsWith(paths.AttachmentsDirectory,saved.ManagedPath,StringComparison.OrdinalIgnoreCase);Assert.Equal("contract.pdf",saved.OriginalFileName);}
 [Fact]public async Task Add_RejectsUnsupportedOrOversizedFiles()
 {var(_,service,owner)=await Create();var text=Path.Combine(_dir,"bad.txt");await File.WriteAllTextAsync(text,"test");await Assert.ThrowsAsync<ArgumentException>(()=>service.AddAsync(owner.OwnerType,owner.OwnerId,text));var large=Path.Combine(_dir,"large.pdf");await using(var stream=new FileStream(large,FileMode.Create))stream.SetLength(20L*1024*1024+1);await Assert.ThrowsAsync<ArgumentException>(()=>service.AddAsync(owner.OwnerType,owner.OwnerId,large));}
 [Fact]public async Task Archive_HidesRecordButKeepsManagedFile()
 {var(_,service,owner)=await Create();var source=Path.Combine(_dir,"photo.jpg");await File.WriteAllBytesAsync(source,[1,2,3]);var saved=await service.AddAsync(owner.OwnerType,owner.OwnerId,source);await service.ArchiveAsync(saved.Id);Assert.Empty(await service.ListAsync());Assert.True(Assert.Single(await service.ListAsync(true)).IsArchived);Assert.True(File.Exists(saved.ManagedPath));}
 private async Task<(AppDataPaths,ManagedAttachmentService,AnXinRent.Application.Attachments.AttachmentOwnerDto)>Create(){var paths=new AppDataPaths(_dir);var store=new SqliteLandlordProfileService(paths);await store.InitializeAsync();await store.ProfileService.SaveAsync(new(null,"本人",null,null,true));await new SqliteTenantService(paths).SaveAsync(new(null,"测试租客",null,null,null,null,null,1,null,null,null,null));var service=new ManagedAttachmentService(paths);var owner=Assert.Single(await service.ListOwnersAsync());return(paths,service,owner);}
 public void Dispose(){if(Directory.Exists(_dir))Directory.Delete(_dir,true);}
}
