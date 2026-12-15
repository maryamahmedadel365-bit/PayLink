using Microsoft.EntityFrameworkCore;
using Npgsql;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.FeesCommissions.Repositories;

public sealed class CommissionRepository : ICommissionRepository
{
    private readonly PayLinkDbContext _db;

    public CommissionRepository(PayLinkDbContext db)
    {
        _db = db;
    }

    public Task<CommissionRecord?> GetByPaymentIdAsync(
        Guid paymentId,
        bool tracked = false,
        CancellationToken cancellationToken = default)
    {
        var query = _db.CommissionRecords.AsQueryable();

        if (!tracked)
        {
            query = query.AsNoTracking();
        }

        return query.SingleOrDefaultAsync(
            record => record.PaymentId == paymentId,
            cancellationToken);
    }

    public void Add(CommissionRecord record)
    {
        _db.CommissionRecords.Add(record);
    }

    public async Task<bool> TryAddPendingAsync(
        CommissionRecord record,
        CancellationToken cancellationToken = default)
    {
        _db.CommissionRecords.Add(record);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            _db.Entry(record).State = EntityState.Detached;
            return false;
        }
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return _db.SaveChangesAsync(cancellationToken);
    }
}
