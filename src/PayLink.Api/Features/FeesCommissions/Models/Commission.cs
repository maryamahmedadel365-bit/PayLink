namespace PayLink.Api.Features.FeesCommissions.Models;

public enum CommissionCreditStatus
{
    Credited,
    AlreadyCredited,
    NotEligible,
    Failed
}

public sealed record CommissionCreditResult(
    CommissionCreditStatus Status,
    decimal Amount,
    string Reason)
{
    public bool Credited => Status == CommissionCreditStatus.Credited;
}
