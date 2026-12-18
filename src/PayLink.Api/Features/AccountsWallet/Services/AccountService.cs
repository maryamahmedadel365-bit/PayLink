using System.Net.Mail;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.AccountsWallet.Services;

public class AccountService : IAccountService
{
    private readonly IAccountRepository _accounts;
    private readonly IWalletRepository _wallets;
    private readonly PayLinkDbContext _db;

    public AccountService(
        IAccountRepository accounts,
        IWalletRepository wallets,
        PayLinkDbContext db)
    {
        _accounts = accounts;
        _wallets = wallets;
        _db = db;
    }

    // 1. Register Customer

    public async Task<AccountResponse> RegisterAsync(
        RegisterRequest request)
    {
        ValidateRegistration(
            request.Name,
            request.Email,
            request.Phone);

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _accounts.EmailExistsAsync(email))
        {
            throw new InvalidOperationException("Email already exists.");
        }

        var phone = request.Phone.Trim();
        if (await _accounts.PhoneExistsAsync(phone))
        {
            throw new InvalidOperationException("Phone number already exists.");
        }

        var customer = new Customer
        {
            Name = request.Name.Trim(),
            Email = email,
            Phone = phone
        };
        AccountPasswords.SetPassword(
        customer, request.Password);

        var wallet = new Wallet
        {
            AccountId = customer.Id
        };

        _accounts.AddAccount(customer);
        _accounts.AddWallet(wallet);

        AddAudit(
            customer.Id,
            "RegisterCustomer",
            customer.Id,
            "New customer registration");

        await _db.SaveChangesAsync();

        return ToResponse(customer, wallet.Id);
    }

    // 2. Register Agent

    public async Task<AccountResponse> RegisterAgentAsync(
        RegisterAgentRequest request,
        Guid actorId)
    {
        await EnsureStaffAsync(actorId, adminOnly: true);

        ValidateRegistration(
            request.Name,
            request.Email,
            request.Phone);

        if (string.IsNullOrWhiteSpace(request.AgentCode) ||
            string.IsNullOrWhiteSpace(request.TerminalId))
        {
            throw new ArgumentException(
                "Agent code and terminal ID are required.");
        }

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _accounts.EmailExistsAsync(email))
        {
            throw new InvalidOperationException("Email already exists.");
        }

        var phone = request.Phone.Trim();
        if (await _accounts.PhoneExistsAsync(phone))
        {
            throw new InvalidOperationException("Phone number already exists.");
        }

        var agent = new Agent
        {
            Name = request.Name.Trim(),
            Email = email,
            Phone = phone,
            AgentCode = request.AgentCode.Trim(),
            TerminalId = request.TerminalId.Trim()
        };
        AccountPasswords.SetPassword(
        agent, request.Password);

        var wallet = new Wallet
        {
            AccountId = agent.Id
        };

        _accounts.AddAccount(agent);
        _accounts.AddWallet(wallet);

        AddAudit(
            actorId,
            "RegisterAgent",
            agent.Id,
            "New agent registration");

        await _db.SaveChangesAsync();

        return ToResponse(agent, wallet.Id);
    }

    // 3. Get Account

    public async Task<AccountResponse?> GetAccountAsync(
        Guid accountId)
    {
        var account = await _accounts.GetByIdAsync(accountId);

        if (account == null)
        {
            return null;
        }

        var wallet = await _wallets
            .GetByAccountIdAsync(accountId);

        return ToResponse(account, wallet?.Id);
    }

    // 4. Verify Customer

    public async Task<AccountResponse> VerifyAsync(
        Guid customerId,
        Guid actorId)
    {
        await EnsureStaffAsync(actorId);

        var customer = await GetCustomerOrThrowAsync(
            customerId);

        customer.UpgradeToVerified();

        AddAudit(
            actorId,
            "VerifyCustomer",
            customerId,
            "Customer verification upgraded");

        await _db.SaveChangesAsync();

        return await GetAccountAsync(customerId)
            ?? throw new InvalidOperationException(
                "Customer not found.");
    }

    // 5. Block Customer

    public async Task<AccountResponse> BlockAsync(
        Guid customerId,
        Guid actorId,
        BlockAccountRequest request)
    {
        await EnsureStaffAsync(actorId);

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new ArgumentException(
                "Blocking reason is required.");
        }

        if (request.BlockedUntil.HasValue &&
            (request.BlockedUntil.Value.Kind != DateTimeKind.Utc ||
             request.BlockedUntil.Value <= DateTime.UtcNow))
        {
            throw new ArgumentException(
                "Blocking expiry must be a future UTC date.");
        }

        var customer = await GetCustomerOrThrowAsync(
            customerId);

        customer.Block(request.BlockedUntil);

        AddAudit(
            actorId,
            "BlockCustomer",
            customerId,
            request.Reason);

        await _db.SaveChangesAsync();

        return await GetAccountAsync(customerId)
            ?? throw new InvalidOperationException(
                "Customer not found.");
    }

    // 6. Unblock Customer

    public async Task<AccountResponse> UnblockAsync(
        Guid customerId,
        Guid actorId)
    {
        await EnsureStaffAsync(actorId);

        var customer = await GetCustomerOrThrowAsync(
            customerId);

        customer.Unblock();

        AddAudit(
            actorId,
            "UnblockCustomer",
            customerId,
            "Customer account reactivated");

        await _db.SaveChangesAsync();

        return await GetAccountAsync(customerId)
            ?? throw new InvalidOperationException(
                "Customer not found.");
    }

    // Helper: Find Customer

    private async Task<Customer> GetCustomerOrThrowAsync(
        Guid customerId)
    {
        return await _accounts.GetCustomerAsync(customerId)
            ?? throw new KeyNotFoundException(
                "Customer not found.");
    }

    // Helper: Validate Staff Permissions

    private async Task EnsureStaffAsync(
        Guid actorId,
        bool adminOnly = false)
    {
        var account = await _accounts.GetByIdAsync(actorId);

        if (account is not StaffUser staff)
        {
            throw new UnauthorizedAccessException(
                "Staff permission is required.");
        }

        if (adminOnly && staff.Role != StaffRole.Admin)
        {
            throw new UnauthorizedAccessException(
                "Admin permission is required.");
        }
    }

    // Helper: Registration Validation

    private static void ValidateRegistration(
        string name,
        string email,
        string phone)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Name is required.");
        }

        if (string.IsNullOrWhiteSpace(email) ||
            !MailAddress.TryCreate(email.Trim(), out var address) ||
            !string.Equals(
                address.Address,
                email.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Invalid email address.");
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ArgumentException(
                "Phone number is required.");
        }
    }

    // Helper: Audit Log

    private void AddAudit(
        Guid actorId,
        string action,
        Guid entityId,
        string reason)
    {
        _accounts.AddAuditLog(new AuditLog
        {
            ActorId = actorId,
            Action = action,
            EntityType = "Account",
            EntityId = entityId,
            Reason = reason,
            Details = action
        });
    }

    // Helper: Convert Model to DTO

    private static AccountResponse ToResponse(
        Account account,
        Guid? walletId)
    {
        var customer = account as Customer;

        bool blocked = customer?.IsBlocked(
            DateTime.UtcNow) ?? false;

        return new AccountResponse(
            account.Id,
            account.Name,
            account.Email,
            account.Phone,
            account switch
            {
                Customer => "Customer",
                Agent => "Agent",
                StaffUser => "Staff",
                _ => "Unknown"
            },
            walletId,
            customer?.VerificationLevel,
            customer == null
                ? null
                : blocked
                    ? AccountStatus.Blocked
                    : AccountStatus.Active,
            blocked ? customer?.BlockedUntil : null
        );
    }
    public async Task<Account?> AuthenticateAsync(
    LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return null;
        }

        var email = request.Email.Trim().ToLowerInvariant();

        var account = await _accounts.GetByEmailAsync(email);

        if (account == null ||
            !AccountPasswords.Verify(account, request.Password))
        {
            return null;
        }

        return account;
    }
}