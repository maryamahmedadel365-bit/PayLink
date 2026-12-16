namespace PayLink.Api.Features.BillerCatalog.Contracts;

public sealed record BillerServiceSnapshot(Guid ServiceId, string BillerCode,
    string BillerName, string Protocol, decimal MinimumAmount, decimal MaximumAmount);

public sealed record CatalogPaymentValidation(bool IsValid, BillerServiceSnapshot? Service,
    IReadOnlyList<string> Errors);

public interface IBillerCatalog
{
    Task<CatalogPaymentValidation> ValidatePaymentAsync(Guid serviceId, decimal amount,
        IReadOnlyDictionary<string, string> customerInputs, CancellationToken cancellationToken);
}
