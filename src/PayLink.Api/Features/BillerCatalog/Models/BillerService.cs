using System.Text.Json.Serialization;

namespace PayLink.Api.Features.BillerCatalog.Models;

public sealed class BillerService
{
    public Guid Id { get; set; }
    public Guid BillerId { get; set; }
    [JsonIgnore]
    public Biller? Biller { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal MinimumAmount { get; set; }
    public decimal MaximumAmount { get; set; }
    public bool IsEnabled { get; set; } = true;
    public List<BillerInputField> InputFields { get; set; } = [];
}
