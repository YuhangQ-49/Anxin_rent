namespace AnXinRent.Application.DataTools;
public sealed record SearchResultDto(string Category,string Title,string Subtitle,string ReferenceId);
public sealed record BackupResult(string FilePath,DateTimeOffset CreatedAtUtc,long SizeBytes);
public interface ISearchService{Task<IReadOnlyList<SearchResultDto>>SearchAsync(string query,CancellationToken cancellationToken=default);}
public interface IDataExportService{Task ExportExcelAsync(string destinationPath,CancellationToken cancellationToken=default);}
public interface IBackupService
{
 Task<BackupResult>CreateBackupAsync(string destinationPath,CancellationToken cancellationToken=default);
 Task<BackupResult>CreateAutomaticBackupAsync(CancellationToken cancellationToken=default);
 Task RestoreAsync(string backupPath,CancellationToken cancellationToken=default);
 string DefaultBackupDirectory{get;}
}
