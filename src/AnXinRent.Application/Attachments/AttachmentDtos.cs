namespace AnXinRent.Application.Attachments;
public sealed record AttachmentOwnerDto(string OwnerType,Guid OwnerId,string DisplayName)
{public string Key=>$"{OwnerType}:{OwnerId}";}
public sealed record AttachmentDto(Guid Id,string OwnerType,Guid OwnerId,string OwnerName,string OriginalFileName,string ManagedPath,string MimeType,long SizeBytes,bool IsArchived,DateTimeOffset CreatedAtUtc)
{public string SizeText=>SizeBytes<1024*1024?$"{SizeBytes/1024d:N1} KB":$"{SizeBytes/1024d/1024d:N1} MB";public string TypeText=>OwnerType switch{"Property"=>"房源","Tenant"=>"租客","Contract"=>"合同","Repair"=>"维修",_=>OwnerType};}
public interface IAttachmentService
{
 Task<IReadOnlyList<AttachmentOwnerDto>>ListOwnersAsync(CancellationToken cancellationToken=default);
 Task<IReadOnlyList<AttachmentDto>>ListAsync(bool includeArchived=false,CancellationToken cancellationToken=default);
 Task<AttachmentDto>AddAsync(string ownerType,Guid ownerId,string sourceFilePath,CancellationToken cancellationToken=default);
 Task ArchiveAsync(Guid id,CancellationToken cancellationToken=default);
}
