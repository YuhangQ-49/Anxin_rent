using AnXinRent.Infrastructure.Data;
using AnXinRent.Infrastructure.Landlords;
using AnXinRent.Infrastructure.Settings;
using Microsoft.Data.Sqlite;

namespace AnXinRent.Tests;

public sealed class AppSettingsServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "AnXinRent.Tests", Guid.NewGuid().ToString("N"));
    private readonly string _second = Path.Combine(Path.GetTempPath(), "AnXinRent.SecondBackup.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Password_IsHashed_Verified_AndPersistsAfterRestart()
    {
        var (paths, service) = await CreateAsync();
        await service.SetPasswordAsync(null, "abc123");

        Assert.True(await service.VerifyPasswordAsync("abc123"));
        Assert.False(await service.VerifyPasswordAsync("wrong-password"));
        Assert.True((await new SqliteAppSettingsService(paths).GetAsync()).HasPassword);

        await using (var connection = new SqliteConnection($"Data Source={paths.DatabasePath};Pooling=False"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT Value FROM app_settings WHERE Key = 'password_hash'";
            Assert.NotEqual("abc123", (string?)await command.ExecuteScalarAsync());
        }
    }

    [Fact]
    public async Task ExistingPassword_RequiresCorrectCurrentPassword_AndCanBeDisabled()
    {
        var (_, service) = await CreateAsync();
        await service.SetPasswordAsync(null, "abc123");
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SetPasswordAsync("bad", "new456"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DisablePasswordAsync("bad"));

        await service.DisablePasswordAsync("abc123");
        Assert.False((await service.GetAsync()).HasPassword);
    }

    [Fact]
    public async Task LocalReset_RemovesOnlyPassword()
    {
        var (_, service) = await CreateAsync();
        await service.SetPasswordAsync(null, "abc123");
        await service.SetLargeFontAsync(true);
        await service.ResetPasswordOnThisComputerAsync();
        var settings = await service.GetAsync();
        Assert.False(settings.HasPassword);
        Assert.True(settings.LargeFont);
    }

    [Fact]
    public async Task AutomaticBackup_IsCopiedToSecondLocation()
    {
        var (paths, service) = await CreateAsync();
        await service.SetSecondBackupDirectoryAsync(_second);
        var result = await new AnXinRent.Infrastructure.DataTools.LocalBackupService(paths).CreateAutomaticBackupAsync();
        Assert.True(File.Exists(result.FilePath));
        Assert.Single(Directory.GetFiles(_second, "安心收租-自动备份-*.anxinbackup"));
    }

    private async Task<(AppDataPaths, SqliteAppSettingsService)> CreateAsync()
    {
        var paths = new AppDataPaths(_dir);
        await new SqliteLandlordProfileService(paths).InitializeAsync();
        return (paths, new SqliteAppSettingsService(paths));
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        if (Directory.Exists(_second)) Directory.Delete(_second, true);
    }
}
