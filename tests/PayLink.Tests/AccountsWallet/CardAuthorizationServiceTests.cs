using PayLink.Api.Features.AccountsWallet.Services;

namespace PayLink.Tests.AccountsWallet;

public sealed class CardAuthorizationServiceTests
{
    private readonly SimulatedCardAuthorizationService _service = new();

    [Fact]
    public async Task ValidCard_IsApproved()
    {
        var result = await _service.AuthorizeAsync(500m, "4111111111111111", default);

        Assert.True(result.Approved);
        Assert.Null(result.Reason);
    }

    [Fact]
    public async Task DeclinedCard_IsRejectedBeforeLedgerProcessing()
    {
        var result = await _service.AuthorizeAsync(500m, "4111111111111110", default);

        Assert.False(result.Approved);
        Assert.Contains("declined", result.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task InvalidCard_IsRejected()
    {
        var result = await _service.AuthorizeAsync(500m, "not-a-card", default);

        Assert.False(result.Approved);
        Assert.Contains("invalid", result.Reason, StringComparison.OrdinalIgnoreCase);
    }
}
