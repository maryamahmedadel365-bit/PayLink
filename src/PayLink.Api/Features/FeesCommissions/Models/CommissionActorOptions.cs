namespace PayLink.Api.Features.FeesCommissions.Models;

public sealed class CommissionActorOptions
{
    public const string SectionName = "PayLink:Commission";

    public Guid SystemActorId { get; set; }

    public string Name { get; set; } = "PayLink Commission Service";

    public string Email { get; set; }
        = "commission-service@paylink.internal";

    public string Phone { get; set; } = "01000000001";

    public void Validate()
    {
        if (SystemActorId == Guid.Empty ||
            string.IsNullOrWhiteSpace(Name) ||
            string.IsNullOrWhiteSpace(Email) ||
            string.IsNullOrWhiteSpace(Phone))
        {
            throw new InvalidOperationException(
                "Commission system actor configuration is incomplete.");
        }
    }
}
