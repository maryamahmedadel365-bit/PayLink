using System.Text.Json.Serialization;

namespace PayLink.Api.Features.BillerCatalog.Models;

public sealed class BillerInputField
{
    public Guid Id { get; set; }
    public Guid BillerServiceId { get; set; }
    [JsonIgnore]
    public BillerService? BillerService { get; set; }
    public string Name { get; set; } = "";
    public string Label { get; set; } = "";
    public string DataType { get; set; } = "string";
    public bool IsRequired { get; set; } = true;
    public string? ValidationPattern { get; set; }
}
