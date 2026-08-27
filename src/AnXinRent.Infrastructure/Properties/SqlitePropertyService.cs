using AnXinRent.Application.Properties;
using AnXinRent.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Properties;

public sealed class SqlitePropertyService(AppDataPaths paths) : IPropertyService
{
    private readonly DbContextOptions<AnXinRentDbContext> _options = SqliteOptionsFactory.Create(paths);

    public async Task<IReadOnlyList<PropertyDto>> ListAsync(
        bool includeArchived = false,
        CancellationToken cancellationToken = default)
    {
        await using var context = new AnXinRentDbContext(_options);
        var query = context.Properties.AsNoTracking();
        if (!includeArchived)
        {
            query = query.Where(property => !property.IsArchived);
        }

        var properties = await query.OrderBy(property => property.Name).ToListAsync(cancellationToken);
        var propertyIds = properties.Select(property => property.Id).ToList();
        var landlordIds = properties.Select(property => property.LandlordProfileId).Distinct().ToList();
        var units = await context.RentalUnits.AsNoTracking()
            .Where(unit => propertyIds.Contains(unit.PropertyId) && !unit.IsArchived)
            .OrderBy(unit => unit.Name)
            .ToListAsync(cancellationToken);
        var landlords = await context.LandlordProfiles.AsNoTracking()
            .Where(landlord => landlordIds.Contains(landlord.Id))
            .ToDictionaryAsync(landlord => landlord.Id, landlord => landlord.Name, cancellationToken);

        return properties.Select(property => ToDto(
            property,
            landlords.GetValueOrDefault(property.LandlordProfileId, "未知房东"),
            units.Where(unit => unit.PropertyId == property.Id))).ToList();
    }

    public async Task<PropertyDto> SaveAsync(
        SavePropertyRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = Required(request.Name, 120, "房源名称");
        var address = Required(request.Address, 300, "详细地址");
        if (request.MonthlyRentCents < 0 || request.DepositCents < 0)
        {
            throw new ArgumentException("租金和押金不能是负数。", nameof(request));
        }

        var roomNames = request.IsSharedRental
            ? request.RoomNames.Select(room => Required(room, 80, "房间名称"))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            : ["整套"];
        if (request.IsSharedRental && roomNames.Count == 0)
        {
            throw new ArgumentException("合租房源至少要填写一个房间名称。", nameof(request));
        }

        await using var context = new AnXinRentDbContext(_options);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var landlord = await context.LandlordProfiles.SingleOrDefaultAsync(
            candidate => candidate.Id == request.LandlordProfileId && candidate.IsActive,
            cancellationToken) ?? throw new InvalidOperationException("请选择一份正在使用的房东资料。");
        var now = DateTimeOffset.UtcNow;
        PropertyRecord property;
        var rebuildUnits = true;
        if (request.Id is null)
        {
            property = new PropertyRecord
            {
                Id = Guid.NewGuid(), LandlordProfileId = landlord.Id, Name = name, Address = address,
                IsSharedRental = request.IsSharedRental, CreatedAtUtc = now, UpdatedAtUtc = now,
            };
            context.Properties.Add(property);
        }
        else
        {
            property = await context.Properties.SingleOrDefaultAsync(
                candidate => candidate.Id == request.Id.Value,
                cancellationToken) ?? throw new InvalidOperationException("找不到要修改的房源，请刷新后重试。");
            var oldMode = property.IsSharedRental;
            property.LandlordProfileId = landlord.Id;
            property.Name = name;
            property.Address = address;
            property.IsSharedRental = request.IsSharedRental;
            property.IsArchived = false;
            property.UpdatedAtUtc = now;
            var oldUnits = await context.RentalUnits.Where(unit => unit.PropertyId == property.Id).ToListAsync(cancellationToken);
            var hasContracts = await context.Contracts.AnyAsync(
                contract => oldUnits.Select(unit => unit.Id).Contains(contract.RentalUnitId),
                cancellationToken);
            if (hasContracts)
            {
                var oldNames = oldUnits.Select(unit => unit.Name).OrderBy(value => value).ToList();
                var newNames = roomNames.OrderBy(value => value).ToList();
                if (oldMode != request.IsSharedRental || !oldNames.SequenceEqual(newNames, StringComparer.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("这套房源已有合同，不能改变整租/合租方式或房间结构。可新增另一套房源，历史合同会继续保留。");
                }

                foreach (var unit in oldUnits)
                {
                    unit.MonthlyRentCents = request.MonthlyRentCents;
                    unit.DepositCents = request.DepositCents;
                    unit.UpdatedAtUtc = now;
                }
                rebuildUnits = false;
            }
            else
            {
                context.RentalUnits.RemoveRange(oldUnits);
            }
        }

        foreach (var roomName in rebuildUnits ? roomNames : [])
        {
            context.RentalUnits.Add(new RentalUnitRecord
            {
                Id = Guid.NewGuid(), PropertyId = property.Id, Name = roomName,
                MonthlyRentCents = request.MonthlyRentCents, DepositCents = request.DepositCents,
                IsWholeProperty = !request.IsSharedRental, CreatedAtUtc = now, UpdatedAtUtc = now,
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDto(property, landlord.Name, await context.RentalUnits.AsNoTracking()
            .Where(unit => unit.PropertyId == property.Id).OrderBy(unit => unit.Name).ToListAsync(cancellationToken));
    }

    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var context = new AnXinRentDbContext(_options);
        var property = await context.Properties.SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("找不到这套房源，请刷新后重试。");
        property.IsArchived = true;
        property.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    private static string Required(string value, int maxLength, string fieldName)
    {
        var normalized = value.Trim();
        if (normalized.Length == 0) throw new ArgumentException($"请填写{fieldName}。");
        if (normalized.Length > maxLength) throw new ArgumentException($"{fieldName}不能超过 {maxLength} 个字。");
        return normalized;
    }

    private static PropertyDto ToDto(PropertyRecord property, string landlordName, IEnumerable<RentalUnitRecord> units) => new(
        property.Id, property.LandlordProfileId, landlordName, property.Name, property.Address,
        property.IsSharedRental, property.IsArchived,
        units.Select(unit => new RentalUnitDto(unit.Id, unit.Name, unit.MonthlyRentCents, unit.DepositCents, unit.IsWholeProperty)).ToList(),
        property.UpdatedAtUtc);
}
