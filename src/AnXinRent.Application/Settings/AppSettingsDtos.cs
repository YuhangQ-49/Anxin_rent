namespace AnXinRent.Application.Settings;
public sealed record AppSettingsDto(bool HasPassword,bool LargeFont,string?SecondBackupDirectory);
public interface IAppSettingsService
{
 Task<AppSettingsDto>GetAsync(CancellationToken cancellationToken=default);
 Task<bool>VerifyPasswordAsync(string password,CancellationToken cancellationToken=default);
 Task SetPasswordAsync(string?currentPassword,string newPassword,CancellationToken cancellationToken=default);
 Task DisablePasswordAsync(string currentPassword,CancellationToken cancellationToken=default);
 Task ResetPasswordOnThisComputerAsync(CancellationToken cancellationToken=default);
 Task SetLargeFontAsync(bool enabled,CancellationToken cancellationToken=default);
 Task SetSecondBackupDirectoryAsync(string?directory,CancellationToken cancellationToken=default);
}
