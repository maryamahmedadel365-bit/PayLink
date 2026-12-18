using Microsoft.EntityFrameworkCore;
using Npgsql;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.AccountsWallet.Repositories;
using PayLink.Api.Features.AccountsWallet.Services;
using PayLink.Api.Infrastructure.Persistence;
using Xunit;

namespace PayLink.Tests.AccountsWallet;

public class AccountServiceTests
{
    // Create test database context

    private static PayLinkDbContext CreateDb()
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "PAYLINK_TEST_CONNECTION");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Test connection string is missing.");
        }

        var connection =
            new NpgsqlConnectionStringBuilder(
                connectionString);

        if (connection.Database != "paylink_wallet_test")
        {
            throw new InvalidOperationException(
                "Use the dedicated testing database.");
        }

        var options =
            new DbContextOptionsBuilder<PayLinkDbContext>()
                .UseNpgsql(connectionString)
                .Options;

        return new PayLinkDbContext(options);
    }

    // Create AccountService

    private static AccountService CreateService(
        PayLinkDbContext db)
    {
        return new AccountService(
            new AccountRepository(db),
            new WalletRepository(db),
            db);
    }

    // Create test registration request

    private static RegisterRequest NewRequest()
    {
        return new RegisterRequest(
            "Test Customer",
            $"{Guid.NewGuid()}@example.com",
            "010" + Guid.NewGuid().ToString("N")[..8],
            Guid.NewGuid().ToString("N"));
    }

    // Create test staff member

    private static async Task<Guid> CreateStaffAsync(
        PayLinkDbContext db,
        StaffRole role = StaffRole.Admin)
    {
        var staff = new StaffUser
        {
            Name = "Test Staff",
            Email = $"{Guid.NewGuid()}@example.com",
            Phone = "010" + Guid.NewGuid().ToString("N")[..8],
            Role = role
        };

        db.StaffUsers.Add(staff);

        await db.SaveChangesAsync();

        return staff.Id;
    }

    // Test 1: Register Customer

    [Fact]
    public async Task Register_ShouldCreateAccountAndWallet()
    {
        await using var db = CreateDb();

        var service = CreateService(db);

        var account = await service.RegisterAsync(
            NewRequest());

        Assert.Equal(
            VerificationLevel.Basic,
            account.VerificationLevel);

        Assert.Equal(
            AccountStatus.Active,
            account.Status);

        Assert.NotNull(account.WalletId);

        Assert.True(await db.Customers.AnyAsync(
            c => c.Id == account.Id));

        Assert.True(await db.Wallets.AnyAsync(
            w => w.AccountId == account.Id));

        Assert.True(await db.AuditLogs.AnyAsync(
            a => a.EntityId == account.Id &&
                 a.Action == "RegisterCustomer"));
    }

    // Test 2: Duplicate Email

    [Fact]
    public async Task Register_ShouldRejectDuplicateEmail()
    {
        await using var db = CreateDb();

        var service = CreateService(db);

        var request = NewRequest();

        await service.RegisterAsync(request);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RegisterAsync(request));

        Assert.Equal(
            1,
            await db.Accounts.CountAsync(
                a => a.Email == request.Email));
    }

    // Test 3: Duplicate phone number

    [Fact]
    public async Task Register_ShouldRejectDuplicatePhoneNumber()
    {
        await using var db = CreateDb();
        var service = CreateService(db);
        var first = NewRequest();
        await service.RegisterAsync(first);

        var second = first with { Email = $"{Guid.NewGuid()}@example.com" };
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RegisterAsync(second));

        Assert.Equal(1, await db.Accounts.CountAsync(a => a.Phone == first.Phone));
    }

    // Test 4: Verify Customer

    [Fact]
    public async Task Verify_ShouldUpgradeCustomer()
    {
        await using var db = CreateDb();

        var service = CreateService(db);

        var adminId = await CreateStaffAsync(db);

        var account = await service.RegisterAsync(
            NewRequest());

        var result = await service.VerifyAsync(
            account.Id,
            adminId);

        Assert.Equal(
            VerificationLevel.Verified,
            result.VerificationLevel);

        Assert.True(await db.AuditLogs.AnyAsync(
            a => a.EntityId == account.Id &&
                 a.Action == "VerifyCustomer" &&
                 a.ActorId == adminId));
    }

    // Test 5: Block and Unblock

    [Fact]
    public async Task Support_ShouldBlockAndUnblockCustomer()
    {
        await using var db = CreateDb();

        var service = CreateService(db);

        var supportId = await CreateStaffAsync(
            db,
            StaffRole.Support);

        var account = await service.RegisterAsync(
            NewRequest());

        var blocked = await service.BlockAsync(
            account.Id,
            supportId,
            new BlockAccountRequest("Test block"));

        Assert.Equal(
            AccountStatus.Blocked,
            blocked.Status);

        var unblocked = await service.UnblockAsync(
            account.Id,
            supportId);

        Assert.Equal(
            AccountStatus.Active,
            unblocked.Status);

        Assert.True(await db.AuditLogs.AnyAsync(
            a => a.EntityId == account.Id &&
                 a.Action == "BlockCustomer"));

        Assert.True(await db.AuditLogs.AnyAsync(
            a => a.EntityId == account.Id &&
                 a.Action == "UnblockCustomer"));
    }

    // Test 6: Unauthorized Verification

    [Fact]
    public async Task Customer_ShouldNotVerifyOwnAccount()
    {
        await using var db = CreateDb();

        var service = CreateService(db);

        var account = await service.RegisterAsync(
            NewRequest());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.VerifyAsync(
                account.Id,
                account.Id));

        var result = await service.GetAccountAsync(
            account.Id);

        Assert.NotNull(result);

        Assert.Equal(
            VerificationLevel.Basic,
            result.VerificationLevel);
    }
    [Fact]
    public async Task Login_ShouldAcceptCorrectPassword()
    {
        await using var db = CreateDb();

        var service = CreateService(db);
        var request = NewRequest();

        var registered = await service.RegisterAsync(request);

        var account = await service.AuthenticateAsync(
            new LoginRequest(
                request.Email,
                request.Password));

        Assert.NotNull(account);
        Assert.Equal(registered.Id, account.Id);
    }
    [Fact]
    public async Task Login_ShouldRejectWrongPassword()
    {
        await using var db = CreateDb();

        var service = CreateService(db);
        var request = NewRequest();

        await service.RegisterAsync(request);

        var account = await service.AuthenticateAsync(
            new LoginRequest(
                request.Email,
                Guid.NewGuid().ToString("N")));

        Assert.Null(account);
    }
    [Fact]
    public async Task Register_ShouldStorePasswordHash()
    {
        await using var db = CreateDb();

        var service = CreateService(db);
        var request = NewRequest();

        var registered = await service.RegisterAsync(request);

        var account = await db.Accounts.SingleAsync(
            a => a.Id == registered.Id);

        Assert.False(
            string.IsNullOrWhiteSpace(account.PasswordHash));

        Assert.NotEqual(
            request.Password,
            account.PasswordHash);

        Assert.True(
            AccountPasswords.Verify(
                account,
                request.Password));
    }
}