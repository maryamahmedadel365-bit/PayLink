using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PayLink.Api.Infrastructure.Persistence;

#nullable disable

namespace PayLink.Api.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("20261216210100_AddBillerCatalogAndSettlementIngestion")]
public partial class AddBillerCatalogAndSettlementIngestion : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Billers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Code = table.Column<string>(type: "text", nullable: false),
                Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Category = table.Column<string>(type: "text", nullable: false),
                Protocol = table.Column<string>(type: "text", nullable: false),
                IsEnabled = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Billers", x => x.Id));

        migrationBuilder.CreateTable(
            name: "BillerServices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                BillerId = table.Column<Guid>(type: "uuid", nullable: false),
                Code = table.Column<string>(type: "text", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                MinimumAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                MaximumAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                IsEnabled = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BillerServices", x => x.Id);
                table.ForeignKey("FK_BillerServices_Billers_BillerId", x => x.BillerId, "Billers", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "BillerCallbackReceipts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EventId = table.Column<string>(type: "text", nullable: false),
                TransactionReference = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                ReceivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Processed = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_BillerCallbackReceipts", x => x.Id));

        migrationBuilder.CreateTable(
            name: "SettlementFiles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FileName = table.Column<string>(type: "text", nullable: false),
                ImportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                RecordCount = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_SettlementFiles", x => x.Id));

        migrationBuilder.CreateTable(
            name: "BillerInputFields",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                BillerServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Label = table.Column<string>(type: "text", nullable: false),
                DataType = table.Column<string>(type: "text", nullable: false),
                IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                ValidationPattern = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BillerInputFields", x => x.Id);
                table.ForeignKey("FK_BillerInputFields_BillerServices_BillerServiceId", x => x.BillerServiceId, "BillerServices", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "SettlementRecordRows",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SettlementFileId = table.Column<Guid>(type: "uuid", nullable: false),
                PaymentReference = table.Column<string>(type: "text", nullable: false),
                BillerCode = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                Amount = table.Column<decimal>(type: "numeric", nullable: false),
                Currency = table.Column<string>(type: "text", nullable: false),
                BillerReference = table.Column<string>(type: "text", nullable: true),
                SettledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SettlementRecordRows", x => x.Id);
                table.ForeignKey("FK_SettlementRecordRows_SettlementFiles_SettlementFileId", x => x.SettlementFileId, "SettlementFiles", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_Billers_Code", "Billers", "Code", unique: true);
        migrationBuilder.CreateIndex("IX_BillerServices_BillerId_Code", "BillerServices", new[] { "BillerId", "Code" }, unique: true);
        migrationBuilder.CreateIndex("IX_BillerInputFields_BillerServiceId", "BillerInputFields", "BillerServiceId");
        migrationBuilder.CreateIndex("IX_BillerCallbackReceipts_EventId", "BillerCallbackReceipts", "EventId", unique: true);
        migrationBuilder.CreateIndex("IX_BillerCallbackReceipts_TransactionReference_Status", "BillerCallbackReceipts", new[] { "TransactionReference", "Status" }, unique: true);
        migrationBuilder.CreateIndex("IX_SettlementRecordRows_SettlementFileId", "SettlementRecordRows", "SettlementFileId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("BillerCallbackReceipts");
        migrationBuilder.DropTable("BillerInputFields");
        migrationBuilder.DropTable("SettlementRecordRows");
        migrationBuilder.DropTable("BillerServices");
        migrationBuilder.DropTable("SettlementFiles");
        migrationBuilder.DropTable("Billers");
    }
}
