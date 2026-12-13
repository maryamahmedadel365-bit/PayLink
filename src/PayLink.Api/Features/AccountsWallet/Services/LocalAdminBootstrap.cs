using Microsoft.EntityFrameworkCore;
using Npgsql;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.AccountsWallet.Services;

public static class LocalAdminBootstrap
{
    public static async Task RunAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment() ||
            !app.Configuration.GetValue<bool>("PayLink:EnableLocalDemo"))
        {
            throw new InvalidOperationException("Local development only.");
        }

        var connection = new NpgsqlConnectionStringBuilder(
            app.Configuration.GetConnectionString("DefaultConnection"));
        if (connection.Host is not ("localhost" or "127.0.0.1" or "::1") ||
            connection.Database != "paylink")
        {
            throw new InvalidOperationException("Use the local paylink development database.");
        }

        var password = Environment.GetEnvironmentVariable("PAYLINK_BOOTSTRAP_PASSWORD")
            ?? throw new InvalidOperationException("Bootstrap password is missing.");

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
        const string email = "admin@paylink.test";
        var account = await db.Accounts.SingleOrDefaultAsync(a => a.Email == email);

        if (account == null)
        {
            account = new StaffUser
            {
                Name = "Demo Admin",
                Email = email,
                Phone = "01000000000",
                Role = StaffRole.Admin
            };
            db.StaffUsers.Add((StaffUser)account);
        }
        else if (account is not StaffUser { Role: StaffRole.Admin })
        {
            throw new InvalidOperationException("Existing email is not an admin; refusing to change its role.");
        }
        else if (!string.IsNullOrEmpty(account.PasswordHash))
        {
            Console.WriteLine("Local admin already has a password; no changes made.");
            return;
        }

        AccountPasswords.SetPassword(account, password);
        db.AuditLogs.Add(new AuditLog
        {
            ActorId = account.Id,
            Action = "BootstrapLocalAdmin",
            EntityType = "Account",
            EntityId = account.Id,
            Reason = "Local development initialization",
            Details = "Initial password configured; no secret recorded."
        });
        await db.SaveChangesAsync();
        Console.WriteLine("Local admin initialized: admin@paylink.test");
    }
}
