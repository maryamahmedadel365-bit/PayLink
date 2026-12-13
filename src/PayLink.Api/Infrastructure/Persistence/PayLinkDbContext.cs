using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.AccountsWallet.Models;

namespace PayLink.Api.Infrastructure.Persistence;

public class PayLinkDbContext : DbContext
{
    public PayLinkDbContext(
        DbContextOptions<PayLinkDbContext> options)
        : base(options)
    {
    }

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Agent> Agents => Set<Agent>();

    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();

    public DbSet<Wallet> Wallets => Set<Wallet>();

    public DbSet<LedgerEntry> LedgerEntries
        => Set<LedgerEntry>();

    public DbSet<Hold> Holds => Set<Hold>();

    public DbSet<TopUp> TopUps => Set<TopUp>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Account inheritance
        modelBuilder.Entity<Account>()
            .UseTptMappingStrategy();

        modelBuilder.Entity<Account>().ToTable("Users");
        modelBuilder.Entity<Customer>().ToTable("Customers");
        modelBuilder.Entity<Agent>().ToTable("Agents");
        modelBuilder.Entity<StaffUser>().ToTable("Staff");

        modelBuilder.Entity<Account>()
            .HasIndex(a => a.Email)
            .IsUnique();

        // Wallet
        modelBuilder.Entity<Wallet>()
            .ToTable("Wallets");

        modelBuilder.Entity<Wallet>()
            .HasIndex(w => w.AccountId)
            .IsUnique();

        modelBuilder.Entity<Wallet>()
            .HasOne<Account>()
            .WithOne()
            .HasForeignKey<Wallet>(w => w.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Wallet>()
            .Property(w => w.Currency)
            .HasMaxLength(3);

        // Ledger entries
        modelBuilder.Entity<LedgerEntry>()
            .HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(e => e.WalletId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<LedgerEntry>()
            .Property(e => e.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<LedgerEntry>()
            .HasIndex(e => new
            {
                e.WalletId,
                e.ReferenceId,
                e.Type,
                e.Bucket
            })
            .IsUnique();

        // Holds
        modelBuilder.Entity<Hold>()
            .HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(h => h.WalletId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Hold>()
            .Property(h => h.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Hold>()
            .HasIndex(h => h.PaymentId)
            .IsUnique();

        // Top-ups
        modelBuilder.Entity<TopUp>()
            .HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(t => t.WalletId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TopUp>()
            .Property(t => t.Amount)
            .HasPrecision(18, 2);

        // Audit logs
        modelBuilder.Entity<AuditLog>()
            .HasOne<Account>()
            .WithMany()
            .HasForeignKey(a => a.ActorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AuditLog>()
            .HasIndex(a => a.CreatedAt);
    }
}