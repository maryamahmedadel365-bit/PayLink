using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Infrastructure.Persistence;
namespace PayLink.Api.Features.Payments.Fraud;

public sealed class DailyLimitRule : IFraudRule
{
    private readonly PayLinkDbContext _db;
    private readonly PaymentFraudOptions _options;
    public DailyLimitRule(PayLinkDbContext db, IOptions<PaymentFraudOptions> options)
    { _db = db; _options = options.Value; }
    public async Task<FraudDecision> CheckAsync(FraudContext context, CancellationToken cancellationToken)
    {
        var limit = context.Account.VerificationLevel == VerificationLevel.Verified
            ? _options.VerifiedDailyLimitEgp : _options.BasicDailyLimitEgp;
        var start = context.Now.Date;
        // The requirements' AMB-3 counts Completed and in-flight payments only.
        // Failed, Refunded and Rejected payments must not consume the daily allowance.
        var used = await _db.Payments.Where(p => p.CustomerId == context.CustomerId &&
            p.CreatedAt >= start &&
            (p.Status == PaymentStatus.Completed ||
             p.Status == PaymentStatus.FundsHeld ||
             p.Status == PaymentStatus.SentToBiller ||
             p.Status == PaymentStatus.Unknown))
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
        return used + context.Amount > limit
            ? new FraudDecision(false, $"Daily payment limit of {limit:N2} EGP would be exceeded.")
            : new FraudDecision(true);
    }
}
