namespace PayLink.Api.Features.AccountsWallet.Models;

public class AuditLog
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid ActorId { get; init; }

    public string Action { get; init; }
        = string.Empty;

    public string EntityType { get; init; }
        = string.Empty;

    public Guid EntityId { get; init; }

    public string Reason { get; init; }
        = string.Empty;

    public string Details { get; init; }
        = string.Empty;

    public DateTime CreatedAt { get; init; }
        = DateTime.UtcNow;
}