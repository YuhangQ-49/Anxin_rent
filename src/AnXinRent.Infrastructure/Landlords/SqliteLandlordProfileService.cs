using AnXinRent.Application.Landlords;
using AnXinRent.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Landlords;

public sealed class SqliteLandlordProfileService
{
    private readonly DbContextOptions<AnXinRentDbContext> _options;

    public SqliteLandlordProfileService(AppDataPaths paths)
    {
        _options = SqliteOptionsFactory.Create(paths);
        ProfileService = new Service(_options);
    }

    public ILandlordProfileService ProfileService { get; }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await LocalDatabaseInitializer.InitializeAsync(_options, cancellationToken);
    }

    private sealed class Service(DbContextOptions<AnXinRentDbContext> options) : ILandlordProfileService
    {
        public async Task<IReadOnlyList<LandlordProfileDto>> ListAsync(
            bool includeInactive = true,
            CancellationToken cancellationToken = default)
        {
            await using var context = new AnXinRentDbContext(options);
            var query = context.LandlordProfiles.AsNoTracking();
            if (!includeInactive)
            {
                query = query.Where(profile => profile.IsActive);
            }

            var profiles = await query
                .OrderByDescending(profile => profile.IsDefault)
                .ThenBy(profile => profile.Name)
                .ToListAsync(cancellationToken);
            return profiles.Select(ToDto).ToList();
        }

        public async Task<LandlordProfileDto> SaveAsync(
            SaveLandlordProfileRequest request,
            CancellationToken cancellationToken = default)
        {
            var name = request.Name.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("请填写房东名称。", nameof(request));
            }

            if (name.Length > 80)
            {
                throw new ArgumentException("房东名称不能超过 80 个字。", nameof(request));
            }

            await using var context = new AnXinRentDbContext(options);
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var now = DateTimeOffset.UtcNow;
            LandlordProfileRecord profile;

            if (request.Id is null)
            {
                profile = new LandlordProfileRecord
                {
                    Id = Guid.NewGuid(),
                    Name = name,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now,
                };
                context.LandlordProfiles.Add(profile);
            }
            else
            {
                profile = await context.LandlordProfiles.SingleOrDefaultAsync(
                    candidate => candidate.Id == request.Id.Value,
                    cancellationToken)
                    ?? throw new InvalidOperationException("找不到要修改的房东资料，请刷新后重试。");
                profile.Name = name;
                profile.UpdatedAtUtc = now;
            }

            profile.Phone = NormalizeOptional(request.Phone, 30, "手机号");
            profile.ReceiptTitle = NormalizeOptional(request.ReceiptTitle, 120, "收据抬头");
            profile.IsActive = true;

            var hasOtherActiveProfile = await context.LandlordProfiles.AnyAsync(
                candidate => candidate.Id != profile.Id && candidate.IsActive,
                cancellationToken);
            if (request.MakeDefault || !hasOtherActiveProfile)
            {
                await ClearDefaultAsync(context, profile.Id, now, cancellationToken);
                profile.IsDefault = true;
            }

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ToDto(profile);
        }

        public async Task SetDefaultAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await using var context = new AnXinRentDbContext(options);
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var profile = await context.LandlordProfiles.SingleOrDefaultAsync(
                candidate => candidate.Id == id,
                cancellationToken)
                ?? throw new InvalidOperationException("找不到这份房东资料，请刷新后重试。");
            if (!profile.IsActive)
            {
                throw new InvalidOperationException("已停用的房东资料不能设为默认，请先恢复使用。");
            }

            var now = DateTimeOffset.UtcNow;
            await ClearDefaultAsync(context, id, now, cancellationToken);
            profile.IsDefault = true;
            profile.UpdatedAtUtc = now;
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await using var context = new AnXinRentDbContext(options);
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var profile = await context.LandlordProfiles.SingleOrDefaultAsync(
                candidate => candidate.Id == id,
                cancellationToken)
                ?? throw new InvalidOperationException("找不到这份房东资料，请刷新后重试。");

            var remainingProfiles = await context.LandlordProfiles
                .Where(candidate => candidate.IsActive && candidate.Id != id)
                .ToListAsync(cancellationToken);
            var remaining = remainingProfiles
                .OrderBy(candidate => candidate.CreatedAtUtc)
                .FirstOrDefault();
            if (remaining is null)
            {
                throw new InvalidOperationException("至少要保留一份正在使用的房东资料，不能停用最后一份。");
            }

            var now = DateTimeOffset.UtcNow;
            profile.IsActive = false;
            profile.IsDefault = false;
            profile.UpdatedAtUtc = now;
            if (!await context.LandlordProfiles.AnyAsync(
                    candidate => candidate.IsActive && candidate.IsDefault && candidate.Id != id,
                    cancellationToken))
            {
                remaining.IsDefault = true;
                remaining.UpdatedAtUtc = now;
            }

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private static async Task ClearDefaultAsync(
            AnXinRentDbContext context,
            Guid exceptId,
            DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            var defaults = await context.LandlordProfiles
                .Where(candidate => candidate.IsDefault && candidate.Id != exceptId)
                .ToListAsync(cancellationToken);
            foreach (var existing in defaults)
            {
                existing.IsDefault = false;
                existing.UpdatedAtUtc = now;
            }
        }

        private static string? NormalizeOptional(string? value, int maxLength, string fieldName)
        {
            var normalized = value?.Trim();
            if (string.IsNullOrEmpty(normalized))
            {
                return null;
            }

            if (normalized.Length > maxLength)
            {
                throw new ArgumentException($"{fieldName}不能超过 {maxLength} 个字。");
            }

            return normalized;
        }

        private static LandlordProfileDto ToDto(LandlordProfileRecord profile) => new(
            profile.Id,
            profile.Name,
            profile.Phone,
            profile.ReceiptTitle,
            profile.IsDefault,
            profile.IsActive,
            profile.UpdatedAtUtc);
    }
}
