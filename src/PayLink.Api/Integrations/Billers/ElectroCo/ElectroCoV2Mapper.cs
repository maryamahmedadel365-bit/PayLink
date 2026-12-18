using System.Security.Cryptography;
using System.Text;

namespace PayLink.Api.Integrations.Billers.ElectroCo;

// API-version-specific mapping stays inside this adapter. Domain money remains EGP decimal.
public sealed class ElectroCoV2Mapper
{
    public ElectroCoV2Request Map(string paymentReference, string meterNumber, decimal amountEgp)
    {
        if (amountEgp <= 0 || decimal.Round(amountEgp, 2) != amountEgp)
            throw new ArgumentOutOfRangeException(nameof(amountEgp), "Amount must be positive with two decimal precision.");
        var piasters = checked((long)(amountEgp * 100m));
        return new ElectroCoV2Request(paymentReference, meterNumber, piasters, "EGP");
    }


    public string SignStatusQuery(string paymentReference, string secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("ElectroCo v2 signing secret is not configured.");
        var canonical = $"GET\n/api/v2/payments/{paymentReference}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }

    public string SignInquiry(string accountReference, string secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("ElectroCo v2 signing secret is not configured.");
        var canonical = $"GET\n/api/v2/inquiries/{accountReference}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }

    public string Sign(ElectroCoV2Request request, string secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("ElectroCo v2 signing secret is not configured.");
        var canonical = $"{request.Reference}\n{request.MeterNumber}\n{request.AmountInPiasters}\n{request.Currency}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }
}

public sealed record ElectroCoV2Request(string Reference, string MeterNumber, long AmountInPiasters, string Currency);
