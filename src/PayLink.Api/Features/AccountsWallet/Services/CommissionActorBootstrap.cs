using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.AccountsWallet.Services;

public static class CommissionActorBootstrap
{
    public static async Task RunAsync(
        IServiceProvider services,
        CommissionActorOptions options)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();

        var account = await db.Accounts
            .SingleOrDefaultAsync(account =>
                account.Id == options.SystemActorId ||
                account.Email == options.Email);

        if (account == null)
        {
            db.StaffUsers.Add(new StaffUser
            {
                Id = options.SystemActorId,
                Name = options.Name,
                Email = options.Email,
                Phone = options.Phone,
                Role = StaffRole.Support
            });

            db.AuditLogs.Add(new AuditLog
            {
                ActorId = options.SystemActorId,
                Action = "BootstrapCommissionActor",
                EntityType = "Account",
                EntityId = options.SystemActorId,
                Reason = "Automated commission actor provisioning",
                Details = "PayLink Commission Service"
            });

            await db.SaveChangesAsync();
            return;
        }

        if (account is not StaffUser { Role: StaffRole.Support })
        {
            throw new InvalidOperationException(
                "Configured commission actor must be a Support staff account.");
        }

        if (account.Id != options.SystemActorId)
        {
            throw new InvalidOperationException(
                "Commission actor email does not match configured actor ID.");
        }
    }
}
