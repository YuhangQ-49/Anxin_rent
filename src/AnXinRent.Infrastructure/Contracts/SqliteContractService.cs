using AnXinRent.Application.Contracts;
using AnXinRent.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Contracts;

public sealed class SqliteContractService(AppDataPaths paths) : IContractService
{
    private readonly DbContextOptions<AnXinRentDbContext> _options = SqliteOptionsFactory.Create(paths);

    public async Task<IReadOnlyList<ContractDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = new AnXinRentDbContext(_options);
        var contracts = await db.Contracts.AsNoTracking().OrderByDescending(x => x.StartDate).ToListAsync(cancellationToken);
        var units = await UnitNamesAsync(db, cancellationToken);
        var tenants = await db.Tenants.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
        return contracts.Select(x => ToDto(x, units.GetValueOrDefault(x.RentalUnitId, "未知房源"), tenants.GetValueOrDefault(x.TenantId, "未知租客"))).ToList();
    }

    public async Task<IReadOnlyList<RentalUnitOptionDto>> ListUnitOptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = new AnXinRentDbContext(_options);
        var properties = await db.Properties.AsNoTracking().Where(x => !x.IsArchived).ToDictionaryAsync(x => x.Id, cancellationToken);
        return (await db.RentalUnits.AsNoTracking().Where(x => !x.IsArchived && properties.Keys.Contains(x.PropertyId)).OrderBy(x => x.Name).ToListAsync(cancellationToken))
            .Select(x => new RentalUnitOptionDto(x.Id, $"{properties[x.PropertyId].Name} · {x.Name}", x.MonthlyRentCents, x.DepositCents)).ToList();
    }

    public async Task<IReadOnlyList<TenantOptionDto>> ListTenantOptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = new AnXinRentDbContext(_options);
        return (await db.Tenants.AsNoTracking().Where(x => !x.IsArchived).OrderBy(x => x.Name).ToListAsync(cancellationToken))
            .Select(x => new TenantOptionDto(x.Id, string.IsNullOrWhiteSpace(x.Phone) ? x.Name : $"{x.Name} · {x.Phone}")).ToList();
    }

    public async Task<ContractDto> SaveAsync(SaveContractRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        await using var db = new AnXinRentDbContext(_options);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await db.RentalUnits.AnyAsync(x => x.Id == request.RentalUnitId && !x.IsArchived, cancellationToken)) throw new InvalidOperationException("请选择可用的房源或房间。");
        if (!await db.Tenants.AnyAsync(x => x.Id == request.TenantId && !x.IsArchived, cancellationToken)) throw new InvalidOperationException("请选择正在使用的租客资料。");
        if (!request.SaveAsDraft && await db.Contracts.AnyAsync(x => x.Id != request.Id && x.RentalUnitId == request.RentalUnitId && x.Status != "Draft" && x.Status != "Cancelled" && x.StartDate <= request.EndDate && request.StartDate <= x.EndDate, cancellationToken))
            throw new InvalidOperationException("这套房源在所选日期内已有合同，请调整日期或选择其他房间。");

        var now = DateTimeOffset.UtcNow;
        ContractRecord record;
        if (request.Id is null)
        {
            record = new ContractRecord { Id = Guid.NewGuid(), ContractNumber = await NextNumberAsync(db, cancellationToken), CreatedAtUtc = now, UpdatedAtUtc = now };
            db.Contracts.Add(record);
        }
        else
        {
            record = await db.Contracts.SingleOrDefaultAsync(x => x.Id == request.Id, cancellationToken) ?? throw new InvalidOperationException("找不到要修改的合同，请刷新后重试。");
            if (record.Status is not ("Draft" or "Pending" or "Active")) throw new InvalidOperationException("这份历史合同不能直接修改。");
            record.UpdatedAtUtc = now;
        }
        if (!string.IsNullOrWhiteSpace(request.ContractNumber)) record.ContractNumber = request.ContractNumber.Trim();
        record.RentalUnitId = request.RentalUnitId; record.TenantId = request.TenantId;
        record.StartDate = request.StartDate; record.EndDate = request.EndDate; record.MoveInDate = request.MoveInDate;
        record.MonthlyRentCents = request.MonthlyRentCents; record.DepositCents = request.DepositCents;
        record.PaymentIntervalMonths = request.PaymentIntervalMonths; record.FirstDueDate = request.FirstDueDate;
        record.GraceDays = request.GraceDays; record.ActivationDate = request.ActivationDate;
        record.Status = request.SaveAsDraft ? "Draft" : request.StartDate > DateOnly.FromDateTime(DateTime.Today) ? "Pending" : "Active";
        record.Notes = request.Notes?.Trim(); record.PreviousContractId = request.PreviousContractId;
        if (!request.SaveAsDraft && request.PreviousContractId is Guid previousId)
        {
            var previous = await db.Contracts.SingleOrDefaultAsync(x => x.Id == previousId, cancellationToken)
                ?? throw new InvalidOperationException("找不到原合同，不能完成续租。");
            previous.Status = "Renewed"; previous.UpdatedAtUtc = now;
        }
        await db.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken);
        var units = await UnitNamesAsync(db, cancellationToken); var tenant = await db.Tenants.AsNoTracking().SingleAsync(x => x.Id == record.TenantId, cancellationToken);
        return ToDto(record, units[record.RentalUnitId], tenant.Name);
    }

    public async Task CancelAsync(Guid id, string reason, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("请填写作废原因。");
        await using var db = new AnXinRentDbContext(_options);
        var record = await db.Contracts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken) ?? throw new InvalidOperationException("找不到这份合同。");
        record.Status = "Cancelled"; record.Notes = $"{record.Notes}\n作废原因：{reason.Trim()}".Trim(); record.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ContractDto> CreateRenewalAsync(Guid previousContractId, CancellationToken cancellationToken = default)
    {
        await using var db = new AnXinRentDbContext(_options);
        var previous = await db.Contracts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == previousContractId, cancellationToken)
            ?? throw new InvalidOperationException("找不到原合同。");
        if (previous.Status is "Cancelled" or "MovedOut") throw new InvalidOperationException("已作废或已退租的合同不能直接续租。");
        var start = previous.EndDate.AddDays(1); var end = start.AddYears(1).AddDays(-1);
        return await SaveAsync(new SaveContractRequest(null, null, previous.RentalUnitId, previous.TenantId, start, end, start,
            previous.MonthlyRentCents, previous.DepositCents, previous.PaymentIntervalMonths, start, previous.GraceDays,
            start, true, "由续租功能创建的草稿", previous.Id), cancellationToken);
    }

    private static void Validate(SaveContractRequest x)
    {
        if (x.EndDate < x.StartDate) throw new ArgumentException("合同结束日期不能早于开始日期。");
        if (x.MoveInDate < x.StartDate || x.MoveInDate > x.EndDate) throw new ArgumentException("入住日期必须在合同租期内。");
        if (x.MonthlyRentCents < 0 || x.DepositCents < 0) throw new ArgumentException("租金和押金不能是负数。");
        if (x.PaymentIntervalMonths is < 1 or > 24) throw new ArgumentException("付款周期请输入 1 到 24 个月。");
        if (x.GraceDays is < 0 or > 90) throw new ArgumentException("宽限天数请输入 0 到 90 天。");
    }

    private static async Task<string> NextNumberAsync(AnXinRentDbContext db, CancellationToken token)
    {
        var prefix = $"HT-{DateTime.Today:yyyyMMdd}-"; var count = await db.Contracts.CountAsync(x => x.ContractNumber.StartsWith(prefix), token);
        return $"{prefix}{count + 1:000}";
    }
    private static async Task<Dictionary<Guid, string>> UnitNamesAsync(AnXinRentDbContext db, CancellationToken token)
    {
        var properties = await db.Properties.AsNoTracking().ToDictionaryAsync(x => x.Id, token);
        return (await db.RentalUnits.AsNoTracking().ToListAsync(token)).ToDictionary(x => x.Id, x => properties.TryGetValue(x.PropertyId, out var p) ? $"{p.Name} · {x.Name}" : x.Name);
    }
    private static ContractDto ToDto(ContractRecord x, string unit, string tenant) => new(x.Id, x.ContractNumber, x.RentalUnitId, unit, x.TenantId, tenant, x.StartDate, x.EndDate, x.MoveInDate, x.MonthlyRentCents, x.DepositCents, x.PaymentIntervalMonths, x.FirstDueDate, x.GraceDays, x.ActivationDate, x.Status, x.Notes, x.PreviousContractId, x.UpdatedAtUtc);
}
