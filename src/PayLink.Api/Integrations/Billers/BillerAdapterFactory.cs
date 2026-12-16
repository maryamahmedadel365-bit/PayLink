using PayLink.Api.Features.Payments.Contracts;

namespace PayLink.Api.Integrations.Billers;

public sealed class BillerAdapterFactory(IServiceProvider services) : IBillerAdapterFactory
{
    public IBillerAdapter GetAdapter(string billerCode) =>
        billerCode.Trim().ToUpperInvariant() switch
        {
            "ELECTROCO" => services.GetRequiredService<ElectroCo.ElectroCoAdapter>(),
            "AQUACO" => services.GetRequiredService<AquaCo.AquaCoAdapter>(),
            "TOPUPNET" => services.GetRequiredService<TopUpNet.TopUpNetAdapter>(),
            _ => throw new KeyNotFoundException($"No adapter is configured for biller '{billerCode}'.")
        };
}
