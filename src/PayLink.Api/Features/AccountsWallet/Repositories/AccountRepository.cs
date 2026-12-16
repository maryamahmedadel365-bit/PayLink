using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.AccountsWallet.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly PayLinkDbContext _db;

    public AccountRepository(PayLinkDbContext db)
    {
        _db = db;
    }

    public async Task<Account?> GetByIdAsync(Guid accountId)
    {
        return await _db.Accounts
            .FirstOrDefaultAsync(a => a.Id == accountId);
    }

    public async Task<Customer?> GetCustomerAsync(Guid customerId)
    {
        return await _db.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId);
    }

    public async Task<Agent?> GetAgentAsync(Guid agentId)
    {
        return await _db.Agents
            .FirstOrDefaultAsync(a => a.Id == agentId);
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        return await _db.Accounts.AnyAsync(a => a.Email == email);
    }

    public async Task<bool> PhoneExistsAsync(string phone)
    {
        return await _db.Accounts.AnyAsync(a => a.Phone == phone);
    }

    public void AddAccount(Account account)
    {
        _db.Accounts.Add(account);
    }

    public void AddWallet(Wallet wallet)
    {
        _db.Wallets.Add(wallet);
    }

    public void AddAuditLog(AuditLog auditLog)
    {
        _db.AuditLogs.Add(auditLog);
    }
    public async Task<Account?> GetByEmailAsync(
    string email)
    {
        return await _db.Accounts
            .SingleOrDefaultAsync(a => a.Email == email);
    }
}