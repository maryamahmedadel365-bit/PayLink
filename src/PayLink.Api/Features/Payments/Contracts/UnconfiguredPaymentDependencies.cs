namespace PayLink.Api.Features.Payments.Contracts;

// Temporary composition defaults so the API can start before Person 3 and Person 4 merge their modules.
// Replace these registrations with the real adapter factory and fee calculator during integration.
public sealed class UnconfiguredFeeCalculator : IFeeCalculator
{
    public Task<decimal> CalculateAsync(Guid serviceId, string billerCode, decimal amount, DateTime at,
        CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Fee calculation is not configured. Integrate Person 4's Fees/Commissions module.");
}
public sealed class UnconfiguredBillerAdapterFactory : IBillerAdapterFactory
{
    public IBillerAdapter GetAdapter(string billerCode) =>
        throw new InvalidOperationException($"No biller adapter is registered for '{billerCode}'. Integrate Person 3's Biller Integration module.");
}
