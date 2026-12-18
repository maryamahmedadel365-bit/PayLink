using System.Security.Cryptography;
using System.Text;

namespace PayLink.Api.Integrations.Billers.TopUpNet;

public sealed record TopUpNetCallback(string EventId, string TransactionReference,
    string Status, string? ProviderReference = null, string? ErrorCode = null);

public interface ITopUpNetCallbackSink
{
    Task<bool> HandleAsync(TopUpNetCallback callback, CancellationToken cancellationToken);
}

public static class TopUpNetCallbackSignature
{
    public static string Compute(TopUpNetCallback callback, string secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("TopUpNet callback secret is not configured.");

        var canonical = string.Join('|', callback.EventId, callback.TransactionReference,
            callback.Status, callback.ProviderReference ?? "", callback.ErrorCode ?? "");
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }

    public static bool IsValid(TopUpNetCallback callback, string? signature, string secret)
    {
        if (string.IsNullOrWhiteSpace(signature) || string.IsNullOrWhiteSpace(secret)) return false;
        var expected = Compute(callback, secret);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant()));
    }
}
