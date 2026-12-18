namespace PayLink.Api.Features.BillerCatalog.Models;

public sealed class Biller
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Protocol { get; set; } = "";
    public bool IsEnabled { get; set; } = true;
    public List<BillerService> Services { get; set; } = [];
}
