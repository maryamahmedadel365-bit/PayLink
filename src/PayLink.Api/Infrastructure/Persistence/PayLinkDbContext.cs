using Microsoft.EntityFrameworkCore;

using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Features.Notifications.Models;
using PayLink.Api.Features.BillerCatalog.Models;
using PayLink.Api.Features.Reconciliation.Models;
using PayLink.Api.Infrastructure.Messaging.Outbox;

using PaymentSettlementRecord =
    PayLink.Api.Features.Payments.Models.SettlementRecord;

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

    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<Hold> Holds => Set<Hold>();
    public DbSet<TopUp> TopUps => Set<TopUp>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // Member 3 - Biller Catalog
    public DbSet<Biller> Billers => Set<Biller>();
    public DbSet<BillerService> BillerServices => Set<BillerService>();
    public DbSet<BillerInputField> BillerInputFields => Set<BillerInputField>();
    public DbSet<BillerCallbackReceipt> BillerCallbackReceipts
        => Set<BillerCallbackReceipt>();

    // Member 3 - Settlement Ingestion
    public DbSet<SettlementFile> SettlementFiles => Set<SettlementFile>();
    public DbSet<SettlementRecordRow> SettlementRecordRows
        => Set<SettlementRecordRow>();

    // Payment Workflow
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentTransition> PaymentTransitions => Set<PaymentTransition>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<PaymentRefundRequest> PaymentRefundRequests => Set<PaymentRefundRequest>();
    public DbSet<UnknownPaymentRetry> UnknownPaymentRetries
        => Set<UnknownPaymentRetry>();
    public DbSet<PaymentDispatch> PaymentDispatches => Set<PaymentDispatch>();
    public DbSet<BillInquiry> BillInquiries => Set<BillInquiry>();

    public DbSet<PaymentSettlementRecord> SettlementRecords
     => Set<PaymentSettlementRecord>();

    // Reconciliation
    public DbSet<ReconciliationReport> ReconciliationReports
        => Set<ReconciliationReport>();

    public DbSet<ReconciliationDifference> ReconciliationDifferences
        => Set<ReconciliationDifference>();

    // Fees and Commissions
    public DbSet<CommissionRecord> CommissionRecords => Set<CommissionRecord>();

    // Notifications
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PaymentEventOutbox> PaymentEventOutboxes => Set<PaymentEventOutbox>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Account inheritance
        modelBuilder.Entity<Account>().UseTptMappingStrategy();
        modelBuilder.Entity<Account>().ToTable("Users");
        modelBuilder.Entity<Customer>().ToTable("Customers");
        modelBuilder.Entity<Agent>().ToTable("Agents");
        modelBuilder.Entity<StaffUser>().ToTable("Staff");

        modelBuilder.Entity<Account>()
            .HasIndex(a => a.Email)
            .IsUnique();

        modelBuilder.Entity<Account>()
            .HasIndex(a => a.Phone)
            .IsUnique();

        // Wallet
        modelBuilder.Entity<Wallet>().ToTable("Wallets");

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

        // Payment workflow
        modelBuilder.Entity<Payment>().ToTable("Payments");
        modelBuilder.Entity<Payment>().Property(p => p.Reference).HasMaxLength(80);
        modelBuilder.Entity<Payment>().HasIndex(p => p.Reference).IsUnique();
        modelBuilder.Entity<Payment>().HasIndex(p => new { p.CustomerId, p.CreatedAt });
        modelBuilder.Entity<Payment>().Property(p => p.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<Payment>().Property(p => p.Fee).HasPrecision(18, 2);
        modelBuilder.Entity<Payment>().Property(p => p.Total).HasPrecision(18, 2);
        modelBuilder.Entity<Payment>().Property(p => p.Status)
            .HasConversion<string>().HasMaxLength(32);
        modelBuilder.Entity<Payment>().Property(p => p.BillerCode).HasMaxLength(80);
        modelBuilder.Entity<Payment>().Property(p => p.BillerAccountRef).HasMaxLength(200);

        modelBuilder.Entity<PaymentEventOutbox>().ToTable("PaymentEventOutbox");
        modelBuilder.Entity<PaymentEventOutbox>().HasIndex(e => e.EventId).IsUnique();
        modelBuilder.Entity<PaymentEventOutbox>().HasIndex(e => new { e.Status, e.NextAttemptAtUtc });
        modelBuilder.Entity<PaymentEventOutbox>().Property(e => e.EventType).HasMaxLength(120);
        modelBuilder.Entity<PaymentEventOutbox>().Property(e => e.Payload).HasColumnType("text");
        modelBuilder.Entity<PaymentEventOutbox>().Property(e => e.LastError).HasMaxLength(2000);
        modelBuilder.Entity<PaymentEventOutbox>().HasOne<Payment>().WithMany()
            .HasForeignKey(e => e.PaymentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>().HasOne<Customer>().WithMany()
            .HasForeignKey(p => p.CustomerId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>().HasOne<Agent>().WithMany()
            .HasForeignKey(p => p.AgentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>().HasOne<Wallet>().WithMany()
            .HasForeignKey(p => p.AgentWalletId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>().HasOne<Wallet>().WithMany()
            .HasForeignKey(p => p.WalletId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PaymentTransition>().ToTable("PaymentTransitions");
        modelBuilder.Entity<PaymentTransition>().HasOne<Payment>().WithMany()
            .HasForeignKey(t => t.PaymentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PaymentTransition>().Property(t => t.FromStatus)
            .HasConversion<string>();
        modelBuilder.Entity<PaymentTransition>().Property(t => t.ToStatus)
            .HasConversion<string>();
        modelBuilder.Entity<PaymentTransition>().HasIndex(t => new { t.PaymentId, t.At });

        modelBuilder.Entity<IdempotencyRecord>().ToTable("IdempotencyRecords");
        modelBuilder.Entity<IdempotencyRecord>().HasIndex(i => i.Key).IsUnique();
        modelBuilder.Entity<IdempotencyRecord>().HasIndex(i => i.PaymentId).IsUnique();
        modelBuilder.Entity<IdempotencyRecord>().Property(i => i.Key).HasMaxLength(128);
        modelBuilder.Entity<IdempotencyRecord>().Property(i => i.RequestHash).HasMaxLength(64);

        modelBuilder.Entity<IdempotencyRecord>().HasOne<Payment>().WithMany()
            .HasForeignKey(i => i.PaymentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Refund>().ToTable("Refunds");
        modelBuilder.Entity<Refund>().Property(r => r.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<Refund>().HasOne<Payment>().WithMany()
            .HasForeignKey(r => r.PaymentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PaymentRefundRequest>().ToTable("PaymentRefundRequests");
        modelBuilder.Entity<PaymentRefundRequest>().Property(r => r.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<PaymentRefundRequest>().Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
        modelBuilder.Entity<PaymentRefundRequest>().HasIndex(r => r.PaymentId);
        modelBuilder.Entity<PaymentRefundRequest>().HasOne<Payment>().WithMany()
            .HasForeignKey(r => r.PaymentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PaymentRefundRequest>().HasOne<Customer>().WithMany()
            .HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UnknownPaymentRetry>().ToTable("UnknownPaymentRetries");
        modelBuilder.Entity<UnknownPaymentRetry>().HasIndex(r => r.PaymentId).IsUnique();
        modelBuilder.Entity<UnknownPaymentRetry>().HasOne<Payment>().WithMany()
            .HasForeignKey(r => r.PaymentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PaymentDispatch>().ToTable("PaymentDispatches");
        modelBuilder.Entity<PaymentDispatch>().HasIndex(d => d.PaymentId).IsUnique();
        modelBuilder.Entity<PaymentDispatch>()
            .HasIndex(d => new { d.Status, d.NextAttemptAtUtc });
        modelBuilder.Entity<PaymentDispatch>().Property(d => d.Status)
            .HasConversion<string>().HasMaxLength(16);
        modelBuilder.Entity<PaymentDispatch>().Property(d => d.LastError)
            .HasMaxLength(2000);
        modelBuilder.Entity<PaymentDispatch>().HasOne<Payment>().WithMany()
            .HasForeignKey(d => d.PaymentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BillInquiry>().ToTable("BillInquiries");
        modelBuilder.Entity<BillInquiry>().Property(i => i.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<BillInquiry>().Property(i => i.Fee).HasPrecision(18, 2);
        modelBuilder.Entity<BillInquiry>().Property(i => i.Total).HasPrecision(18, 2);
        modelBuilder.Entity<BillInquiry>().HasIndex(i => new { i.CustomerId, i.CreatedAtUtc });
        modelBuilder.Entity<BillInquiry>().HasOne<Customer>().WithMany()
            .HasForeignKey(i => i.CustomerId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BillInquiry>().HasOne<BillerService>().WithMany()
            .HasForeignKey(i => i.ServiceId).OnDelete(DeleteBehavior.Restrict);

        // Payment SettlementRecord (explicitly Payments version)
        modelBuilder.Entity<PaymentSettlementRecord>()
            .ToTable("SettlementRecords");

        modelBuilder.Entity<PaymentSettlementRecord>()
            .Property(r => r.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PaymentSettlementRecord>()
            .HasIndex(r => new
            {
                r.PaymentReference,
                r.BillerReference,
                r.SettlementDate
            });

        modelBuilder.Entity<ReconciliationReport>()
            .ToTable("ReconciliationReports");

        modelBuilder.Entity<ReconciliationDifference>()
            .ToTable("ReconciliationDifferences");

        modelBuilder.Entity<ReconciliationDifference>().HasOne<ReconciliationReport>()
            .WithMany()
            .HasForeignKey(d => d.ReportId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ReconciliationDifference>().HasOne<Payment>()
            .WithMany()
            .HasForeignKey(d => d.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Commissions
        modelBuilder.Entity<CommissionRecord>().ToTable("Commissions");

        modelBuilder.Entity<CommissionRecord>()
            .HasIndex(c => c.PaymentId)
            .IsUnique();

        modelBuilder.Entity<CommissionRecord>()
            .Property(c => c.ServiceFee)
            .HasPrecision(18, 2);

        modelBuilder.Entity<CommissionRecord>()
            .Property(c => c.CommissionAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<CommissionRecord>()
            .Property(c => c.Currency)
            .HasMaxLength(3)
            .IsRequired();

        modelBuilder.Entity<CommissionRecord>()
            .Property(c => c.PaymentReference)
            .HasMaxLength(100)
            .IsRequired();

        modelBuilder.Entity<CommissionRecord>()
            .Property(c => c.FailureReason)
            .HasMaxLength(500);

        // Notifications
        modelBuilder.Entity<Notification>().ToTable("Notifications");
        modelBuilder.Entity<Notification>().Property(n => n.Channel)
            .HasConversion<string>().HasMaxLength(16);

        modelBuilder.Entity<Notification>()
            .HasIndex(n => new { n.EventId, n.Channel })
            .IsUnique();

        modelBuilder.Entity<Notification>().Property(n => n.Status)
            .HasConversion<string>().HasMaxLength(16);
        modelBuilder.Entity<Notification>().Property(n => n.RetryAttempts).HasDefaultValue(0);

        modelBuilder.Entity<Notification>().Property(n => n.Recipient)
            .HasMaxLength(320).IsRequired();

        modelBuilder.Entity<Notification>().Property(n => n.Body)
            .HasMaxLength(2000).IsRequired();

        modelBuilder.Entity<Notification>()
            .HasIndex(n => new { n.PaymentId, n.Channel });

        modelBuilder.Entity<Notification>()
            .HasIndex(n => new { n.Status, n.LastAttemptAtUtc });

        modelBuilder.Entity<Notification>().HasOne<Payment>().WithMany()
            .HasForeignKey(n => n.PaymentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Notification>().HasOne<Account>().WithMany()
            .HasForeignKey(n => n.AccountId).OnDelete(DeleteBehavior.Restrict);

        // Member 3 - Biller Catalog
        modelBuilder.Entity<Biller>().ToTable("Billers");

        modelBuilder.Entity<Biller>()
            .HasIndex(x => x.Code)
            .IsUnique();

        modelBuilder.Entity<Biller>()
            .Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<BillerService>().ToTable("BillerServices");

        modelBuilder.Entity<BillerService>()
            .HasIndex(x => new { x.BillerId, x.Code })
            .IsUnique();

        modelBuilder.Entity<BillerService>()
            .Property(x => x.MinimumAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<BillerService>()
            .Property(x => x.MaximumAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<BillerService>()
            .HasOne(x => x.Biller)
            .WithMany(x => x.Services)
            .HasForeignKey(x => x.BillerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BillerInputField>().ToTable("BillerInputFields");

        modelBuilder.Entity<BillerInputField>()
            .HasOne(x => x.BillerService)
            .WithMany(x => x.InputFields)
            .HasForeignKey(x => x.BillerServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // Member 3 - TopUpNet Callback Receipts
        modelBuilder.Entity<BillerCallbackReceipt>()
            .ToTable("BillerCallbackReceipts");

        modelBuilder.Entity<BillerCallbackReceipt>()
            .HasIndex(x => x.EventId)
            .IsUnique();

        modelBuilder.Entity<BillerCallbackReceipt>()
            .HasIndex(x => new
            {
                x.TransactionReference,
                x.Status
            })
            .IsUnique();

        // Member 3 - Settlement Files
        // Settlement file ingestion relationship
        modelBuilder.Entity<SettlementFile>()
            .HasMany(f => f.Records)
            .WithOne(r => r.SettlementFile)
            .HasForeignKey(r => r.SettlementFileId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PaymentSettlementRecord>()
             .ToTable("SettlementRecords");

        modelBuilder.Entity<PaymentSettlementRecord>()
            .Property(r => r.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PaymentSettlementRecord>()
            .HasIndex(r => new
            {
                r.PaymentReference,
                r.BillerReference,
                r.SettlementDate
            });
    }
}
