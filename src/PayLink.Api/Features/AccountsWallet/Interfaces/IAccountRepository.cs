using PayLink.Api.Features.AccountsWallet.Models;

namespace PayLink.Api.Features.AccountsWallet.Interfaces;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid accountId);

    Task<Customer?> GetCustomerAsync(Guid customerId);

    Task<Agent?> GetAgentAsync(Guid agentId);
    Task<Account?> GetByEmailAsync(string email);
    Task<bool> EmailExistsAsync(string email);
    Task<bool> PhoneExistsAsync(string phone);

    void AddAccount(Account account);

    void AddWallet(Wallet wallet);

    void AddAuditLog(AuditLog auditLog);
}