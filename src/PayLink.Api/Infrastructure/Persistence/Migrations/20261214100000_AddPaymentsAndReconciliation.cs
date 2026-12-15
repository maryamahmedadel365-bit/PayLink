using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PayLink.Api.Infrastructure.Persistence;

#nullable disable

namespace PayLink.Api.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("20261214100000_AddPaymentsAndReconciliation")]
public partial class AddPaymentsAndReconciliation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Payments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Reference = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                AgentId = table.Column<Guid>(type: "uuid", nullable: true),
                ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                WalletId = table.Column<Guid>(type: "uuid", nullable: false),
                BillerCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                BillerAccountRef = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Fee = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                FailureReason = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Payments", x => x.Id);
                table.ForeignKey("FK_Payments_Wallets_WalletId", x => x.WalletId, "Wallets", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_Payments_Customers_CustomerId", x => x.CustomerId, "Customers", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_Payments_Agents_AgentId", x => x.AgentId, "Agents", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ReconciliationReports",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RunDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                TotalChecked = table.Column<int>(type: "integer", nullable: false),
                TotalDifferences = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_ReconciliationReports", x => x.Id));

        migrationBuilder.CreateTable(
            name: "SettlementRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PaymentReference = table.Column<string>(type: "text", nullable: false),
                BillerReference = table.Column<string>(type: "text", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                SettlementDate = table.Column<DateOnly>(type: "date", nullable: false),
                ImportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_SettlementRecords", x => x.Id));

        migrationBuilder.CreateTable(
            name: "IdempotencyRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                ResponseSnapshot = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IdempotencyRecords", x => x.Id);
                table.ForeignKey("FK_IdempotencyRecords_Payments_PaymentId", x => x.PaymentId, "Payments", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PaymentTransitions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                FromStatus = table.Column<string>(type: "text", nullable: true),
                ToStatus = table.Column<string>(type: "text", nullable: false),
                Event = table.Column<string>(type: "text", nullable: false),
                At = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PaymentTransitions", x => x.Id);
                table.ForeignKey("FK_PaymentTransitions_Payments_PaymentId", x => x.PaymentId, "Payments", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Refunds",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Reason = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                RequestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Refunds", x => x.Id);
                table.ForeignKey("FK_Refunds_Payments_PaymentId", x => x.PaymentId, "Payments", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "UnknownPaymentRetries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Exhausted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UnknownPaymentRetries", x => x.Id);
                table.ForeignKey("FK_UnknownPaymentRetries_Payments_PaymentId", x => x.PaymentId, "Payments", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ReconciliationDifferences",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ReportId = table.Column<Guid>(type: "uuid", nullable: false),
                PaymentId = table.Column<Guid>(type: "uuid", nullable: true),
                Type = table.Column<string>(type: "text", nullable: false),
                PayLinkStatus = table.Column<string>(type: "text", nullable: false),
                BillerStatus = table.Column<string>(type: "text", nullable: false),
                ReviewStatus = table.Column<string>(type: "text", nullable: false),
                PaymentReference = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReconciliationDifferences", x => x.Id);
                table.ForeignKey("FK_ReconciliationDifferences_Payments_PaymentId", x => x.PaymentId, "Payments", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_ReconciliationDifferences_ReconciliationReports_ReportId", x => x.ReportId, "ReconciliationReports", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(name: "IX_Payments_Reference", table: "Payments", column: "Reference", unique: true);
        migrationBuilder.CreateIndex(name: "IX_Payments_WalletId", table: "Payments", column: "WalletId");
        migrationBuilder.CreateIndex(name: "IX_Payments_CustomerId", table: "Payments", column: "CustomerId");
        migrationBuilder.CreateIndex(name: "IX_Payments_AgentId", table: "Payments", column: "AgentId");
        migrationBuilder.CreateIndex(name: "IX_Payments_CustomerId_CreatedAt", table: "Payments", columns: new[] { "CustomerId", "CreatedAt" });
        migrationBuilder.CreateIndex(name: "IX_IdempotencyRecords_Key", table: "IdempotencyRecords", column: "Key", unique: true);
        migrationBuilder.CreateIndex(name: "IX_IdempotencyRecords_PaymentId", table: "IdempotencyRecords", column: "PaymentId", unique: true);
        migrationBuilder.CreateIndex(name: "IX_PaymentTransitions_PaymentId_At", table: "PaymentTransitions", columns: new[] { "PaymentId", "At" });
        migrationBuilder.CreateIndex(name: "IX_Refunds_PaymentId", table: "Refunds", column: "PaymentId");
        migrationBuilder.CreateIndex(name: "IX_UnknownPaymentRetries_PaymentId", table: "UnknownPaymentRetries", column: "PaymentId", unique: true);
        migrationBuilder.CreateIndex(name: "IX_SettlementRecords_PaymentReference_BillerReference_SettlementDate", table: "SettlementRecords", columns: new[] { "PaymentReference", "BillerReference", "SettlementDate" });
        migrationBuilder.CreateIndex(name: "IX_ReconciliationDifferences_ReportId", table: "ReconciliationDifferences", column: "ReportId");
        migrationBuilder.CreateIndex(name: "IX_ReconciliationDifferences_PaymentId", table: "ReconciliationDifferences", column: "PaymentId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "IdempotencyRecords");
        migrationBuilder.DropTable(name: "PaymentTransitions");
        migrationBuilder.DropTable(name: "Refunds");
        migrationBuilder.DropTable(name: "UnknownPaymentRetries");
        migrationBuilder.DropTable(name: "ReconciliationDifferences");
        migrationBuilder.DropTable(name: "SettlementRecords");
        migrationBuilder.DropTable(name: "Payments");
        migrationBuilder.DropTable(name: "ReconciliationReports");
    }
}
