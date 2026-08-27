using AnXinRent.Application.Landlords;
using AnXinRent.Infrastructure.Data;
using AnXinRent.Infrastructure.Landlords;

namespace AnXinRent.Tests;

public sealed class LandlordProfileServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "AnXinRent.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task SaveAsync_PersistsAcrossServiceRestart()
    {
        var firstStore = await CreateStoreAsync();
        var saved = await firstStore.ProfileService.SaveAsync(new SaveLandlordProfileRequest(
            null,
            "王女士",
            "13800000000",
            "王女士房租收据",
            true));

        var restartedStore = await CreateStoreAsync();
        var profiles = await restartedStore.ProfileService.ListAsync();

        var profile = Assert.Single(profiles);
        Assert.Equal(saved.Id, profile.Id);
        Assert.Equal("王女士", profile.Name);
        Assert.Equal("王女士房租收据", profile.ReceiptTitle);
        Assert.True(profile.IsDefault);
        Assert.True(profile.IsActive);
    }

    [Fact]
    public async Task SaveAsync_OnlyOneProfileRemainsDefault()
    {
        var store = await CreateStoreAsync();
        var first = await store.ProfileService.SaveAsync(new SaveLandlordProfileRequest(
            null, "本人", null, null, true));
        var second = await store.ProfileService.SaveAsync(new SaveLandlordProfileRequest(
            null, "父母", null, null, true));

        var profiles = await store.ProfileService.ListAsync();

        Assert.False(profiles.Single(profile => profile.Id == first.Id).IsDefault);
        Assert.True(profiles.Single(profile => profile.Id == second.Id).IsDefault);
        Assert.Single(profiles, profile => profile.IsDefault);
    }

    [Fact]
    public async Task DeactivateAsync_RejectsLastActiveProfile()
    {
        var store = await CreateStoreAsync();
        var profile = await store.ProfileService.SaveAsync(new SaveLandlordProfileRequest(
            null, "唯一房东", null, null, true));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => store.ProfileService.DeactivateAsync(profile.Id));

        Assert.Contains("至少要保留一份", exception.Message);
    }

    [Fact]
    public async Task DeactivateAsync_MovesDefaultToRemainingProfile()
    {
        var store = await CreateStoreAsync();
        var first = await store.ProfileService.SaveAsync(new SaveLandlordProfileRequest(
            null, "本人", null, null, true));
        var second = await store.ProfileService.SaveAsync(new SaveLandlordProfileRequest(
            null, "父母", null, null, false));

        await store.ProfileService.DeactivateAsync(first.Id);
        var profiles = await store.ProfileService.ListAsync();

        Assert.False(profiles.Single(profile => profile.Id == first.Id).IsActive);
        Assert.True(profiles.Single(profile => profile.Id == second.Id).IsDefault);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private async Task<SqliteLandlordProfileService> CreateStoreAsync()
    {
        var store = new SqliteLandlordProfileService(new AppDataPaths(_directory));
        await store.InitializeAsync();
        return store;
    }
}
