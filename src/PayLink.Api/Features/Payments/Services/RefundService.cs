using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.Payments.Services;

public sealed class RefundService
{
    private readonly PayLinkDbContext _db;
    private readonly IWalletService _wallet;

    public RefundService(PayLinkDbContext db, IWalletService wallet)
    { _db = db; _wallet = wallet; }

    public async Task RefundFailedPaymentAsync(Payment payment, Guid actorId,
        CancellationToken cancellationToken)
    {
        if (payment.Status == PaymentStatus.Unknown)
            throw new InvalidOperationException("Unknown payments must never be refunded automatically.");
        if (payment.Status != PaymentStatus.Failed)
            throw new InvalidOperationException("Only a confirmed failed payment can be refunded.");

        var reason = payment.FailureReason ?? "Biller refused payment.";
        // WalletService makes release idempotent. If a process stops after the release,
        // retrying this method will observe the released hold and safely finish the state update.
        await _wallet.ReleaseAsync(payment.Id, actorId);
        payment.TransitionTo(PaymentStatus.Refunded);
        _db.PaymentTransitions.Add(new PaymentTransition(
            payment.Id, PaymentStatus.Failed, PaymentStatus.Refunded, "HeldFundsReleased"));
        _db.Refunds.Add(new Refund(payment.Id, payment.Total, reason));
        await _db.SaveChangesAsync(cancellationToken);
    }
}
