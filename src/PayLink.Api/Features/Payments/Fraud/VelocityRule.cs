using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Infrastructure.Persistence;
namespace PayLink.Api.Features.Payments.Fraud;

public sealed class VelocityRule : IFraudRule
{
    private readonly PayLinkDbContext _db;
    private readonly PaymentFraudOptions _options;
    public VelocityRule(PayLinkDbContext db, IOptions<PaymentFraudOptions> options)
    { _db = db; _options = options.Value; }
    public async Task<FraudDecision> CheckAsync(FraudContext context, CancellationToken cancellationToken)
    {
        var windowStart = context.Now.AddSeconds(-_options.VelocityWindowSeconds);
        var recent = await _db.Payments.CountAsync(p => p.CustomerId == context.CustomerId &&
            p.CreatedAt >= windowStart, cancellationToken);
        if (recent < _options.VelocityMaximumPayments) return new FraudDecision(true);

        var customer = await _db.Customers.SingleOrDefaultAsync(c => c.Id == context.CustomerId, cancellationToken);
        if (customer != null)
        {
            customer.Block(context.Now.AddMinutes(_options.VelocityBlockMinutes));
            _db.AuditLogs.Add(new AuditLog
            {
                ActorId = context.ActorId,
                Action = "VelocityBlock",
                EntityType = "Customer",
                EntityId = context.CustomerId,
                Reason = $"More than {_options.VelocityMaximumPayments} payment attempts in {_options.VelocityWindowSeconds} seconds",
                Details = $"Automatically blocked for {_options.VelocityBlockMinutes} minutes."
            });
            await _db.SaveChangesAsync(cancellationToken);
        }
        return new FraudDecision(false, $"Velocity limit exceeded. Account blocked for {_options.VelocityBlockMinutes} minutes.");
    }
}
