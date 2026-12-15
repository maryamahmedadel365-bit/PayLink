namespace PayLink.Api.Features.FeesCommissions.Models;

public sealed class FeeRulesOptions
{
    public const string SectionName = "Fees";

    public decimal ElectricityWaterFixedFee { get; set; } = 2.50m;

    public decimal MobilePercentage { get; set; } = 0.015m;

    public decimal MobileMinimumFee { get; set; } = 1.00m;

    public decimal AgentCommissionRate { get; set; } = 0.40m;

    public decimal InternetThreshold { get; set; } = 200.00m;

    public decimal InternetLowerFee { get; set; } = 2.00m;

    public decimal InternetUpperFee { get; set; } = 4.00m;

    public PromotionOptions Promotion { get; set; } = new();

    public void Validate()
    {
        if (Promotion == null)
        {
            throw new InvalidOperationException(
                "Promotion configuration is required.");
        }

        if (ElectricityWaterFixedFee < 0m ||
            MobilePercentage < 0m ||
            MobilePercentage > 1m ||
            MobileMinimumFee < 0m ||
            AgentCommissionRate < 0m ||
            AgentCommissionRate > 1m ||
            InternetThreshold <= 0m ||
            InternetLowerFee < 0m ||
            InternetUpperFee < InternetLowerFee ||
            !HasAtMostTwoDecimals(ElectricityWaterFixedFee) ||
            !HasAtMostTwoDecimals(MobileMinimumFee) ||
            !HasAtMostTwoDecimals(AgentCommissionRate) ||
            !HasAtMostTwoDecimals(InternetThreshold) ||
            !HasAtMostTwoDecimals(InternetLowerFee) ||
            !HasAtMostTwoDecimals(InternetUpperFee))
        {
            throw new InvalidOperationException(
                "Fee configuration contains invalid values.");
        }

        if (!Promotion.Enabled)
        {
            return;
        }

        if (!Promotion.BillerId.HasValue ||
            Promotion.BillerId.Value == Guid.Empty ||
            !Promotion.StartsAtUtc.HasValue ||
            !Promotion.EndsAtUtc.HasValue ||
            Promotion.EndsAtUtc <= Promotion.StartsAtUtc)
        {
            throw new InvalidOperationException(
                "Enabled promotion configuration is incomplete or invalid.");
        }
    }

    private static bool HasAtMostTwoDecimals(decimal value)
    {
        return value == decimal.Round(value, 2);
    }
}

public sealed class PromotionOptions
{
    public bool Enabled { get; set; }

    public Guid? BillerId { get; set; }

    public DateTimeOffset? StartsAtUtc { get; set; }

    public DateTimeOffset? EndsAtUtc { get; set; }

    public bool IsActive(Guid billerId, DateTimeOffset nowUtc)
    {
        return Enabled
            && BillerId == billerId
            && StartsAtUtc.HasValue
            && EndsAtUtc.HasValue
            && nowUtc >= StartsAtUtc.Value
            && nowUtc < EndsAtUtc.Value;
    }
}
