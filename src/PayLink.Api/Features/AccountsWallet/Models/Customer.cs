using PayLink.Api.Features.AccountsWallet.Enums;

namespace PayLink.Api.Features.AccountsWallet.Models;

public class Customer : Account
{
    public VerificationLevel VerificationLevel
        { get; private set; } = VerificationLevel.Basic;

    public AccountStatus Status
        { get; private set; } = AccountStatus.Active;

    public DateTime? BlockedUntil
        { get; private set; }

    public void UpgradeToVerified()
    {
        VerificationLevel = VerificationLevel.Verified;
    }

    public void Block(DateTime? until = null)
    {
        Status = AccountStatus.Blocked;
        BlockedUntil = until;
    }

    public void Unblock()
    {
        Status = AccountStatus.Active;
        BlockedUntil = null;
    }

    public bool IsBlocked(DateTime now)
    {
        if (Status != AccountStatus.Blocked)
        {
            return false;
        }

        return BlockedUntil == null ||
               BlockedUntil > now;
    }
}