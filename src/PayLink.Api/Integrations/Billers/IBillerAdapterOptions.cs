namespace PayLink.Api.Integrations.Billers;

public sealed class BillerAdapterOptions
{
    public string ElectroCoBaseUrl { get; set; } = "http://mock-billers:8081/electroco/";
    public string AquaCoBaseUrl { get; set; } = "http://mock-billers:8081/aquaco/";
    public string TopUpNetBaseUrl { get; set; } = "http://mock-billers:8081/topupnet/";
    public string ElectroCoSigningSecret { get; set; } = "";
    public string TopUpNetCallbackSecret { get; set; } = "";
    public string PublicCallbackUrl { get; set; } = "http://api:8080/api/biller-callbacks/topupnet";
    public int TimeoutSeconds { get; set; } = 10;
    public int MaxTransientRetries { get; set; } = 2;
}
