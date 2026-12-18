using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Features.Payments.Fraud;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.FeesCommissions.Services;

public sealed class RuntimeSettingsService(PayLinkDbContext db, FeeRulesOptions fees,
    IOptions<PaymentFraudOptions> fraudOptions)
{
    private readonly object _gate = new();

    public RuntimeSettingsResponse Get()
    {
        lock (_gate)
        {
            var fraud = fraudOptions.Value;
            return new(fees.ElectricityWaterFixedFee, fees.MobilePercentage,
                fees.MobileMinimumFee, fees.AgentCommissionRate, fees.InternetThreshold,
                fees.InternetLowerFee, fees.InternetUpperFee, fraud.BasicDailyLimitEgp,
                fraud.VerifiedDailyLimitEgp, fraud.MinimumSinglePaymentEgp,
                fraud.MaximumSinglePaymentEgp);
        }
    }

    public async Task<RuntimeSettingsResponse> UpdateAsync(RuntimeSettingsUpdateRequest request,
        Guid actorId, CancellationToken ct)
    {
        lock (_gate)
        {
            var old = Get();
            var updated = old with
            {
                ElectricityWaterFixedFee = request.ElectricityWaterFixedFee ?? old.ElectricityWaterFixedFee,
                MobilePercentage = request.MobilePercentage ?? old.MobilePercentage,
                MobileMinimumFee = request.MobileMinimumFee ?? old.MobileMinimumFee,
                AgentCommissionRate = request.AgentCommissionRate ?? old.AgentCommissionRate,
                InternetThreshold = request.InternetThreshold ?? old.InternetThreshold,
                InternetLowerFee = request.InternetLowerFee ?? old.InternetLowerFee,
                InternetUpperFee = request.InternetUpperFee ?? old.InternetUpperFee,
                BasicDailyLimitEgp = request.BasicDailyLimitEgp ?? old.BasicDailyLimitEgp,
                VerifiedDailyLimitEgp = request.VerifiedDailyLimitEgp ?? old.VerifiedDailyLimitEgp,
                MinimumSinglePaymentEgp = request.MinimumSinglePaymentEgp ?? old.MinimumSinglePaymentEgp,
                MaximumSinglePaymentEgp = request.MaximumSinglePaymentEgp ?? old.MaximumSinglePaymentEgp
            };
            Validate(updated);

            Apply(updated);
            db.AuditLogs.Add(new AuditLog
            {
                ActorId = actorId,
                Action = "RuntimeSettingsUpdated",
                EntityType = "RuntimeSettings",
                EntityId = actorId,
                Reason = "Admin changed runtime fee or payment limits.",
                Details = $"Old: {JsonSerializer.Serialize(old)} New: {JsonSerializer.Serialize(updated)}"
            });
            try
            {
                db.SaveChangesAsync(ct).GetAwaiter().GetResult();
            }
            catch
            {
                Apply(old);
                throw;
            }
            return updated;
        }
    }

    private void Apply(RuntimeSettingsResponse value)
    {
        fees.ElectricityWaterFixedFee = value.ElectricityWaterFixedFee;
        fees.MobilePercentage = value.MobilePercentage;
        fees.MobileMinimumFee = value.MobileMinimumFee;
        fees.AgentCommissionRate = value.AgentCommissionRate;
        fees.InternetThreshold = value.InternetThreshold;
        fees.InternetLowerFee = value.InternetLowerFee;
        fees.InternetUpperFee = value.InternetUpperFee;
        fraudOptions.Value.BasicDailyLimitEgp = value.BasicDailyLimitEgp;
        fraudOptions.Value.VerifiedDailyLimitEgp = value.VerifiedDailyLimitEgp;
        fraudOptions.Value.MinimumSinglePaymentEgp = value.MinimumSinglePaymentEgp;
        fraudOptions.Value.MaximumSinglePaymentEgp = value.MaximumSinglePaymentEgp;
    }

    private static void Validate(RuntimeSettingsResponse value)
    {
        var feeRules = new FeeRulesOptions
        {
            ElectricityWaterFixedFee = value.ElectricityWaterFixedFee,
            MobilePercentage = value.MobilePercentage,
            MobileMinimumFee = value.MobileMinimumFee,
            AgentCommissionRate = value.AgentCommissionRate,
            InternetThreshold = value.InternetThreshold,
            InternetLowerFee = value.InternetLowerFee,
            InternetUpperFee = value.InternetUpperFee,
            Promotion = new PromotionOptions()
        };
        feeRules.Validate();
        if (value.MinimumSinglePaymentEgp <= 0m ||
            value.MaximumSinglePaymentEgp < value.MinimumSinglePaymentEgp ||
            value.BasicDailyLimitEgp <= 0m || value.VerifiedDailyLimitEgp < value.BasicDailyLimitEgp ||
            value.MinimumSinglePaymentEgp != decimal.Round(value.MinimumSinglePaymentEgp, 2) ||
            value.MaximumSinglePaymentEgp != decimal.Round(value.MaximumSinglePaymentEgp, 2))
            throw new ArgumentException("Payment limits must be positive, ordered and use two decimals.");
    }
}
