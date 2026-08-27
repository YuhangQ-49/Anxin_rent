using AnXinRent.Application.Tenants;
using AnXinRent.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Tenants;

public sealed class SqliteTenantService(AppDataPaths paths) : ITenantService
{
    private readonly DbContextOptions<AnXinRentDbContext> _options = SqliteOptionsFactory.Create(paths);

    public async Task<IReadOnlyList<TenantDto>> ListAsync(bool includeArchived = false, CancellationToken cancellationToken = default)
    {
        await using var context = new AnXinRentDbContext(_options);
        var query = context.Tenants.AsNoTracking();
        if (!includeArchived) query = query.Where(x => !x.IsArchived);
        return (await query.OrderBy(x => x.Name).ToListAsync(cancellationToken)).Select(ToDto).ToList();
    }

    public async Task<TenantDto> SaveAsync(SaveTenantRequest request, CancellationToken cancellationToken = default)
    {
        var name = Required(request.Name, 80, "租客姓名");
        if (request.OccupantCount < 1 || request.OccupantCount > 50) throw new ArgumentException("入住人数请输入 1 到 50。", nameof(request));
        await using var context = new AnXinRentDbContext(_options);
        var now = DateTimeOffset.UtcNow;
        TenantRecord tenant;
        if (request.Id is null)
        {
            tenant = new TenantRecord { Id = Guid.NewGuid(), Name = name, CreatedAtUtc = now, UpdatedAtUtc = now };
            context.Tenants.Add(tenant);
        }
        else
        {
            tenant = await context.Tenants.SingleOrDefaultAsync(x => x.Id == request.Id, cancellationToken)
                ?? throw new InvalidOperationException("找不到要修改的租客，请刷新后重试。");
            tenant.Name = name; tenant.IsArchived = false; tenant.UpdatedAtUtc = now;
        }
        tenant.Phone = Optional(request.Phone, 30, "手机号");
        tenant.IdDocumentType = Optional(request.IdDocumentType, 30, "证件类型");
        if (request.Id is null || !string.IsNullOrWhiteSpace(request.IdNumber))
            tenant.IdNumber = Optional(request.IdNumber, 80, "证件号码");
        tenant.EmergencyContact = Optional(request.EmergencyContact, 100, "紧急联系人");
        tenant.Cohabitants = Optional(request.Cohabitants, 300, "同住人");
        tenant.OccupantCount = request.OccupantCount;
        tenant.WeChatNote = Optional(request.WeChatNote, 100, "微信备注");
        tenant.Vehicles = Optional(request.Vehicles, 200, "车辆"); tenant.Pets = Optional(request.Pets, 200, "宠物");
        tenant.Notes = Optional(request.Notes, 1000, "备注");
        await context.SaveChangesAsync(cancellationToken);
        return ToDto(tenant);
    }

    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var context = new AnXinRentDbContext(_options);
        var tenant = await context.Tenants.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("找不到这位租客，请刷新后重试。");
        if (await context.Contracts.AnyAsync(x => x.TenantId == id && (x.Status == "Active" || x.Status == "Pending"), cancellationToken))
            throw new InvalidOperationException("这位租客还有生效或待入住合同，请先处理合同再归档。");
        tenant.IsArchived = true; tenant.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    private static TenantDto ToDto(TenantRecord x) => new(x.Id, x.Name, x.Phone, x.IdDocumentType, Mask(x.IdNumber), x.EmergencyContact, x.Cohabitants, x.OccupantCount, x.WeChatNote, x.Vehicles, x.Pets, x.Notes, x.IsArchived, x.UpdatedAtUtc);
    private static string? Mask(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Length <= 4 ? new string('*', value.Length) : $"{value[..2]}{new string('*', value.Length - 4)}{value[^2..]}";
    private static string Required(string value, int max, string field) { var result = value.Trim(); if (result.Length == 0) throw new ArgumentException($"请填写{field}。"); if (result.Length > max) throw new ArgumentException($"{field}不能超过 {max} 个字。"); return result; }
    private static string? Optional(string? value, int max, string field) { var result = value?.Trim(); if (string.IsNullOrEmpty(result)) return null; if (result.Length > max) throw new ArgumentException($"{field}不能超过 {max} 个字。"); return result; }
}
