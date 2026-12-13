using System.Text.Json.Serialization;

namespace PayLink.Api.Features.AccountsWallet.Models;

public abstract class Account
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    [JsonIgnore]
    public string? PasswordHash { get; set; }

    public DateTime CreatedAt { get; init; }
        = DateTime.UtcNow;
}