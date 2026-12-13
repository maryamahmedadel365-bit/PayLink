using PayLink.Api.Features.AccountsWallet.DTOs;

namespace PayLink.Api.Features.AccountsWallet.Interfaces;

public interface IAccountService
{
    Task<AccountResponse> RegisterAsync(
        RegisterRequest request);

    Task<AccountResponse> RegisterAgentAsync(
        RegisterAgentRequest request,
        Guid actorId);

    Task<AccountResponse?> GetAccountAsync(
        Guid accountId);

    Task<AccountResponse> VerifyAsync(
        Guid customerId,
        Guid actorId);

    Task<AccountResponse> BlockAsync(
        Guid customerId,
        Guid actorId,
        BlockAccountRequest request);

    Task<AccountResponse> UnblockAsync(
        Guid customerId,
        Guid actorId);
}