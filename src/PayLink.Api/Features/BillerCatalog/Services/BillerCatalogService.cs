using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PayLink.Api.Features.BillerCatalog.DTOs;
using PayLink.Api.Features.BillerCatalog.Contracts;
using PayLink.Api.Features.BillerCatalog.Models;
using PayLink.Api.Infrastructure.Persistence;
using PayLink.Api.Features.AccountsWallet.Models;

namespace PayLink.Api.Features.BillerCatalog.Services;

public sealed class BillerCatalogService(PayLinkDbContext db, IMemoryCache? cache = null) : IBillerCatalog
{
    private static readonly TimeSpan ValidationCacheDuration = TimeSpan.FromSeconds(30);
    private readonly IMemoryCache _cache = cache ?? new MemoryCache(new MemoryCacheOptions());

    public async Task<IReadOnlyList<Biller>> ListAsync(CancellationToken ct, bool includeDisabled = false)
    {
        var query = db.Billers.AsQueryable();
        if (!includeDisabled) query = query.Where(x => x.IsEnabled);
        return await query.Include(x => x.Services.Where(s => includeDisabled || s.IsEnabled))
            .ThenInclude(x => x.InputFields).AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
    }

    public async Task<Biller?> GetAsync(Guid id, CancellationToken ct, bool includeDisabled = false)
    {
        var query = db.Billers.AsQueryable();
        if (!includeDisabled) query = query.Where(x => x.IsEnabled);
        return await query.Include(x => x.Services.Where(service => includeDisabled || service.IsEnabled))
            .ThenInclude(x => x.InputFields).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<Biller> AddAsync(CreateBillerDto dto, Guid actorId, CancellationToken ct)
    {
        ValidateCode(dto.Code);
        var code = dto.Code.Trim().ToUpperInvariant();
        if (await db.Billers.AnyAsync(x => x.Code == code, ct))
            throw new InvalidOperationException("A biller with this code already exists.");
        var entity = new Biller
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = dto.Name.Trim(),
            Category = dto.Category.Trim(),
            Protocol = dto.Protocol.Trim()
        };
        db.Billers.Add(entity);
        db.AuditLogs.Add(new AuditLog
        {
            ActorId = actorId,
            Action = "CREATE",
            EntityType = "Biller",
            EntityId = entity.Id,
            Reason = "Admin catalog management",
            Details = $"Created biller {entity.Code} ({entity.Name})."
        });
        await db.SaveChangesAsync(ct);
        return entity;
    }


    public async Task<CatalogPaymentValidation> ValidatePaymentAsync(Guid serviceId, decimal amount,
        IReadOnlyDictionary<string, string> customerInputs, CancellationToken ct)
    {
        var service = await GetValidationSnapshotAsync(serviceId, ct);
        if (service is null) return new(false, null, ["Biller service was not found."]);
        var errors = new List<string>();
        if (!service.IsEnabled || !service.BillerIsEnabled)
            errors.Add("This biller service is disabled.");
        if (amount < service.MinimumAmount || amount > service.MaximumAmount)
            errors.Add($"Amount must be between {service.MinimumAmount:0.00} and {service.MaximumAmount:0.00} EGP.");
        errors.AddRange(ValidateInput(service.InputFields, customerInputs));
        var snapshot = new BillerServiceSnapshot(service.Id, service.BillerCode,
            service.BillerName, service.BillerProtocol,
            service.MinimumAmount, service.MaximumAmount);
        return new(errors.Count == 0, snapshot, errors);
    }

    private async Task<ValidationSnapshot?> GetValidationSnapshotAsync(Guid serviceId, CancellationToken ct)
    {
        return await _cache.GetOrCreateAsync($"biller-validation:{serviceId}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = ValidationCacheDuration;
            var service = await db.BillerServices.Include(x => x.Biller)
                .Include(x => x.InputFields).AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == serviceId, ct);
            return service is null
                ? null
                : new ValidationSnapshot(
                    service.Id,
                    service.IsEnabled,
                    service.Biller?.IsEnabled == true,
                    service.Biller?.Code ?? "",
                    service.Biller?.Name ?? "",
                    service.Biller?.Protocol ?? "",
                    service.MinimumAmount,
                    service.MaximumAmount,
                    service.InputFields.Select(field => new InputValidationRule(
                        field.Name, field.Label, field.IsRequired, field.ValidationPattern)).ToArray());
        });
    }

    public async Task<Biller?> UpdateAsync(Guid id, UpdateBillerDto dto, Guid actorId, CancellationToken ct)
    {
        var entity = await db.Billers.FindAsync([id], ct);
        if (entity is null) return null;
        var previous = $"Name={entity.Name}; Category={entity.Category}; Protocol={entity.Protocol}; Enabled={entity.IsEnabled}";
        entity.Name = dto.Name.Trim(); entity.Category = dto.Category.Trim();
        entity.Protocol = dto.Protocol.Trim(); entity.IsEnabled = dto.IsEnabled;
        db.AuditLogs.Add(new AuditLog
        {
            ActorId = actorId,
            Action = "UPDATE",
            EntityType = "Biller",
            EntityId = entity.Id,
            Reason = "Admin catalog management",
            Details = $"Before: {previous}. After: Name={entity.Name}; Category={entity.Category}; Protocol={entity.Protocol}; Enabled={entity.IsEnabled}."
        });
        await db.SaveChangesAsync(ct);
        foreach (var serviceId in await db.BillerServices
                     .Where(service => service.BillerId == id)
                     .Select(service => service.Id).ToListAsync(ct))
            _cache.Remove($"biller-validation:{serviceId}");
        return entity;
    }

    public async Task<BillerService?> AddServiceAsync(Guid billerId, CreateBillerServiceDto dto, Guid actorId, CancellationToken ct)
    {
        var biller = await db.Billers.FindAsync([billerId], ct);
        if (biller is null) return null;
        ValidateCode(dto.Code);
        ValidateAmounts(dto.MinimumAmount, dto.MaximumAmount);
        var code = dto.Code.Trim().ToUpperInvariant();
        if (await db.BillerServices.AnyAsync(x => x.BillerId == billerId && x.Code == code, ct))
            throw new InvalidOperationException("This service code already exists for the biller.");
        var service = new BillerService
        {
            Id = Guid.NewGuid(),
            BillerId = billerId,
            Code = code,
            Name = dto.Name.Trim(),
            MinimumAmount = dto.MinimumAmount,
            MaximumAmount = dto.MaximumAmount,
            InputFields = dto.InputFields.Select(ToEntity).ToList()
        };
        db.BillerServices.Add(service);
        db.AuditLogs.Add(new AuditLog
        {
            ActorId = actorId,
            Action = "CREATE",
            EntityType = "BillerService",
            EntityId = service.Id,
            Reason = "Admin catalog management",
            Details = $"Created service {service.Code} for biller {biller.Code}; bounds={service.MinimumAmount:0.00}-{service.MaximumAmount:0.00} EGP."
        });
        await db.SaveChangesAsync(ct);
        _cache.Remove($"biller-validation:{service.Id}");
        return service;
    }

    public async Task<BillerService?> UpdateServiceAsync(Guid id, UpdateBillerServiceDto dto, Guid actorId, CancellationToken ct)
    {
        var service = await db.BillerServices.Include(x => x.InputFields).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (service is null) return null;
        ValidateAmounts(dto.MinimumAmount, dto.MaximumAmount);
        var previous = $"Name={service.Name}; Min={service.MinimumAmount}; Max={service.MaximumAmount}; Enabled={service.IsEnabled}";
        service.Name = dto.Name.Trim(); service.MinimumAmount = dto.MinimumAmount;
        service.MaximumAmount = dto.MaximumAmount; service.IsEnabled = dto.IsEnabled;
        db.BillerInputFields.RemoveRange(service.InputFields);
        service.InputFields = dto.InputFields.Select(ToEntity).ToList();
        db.AuditLogs.Add(new AuditLog
        {
            ActorId = actorId,
            Action = "UPDATE",
            EntityType = "BillerService",
            EntityId = service.Id,
            Reason = "Admin catalog management",
            Details = $"Before: {previous}. After: Name={service.Name}; Min={service.MinimumAmount}; Max={service.MaximumAmount}; Enabled={service.IsEnabled}."
        });
        await db.SaveChangesAsync(ct);
        _cache.Remove($"biller-validation:{service.Id}");
        return service;
    }

    public static void ValidateAmounts(decimal min, decimal max)
    {
        if (min < 0 || max <= 0 || min > max || decimal.Round(min, 2) != min || decimal.Round(max, 2) != max)
            throw new ArgumentException("Amount bounds must be positive, ordered and have at most two decimal places.");
    }

    public static IReadOnlyList<string> ValidateInput(BillerService service, IReadOnlyDictionary<string, string> values)
        => ValidateInput(service.InputFields.Select(field => new InputValidationRule(
            field.Name, field.Label, field.IsRequired, field.ValidationPattern)), values);

    private static IReadOnlyList<string> ValidateInput(
        IEnumerable<InputValidationRule> fields,
        IReadOnlyDictionary<string, string> values)
    {
        var errors = new List<string>();
        foreach (var field in fields)
        {
            values.TryGetValue(field.Name, out var value);
            if (field.IsRequired && string.IsNullOrWhiteSpace(value))
            { errors.Add($"{field.Label} is required."); continue; }
            if (!string.IsNullOrWhiteSpace(value) && field.ValidationPattern is { Length: > 0 } pattern)
            {
                try
                {
                    if (!Regex.IsMatch(value, pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)))
                        errors.Add($"{field.Label} has an invalid format.");
                }
                catch (RegexMatchTimeoutException)
                {
                    errors.Add($"{field.Label} could not be validated safely.");
                }
            }
        }
        return errors;
    }

    private static BillerInputField ToEntity(InputFieldDto x)
    {
        if (!string.IsNullOrWhiteSpace(x.ValidationPattern))
        {
            try { _ = new Regex(x.ValidationPattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)); }
            catch (ArgumentException) { throw new ArgumentException($"Input field '{x.Name}' has an invalid validation pattern."); }
        }
        return new BillerInputField
        {
            Id = Guid.NewGuid(),
            Name = x.Name.Trim(),
            Label = x.Label.Trim(),
            DataType = x.DataType,
            IsRequired = x.IsRequired,
            ValidationPattern = x.ValidationPattern
        };
    }
    private static void ValidateCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > 30 ||
            !Regex.IsMatch(code, "^[A-Za-z0-9_-]+$"))
            throw new ArgumentException("Biller code must contain only letters, digits, underscore or hyphen.");
    }

    private sealed record ValidationSnapshot(
        Guid Id,
        bool IsEnabled,
        bool BillerIsEnabled,
        string BillerCode,
        string BillerName,
        string BillerProtocol,
        decimal MinimumAmount,
        decimal MaximumAmount,
        IReadOnlyList<InputValidationRule> InputFields);

    private sealed record InputValidationRule(
        string Name,
        string Label,
        bool IsRequired,
        string? ValidationPattern);
}
