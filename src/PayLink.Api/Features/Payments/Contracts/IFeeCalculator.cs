namespace PayLink.Api.Features.Payments.Contracts;

public interface IFeeCalculator
{
    Task<decimal> CalculateAsync(Guid serviceId, string billerCode, decimal amount, DateTime at,
        CancellationToken cancellationToken);
}
